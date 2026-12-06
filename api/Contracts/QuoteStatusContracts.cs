namespace QuoteFlow.Api.Contracts;

public sealed record QuoteSummaryResponse(
		int Id,
		string ClientName,
		string Status,
		decimal Total);

public sealed record UpdateQuoteStatusRequest(string? Status);