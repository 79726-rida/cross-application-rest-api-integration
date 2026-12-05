using ApplicationA.Api.DTOs;
using ApplicationA.Api.Models;
using ApplicationA.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// This application's own name - used to stamp every locally-owned product.
var appName = builder.Configuration["AppName"] ?? "Application A";

// --- Database (this application's OWN data store - never shared with the
// partner): Supabase Postgres, accessed through its REST API (PostgREST)
// using a publishable key, rather than a direct Postgres connection
// string. See SupabaseProductRepository for why. ---
var supabaseUrl = builder.Configuration["Supabase:Url"]
    ?? throw new InvalidOperationException("Supabase:Url is not configured.");
var supabasePublishableKey = builder.Configuration["Supabase:PublishableKey"]
    ?? throw new InvalidOperationException("Supabase:PublishableKey is not configured.");

builder.Services.AddHttpClient<IProductRepository, SupabaseProductRepository>(client =>
{
    client.BaseAddress = new Uri($"{supabaseUrl.TrimEnd('/')}/rest/v1/");
    client.DefaultRequestHeaders.Add("apikey", supabasePublishableKey);
    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {supabasePublishableKey}");
});

// --- Partner API client (task: "backend calls partner's API") ---
var partnerBaseUrl = builder.Configuration["PartnerApi:BaseUrl"];
builder.Services.AddHttpClient<PartnerApiClient>(client =>
{
    if (!string.IsNullOrWhiteSpace(partnerBaseUrl))
    {
        client.BaseAddress = new Uri(partnerBaseUrl);
    }
    client.Timeout = TimeSpan.FromSeconds(
        builder.Configuration.GetValue<double?>("PartnerApi:TimeoutSeconds") ?? 5);
});

// --- CORS, so the separately-hosted frontend can call this API ---
const string corsPolicy = "Frontend";
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:5173" };
builder.Services.AddCors(options =>
{
    options.AddPolicy(corsPolicy, policy =>
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod());
});

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors(corsPolicy);

// Only redirect to HTTPS when an HTTPS endpoint is actually configured
// (Kestrel in a plain container/dev setup may only expose HTTP).
if (app.Urls.Any(u => u.StartsWith("https", StringComparison.OrdinalIgnoreCase))
    || builder.Configuration["ASPNETCORE_URLS"]?.Contains("https") == true)
{
    app.UseHttpsRedirection();
}

static ProductDto ToDto(Product p) => new(p.Id, p.Name, p.Description, p.Price, p.Currency, p.Source);

var api = app.MapGroup("/api");

// ---------------------------------------------------------------------
// Local CRUD - THIS is also the exact endpoint the partner's backend
// calls to read this application's products. It must only ever read from
// the local database below - never call out to the partner - or the two
// applications would call each other forever.
// ---------------------------------------------------------------------
api.MapGet("/products", async (IProductRepository repo) =>
{
    var products = await repo.ListAsync();
    return Results.Ok(products.Select(ToDto));
});

api.MapGet("/products/{id:int}", async (int id, IProductRepository repo) =>
{
    var product = await repo.GetAsync(id);
    return product is null ? Results.NotFound() : Results.Ok(ToDto(product));
});

api.MapPost("/products", async (ProductInput input, IProductRepository repo) =>
{
    var product = new Product
    {
        Name = input.Name,
        Description = input.Description,
        Price = input.Price,
        Currency = input.Currency,
        Source = appName, // always server-assigned, never trusted from the client
    };
    var created = await repo.CreateAsync(product);
    return Results.Created($"/api/products/{created.Id}", ToDto(created));
});

api.MapPut("/products/{id:int}", async (int id, ProductInput input, IProductRepository repo) =>
{
    var product = new Product
    {
        Name = input.Name,
        Description = input.Description,
        Price = input.Price,
        Currency = input.Currency,
    };
    var updated = await repo.UpdateAsync(id, product);
    return updated is null ? Results.NotFound() : Results.Ok(ToDto(updated));
});

api.MapDelete("/products/{id:int}", async (int id, IProductRepository repo) =>
{
    var deleted = await repo.DeleteAsync(id);
    return deleted ? Results.NoContent() : Results.NotFound();
});

// ---------------------------------------------------------------------
// External integration: THIS application's backend calling the PARTNER's
// API (task 4 of the integration requirements). Used by this app's own
// frontend to show "external supplier products". Falls back to an empty,
// clearly-flagged result if the partner is unreachable, so the rest of
// this application keeps working.
// ---------------------------------------------------------------------
api.MapGet("/partner-products", async (PartnerApiClient partnerApiClient) =>
{
    var result = await partnerApiClient.GetPartnerProductsAsync();
    return Results.Ok(new
    {
        available = result.Available,
        error = result.Error,
        products = result.Products,
    });
});

// Convenience endpoint: local + external products in a single call, each
// clearly labeled, for a simpler frontend "combined catalog" view.
api.MapGet("/catalog", async (IProductRepository repo, PartnerApiClient partnerApiClient) =>
{
    var local = await repo.ListAsync();
    var partnerResult = await partnerApiClient.GetPartnerProductsAsync();

    return Results.Ok(new
    {
        local = local.Select(ToDto),
        external = new
        {
            available = partnerResult.Available,
            error = partnerResult.Error,
            products = partnerResult.Products,
        },
    });
});

app.Run();
