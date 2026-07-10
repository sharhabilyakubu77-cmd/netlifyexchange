using Microsoft.EntityFrameworkCore;

namespace CurrencyBackend.Models;

public class CurrencyDbContext : DbContext
{
    public CurrencyDbContext(DbContextOptions<CurrencyDbContext> options) : base(options) { }

    public DbSet<HistoricalRate> HistoricalRates => Set<HistoricalRate>();
}