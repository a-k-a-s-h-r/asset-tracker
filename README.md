# Asset Tracker

A single-page app to manage a small set of assets: table with filters, search and pagination, add and edit forms, and a change history for each asset.

Back end: ASP.NET Core Web API (.NET 10) with EF Core and SQLite. Front end: vanilla JavaScript, served by the same app.

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

No database server is needed. The app uses a SQLite file.

## Run

```
git clone <repository-url>
cd asset-tracker
dotnet run --project src/AssetTracker.Api
```

Then open http://localhost:5080

## Notes

- On first run the app creates the database file (`src/AssetTracker.Api/assettracker.db`) and loads 42 demo assets. To reset the data, stop the app, delete that file, and run again.
- Make sure port 5080 is free or change it in `launchSettings.json`.
- Optional: `requests.http` has ready-made API requests. Open it in VS Code with the REST Client extension and click "Send Request".
