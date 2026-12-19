using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace ProductCatalogMcpDemo.Auth;

/// <summary>
/// Simple demo authentication: compare the X-Api-Key header to the configured key.
/// This shows how MCP (and REST) can require a caller identity before tools run.
/// Note: Use real tokens or OAuth in production instead of a shared demo key.
/// </summary>
public sealed class ApiKeyAuthenticationHandler : AuthenticationHandler<ApiKeyAuthenticationOptions>
{
    public ApiKeyAuthenticationHandler(
        IOptionsMonitor<ApiKeyAuthenticationOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(ApiKeyDefaults.HeaderName, out var provided) ||
            string.IsNullOrWhiteSpace(provided))
        {
            // No key sent — leave unauthenticated so [Authorize] can return 401.
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var expected = Options.ApiKey;
        if (string.IsNullOrWhiteSpace(expected) ||
            !string.Equals(provided.ToString(), expected, StringComparison.Ordinal))
        {
            return Task.FromResult(AuthenticateResult.Fail("Invalid API key."));
        }

        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.Name, "catalog-api-client")],
            Scheme.Name);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
