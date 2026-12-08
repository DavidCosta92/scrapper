# Scrapper

Small .NET console tool that downloads a distributor's product catalog from its web shop's public
JSON API and writes it to disk, so a companion store-management desktop app can import it.

It replaces copying product data by hand: one run produces an up-to-date list of codes, names,
descriptions, prices, stock flags and photos.

## What it does

1. Pages through the catalog list (`rows`/`skip`) and stops if the server repeats rows.
2. Fetches each item's detail (four calls at a time) to get its description.
3. Downloads every product photo to `imagenes/<code>.<ext>`, overwriting earlier copies (optional).
4. Writes `catalogo.json` (the contract with the app) and, optionally, a CSV for Excel.

Progress lines (`Fetching items...`, `  n/total`) go to standard output; the app parses them to
show a progress bar. A failed item is logged to standard error and the run continues; a fatal
error exits with a non-zero code.

## Project layout

| File | Purpose |
|---|---|
| `Program.cs` | Command-line entry point and the overall flow |
| `ScraperSettings.cs` | Loads the private settings file |
| `CatalogApiClient.cs` | Calls to the catalog API |
| `ImageDownloader.cs` | Saves the product photos |
| `JsonExporter.cs` / `CsvExporter.cs` | Output files |
| `Models/` | API rows and the normalized product |

Output names, JSON keys and CSV headers are in Spanish on purpose: they are read by the app and
by Spanish-speaking users.

## Usage

```bash
Scrapper.exe [outputFolder] [--no-images] [--no-csv] [--base-url <url>]
```

## Settings

The catalog API address is private, so it is not in the source. Copy
`scraper.settings.example.json` to `scraper.settings.json` (ignored by git) next to the
executable and fill it in:

```json
{
  "CatalogApiBaseUrl": "https://example.com/path/to/catalog-api/",
  "WholesaleFactor": 1.0
}
```

`--base-url` overrides the file. `WholesaleFactor` is the multiplier applied to the list price
to get the web price.

## Build

```bash
dotnet publish -c Release -o publish
```

Produces a single self-contained `Scrapper.exe` (win-x64) plus `scraper.settings.json` when it
exists. The app's build copies both into its `scrapper` subfolder.

## License

All rights reserved. The source is published for reference only; no license is granted to use,
copy or distribute it.
