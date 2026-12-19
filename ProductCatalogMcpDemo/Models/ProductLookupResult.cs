namespace ProductCatalogMcpDemo.Models;

/// <summary>
/// Result of a product-by-id lookup.
/// Agents need an explicit Found/Message so "not found" is not a silent null.
/// </summary>
public sealed class ProductLookupResult
{
    /// <summary>True when the catalog has a product with this id.</summary>
    public bool Found { get; init; }

    /// <summary>Short text the agent can show or say to the user.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>The product when Found is true; otherwise null.</summary>
    public Product? Product { get; init; }
}
