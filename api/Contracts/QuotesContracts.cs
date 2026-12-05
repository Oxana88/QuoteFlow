namespace QuoteFlow.Api.Contracts;

public sealed record CreateQuoteRequest(
		string? ClientName,
		List<CreateQuoteItemRequest?>? Items);

public sealed record CreateQuoteItemRequest(
		string? Description,
		int? Quantity,
		decimal? UnitPrice);

public sealed record QuoteResponse(
		int Id,
		string ClientName,
		string Status,
		decimal Total,
		IReadOnlyList<QuoteItemResponse> Items);

public sealed record QuoteItemResponse(
		int Id, string Description, int Quantity, decimal UnitPrice);
