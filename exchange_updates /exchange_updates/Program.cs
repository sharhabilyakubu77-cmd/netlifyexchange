
using CurrencyBackend.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;


var builder = WebApplication.CreateBuilder(args);

// 1. Database and Core Infrastructure Components Configuration
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<CurrencyDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// 2. Configure Local Browser Access Security Policies (CORS)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontendNode", policy =>
        policy.WithOrigins("https://localhost:7002", "http://localhost:5002")
              .AllowAnyMethod()
              .AllowAnyHeader());
});

var app = builder.Build();

// 3. Environment Handlers and Middleware Registration
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("AllowFrontendNode");
app.UseAuthorization();
app.MapControllers();

// Cache configurations
const string cacheKey = "UnifiedGhsRatesCache";
var cacheExpiry = TimeSpan.FromHours(12);

// 4. API Endpoint: Returns active global unified calculations and saves daily snapshots
app.MapGet("/api/rates/ghs/unified", async (
    IMemoryCache cache, 
    IHttpClientFactory clientFactory, 
    IConfiguration config, 
    CurrencyDbContext dbContext) =>
{
    if (cache.TryGetValue(cacheKey, out GhsUnifiedResponse? cachedPayload))
    {
        return Results.Ok(cachedPayload);
    }

    var apiKey = config["CurrencySettings:ApiKey"];
    if (string.IsNullOrEmpty(apiKey))
    {
        return Results.Problem("System API Key is missing. Add your token via Rider User Secrets.");
    }

    var client = clientFactory.CreateClient();
    
   
    var providerUrl = $"https://exchangerate-api.com{apiKey}/latest/USD";

    try
    {
        var apiResult = await client.GetFromJsonAsync<ExchangeRateResponse>(providerUrl);

        if (apiResult == null || apiResult.Result != "success" || !apiResult.ConversionRates.TryGetValue("GHS", out double usdToGhs))
        {
            return Results.Problem("Failed to read a valid currency bundle structure from the external provider.");
        }

        var dualExchangeMap = new Dictionary<string, RatePairDto>();
        var today = DateTime.UtcNow.Date;

        // Perform both mathematical transformations inside a single unified loop block
        foreach (var rate in apiResult.ConversionRates)
        {
            if (rate.Value == 0) continue;

            // Direction 1: How many foreign units equal 1 GHS (e.g. 1 GHS = 0.064 USD)
            double valuePerCedi = rate.Value / usdToGhs;

            // Direction 2: How many Ghana Cedis it costs to buy 1 foreign unit (e.g. 1 USD = 15.5 GHS)
            double cediCostPerUnit = usdToGhs / rate.Value;

            dualExchangeMap[rate.Key] = new RatePairDto
            {
                ValuePerGhs = Math.Round(valuePerCedi, 6),
                GhsCostPerUnit = Math.Round(cediCostPerUnit, 6)
            };
        }

        var finalizedResponse = new GhsUnifiedResponse
        {
            Success = true,
            LastUpdateUtc = apiResult.LastUpdateUtc,
            ExchangeRates = dualExchangeMap
        };

        // Save daily historical metrics to your unified MySQL table rows cleanly
        var alreadySavedToday = await dbContext.HistoricalRates.AnyAsync(r => r.CapturedAt == today);

        if (!alreadySavedToday)
        {
            var databaseRecords = dualExchangeMap.Select(pair => new HistoricalRate
            {
                CapturedAt = today,
                CurrencyCode = pair.Key,
                RateToGhs = pair.Value.ValuePerGhs,
                GhsCostPerUnit = pair.Value.GhsCostPerUnit
            });

            await dbContext.HistoricalRates.AddRangeAsync(databaseRecords);
            await dbContext.SaveChangesAsync();
        }

        // Save to cache for 12 hours to conserve free provider metrics quota thresholds
        cache.Set(cacheKey, finalizedResponse, cacheExpiry);

        return Results.Ok(finalizedResponse);
    }
    catch (Exception ex)
    {
        return Results.Problem($"Backend internal calculation breakdown failure error: {ex.Message}");
    }
});

// 5. API Endpoint: Fetches all saved metrics history sequentially from MySQL database rows
app.MapGet("/api/rates/ghs/history", async (CurrencyDbContext dbContext) =>
{
    var historicalData = await dbContext.HistoricalRates
        .OrderBy(r => r.CapturedAt)
        .ToListAsync();

    return Results.Ok(historicalData);
});

app.Run();
