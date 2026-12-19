using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductCatalogMcpDemo.Models;
using ProductCatalogMcpDemo.Services;

namespace ProductCatalogMcpDemo.Controllers;

/// <summary>
/// REST adapter over the same IProductService the MCP tools use.
/// Requires the demo API key (same auth as /mcp).
/// </summary>
[ApiController]
[Authorize]
[Route("api")]
public sealed class CatalogController : ControllerBase
{
    private readonly IProductService _productsService;

    public CatalogController(IProductService products)
        => _productsService = products;

    /// <summary>Search the catalog by keyword (query: q, max).</summary>
    [HttpGet("products")]
    [ProducesResponseType(typeof(IReadOnlyList<Product>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SearchProducts(
        [FromQuery] string? q,
        [FromQuery] int? max,
        CancellationToken cancellationToken)
    {
        try
        {
            var keyword = q ?? string.Empty;
            var maxResults = max ?? 10;
            var results = await _productsService.SearchAsync(keyword, maxResults, cancellationToken).ConfigureAwait(false);
            return Ok(results);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>Get a product by id. 404 when not founde.</summary>
    [HttpGet("products/{id:int}")]
    [ProducesResponseType(typeof(Product), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetProductById(int id, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _productsService.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
            return result.Found && result.Product is not null
                ? Ok(result.Product)
                : NotFound(result.Message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Get inventory for a SKU.
    /// 404 when the SKU is unknown; 200 with quantity 0 when it exists but is out of stock.
    /// </summary>
    [HttpGet("inventory/{sku}")]
    [ProducesResponseType(typeof(InventoryStatus), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetInventoryBySku(string sku, CancellationToken cancellationToken)
    {
        try
        {
            var status = await _productsService.GetInventoryStatusAsync(sku, cancellationToken).ConfigureAwait(false);
            return status.Found ? Ok(status) : NotFound(status);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}
