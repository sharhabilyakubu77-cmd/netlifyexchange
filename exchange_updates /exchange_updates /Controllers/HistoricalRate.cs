
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CurrencyBackend.Models;

[Table("historical_rates")] // Maps cleanly to your MySQL table
public  class HistoricalRate
{
    [Key]
    public int Id { get; set; }

    [Column(TypeName = "DATE")] // Creates a clean 'YYYY-MM-DD' date column in MySQL
    public DateTime CapturedAt { get; set; }

    [MaxLength(5)]
    public string CurrencyCode { get; set; } = string.Empty;

    public double RateToGhs { get; set; }

    public double GhsCostPerUnit { get; set; }
}