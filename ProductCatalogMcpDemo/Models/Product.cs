namespace ProductCatalogMcpDemo.Models;

/// <summary>
/// One product in the demo catalog (id, SKU, name, description, price).
/// </summary>
public class Product
{
    public int Id { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public decimal Price { get; set; }
}
