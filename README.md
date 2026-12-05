# QuoteFlow

QuoteFlow is a client quotation manager. The API creates draft quotes,
calculates totals from line items, and stores quotes in PostgreSQL.

## Prerequisites

- Intel Mac with a supported macOS version.
- .NET 10 SDK (10.0.404 is the baseline in global.json).
- Docker Desktop for Intel Mac and curl.

## Run locally

From the repository root:

```bash
cp .env.example .env
docker compose up -d --wait
dotnet tool restore
export ConnectionStrings__QuoteFlow='Host=127.0.0.1;Port=5433;'\
'Database=quoteflow;Username=quoteflow;Password=quoteflow_local_dev'
dotnet ef database update --project api
dotnet test QuoteFlow.slnx
dotnet run --project api --no-launch-profile -- --urls http://127.0.0.1:5080
```

## Create and read a quote

In a second terminal, from the repository root:

```bash
curl -i -X POST 'http://127.0.0.1:5080/api/quotes' \
	-H 'Content-Type: application/json' \
	--data-binary '@quote.example.json'
# Replace the URL with the actual Location from the response.
curl -i 'http://127.0.0.1:5080/api/quotes/1'
```

Expect 201 Created with a Location header, followed by 200 OK with
both line items, status Draft, and a total of 251.00. Restart the API
and repeat the GET to verify that the quote is still available.

Run docker compose stop to stop PostgreSQL and keep its data.
