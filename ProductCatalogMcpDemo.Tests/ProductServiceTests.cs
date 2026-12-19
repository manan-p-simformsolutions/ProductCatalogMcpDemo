using ProductCatalogMcpDemo.Services;
using Xunit;

namespace ProductCatalogMcpDemo.Tests;

/// <summary>
/// Unit tests for ProductService — shared by REST and MCP.
/// </summary>
public sealed class ProductServiceTests
{
    private readonly ProductService _sut = new();

    [Fact]
    public async Task Search_ByKeyword_ReturnsMatchingProduct()
    {
        var results = await _sut.SearchAsync("mouse", 10);

        var product = Assert.Single(results);
        Assert.Equal(1, product.Id);
        Assert.Equal("Wireless Mouse", product.Name);
    }

    [Fact]
    public async Task GetById_KnownId_ReturnsFoundProduct()
    {
        var result = await _sut.GetByIdAsync(1);

        Assert.True(result.Found);
        Assert.NotNull(result.Product);
        Assert.Equal("SKU-MOUSE-001", result.Product.Sku);
    }

    [Fact]
    public async Task GetById_UnknownId_ReturnsClearNotFound()
    {
        var result = await _sut.GetByIdAsync(999);

        Assert.False(result.Found);
        Assert.Null(result.Product);
        Assert.Contains("No product for id 999", result.Message);
    }

    [Fact]
    public async Task Search_EmptyKeyword_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.SearchAsync("  ", 10));
    }

    [Fact]
    public async Task Search_MaxResultsOutOfRange_Throws()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _sut.SearchAsync("mouse", 0));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _sut.SearchAsync("mouse", 51));
    }

    [Fact]
    public async Task GetById_NonPositiveId_Throws()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _sut.GetByIdAsync(0));
    }

    [Fact]
    public async Task GetInventory_EmptySku_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.GetInventoryStatusAsync(""));
    }

    [Fact]
    public async Task GetInventory_KnownSkuInStock_ReturnsFound()
    {
        var status = await _sut.GetInventoryStatusAsync("SKU-MOUSE-001");

        Assert.True(status.Found);
        Assert.Equal(120, status.AvailableQuantity);
        Assert.Equal("In stock.", status.Message);
    }

    [Fact]
    public async Task GetInventory_KnownSkuOutOfStock_IsNotUnknownSku()
    {
        var status = await _sut.GetInventoryStatusAsync("SKU-CHARGER-42");

        Assert.True(status.Found);
        Assert.Equal(0, status.AvailableQuantity);
        Assert.Equal("Out of stock.", status.Message);
    }

    [Fact]
    public async Task GetInventory_UnknownSku_ReturnsNotFound()
    {
        var status = await _sut.GetInventoryStatusAsync("SKU-DOES-NOT-EXIST");

        Assert.False(status.Found);
        Assert.Equal(0, status.AvailableQuantity);
        Assert.Contains("not found", status.Message, StringComparison.OrdinalIgnoreCase);
    }
}
