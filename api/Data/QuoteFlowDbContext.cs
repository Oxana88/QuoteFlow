using Microsoft.EntityFrameworkCore;
using QuoteFlow.Api.Domain;

namespace QuoteFlow.Api.Data;

public sealed class QuoteFlowDbContext(
		DbContextOptions<QuoteFlowDbContext> options) : DbContext(options)
{
	public DbSet<Quote> Quotes => Set<Quote>();
	public DbSet<QuoteItem> QuoteItems => Set<QuoteItem>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		var quote = modelBuilder.Entity<Quote>();
		quote.Property(q => q.ClientName).HasMaxLength(120).IsRequired();
		quote.Property(q => q.Status).HasConversion<string>().HasMaxLength(16);
		quote.HasMany(q => q.Items)
				.WithOne()
				.HasForeignKey(item => item.QuoteId)
				.IsRequired();

		var item = modelBuilder.Entity<QuoteItem>();
		item.Property(i => i.Description).HasMaxLength(200).IsRequired();
		item.Property(i => i.UnitPrice).HasPrecision(12, 2);
	}
}
