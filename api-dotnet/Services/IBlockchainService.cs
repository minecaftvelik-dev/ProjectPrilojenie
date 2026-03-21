namespace VerifyShot.Api.Services;

public record BlockchainRegistration(string TxHash);

public record BlockchainVerification(bool Exists, ulong Timestamp, string Registrant);

public interface IBlockchainService
{
    Task<BlockchainRegistration> RegisterHashAsync(string sha256Hex);
    Task<BlockchainVerification> VerifyHashAsync(string sha256Hex);
}
