using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MarketAnalytics.Domain.Entities;

namespace MarketAnalytics.Infrastructure.Data.Configurations;

/// <summary>
/// Entity Framework configuration for the paper account and what belongs to it.
/// </summary>
public class PaperTradingConfiguration :
    IEntityTypeConfiguration<PaperAccount>,
    IEntityTypeConfiguration<PaperHolding>,
    IEntityTypeConfiguration<PaperOrder>,
    IEntityTypeConfiguration<PaperTrade>,
    IEntityTypeConfiguration<PaperDay>
{
    public void Configure(EntityTypeBuilder<PaperAccount> builder)
    {
        builder.ToTable("PaperAccounts");
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Ignore(a => a.Value);
        builder.Property(a => a.StartCash).HasPrecision(18, 4);
        builder.Property(a => a.FeePercent).HasPrecision(6, 3);
        builder.Property(a => a.Cash).HasPrecision(18, 4);
        builder.Property(a => a.Unsettled).HasPrecision(18, 4);
        builder.Property(a => a.BenchmarkValue).HasPrecision(18, 4);
        builder.Property(a => a.BenchmarkPrice).HasPrecision(18, 6);
        builder.HasMany(a => a.Holdings).WithOne().HasForeignKey(h => h.AccountId);
        builder.HasMany(a => a.Orders).WithOne().HasForeignKey(o => o.AccountId);
        builder.HasMany(a => a.Trades).WithOne().HasForeignKey(t => t.AccountId);
        builder.HasMany(a => a.Days).WithOne().HasForeignKey(d => d.AccountId);
    }

    public void Configure(EntityTypeBuilder<PaperHolding> builder)
    {
        builder.ToTable("PaperHoldings");
        builder.Property(h => h.Cost).HasPrecision(18, 6);
        builder.Property(h => h.BuyFee).HasPrecision(18, 4);
        builder.Property(h => h.LastPrice).HasPrecision(18, 6);
        builder.HasOne(h => h.Instrument).WithMany().HasForeignKey(h => h.InstrumentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(h => new { h.AccountId, h.InstrumentId }).IsUnique();
    }

    public void Configure(EntityTypeBuilder<PaperOrder> builder)
    {
        builder.ToTable("PaperOrders");
        builder.Property(o => o.Side).HasMaxLength(16);
        builder.Property(o => o.Reason).HasMaxLength(16);
        builder.Property(o => o.Budget).HasPrecision(18, 4);
        builder.HasOne(o => o.Instrument).WithMany().HasForeignKey(o => o.InstrumentId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<PaperTrade> builder)
    {
        builder.ToTable("PaperTrades");
        builder.Property(t => t.Side).HasMaxLength(16);
        builder.Property(t => t.Reason).HasMaxLength(16);
        builder.Property(t => t.Price).HasPrecision(18, 6);
        builder.Property(t => t.Fee).HasPrecision(18, 4);
        builder.Property(t => t.Profit).HasPrecision(18, 4);
        builder.HasOne(t => t.Instrument).WithMany().HasForeignKey(t => t.InstrumentId).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<PaperDay> builder)
    {
        builder.ToTable("PaperDays");
        builder.Property(d => d.Value).HasPrecision(18, 4);
        builder.Property(d => d.BenchmarkValue).HasPrecision(18, 4);
        // The Worker and the refresh button can run at the same moment; only one of them can record a day
        builder.HasIndex(d => new { d.AccountId, d.Date }).IsUnique();
    }
}
