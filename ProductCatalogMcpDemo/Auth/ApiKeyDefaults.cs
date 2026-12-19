namespace ProductCatalogMcpDemo.Auth;

/// <summary>
/// Name of the API-key authentication scheme used by this demo.
/// </summary>
public static class ApiKeyDefaults
{
    public const string Scheme = "ApiKey";

    /// <summary>HTTP header clients must send with the demo API key.</summary>
    public const string HeaderName = "X-Api-Key";
}
