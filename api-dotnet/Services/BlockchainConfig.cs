namespace VerifyShot.Api.Services;

public class BlockchainConfig
{
    public string RpcUrl { get; set; } = "https://api.avax.network/ext/bc/C/rpc";
    public string ContractAddress { get; set; } = "";
    public string PrivateKey { get; set; } = "";
    public int ChainId { get; set; } = 43114;
}
