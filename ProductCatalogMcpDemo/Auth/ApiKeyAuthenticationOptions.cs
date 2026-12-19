using Microsoft.AspNetCore.Authentication;

namespace ProductCatalogMcpDemo.Auth;

/// <summary>
/// Holds the expected API key for this sample.
/// Set the value in appsettings under Authentication:ApiKey.
/// </summary>
public sealed class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
{
    /// <summary>Shared secret the client sends in the X-Api-Key header.</summary>
    public string ApiKey { get; set; } = string.Empty;
}
