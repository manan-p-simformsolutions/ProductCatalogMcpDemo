using ModelContextProtocol;
using ModelContextProtocol.Server;
using ProductCatalogMcpDemo.Models;
using ProductCatalogMcpDemo.Services;
using System.ComponentModel;

namespace ProductCatalogMcpDemo.Tools;

/// <summary>
/// MCP tools for the product catalog.
/// These methods call IProductService directly — they do not call the REST controller.
/// Clear tool results matter: agents decide what to say from the JSON you return.
/// </summary>
[McpServerToolType]
public sealed class ProductCatalogTools
{
    private readonly IProductService _productsService;
    private readonly ILogger<ProductCatalogTools> _logger;

    public ProductCatalogTools(IProductService products, ILogger<ProductCatalogTools> logger)
    {
        _productsService = products;
        _logger = logger;
    }

    [McpServerTool(ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Search the product catalog by product name or keyword. Returns up to 50 matching products.")]
    public Task<IEnumerable<Product>> SearchProductsAsync(
        [Description("Search text to match against product name, description, or SKU. Required, 1 to 80 characters.")] string keyword,
        [Description("How many products to return. Integer from 1 to 50. Default is 10.")] int maxResults = 10,
        CancellationToken cancellationToken = default)
    {
        return InvokeAsync(async () =>
        {
            var list = await _productsService.SearchAsync(keyword, maxResults, cancellationToken).ConfigureAwait(false);
            return (IEnumerable<Product>)list;
        });
    }

    /// <summary>
    /// Returns Found + Message when the id is missing so the agent is not left with a null.
    /// </summary>
    [McpServerTool(ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Retrieve a product by its catalog id. Returns found=false and a message when the id does not exist.")]
    public Task<ProductLookupResult> GetProductByIdAsync(
        [Description("The product id from the catalog. A positive integer, for example 1.")] int productId,
        CancellationToken cancellationToken = default)
    {
        return InvokeAsync(() => _productsService.GetByIdAsync(productId, cancellationToken));
    }

    /// <summary>
    /// Uses Found on InventoryStatus so "not found" is not confused with "out of stock".
    /// </summary>
    [McpServerTool(ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Check available stock for a product SKU. found=false means the SKU is unknown; found=true with quantity 0 means out of stock.")]
    public Task<InventoryStatus> CheckInventoryAsync(
        [Description("The product SKU to look up, for example SKU-MOUSE-001.")] string sku,
        CancellationToken cancellationToken = default)
    {
        return InvokeAsync(() => _productsService.GetInventoryStatusAsync(sku, cancellationToken));
    }

    /// <summary>
    /// Turns validation errors into McpException so the agent sees the same text as REST 400.
    /// </summary>
    private async Task<T> InvokeAsync<T>(Func<Task<T>> action)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (ArgumentException ex)
        {
            throw new McpException(ex.Message);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Catalog tool failed.");
            throw;
        }
    }
}
