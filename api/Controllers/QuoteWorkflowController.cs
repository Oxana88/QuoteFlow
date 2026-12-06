using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuoteFlow.Api.Contracts;
using QuoteFlow.Api.Data;
using QuoteFlow.Api.Domain;

namespace QuoteFlow.Api.Controllers;

[ApiController]
[Route("api/quotes")]
public sealed class QuoteWorkflowController(QuoteFlowDbContext db) : ControllerBase
{
	[HttpGet]
	public async Task<ActionResult<List<QuoteSummaryResponse>>> GetList(
			[FromQuery] string? status,
			CancellationToken cancellationToken)
	{
		var query = db.Quotes.AsNoTracking();

		if (Request.Query.ContainsKey("status"))
		{
			if (!TryReadStatus(status, out var filter))
			{
				ModelState.AddModelError("status", "Use Draft or Sent.");
				return ValidationProblem(ModelState);
			}

			query = query.Where(quote => quote.Status == filter);
		}

		var summaries = await query
				.OrderByDescending(quote => quote.Id)
				.Select(quote => new QuoteSummaryResponse(
						quote.Id,
						quote.ClientName,
						quote.Status.ToString(),
						quote.Items.Sum(item => item.UnitPrice * item.Quantity)))
				.ToListAsync(cancellationToken);

		return Ok(summaries);
	}

	[HttpPatch("{id:int}/status")]
	public async Task<IActionResult> UpdateStatus(
			int id,
			UpdateQuoteStatusRequest request,
			CancellationToken cancellationToken)
	{
		if (!TryReadStatus(request.Status, out var requestedStatus))
		{
			ModelState.AddModelError("status", "Use Draft or Sent.");
			return ValidationProblem(ModelState);
		}

		var quote = await db.Quotes.SingleOrDefaultAsync(
				quote => quote.Id == id, cancellationToken);

		if (quote is null)
		{
			return NotFound();
		}

		if (quote.Status == requestedStatus)
		{
			return NoContent();
		}

		if (quote.Status == QuoteStatus.Sent && requestedStatus == QuoteStatus.Draft)
		{
			return Problem(
					statusCode: StatusCodes.Status409Conflict,
					title: "A sent quote cannot return to Draft.");
		}

		quote.Status = requestedStatus;
		await db.SaveChangesAsync(cancellationToken);

		return NoContent();
	}

	private static bool TryReadStatus(string? value, out QuoteStatus status)
	{
		if (string.Equals(value, "Draft", StringComparison.OrdinalIgnoreCase))
		{
			status = QuoteStatus.Draft;
			return true;
		}

		if (string.Equals(value, "Sent", StringComparison.OrdinalIgnoreCase))
		{
			status = QuoteStatus.Sent;
			return true;
		}

		status = default;
		return false;
	}
}
