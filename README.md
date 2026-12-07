# QuoteFlow

[![Backend CI](https://github.com/Oxana88/QuoteFlow/actions/workflows/backend.yml/badge.svg?branch=day-3-react)](https://github.com/Oxana88/QuoteFlow/actions/runs/47679131781)
[![Frontend CI](https://github.com/Oxana88/QuoteFlow/actions/workflows/frontend.yml/badge.svg?branch=day-3-react)](https://github.com/Oxana88/QuoteFlow/actions/runs/47679131861)

QuoteFlow is a client quotation manager. A manager can enter a client name, add line items, preview the total, and save a draft. Once the quote has been sent to the client, the manager can mark it as sent and find it using the status filter. Quotes and their line items are stored in PostgreSQL.

[Watch the QuoteFlow demo on Google Drive](https://drive.google.com/file/d/13tORmpcg0sJFuUZfT7ZaMxNDaoS1MqjI/view?usp=sharing)

![Quote details showing the client, two line items, status and total](docs/media/quote-details.png)

## Architecture

flowchart LR
UI["React + TypeScript"] -->|HTTP requests| API["ASP.NET Core Web API"]
API -->|EF Core + Npgsql| DB[(PostgreSQL)]
The React form calculates a preview as the manager edits quantities and prices. On submission, the API validates the request, calculates the final total using decimal, and saves the quote and its items. A successful response includes the new quote's URL in the Location header.

For the list view, EF Core projects the summary fields and calculates totals in SQL. Opening a quote loads its individual line items.

## Requirements

- .NET 10 SDK compatible with global.json. The project baseline is 10.0.404.
- Node.js 22.12 or later in the 22.x release line, with npm.
- Git and Docker Desktop with Docker Compose.
- Three terminal tabs. The commands below use macOS zsh.

| Service                         | Local port |
| ------------------------------- | ---------- |
| React development server        | 5173       |
| ASP.NET Core API                | 5080       |
| Application PostgreSQL database | 5433       |
| Test PostgreSQL database        | 5434       |

## Clone the repository

git clone https://github.com/Oxana88/QuoteFlow.git
cd QuoteFlow
Open terminals A, B and C in the cloned repository root, the directory containing QuoteFlow.slnx. If the application is already running from another checkout, stop those processes and containers before reusing the same ports.

## Terminal A — start PostgreSQL and the API

cp -n .env.example .env
docker compose -p quoteflow-verify-app up -d --wait
export ConnectionStrings\_\_QuoteFlow='Host=127.0.0.1;Port=5433;Database=quoteflow;Username=quoteflow;Password=quoteflow_local_dev'
dotnet tool restore
dotnet restore QuoteFlow.slnx
dotnet build QuoteFlow.slnx --no-restore
dotnet ef database update --project api --no-build
dotnet run --project api --no-build --no-launch-profile -- --urls http://127.0.0.1:5080
Wait for Now listening on: http://127.0.0.1:5080 and leave terminal A running. These credentials are for local development.

## Terminal B — start the web application

cd web
npm ci
npm run dev
Open [QuoteFlow in the browser](http://127.0.0.1:5173). Vite forwards /api requests to the API on port 5080. A fresh application database starts with an empty list of quotes.

## Try the complete workflow

1. Select Создать смету and enter Northwind Studio as the client.
2. Add Design consultation with quantity 2 and unit price 100.25.
3. Select Добавить позицию and add Project setup with quantity 1 and unit price 50.50. The preview total should be 251.00.
4. Select Сохранить черновик. The detail view should show the assigned ID, both line items, status Draft, and the saved total of 251.00.
5. Select Отметить отправленной, return to the list, and choose Отправленные. The quote should appear under this filter.
6. Reload the page, select the sent filter again, and open the same ID. The status and line items should still be present.

To check how the form handles a failed save, fill in a new quote and stop the API with Control+C in terminal A. Try saving. The form should show an error and retain the entered values. Restart the API with the final dotnet run command from terminal A, then retry from the same form.

## Terminal C — run the backend tests

Run these commands from the repository root after completing the build in terminal A. The integration tests use a separate PostgreSQL database named quoteflow_test on port 5434. Keep this connection string in terminal C.
docker compose -p quoteflow-verify-tests -f compose.test.yaml up -d --wait
export ConnectionStrings\_\_QuoteFlow='Host=127.0.0.1;Port=5434;Database=quoteflow_test;Username=quoteflow_test;Password=quoteflow_test_local'
dotnet ef database update --project api --no-build
dotnet test QuoteFlow.slnx --no-build
The five backend tests cover:

- Calculating a total from multiple line items.
- Creating a quote over HTTP and retrieving it using its Location URL.
- Rejecting an item with zero quantity.
- Rejecting a Sent to Draft transition and preserving the stored status.
- Filtering quote summaries by status and omitting line-item details from the list.

## Terminal C — run the frontend tests and build

cd web
npm test
npm run build
cd ..
The two frontend tests check that changing a quantity updates the preview total and that an HTTP 500 response preserves the user's input. The build checks TypeScript and writes the production bundle to web/dist.

## Continuous integration

| Workflow    | What it checks                                                                              | Successful run                                                                     |
| ----------- | ------------------------------------------------------------------------------------------- | ---------------------------------------------------------------------------------- |
| Backend CI  | Starts PostgreSQL, builds the .NET solution, applies migrations, and runs the backend tests | [View backend run](https://github.com/Oxana88/QuoteFlow/actions/runs/47679131781)  |
| Frontend CI | Installs dependencies from package-lock.json, builds the React application, and runs Vitest | [View frontend run](https://github.com/Oxana88/QuoteFlow/actions/runs/47679131861) |

## API

| Method | Endpoint                | Behavior                                                                                                          |
| ------ | ----------------------- | ----------------------------------------------------------------------------------------------------------------- |
| POST   | /api/quotes             | Creates a draft and returns 201 Created with a Location header. Invalid input returns 400.                        |
| GET    | /api/quotes             | Returns quote summaries. Use ?status=Draft or ?status=Sent to filter.                                             |
| GET    | /api/quotes/{id}        | Returns a quote with its line items, or 404 for an unknown ID.                                                    |
| PATCH  | /api/quotes/{id}/status | Accepts a body such as {"status":"Sent"}. Returns 204 on success and 409 Conflict for a Sent to Draft transition. |

## Trade-offs and limitations

- Sent records the manager's action. Email delivery is outside the scope of this project.
- The API derives totals from stored quantities and unit prices. For the list, this requires an aggregate query and avoids keeping a separate total column in sync.
- A failed save preserves the open form. Reloading the page clears an unsaved form.
- The submit button is disabled while a request is pending. Handling retries after an ambiguous network failure would require a server-side idempotency policy.
- The local MVP has no authentication. A multi-user deployment would require authentication, authorization, and production routing for /api.

## Stop local services

Press Control+C in terminals A and B. Then run these commands from the repository root in terminal C:
docker compose -p quoteflow-verify-app stop
docker compose -p quoteflow-verify-tests -f compose.test.yaml stop
The containers stop and their database data remains available for the next run with the same Compose project names.
