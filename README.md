# Guildford Bin Day

A full-stack app that scrapes your bin collection dates from Guildford Borough Council and displays them in a clean UI.

## Tech stack

| Layer    | Technology |
|----------|------------|
| Backend  | C# ASP.NET Core 10 Web API |
| Scraping | Microsoft.Playwright (Chromium headless) |
| Frontend | React 19 + TypeScript (Vite) |

## Project structure

```
GuildfordBinDay/
├── BinDay.Api/          ← ASP.NET Core Web API
│   ├── Controllers/BinController.cs
│   ├── Services/BinCollectionService.cs
│   └── Models/BinCollection.cs
└── binday-ui/           ← React + TypeScript frontend
    └── src/
        ├── App.tsx
        ├── SearchForm.tsx
        ├── BinCard.tsx
        └── types.ts
```

## Running locally

### 1. Start the API

```bash
cd BinDay.Api
dotnet run
# Listens on http://localhost:5000
```

### 2. Start the React app

```bash
cd binday-ui
npm install   # first time only
npm run dev
# Opens http://localhost:5173
```

The Vite dev server proxies `/api` requests to the API at `http://localhost:5000`.

## API

```
GET /api/bin?postcode=GU1 3AB&houseNumber=12
```

Returns:

```json
{
  "success": true,
  "error": null,
  "collections": [
    {
      "binType": "Rubbish",
      "colour": "#2d2d2d",
      "nextCollectionDate": "17/03/2026",
      "icon": "🗑️"
    },
    {
      "binType": "Recycling",
      "colour": "#007bc7",
      "nextCollectionDate": "24/03/2026",
      "icon": "♻️"
    }
  ]
}
```

## Notes

- The backend uses Playwright to automate a headless Chromium browser to the Salesforce-hosted Guildford portal (`my.guildford.gov.uk`). This may take 10–30 seconds per request.
- Playwright Chromium must be installed. Run this once if needed:
  ```bash
  cd BinDay.Api
  ~/.nuget/packages/microsoft.playwright/1.58.0/.playwright/node/darwin-arm64/node \
    ~/.nuget/packages/microsoft.playwright/1.58.0/.playwright/package/lib/cli/program.js \
    install chromium
  ```
