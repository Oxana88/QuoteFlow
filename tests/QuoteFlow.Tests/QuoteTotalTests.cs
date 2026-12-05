using System.Collections.Generic;
using QuoteFlow.Api.Domain;
using Xunit;

namespace QuoteFlow.Tests;

public sealed class QuoteTotalTests
{
	[Fact]
	public void CalculateTotal_SumsQuantityTimesPrice()
	{
		var quote = new Quote
		{
			Items = new List<QuoteItem>
						{
								new() { Quantity = 2, UnitPrice = 100.25m },
								new() { Quantity = 1, UnitPrice = 50.50m }
						}
		};

		Assert.Equal(251.00m, quote.CalculateTotal());
	}
}