# RouteOptimizer

A small route planning tool. You give it a start, an end, and any stops in between, and it draws the fastest and shortest driving routes on a map with the time and distance for each.

The backend is an ASP.NET Core minimal API that talks to [OSRM](https://project-osrm.org/) for the actual routing. The frontend is one HTML page using Leaflet.

<img width="1920" height="1080" alt="Preview" src="https://github.com/user-attachments/assets/117562b6-32f3-4e54-bdc2-7f9f636c3a05"/>

## What it does

- Click the map to set the origin and destination, or paste `lat, lng`, or type a place name (it gets geocoded with Nominatim)
- Add as many intermediate stops as you want and reorder them by hand with the arrow buttons
- A **Keep my order / Best order** switch. Keep my order drives the stops exactly as listed. Best order lets the server shuffle the stops to cut total travel time (origin stays first, destination stays last), then labels the markers with the visiting order
- Shows the fastest and shortest routes at once in different colors, each one can be toggled on and off
- Hover a result card and that route gets highlighted on the map
- Right-click anywhere on the map to copy the coordinates
- Three presets (Alexandria coast, Cairo pyramids, a 3-stop tour in Alexandria) so you can try it without typing anything

## Running it

You need a recent .NET SDK. The `.slnx` solution format needs 9.0.200 or newer.

```bash
git clone https://github.com/mohamed8905/RouteOptimizer.git
cd RouteOptimizer
dotnet run
```

Then open the URL that shows up in the console. The frontend is served from the root, and in Development there's a Swagger page at `/swagger`.

If you open `index.html` straight from disk instead of through the server, it falls back to calling `https://localhost:7063`, so that port needs to match whatever your launch profile uses.

## API

There's one endpoint.

`POST /api/v1/routes/optimize-multi`

```json
{
  "origin": { "lat": 31.1912, "lng": 29.9325 },
  "intermediateStops": [
    { "lat": 31.2052, "lng": 29.9417 }
  ],
  "destination": { "lat": 31.2277, "lng": 29.9620 },
  "optimizeOrder": false
}
```

`intermediateStops` and `optimizeOrder` are optional. `optimizeOrder` defaults to `false`, so stops are visited in the order you send them. Set it to `true` and, if there are at least two stops, they get reordered first. Origin and destination are required, otherwise you get a 400.

The response has the fastest and shortest routes plus everything OSRM returned:

```json
{
  "success": true,
  "fastest":  { "category": "FASTEST",  "distanceKm": 0, "durationMinutes": 0, "visitingOrder": [], "geometry": {} },
  "shortest": { "...": "same shape" },
  "allCandidates": [ { "...": "same shape" } ],
  "orderOptimized": false,
  "stopOrder": [1, 2]
}
```

`stopOrder` lists your original stop numbers (1-based) in the order they're visited, so `[2, 1, 3]` means the second stop you sent comes first. `orderOptimized` is `false` when you didn't ask for reordering.

`geometry` is a GeoJSON `LineString`, so you can drop it straight into Leaflet, Mapbox or whatever else.

## Project layout

```
RouteOptimizer.Api.csproj
Program.cs                              app setup, CORS, the endpoint
Models/RouteModels.cs                   request and response records
Services/IRouteOptimizationService.cs
Services/OsrmRouteOptimizationService.cs  builds the OSRM request and parses the result
wwwroot/index.html                      the whole frontend
```

The routing sits behind `IRouteOptimizationService`, so swapping OSRM for something else (Google, Mapbox, your own engine) only means writing a new implementation and changing one line in `Program.cs`.

## Things to know

- **Best order means quickest, not shortest.** The reordering is done by OSRM's trip service, which minimizes total travel time. It's a heuristic once you have a lot of stops, so it's not guaranteed to be perfect. It also runs as an extra request before the route request, so it's a bit slower than Keep my order.
- **Fastest and shortest can be the same route.** If OSRM only finds one route, both slots point to it.
- **It uses the public OSRM demo server** (`router.project-osrm.org`), which is driving only, has no uptime promise, and isn't meant for heavy traffic.
- Place-name search goes through Nominatim's public API, which has its own usage limits.
- CORS is wide open (`AllowAnyOrigin`). Fine for local use, tighten it before deploying anywhere.

## Ideas for later

- Time-of-day traffic instead of static durations
- Move the OSRM URL into `appsettings.json`
- Different vehicle profiles (walking, cycling)
- Save and share routes

## Built with

ASP.NET Core, OSRM, Leaflet, OpenStreetMap tiles, Nominatim
