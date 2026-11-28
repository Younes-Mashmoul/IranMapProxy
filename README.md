# IranMapProxy — Caching Map Tile Server

A lightweight ASP.NET Core service that serves an interactive map of Iran and caches OpenStreetMap tiles on disk, so maps keep loading fast — and keep working — on networks with slow, filtered or unreliable internet access.

> 🇮🇷 Persian documentation: [README.fa.md](README.fa.md)

## Why

On internal networks (hotels, offices, field sites) internet access to tile servers is often slow or intermittent. IranMapProxy sits between your map clients and OpenStreetMap: the first request for a tile is fetched upstream and saved locally; every later request is served straight from disk.

## Features

- **On-demand tile caching** — `TileCache/{z}/{x}/{y}.png`, created automatically
- **Resilient upstream fetching** — load-spread across OSM `a/b/c` servers, 3 retries with backoff, 10 s timeout
- **Graceful failure** — returns a transparent tile instead of breaking the map when a tile can't be fetched
- **Input validation** — rejects invalid zoom/coordinates (zoom 0–18)
- **Ops endpoints** — health check, cache statistics, cache clear
- **Built-in viewer** — Leaflet map with an RTL Persian UI, served from `wwwroot`

## Architecture

```
Browser / Leaflet ──GET /tile/z/x/y──▶ IranMapProxy (ASP.NET Core)
                                           │
                         cache hit ◀───────┤ TileCache/z/x/y.png
                                           │
                         cache miss ──────▶ {a|b|c}.tile.openstreetmap.org
                                           │   (retry ×3, then save to disk)
```

## API

| Route | Method | Description |
|---|---|---|
| `/` | GET | Map viewer |
| `/tile/{z}/{x}/{y}` | GET | Map tile (served from cache, fetched on miss) |
| `/health` | GET | Health check |
| `/api/cache-stats` | GET | Number and total size of cached tiles |
| `/api/clear-cache` | DELETE | Clear the tile cache |

## Tech stack

C# · .NET 9 · ASP.NET Core Minimal APIs · `IHttpClientFactory` · Leaflet.js

## Getting started

```bash
git clone https://github.com/Younes-Mashmoul/IranMapProxy.git
cd IranMapProxy
dotnet run --project IranMapProxy/IranMapProxy.csproj
```

Open <http://localhost:5000>. The listen address is configured in `appsettings.json` (`Kestrel:Endpoints`).

Publish a release build:

```bash
dotnet publish IranMapProxy/IranMapProxy.csproj -c Release -o ./publish
```

A step-by-step deployment guide is in [`docs/`](docs/).

## Tile usage policy

Tiles come from OpenStreetMap. If you deploy this publicly, follow the [OSM tile usage policy](https://operations.osmfoundation.org/policies/tiles/) and keep the "© OpenStreetMap contributors" attribution visible. For heavy traffic, point the proxy at your own tile server or a commercial provider.
