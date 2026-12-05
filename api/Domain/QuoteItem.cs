namespace QuoteFlow.Api.Domain;

public sealed class QuoteItem
{
	public int Id { get; set; }
	public int QuoteId { get; set; }
	public string Description { get; set; } = string.Empty;
	public int Quantity { get; set; }
	public decimal UnitPrice { get; set; }
}
