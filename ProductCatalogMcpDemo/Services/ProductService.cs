using ProductCatalogMcpDemo.Models;

namespace ProductCatalogMcpDemo.Services;

/// <summary>
/// In-memory catalog for the blog demo (replace with your API or database).
/// CancellationToken is here so the same call chain is ready for
/// production I/O such as FindAsync or HttpClient.GetAsync.
/// </summary>
public sealed class ProductService : IProductService
{
    private static readonly List<Product> Products =
    [
        new()
        {
            Id = 1,
            Sku = "SKU-MOUSE-001",
            Name = "Wireless Mouse",
            Description = "Ergonomic wireless mouse with silent clicks.",
            Price = 29.99m,
        },
        new()
        {
            Id = 2,
            Sku = "SKU-CHARGER-42",
            Name = "USB-C Hub",
            Description = "7-in-1 hub with HDMI and SD card reader.",
            Price = 59.00m,
        },
        new()
        {
            Id = 3,
            Sku = "SKU-ADVENTURE-7",
            Name = "Adventure Travel Backpack",
            Description = "Water-resistant backpack with laptop sleeve.",
            Price = 89.50m,
        },
    ];

    // SKU-CHARGER-42 is intentionally 0 so demos can show "out of stock" vs "SKU not found".
    private static readonly Dictionary<string, InventoryStatus> Inventory = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SKU-MOUSE-001"] = new()
        {
            Sku = "SKU-MOUSE-001",
            Found = true,
            AvailableQuantity = 120,
            WarehouseCode = "WH-EAST-1",
            Message = "In stock.",
        },
        ["SKU-CHARGER-42"] = new()
        {
            Sku = "SKU-CHARGER-42",
            Found = true,
            AvailableQuantity = 0,
            WarehouseCode = "WH-WEST-2",
            Message = "Out of stock.",
        },
        ["SKU-ADVENTURE-7"] = new()
        {
            Sku = "SKU-ADVENTURE-7",
            Found = true,
            AvailableQuantity = 12,
            WarehouseCode = "WH-EAST-1",
            Message = "In stock.",
        },
    };

    private const int MaxKeywordLength = 80;
    private const int MaxSkuLength = 32;

    public Task<IReadOnlyList<Product>> SearchAsync(string keyword, int maxResults, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(keyword))
        {
            throw new ArgumentException("Keyword is required.", nameof(keyword));
        }

        var k = keyword.Trim();
        if (k.Length > MaxKeywordLength)
        {
            throw new ArgumentException("Keyword must be 80 characters or fewer.", nameof(keyword));
        }

        if (maxResults is < 1 or > 50)
        {
            throw new ArgumentOutOfRangeException(nameof(maxResults), "maxResults must be between 1 and 50.");
        }

        var matches = Products
            .Where(p =>
                p.Name.Contains(k, StringComparison.OrdinalIgnoreCase) ||
                p.Description.Contains(k, StringComparison.OrdinalIgnoreCase) ||
                p.Sku.Contains(k, StringComparison.OrdinalIgnoreCase))
            .Take(maxResults)
            .ToList();

        return Task.FromResult<IReadOnlyList<Product>>(matches);
    }

    public Task<ProductLookupResult> GetByIdAsync(int productId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (productId < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(productId), "productId must be a positive integer.");
        }

        var product = Products.FirstOrDefault(p => p.Id == productId);
        if (product is null)
        {
            // Clear text beats null: the agent can tell the user the id is unknown.
            return Task.FromResult(new ProductLookupResult
            {
                Found = false,
                Message = $"No product for id {productId}.",
                Product = null,
            });
        }

        return Task.FromResult(new ProductLookupResult
        {
            Found = true,
            Message = $"Found product {product.Name}.",
            Product = product,
        });
    }

    public Task<InventoryStatus> GetInventoryStatusAsync(string sku, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(sku))
        {
            throw new ArgumentException("SKU is required.", nameof(sku));
        }

        var s = sku.Trim();
        if (s.Length > MaxSkuLength)
        {
            throw new ArgumentException("SKU must be 32 characters or fewer.", nameof(sku));
        }

        if (Inventory.TryGetValue(s, out var status))
        {
            // Return a copy so callers cannot mutate the static seed data.
            return Task.FromResult(new InventoryStatus
            {
                Sku = status.Sku,
                Found = true,
                AvailableQuantity = status.AvailableQuantity,
                WarehouseCode = status.WarehouseCode,
                Message = status.AvailableQuantity == 0 ? "Out of stock." : "In stock.",
            });
        }

        // Unknown SKU is not the same as quantity 0 — say so clearly for the agent.
        return Task.FromResult(new InventoryStatus
        {
            Sku = s,
            Found = false,
            AvailableQuantity = 0,
            WarehouseCode = string.Empty,
            Message = $"No inventory record for SKU '{s}'. This SKU was not found.",
        });
    }
}
