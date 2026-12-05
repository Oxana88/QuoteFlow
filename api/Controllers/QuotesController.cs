using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuoteFlow.Api.Contracts;
using QuoteFlow.Api.Data;
using QuoteFlow.Api.Domain;

namespace QuoteFlow.Api.Controllers;

[ApiController]
[Route("api/quotes")]
public sealed class QuotesController(QuoteFlowDbContext db) : ControllerBase
{
	[HttpPost]
	public async Task<ActionResult<QuoteResponse>> Create(
			CreateQuoteRequest request,
			CancellationToken cancellationToken)
	{
		var clientName = request.ClientName?.Trim();

		if (string.IsNullOrEmpty(clientName) || clientName.Length > 120)
		{
			ModelState.AddModelError(
					"clientName", "Enter a client name of 1 to 120 characters.");
		}

		if (request.Items is not { Count: >= 1 and <= 100 } items)
		{
			ModelState.AddModelError("items", "Provide 1 to 100 items.");
			return ValidationProblem(ModelState);
		}

		var quote = new Quote { ClientName = clientName ?? string.Empty };

		for (var index = 0; index < items.Count; index++)
		{
			var item = items[index];
			var description = item?.Description?.Trim();

			if (item is null ||
					string.IsNullOrEmpty(description) || description.Length > 200 ||
					item.Quantity is not int quantity || quantity < 1 ||
					item.UnitPrice is not decimal price ||
					price < 0m || price > 9_999_999_999.99m ||
					decimal.Round(price, 2) != price)
			{
				ModelState.AddModelError(
						$"items[{index}]",
						"Provide a description of 1 to 200 characters, " +
						"a positive integer quantity, and a price from 0 to " +
						"9999999999.99 with up to two decimal places.");
				continue;
			}

			quote.Items.Add(new QuoteItem
			{
				Description = description,
				Quantity = quantity,
				UnitPrice = price
			});
		}

		if (!ModelState.IsValid)
		{
			return ValidationProblem(ModelState);
		}

		db.Quotes.Add(quote);
		await db.SaveChangesAsync(cancellationToken);

		return CreatedAtAction(
				nameof(GetById), new { id = quote.Id }, ToResponse(quote));
	}

	[HttpGet("{id:int}")]
	public async Task<ActionResult<QuoteResponse>> GetById(
			int id,
			CancellationToken cancellationToken)
	{
		var quote = await db.Quotes
				.AsNoTracking()
				.Include(q => q.Items)
				.SingleOrDefaultAsync(q => q.Id == id, cancellationToken);

		if (quote is null)
		{
			return NotFound();
		}

		return Ok(ToResponse(quote));
	}

	private static QuoteResponse ToResponse(Quote quote)
	{
		var items = quote.Items
				.OrderBy(item => item.Id)
				.Select(item => new QuoteItemResponse(
						item.Id, item.Description, item.Quantity, item.UnitPrice))
				.ToArray();

		return new QuoteResponse(
				quote.Id,
				quote.ClientName,
				quote.Status.ToString(),
				quote.CalculateTotal(),
				items);
	}
}