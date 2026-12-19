# Product Catalog MCP Demo

Sample ASP.NET Core app that exposes the same in-memory product catalog through **REST** and **MCP** (Model Context Protocol) over **streamable HTTP**. The MCP server is implemented with [`ModelContextProtocol.AspNetCore`](https://www.nuget.org/packages/ModelContextProtocol.AspNetCore) and registered in [`ProductCatalogMcpDemo/Program.cs`](ProductCatalogMcpDemo/Program.cs).

**Repository:** [https://github.com/manan-p-simformsolutions/ProductCatalogMcpDemo](https://github.com/manan-p-simformsolutions/ProductCatalogMcpDemo)

## Prerequisites

- **.NET SDK 10:** This repo pins a minimum SDK in [`global.json`](global.json) (currently **10.0.103**). The project targets `net10.0`. If `dotnet` reports an SDK resolution error, install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) or a newer supported SDK (`rollForward` allows newer feature bands).
- **Optional:** [Node.js](https://nodejs.org/) only if you use [MCP Inspector](#optional-mcp-inspector) instead of your editor’s built-in MCP client.

## Clone, restore, and run

```bash
git clone https://github.com/manan-p-simformsolutions/ProductCatalogMcpDemo.git
cd ProductCatalogMcpDemo
dotnet restore
dotnet run --project ProductCatalogMcpDemo/ProductCatalogMcpDemo.csproj
dotnet test ProductCatalogMcpDemo.Tests/ProductCatalogMcpDemo.Tests.csproj
```

`dotnet test` runs the `ProductService` unit tests (search, get-by-id found/not-found, inventory in-stock/out-of-stock/unknown SKU, validation errors).

By default the **http** profile listens on **http://localhost:5010** (see `ProductCatalogMcpDemo/Properties/launchSettings.json`). The **https** profile also binds **https://localhost:7249**.

### Authentication (demo API key)

REST (`/api/...`) and MCP (`POST /mcp`) both require header **`X-Api-Key: dev-catalog-key`** (configured in `appsettings.json` under `Authentication:ApiKey`). `/` and `/swagger` stay open. This is a teaching sample — replace the shared key with OAuth/JWT in production.

| URL | Description |
|-----|-------------|
| [http://localhost:5010/](http://localhost:5010/) | Short help text (Swagger, MCP, and REST paths) |
| [http://localhost:5010/swagger](http://localhost:5010/swagger) | Swagger UI (Authorize with the API key) |
| [http://localhost:5010/api/...](http://localhost:5010/api/products) | REST API under `/api` (requires `X-Api-Key`) |
| `POST http://localhost:5010/mcp` | MCP streamable HTTP endpoint (requires `X-Api-Key`) |

## Architecture

Both entry points call the same domain logic:

- **REST:** Swagger UI → [`CatalogController`](ProductCatalogMcpDemo/Controllers/CatalogController.cs) → [`IProductService`](ProductCatalogMcpDemo/Services/IProductService.cs) → [`ProductService`](ProductCatalogMcpDemo/Services/ProductService.cs).
- **MCP:** `POST /mcp` → [`ProductCatalogTools`](ProductCatalogMcpDemo/Tools/ProductCatalogTools.cs) → the same **`IProductService`** implementation.

So behavior and data match whether you use HTTP APIs or MCP tools.

## REST API and expected results

All examples assume the app is running on `http://localhost:5010` with the default seed data in `ProductService` (products **1–3**, SKUs such as `SKU-MOUSE-001`). Send **`X-Api-Key: dev-catalog-key`** on every REST call.

### Try it in Swagger UI

Open [http://localhost:5010/swagger](http://localhost:5010/swagger), click **Authorize**, enter `dev-catalog-key`, then expand **GET** `/api/products/{id}`, set **`id`** to **3**, click **Execute**. You should receive **200** and JSON for the Adventure Travel Backpack, for example:

```json
{
  "id": 3,
  "sku": "SKU-ADVENTURE-7",
  "name": "Adventure Travel Backpack",
  "description": "Water-resistant backpack with laptop sleeve.",
  "price": 89.5
}
```

### Search products

`GET /api/products?q={keyword}&max={1-50}` — `max` defaults to **10** only when it is omitted. An empty or missing `q`, or a `max` outside **1–50**, returns **400** with the validation message (for example `Keyword is required.` or `maxResults must be between 1 and 50.`).

**Example (curl):**

```bash
curl -s -H "X-Api-Key: dev-catalog-key" "http://localhost:5010/api/products?q=mouse&max=5"
```

**Example (PowerShell):**

```powershell
Invoke-RestMethod "http://localhost:5010/api/products?q=mouse&max=5" -Headers @{ "X-Api-Key" = "dev-catalog-key" } | ConvertTo-Json
```

**Expected (shape):** JSON array of products. For `q=mouse` you should see the Wireless Mouse entry, for example:

```json
[
  {
    "id": 1,
    "sku": "SKU-MOUSE-001",
    "name": "Wireless Mouse",
    "description": "Ergonomic wireless mouse with silent clicks.",
    "price": 29.99
  }
]
```

**Empty search (HTTP 400):**

```bash
curl -s -w "\nHTTP_CODE:%{http_code}\n" -H "X-Api-Key: dev-catalog-key" "http://localhost:5010/api/products?q="
```

**Expected:** **400**. The body is the validation message, `Keyword is required. (Parameter 'keyword')`.

**Invalid max (HTTP 400):** `GET /api/products?q=mouse&max=0` or `max=51` → **400**, with `maxResults must be between 1 and 50.` in the body.

**Missing API key (HTTP 401):** omit `X-Api-Key` → **401**.

### Get product by ID

`GET /api/products/{id}` — **200** with a product object, or **404** with a clear message if the ID does not exist.

```bash
curl -s -w "\nHTTP_CODE:%{http_code}\n" -H "X-Api-Key: dev-catalog-key" "http://localhost:5010/api/products/1"
```

**Expected (HTTP 200):**

```json
{
  "id": 1,
  "sku": "SKU-MOUSE-001",
  "name": "Wireless Mouse",
  "description": "Ergonomic wireless mouse with silent clicks.",
  "price": 29.99
}
```

**Unknown ID (example):** `GET /api/products/999` → **404** with body text such as `No product for id 999.` (MCP returns the same idea as `found: false` + `message`).

### Inventory by SKU

`GET /api/inventory/{sku}` — **200** when the SKU exists (including quantity **0** = out of stock). **404** when the SKU is unknown. Agents must not treat “not found” and “out of stock” as the same outcome.

```bash
curl -s -H "X-Api-Key: dev-catalog-key" "http://localhost:5010/api/inventory/SKU-MOUSE-001"
```

**Expected (in stock):**

```json
{
  "sku": "SKU-MOUSE-001",
  "found": true,
  "availableQuantity": 120,
  "warehouseCode": "WH-EAST-1",
  "message": "In stock."
}
```

**Out of stock (known SKU):** `GET /api/inventory/SKU-CHARGER-42` → **200**, `found: true`, `availableQuantity: 0`, `message: "Out of stock."`

**Unknown SKU:** `GET /api/inventory/SKU-DOES-NOT-EXIST` → **404**, `found: false`, with a “not found” message.

## MCP testing

The server exposes MCP at **`POST /mcp`** using **streamable HTTP** (`WithHttpTransport`, stateless). Tool implementations live in [`ProductCatalogMcpDemo/Tools/ProductCatalogTools.cs`](ProductCatalogMcpDemo/Tools/ProductCatalogTools.cs) (`SearchProductsAsync`, `GetProductByIdAsync`, `CheckInventoryAsync`). The MCP C# SDK publishes tool names to clients (for example snake_case such as **`get_product_by_id`**); your IDE displays them when the server is connected. Clients must send **`X-Api-Key: dev-catalog-key`**.

### Recommended: `mcp.json` + IDE chat (Copilot)

Configure MCP in your editor, keep the app on port **5010**, then use natural language in chat (for example “Get product details for id **3**”). **GitHub Copilot Chat** (or another MCP-aware agent in your IDE) selects the catalog tool and returns the same fields you see in Swagger for that product.

1. **Start the API** (same command as in [Clone, restore, and run](#clone-restore-and-run)) so **`http://localhost:5010/mcp`** is available.
2. **Register the MCP server.** VS Code and Cursor use different files. VS Code requires `"type": "http"`. Include the API key header in both.

**VS Code** (user or workspace `mcp.json`; see [Add and manage MCP servers in VS Code](https://code.visualstudio.com/docs/copilot/customization/mcp-servers) and the [MCP configuration reference](https://code.visualstudio.com/docs/copilot/reference/mcp-configuration)):

```json
{
  "servers": {
    "product-catalog-mcp": {
      "type": "http",
      "url": "http://localhost:5010/mcp",
      "headers": {
        "X-Api-Key": "dev-catalog-key"
      }
    }
  }
}
```

**Cursor** (`.cursor/mcp.json`):

```json
{
  "mcpServers": {
    "product-catalog-mcp": {
      "url": "http://localhost:5010/mcp",
      "headers": {
        "X-Api-Key": "dev-catalog-key"
      }
    }
  }
}
```

3. **Confirm the connection** in the MCP UI: the **product-catalog-mcp** server should show as running and report **three tools** (search, product by id, inventory). Without the header the server returns **401**.
4. **Chat:** Ask for catalog data in plain language (for example “Find the product with id **1**” or “Get product details for id **3**”). You should see a tool run (for example **`get_product_by_id`**) and a reply with **id**, **sku**, **name**, **description**, and **price** consistent with [`ProductService`](ProductCatalogMcpDemo/Services/ProductService.cs).

**Expected output (example):** For product id **3**, the assistant should return data aligned with the Swagger example above (**SKU-ADVENTURE-7**, Adventure Travel Backpack, price **89.50**). For id **999**, expect `found: false` and message `No product for id 999.` — not a silent null.

### Optional: MCP Inspector

If you prefer a standalone debugger, use the official [MCP Inspector](https://modelcontextprotocol.io/docs/tools/inspector) against **`http://localhost:5010/mcp`** (see Inspector docs for HTTP transport and `npx` prerequisites).

### Protocol note

Under the hood, clients use **JSON-RPC** on the MCP endpoint (**`initialize`** → **`tools/list`** → **`tools/call`**). Framing is handled by the [MCP C# SDK](https://github.com/modelcontextprotocol/csharp-sdk) streamable HTTP implementation—you normally do not call **`curl`** directly for interactive testing.

### MCP server metadata

Configured in code as **ProductCatalogMCP** version **1.0.0** (`Implementation` in `Program.cs`), for parity with clients that display server name/version.

## Version matrix (source of truth)

Keep documentation (including blog posts) aligned with this table.

| Item | Version |
|------|---------|
| **Pinned SDK (minimum)** | 10.0.103 (see [`global.json`](global.json); `rollForward` applies) |
| **Target framework** | `net10.0` |
| **ModelContextProtocol.AspNetCore** | 2.2.0 |
| **Swashbuckle.AspNetCore** | 10.2.3 |
| **MCP server name / version (runtime)** | ProductCatalogMCP / 1.0.0 |
