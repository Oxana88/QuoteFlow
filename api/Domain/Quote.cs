namespace QuoteFlow.Api.Domain;

public enum QuoteStatus { Draft, Sent }

public sealed class Quote
{
	public int Id { get; set; }
	public string ClientName { get; set; } = string.Empty;
	public QuoteStatus Status { get; set; } = QuoteStatus.Draft;
	public List<QuoteItem> Items { get; set; } = new();

	public decimal CalculateTotal()
	{
		return Items.Sum(item => item.Quantity * item.UnitPrice);
	}
}
