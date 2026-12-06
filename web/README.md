# QuoteFlow web

Use Node.js 22.12 or later in the 22.x release line.
Start the ASP.NET Core API at http://127.0.0.1:5080 with the
development PostgreSQL database, following the root README.

From the repository root:

```bash
cd web
npm ci
npm run dev
```

Open http://127.0.0.1:5173. The Vite development server proxies
/api requests to the backend. Create a quote, open its details,
mark it as sent, filter the list and reload to verify persistence.

In another terminal, from web:

```bash
npm run build
npm test
```

The form keeps its values when an API request fails. The displayed
preview is derived from the line items. The API calculates the saved total.
