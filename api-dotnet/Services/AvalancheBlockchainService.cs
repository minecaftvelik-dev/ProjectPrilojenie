using System.Numerics;
using Nethereum.Web3;
using Nethereum.Web3.Accounts;
using Nethereum.Contracts;
using Nethereum.Hex.HexConvertors.Extensions;
using Nethereum.ABI.FunctionEncoding.Attributes;

namespace VerifyShot.Api.Services;

// Nethereum function/output definitions for the HashRegistry contract

[Function("registerHash")]
public class RegisterHashFunction : FunctionMessage
{
    [Parameter("bytes32", "hash", 1)]
    public byte[] Hash { get; set; } = Array.Empty<byte>();
}

[Function("verifyHash", typeof(VerifyHashOutputDTO))]
public class VerifyHashFunction : FunctionMessage
{
    [Parameter("bytes32", "hash", 1)]
    public byte[] Hash { get; set; } = Array.Empty<byte>();
}

[FunctionOutput]
public class VerifyHashOutputDTO : IFunctionOutputDTO
{
    [Parameter("bool", "exists", 1)]
    public bool Exists { get; set; }

    [Parameter("uint256", "timestamp", 2)]
    public BigInteger Timestamp { get; set; }

    [Parameter("address", "registrant", 3)]
    public string Registrant { get; set; } = "";
}

public class AvalancheBlockchainService : IBlockchainService
{
    private readonly Web3 _web3;
    private readonly string _contractAddress;
    private readonly ILogger<AvalancheBlockchainService> _logger;

    public AvalancheBlockchainService(BlockchainConfig config, ILogger<AvalancheBlockchainService> logger)
    {
        _logger = logger;
        _contractAddress = config.ContractAddress;

        var account = new Account(config.PrivateKey, config.ChainId);
        _web3 = new Web3(account, config.RpcUrl);

        // Scrub private key from shared config after use
        config.PrivateKey = "";
    }

    public async Task<BlockchainRegistration> RegisterHashAsync(string sha256Hex)
    {
        var hashBytes = ConvertHexToBytes32(sha256Hex);

        var registerFunction = new RegisterHashFunction { Hash = hashBytes };

        var handler = _web3.Eth.GetContractTransactionHandler<RegisterHashFunction>();
        var receipt = await handler.SendRequestAndWaitForReceiptAsync(
            _contractAddress,
            registerFunction
        );

        _logger.LogInformation(
            "Hash {Hash} registered on-chain. TxHash: {TxHash}, Block: {Block}, Gas: {Gas}",
            sha256Hex,
            receipt.TransactionHash,
            receipt.BlockNumber.Value,
            receipt.GasUsed.Value
        );

        return new BlockchainRegistration(receipt.TransactionHash);
    }

    public async Task<BlockchainVerification> VerifyHashAsync(string sha256Hex)
    {
        var hashBytes = ConvertHexToBytes32(sha256Hex);

        var verifyFunction = new VerifyHashFunction { Hash = hashBytes };

        var handler = _web3.Eth.GetContractQueryHandler<VerifyHashFunction>();
        var result = await handler.QueryDeserializingToObjectAsync<VerifyHashOutputDTO>(
            verifyFunction,
            _contractAddress
        );

        return new BlockchainVerification(
            result.Exists,
            (ulong)result.Timestamp,
            result.Registrant
        );
    }

    private static byte[] ConvertHexToBytes32(string hex)
    {
        var cleanHex = hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            ? hex[2..]
            : hex;

        if (cleanHex.Length != 64)
            throw new ArgumentException($"SHA-256 hex must be 64 characters, got {cleanHex.Length}");

        return cleanHex.HexToByteArray();
    }
}
