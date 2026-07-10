

using System.Text.Json.Serialization;


namespace CurrencyBackend.Models;

public class ExchangeRateResponse
{
    [JsonPropertyName("result")]
    public string Result { get; set; } = string.Empty;

    [JsonPropertyName("time_last_update_utc")]
    public string LastUpdateUtc { get; set; } = string.Empty;

    [JsonPropertyName("conversion_rates")]
    public Dictionary<string, double> ConversionRates { get; set; } = [];
}

public class GhsConversionResponse
{
    public bool Success { get; set; }
    public string BaseTarget { get; set; } = "GHS_COST_PER_FOREIGN_UNIT";
    public string LastUpdateUtc { get; set; } = string.Empty;
    public Dictionary<string, double> Conversions { get; set; } = [];
}

public class RatePairDto
{
    public double ValuePerGhs { get; set; }
    public double GhsCostPerUnit { get; set; }
}

public class GhsUnifiedResponse
{
    public bool Success { get; set; }
    public string LastUpdateUtc { get; set; } = string.Empty;
    public Dictionary<string, RatePairDto> ExchangeRates { get; set; } = [];
}