using ProductCatalogMcpDemo.Models;

namespace ProductCatalogMcpDemo.Services;

/// <summary>
/// Shared catalog operations used by both REST and MCP adapters.
/// </summary>
public interface IProductService
{
    Task<IReadOnlyList<Product>> SearchAsync(string keyword, int maxResults, CancellationToken cancellationToken = default);

    /// <summary>Look up one product. Returns Found=false when the id is unknown.</summary>
    Task<ProductLookupResult> GetByIdAsync(int productId, CancellationToken cancellationToken = default);

    /// <summary>Look up stock. Found=false means the SKU is unknown, not out of stock.</summary>
    Task<InventoryStatus> GetInventoryStatusAsync(string sku, CancellationToken cancellationToken = default);
}
