using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using QuoteFlow.Api.Domain;
using Xunit;

namespace QuoteFlow.Tests;

public sealed class QuoteApiTests : IDisposable
{
	private readonly WebApplicationFactory<Quote> factory;
	private readonly HttpClient client;

	public QuoteApiTests()
	{
		var connectionString =
				Environment.GetEnvironmentVariable("ConnectionStrings__QuoteFlow");

		if (string.IsNullOrWhiteSpace(connectionString) ||
				new NpgsqlConnectionStringBuilder(connectionString).Database
						!= "quoteflow_test")
		{
			throw new InvalidOperationException(
					"Set ConnectionStrings__QuoteFlow to the quoteflow_test database.");
		}

		factory = new WebApplicationFactory<Quote>();
		client = factory.CreateClient();
	}

	[Fact]
	public async Task CreateThenGet_ReturnsPersistedQuoteWithTwoItems()
	{
		using var created = await CreateQuoteAsync();

		Assert.Equal(HttpStatusCode.Created, created.StatusCode);
		var location = Assert.IsType<Uri>(created.Headers.Location);

		using var fetched = await client.GetAsync(location);
		Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);

		var quote = await fetched.Content.ReadFromJsonAsync<JsonElement>();
		Assert.True(quote.GetProperty("id").GetInt32() > 0);
		Assert.Equal("Integration client", quote.GetProperty("clientName").GetString());
		Assert.Equal("Draft", quote.GetProperty("status").GetString());
		Assert.Equal(251.00m, quote.GetProperty("total").GetDecimal());
		Assert.Equal(2, quote.GetProperty("items").GetArrayLength());
	}

	[Fact]
	public async Task Create_WithZeroQuantity_ReturnsBadRequest()
	{
		using var response = await client.PostAsJsonAsync("/api/quotes", new
		{
			clientName = "Invalid quantity example",
			items = new[]
				{
								new { description = "Setup", quantity = 0, unitPrice = 50.50m }
						}
		});

		Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

		var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
		Assert.True(problem.GetProperty("errors").TryGetProperty("items[0]", out _));
	}

	[Fact]
	public async Task SentQuote_CannotReturnToDraft()
	{
		using var created = await CreateQuoteAsync();
		Assert.Equal(HttpStatusCode.Created, created.StatusCode);
		var location = Assert.IsType<Uri>(created.Headers.Location);
		var statusUrl = $"{location}/status";

		using var sent = await client.PatchAsJsonAsync(
				statusUrl, new { status = "Sent" });
		Assert.Equal(HttpStatusCode.NoContent, sent.StatusCode);

		using var reverse = await client.PatchAsJsonAsync(
				statusUrl, new { status = "Draft" });
		Assert.Equal(HttpStatusCode.Conflict, reverse.StatusCode);

		using var fetched = await client.GetAsync(location);
		Assert.Equal(HttpStatusCode.OK, fetched.StatusCode);
		var quote = await fetched.Content.ReadFromJsonAsync<JsonElement>();
		Assert.Equal("Sent", quote.GetProperty("status").GetString());
	}

	[Fact]
	public async Task FilterByStatus_ReturnsMatchingSummaryWithoutItems()
	{
		using var created = await CreateQuoteAsync();
		Assert.Equal(HttpStatusCode.Created, created.StatusCode);

		var body = await created.Content.ReadFromJsonAsync<JsonElement>();
		var id = body.GetProperty("id").GetInt32();

		var drafts = await client.GetFromJsonAsync<JsonElement>(
				"/api/quotes?status=Draft");
		var summary = Assert.Single(
				drafts.EnumerateArray().Where(row => row.GetProperty("id").GetInt32() == id));

		Assert.Equal("Draft", summary.GetProperty("status").GetString());
		Assert.Equal(251.00m, summary.GetProperty("total").GetDecimal());
		Assert.False(summary.TryGetProperty("items", out _));

		var sent = await client.GetFromJsonAsync<JsonElement>(
				"/api/quotes?status=Sent");
		Assert.DoesNotContain(
				sent.EnumerateArray(),
				row => row.GetProperty("id").GetInt32() == id);
	}

	private Task<HttpResponseMessage> CreateQuoteAsync()
	{
		return client.PostAsJsonAsync("/api/quotes", new
		{
			clientName = "Integration client",
			items = new[]
				{
								new { description = "Consultation", quantity = 2, unitPrice = 100.25m },
								new { description = "Setup", quantity = 1, unitPrice = 50.50m }
						}
		});
	}

	public void Dispose()
	{
		client.Dispose();
		factory.Dispose();
	}
}
