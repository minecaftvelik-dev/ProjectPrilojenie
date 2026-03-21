using System.Threading.Channels;
using Microsoft.EntityFrameworkCore;

namespace VerifyShot.Api.Services;

public class BlockchainQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateBounded<Guid>(new BoundedChannelOptions(1000)
    {
        FullMode = BoundedChannelFullMode.Wait
    });

    public ChannelWriter<Guid> Writer => _channel.Writer;
    public ChannelReader<Guid> Reader => _channel.Reader;
}

public class BlockchainBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly BlockchainQueue _queue;
    private readonly IBlockchainService _blockchainService;
    private readonly ILogger<BlockchainBackgroundService> _logger;
    private const int MaxRetries = 3;

    public BlockchainBackgroundService(
        IServiceScopeFactory scopeFactory,
        BlockchainQueue queue,
        IBlockchainService blockchainService,
        ILogger<BlockchainBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _queue = queue;
        _blockchainService = blockchainService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Blockchain background service started");

        // Re-enqueue any pending items from previous runs
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDb>();
            var pendingIds = await db.Evidence
                .Where(e => e.BlockchainStatus == "pending" || e.BlockchainStatus == "failed")
                .Select(e => e.Id)
                .ToListAsync(stoppingToken);

            foreach (var id in pendingIds)
                await _queue.Writer.WriteAsync(id, stoppingToken);

            if (pendingIds.Count > 0)
                _logger.LogInformation("Re-enqueued {Count} pending blockchain registrations", pendingIds.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to re-enqueue pending items");
        }

        await foreach (var evidenceId in _queue.Reader.ReadAllAsync(stoppingToken))
        {
            await ProcessWithRetryAsync(evidenceId, stoppingToken);
        }
    }

    private async Task ProcessWithRetryAsync(Guid evidenceId, CancellationToken ct)
    {
        for (int attempt = 1; attempt <= MaxRetries; attempt++)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDb>();

                var evidence = await db.Evidence.FindAsync(new object[] { evidenceId }, ct);
                if (evidence == null)
                {
                    _logger.LogWarning("Evidence {Id} not found, skipping", evidenceId);
                    return;
                }

                if (evidence.BlockchainStatus == "confirmed")
                {
                    _logger.LogInformation("Evidence {Id} already confirmed, skipping", evidenceId);
                    return;
                }

                var result = await _blockchainService.RegisterHashAsync(evidence.Sha256);

                evidence.TxHash = result.TxHash;
                evidence.BlockchainStatus = "confirmed";
                evidence.BlockchainTimestamp = DateTime.UtcNow;
                await db.SaveChangesAsync(ct);

                _logger.LogInformation(
                    "Evidence {Id} registered on-chain. TxHash: {TxHash}",
                    evidenceId,
                    result.TxHash
                );
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to register evidence {Id} on-chain (attempt {Attempt}/{Max})",
                    evidenceId,
                    attempt,
                    MaxRetries
                );

                if (attempt == MaxRetries)
                {
                    try
                    {
                        using var scope = _scopeFactory.CreateScope();
                        var db = scope.ServiceProvider.GetRequiredService<AppDb>();
                        var evidence = await db.Evidence.FindAsync(new object[] { evidenceId }, ct);
                        if (evidence != null)
                        {
                            evidence.BlockchainStatus = "failed";
                            await db.SaveChangesAsync(ct);
                        }
                    }
                    catch (Exception innerEx)
                    {
                        _logger.LogError(innerEx, "Failed to update status to 'failed' for {Id}", evidenceId);
                    }
                }
                else
                {
                    await Task.Delay(TimeSpan.FromSeconds(attempt * 2), ct);
                }
            }
        }
    }
}
