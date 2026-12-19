namespace ProductCatalogMcpDemo.Models;

/// <summary>
/// Stock check for one SKU.
/// Found separates "SKU does not exist" from "SKU exists but quantity is 0".
/// </summary>
public class InventoryStatus
{
    public string Sku { get; set; } = string.Empty;

    /// <summary>True when this SKU is in the inventory table.</summary>
    public bool Found { get; set; }

    public int AvailableQuantity { get; set; }

    public string WarehouseCode { get; set; } = string.Empty;

    /// <summary>Short text so an agent can tell not-found from out-of-stock.</summary>
    public string Message { get; set; } = string.Empty;
}
