using ModelContextProtocol.Protocol;
using Microsoft.OpenApi;
using ProductCatalogMcpDemo.Auth;
using ProductCatalogMcpDemo.Services;
using ProductCatalogMcpDemo.Tools;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddScoped<IProductService, ProductService>();

// Demo auth: one shared API key for REST and MCP. Prefer OAuth/JWT in production.
builder.Services
    .AddAuthentication(ApiKeyDefaults.Scheme)
    .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(
        ApiKeyDefaults.Scheme,
        options => builder.Configuration.GetSection("Authentication").Bind(options));
builder.Services.AddAuthorization();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Product Catalog API",
        Version = "v1",
        Description = "REST endpoints for the product catalog (same logic as MCP tools). Send X-Api-Key.",
    });

    // Let Swagger UI send the same demo API key MCP clients use.
    options.AddSecurityDefinition(ApiKeyDefaults.Scheme, new OpenApiSecurityScheme
    {
        Description = $"Demo API key header. Example: {ApiKeyDefaults.HeaderName}: dev-catalog-key",
        Name = ApiKeyDefaults.HeaderName,
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference(ApiKeyDefaults.Scheme, document)] = [],
    });
});

builder.Services
    .AddMcpServer(options =>
    {
        options.ServerInfo = new Implementation
        {
            Name = "ProductCatalogMCP",
            Version = "1.0.0",
        };
    })
    .WithHttpTransport(o =>
    {
        // Explicit even though SDK 2.2.0 defaults to stateless.
        o.Stateless = true;
    })
    .WithToolsFromAssembly()
    // Needed so [Authorize] on tools is enforced (route auth alone is not enough).
    .AddAuthorizationFilters();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Product Catalog v1");
});

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/", () => Results.Text(
    "Product catalog demo. Swagger UI: /swagger  |  MCP: POST /mcp (X-Api-Key required)  |  REST: /api/products, /api/products/{id}, /api/inventory/{sku}"));

// Gate the MCP endpoint the same way as REST — no key means no tools.
app.MapMcp("/mcp").RequireAuthorization();

app.Run();
