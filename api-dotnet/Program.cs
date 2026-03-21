using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using VerifyShot.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Fix PostgreSQL timestamp handling
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

// PostgreSQL — reads from environment variable or appsettings
var connStr = Environment.GetEnvironmentVariable("DATABASE_URL")
    ?? builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Host=localhost;Port=5432;Database=verifyshot;Username=postgres;Password=postgres";

builder.Services.AddDbContext<AppDb>(o => o.UseNpgsql(connStr));
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader()));

// Avalanche C-Chain blockchain services
var blockchainConfig = new BlockchainConfig
{
    RpcUrl = Environment.GetEnvironmentVariable("AVAX_RPC_URL")
        ?? builder.Configuration["Blockchain:RpcUrl"]
        ?? "https://api.avax.network/ext/bc/C/rpc",
    ContractAddress = Environment.GetEnvironmentVariable("AVAX_CONTRACT_ADDRESS")
        ?? builder.Configuration["Blockchain:ContractAddress"]
        ?? "",
    PrivateKey = Environment.GetEnvironmentVariable("AVAX_PRIVATE_KEY")
        ?? builder.Configuration["Blockchain:PrivateKey"]
        ?? "",
    ChainId = int.TryParse(
        Environment.GetEnvironmentVariable("AVAX_CHAIN_ID")
        ?? builder.Configuration["Blockchain:ChainId"],
        out var chainId) ? chainId : 43114
};

builder.Services.AddSingleton(blockchainConfig);
builder.Services.AddSingleton<BlockchainQueue>();

if (!string.IsNullOrEmpty(blockchainConfig.ContractAddress) && !string.IsNullOrEmpty(blockchainConfig.PrivateKey))
{
    builder.Services.AddSingleton<IBlockchainService, AvalancheBlockchainService>();
    builder.Services.AddHostedService<BlockchainBackgroundService>();
    Console.WriteLine("  Blockchain: Avalanche C-Chain enabled");
}
else
{
    Console.WriteLine("  Blockchain: Disabled (AVAX_CONTRACT_ADDRESS or AVAX_PRIVATE_KEY not set)");
}

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDb>();
    try
    {
        // Create tables if they don't exist
        db.Database.EnsureCreated();
        // Test connection
        var count = db.Evidence.Count();
        Console.WriteLine($"  Database OK. {count} evidence records.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"  Database error: {ex.Message}");
        Console.WriteLine("  Attempting to create tables...");
        db.Database.EnsureCreated();
        Console.WriteLine("  Database tables created.");
    }

    // Ensure WaitlistEntries table exists (EnsureCreated may skip it if DB already exists)
    try
    {
        db.Database.ExecuteSqlRaw(@"
            CREATE TABLE IF NOT EXISTS ""WaitlistEntries"" (
                ""Id"" SERIAL PRIMARY KEY,
                ""Email"" TEXT NOT NULL,
                ""Source"" TEXT NOT NULL DEFAULT 'landing',
                ""CreatedAtUtc"" TIMESTAMP NOT NULL DEFAULT NOW(),
                ""IpAddress"" TEXT,
                ""UserAgent"" TEXT
            )");
        Console.WriteLine("  WaitlistEntries table ready.");
    }
    catch (Exception wex)
    {
        Console.WriteLine($"  WaitlistEntries table check: {wex.Message}");
    }
}

app.UseCors();
app.UseStaticFiles();

// POST /api/evidence/photo
app.MapPost("/api/evidence/photo", async (HttpRequest request, AppDb db) =>
{
    var form = await request.ReadFormAsync();
    var file = form.Files.GetFile("file");
    if (file == null || file.Length == 0)
        return Results.BadRequest(new { error = "No file provided" });
    if (file.Length > 20 * 1024 * 1024)
        return Results.BadRequest(new { error = "File too large (max 20MB)" });

    var allowedExtensions = new HashSet<string> { ".jpg", ".jpeg", ".png", ".webp", ".heic" };
    var storageDir = Path.Combine(app.Environment.ContentRootPath, "Storage");
    Directory.CreateDirectory(storageDir);
    var fileId = Guid.NewGuid();
    var ext = Path.GetExtension(file.FileName)?.ToLowerInvariant() ?? ".jpg";
    if (!allowedExtensions.Contains(ext)) ext = ".jpg";
    var fileName = fileId.ToString() + ext;
    var filePath = Path.Combine(storageDir, fileName);

    using (var stream = new FileStream(filePath, FileMode.Create))
        await file.CopyToAsync(stream);

    string sha256;
    using (var sha = SHA256.Create())
    using (var stream = new FileStream(filePath, FileMode.Open))
    {
        var hash = await sha.ComputeHashAsync(stream);
        sha256 = BitConverter.ToString(hash).Replace("-", "").ToLower();
    }

    var captureMethod = form.ContainsKey("capture_method") ? form["capture_method"].ToString() : "live_web_capture";
    double? geoLat = double.TryParse(form["geo_lat"], out var lat) ? lat : null;
    double? geoLon = double.TryParse(form["geo_lon"], out var lon) ? lon : null;
    double? geoAcc = double.TryParse(form["geo_accuracy"], out var acc) ? acc : null;

    var now = DateTime.UtcNow;

    object? geoObj = null;
    if (geoLat.HasValue && geoLon.HasValue)
        geoObj = new { lat = geoLat.Value, lon = geoLon.Value, accuracy = geoAcc };

    var cert = new
    {
        version = "1.0",
        evidence_id = fileId.ToString(),
        sha256 = sha256,
        created_at_utc = now.ToString("o"),
        type = "photo",
        capture_method = captureMethod,
        file_size_bytes = file.Length,
        geo = geoObj
    };

    var evidence = new Evidence
    {
        Id = fileId,
        Type = "photo",
        CreatedAtUtc = now,
        Sha256 = sha256,
        FilePath = fileName,
        CertificateJson = JsonSerializer.Serialize(cert),
        CaptureMethod = captureMethod,
        GeoLat = geoLat,
        GeoLon = geoLon,
        GeoAccuracy = geoAcc,
        FileSizeBytes = file.Length,
        UserAgent = request.Headers.UserAgent.ToString(),
        BlockchainStatus = "pending"
    };
    db.Evidence.Add(evidence);
    await db.SaveChangesAsync();

    // Enqueue for blockchain registration
    var queue = request.HttpContext.RequestServices.GetService<BlockchainQueue>();
    if (queue != null)
        await queue.Writer.WriteAsync(fileId);

    var baseUrl = request.Scheme + "://" + request.Host;
    return Results.Ok(new
    {
        id = fileId,
        sha256 = sha256,
        created_at_utc = now.ToString("o"),
        verify_url = baseUrl + "/verify/" + fileId,
        blockchain_status = "pending",
        certificate = cert
    });
});

// GET /api/evidence/{id}
app.MapGet("/api/evidence/{id}", async (string id, AppDb db) =>
{
    if (!Guid.TryParse(id, out var guid))
        return Results.BadRequest(new { error = "Invalid ID" });
    var e = await db.Evidence.FindAsync(guid);
    if (e == null) return Results.NotFound(new { error = "Not found" });
    return Results.Ok(new
    {
        id = e.Id,
        type = e.Type,
        sha256 = e.Sha256,
        created_at_utc = e.CreatedAtUtc.ToString("o"),
        capture_method = e.CaptureMethod,
        file_size_bytes = e.FileSizeBytes,
        tx_hash = e.TxHash,
        blockchain_status = e.BlockchainStatus,
        blockchain_timestamp = e.BlockchainTimestamp?.ToString("o"),
        snowtrace_url = e.TxHash != null ? $"https://snowtrace.io/tx/{e.TxHash}" : null
    });
});

// POST /api/evidence/{id}/verify
app.MapPost("/api/evidence/{id}/verify", async (string id, HttpRequest request, AppDb db) =>
{
    if (!Guid.TryParse(id, out var guid))
        return Results.BadRequest(new { error = "Invalid ID" });
    var form = await request.ReadFormAsync();
    var file = form.Files.GetFile("file");
    if (file == null) return Results.BadRequest(new { error = "No file" });

    var e = await db.Evidence.FindAsync(guid);
    if (e == null) return Results.NotFound(new { error = "Not found" });

    string computed;
    using (var sha = SHA256.Create())
    using (var stream = file.OpenReadStream())
    {
        var hash = await sha.ComputeHashAsync(stream);
        computed = BitConverter.ToString(hash).Replace("-", "").ToLower();
    }

    var match = computed == e.Sha256;
    return Results.Ok(new
    {
        match = match,
        status = match ? "MATCH - ORIGINAL" : "MISMATCH - MODIFIED",
        computed_hash = computed,
        original_hash = e.Sha256
    });
});

// GET /api/evidence
app.MapGet("/api/evidence", async (AppDb db) =>
{
    var items = await db.Evidence
        .OrderByDescending(e => e.CreatedAtUtc)
        .Take(50)
        .Select(e => new { id = e.Id, type = e.Type, sha256 = e.Sha256, created_at_utc = e.CreatedAtUtc, capture_method = e.CaptureMethod, file_size_bytes = e.FileSizeBytes, blockchain_status = e.BlockchainStatus, tx_hash = e.TxHash })
        .ToListAsync();
    return Results.Ok(new { count = items.Count, items = items });
});

// POST /api/evidence/verify-onchain
app.MapPost("/api/evidence/verify-onchain", async (HttpRequest request, IServiceProvider sp) =>
{
    var blockchainService = sp.GetService<IBlockchainService>();
    if (blockchainService == null)
        return Results.BadRequest(new { error = "Blockchain service not configured" });

    var body = await JsonSerializer.DeserializeAsync<JsonElement>(request.Body);
    if (!body.TryGetProperty("sha256", out var hashProp))
        return Results.BadRequest(new { error = "sha256 field required" });

    var sha256 = hashProp.GetString();
    if (string.IsNullOrEmpty(sha256) || !Regex.IsMatch(sha256, "^[0-9a-fA-F]{64}$"))
        return Results.BadRequest(new { error = "Invalid SHA-256 hash (must be 64 hex characters)" });

    try
    {
        var result = await blockchainService.VerifyHashAsync(sha256);
        return Results.Ok(new
        {
            exists = result.Exists,
            timestamp = result.Timestamp,
            registrant = result.Registrant,
            hash = sha256
        });
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Blockchain query failed: {ex}");
        return Results.Problem("Blockchain query failed. Please try again later.");
    }
});

// GET /api/evidence/{id}/photo
app.MapGet("/api/evidence/{id}/photo", async (string id, AppDb db) =>
{
    if (!Guid.TryParse(id, out var guid))
        return Results.BadRequest(new { error = "Invalid ID" });
    var e = await db.Evidence.FindAsync(guid);
    if (e == null) return Results.NotFound(new { error = "Not found" });
    var filePath = Path.Combine(app.Environment.ContentRootPath, "Storage", e.FilePath);
    if (!File.Exists(filePath)) return Results.NotFound(new { error = "File not found" });
    var ext = Path.GetExtension(filePath).ToLower();
    var contentType = ext switch { ".png" => "image/png", ".webp" => "image/webp", _ => "image/jpeg" };
    return Results.File(filePath, contentType);
});

// === Waitlist rate limiter ===
var waitlistRateLimit = new ConcurrentDictionary<string, (int count, DateTime window)>();

// POST /api/waitlist
app.MapPost("/api/waitlist", async (HttpRequest request, AppDb db) =>
{
    var body = await JsonSerializer.DeserializeAsync<JsonElement>(request.Body);
    var email = body.TryGetProperty("email", out var ep) ? ep.GetString()?.Trim().ToLowerInvariant() : null;
    var source = body.TryGetProperty("source", out var sp) ? sp.GetString() ?? "landing" : "landing";

    if (string.IsNullOrEmpty(email) || !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        return Results.BadRequest(new { error = "Invalid email address" });

    // Rate limiting by IP
    var ip = request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    var now = DateTime.UtcNow;
    var entry = waitlistRateLimit.GetOrAdd(ip, _ => (0, now));
    if ((now - entry.window).TotalMinutes >= 1)
        entry = (0, now);
    if (entry.count >= 5)
        return Results.StatusCode(429);
    waitlistRateLimit[ip] = (entry.count + 1, entry.window);

    // Check for duplicate
    var existing = await db.WaitlistEntries.AnyAsync(w => w.Email == email);
    if (existing)
        return Results.Ok(new { already_registered = true });

    var waitlistEntry = new WaitlistEntry
    {
        Email = email,
        Source = source,
        CreatedAtUtc = now,
        IpAddress = ip,
        UserAgent = request.Headers.UserAgent.ToString()
    };
    db.WaitlistEntries.Add(waitlistEntry);
    await db.SaveChangesAsync();

    var position = await db.WaitlistEntries.CountAsync();
    return Results.Ok(new { success = true, position });
});

// GET /api/waitlist/stats
app.MapGet("/api/waitlist/stats", async (AppDb db) =>
{
    var count = await db.WaitlistEntries.CountAsync();
    return Results.Ok(new { count });
});

// Serve static HTML pages
foreach (var (route, file) in new[] {
    ("/whitepaper", "whitepaper.html"),
    ("/docs", "api-docs.html"),
    ("/pricing", "pricing.html"),
    ("/case-study", "case-study.html"),
    ("/solutions/insurance", "insurance.html"),
    ("/solutions/legal", "legal.html"),
    ("/solutions/real-estate", "real-estate.html")
})
{
    var htmlFile = file;
    app.MapGet(route, async context =>
    {
        var filePath = Path.Combine(app.Environment.WebRootPath, htmlFile);
        if (File.Exists(filePath))
        {
            context.Response.ContentType = "text/html";
            await context.Response.SendFileAsync(filePath);
        }
        else
        {
            context.Response.StatusCode = 404;
        }
    });
}

// Custom fallback: /app and /verify/* serve app.html, everything else serves index.html
app.MapFallback(async context =>
{
    var path = context.Request.Path.Value ?? "";
    string file;
    if (path.StartsWith("/app", StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith("/verify/", StringComparison.OrdinalIgnoreCase))
    {
        file = "app.html";
    }
    else
    {
        file = "index.html";
    }

    var filePath = Path.Combine(app.Environment.WebRootPath, file);
    if (File.Exists(filePath))
    {
        context.Response.ContentType = "text/html";
        await context.Response.SendFileAsync(filePath);
    }
    else
    {
        context.Response.StatusCode = 404;
    }
});

var port = Environment.GetEnvironmentVariable("PORT") ?? "5000";
Console.WriteLine("===========================================");
Console.WriteLine($"  VerifyShot API running on port {port}");
Console.WriteLine("  Database: PostgreSQL");
Console.WriteLine($"  Open: http://localhost:{port}");
Console.WriteLine("===========================================");

app.Run($"http://0.0.0.0:{port}");


// === Database ===

public class Evidence
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Type { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string Sha256 { get; set; } = "";
    public string FilePath { get; set; } = "";
    public string? CertificateJson { get; set; }
    public string CaptureMethod { get; set; } = "";
    public double? GeoLat { get; set; }
    public double? GeoLon { get; set; }
    public double? GeoAccuracy { get; set; }
    public long FileSizeBytes { get; set; }
    public string? UserAgent { get; set; }
    public string? TxHash { get; set; }
    public string? BlockchainStatus { get; set; }
    public DateTime? BlockchainTimestamp { get; set; }
}

public class WaitlistEntry
{
    [Key]
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string Source { get; set; } = "landing";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
}

public class AppDb : DbContext
{
    public AppDb(DbContextOptions<AppDb> options) : base(options) { }
    public DbSet<Evidence> Evidence => Set<Evidence>();
    public DbSet<WaitlistEntry> WaitlistEntries => Set<WaitlistEntry>();
}
