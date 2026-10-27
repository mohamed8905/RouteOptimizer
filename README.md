# VoyageMind
 
A small route planning tool. You give it a start, an end, and any stops in between, and it draws the fastest, shortest and cheapest driving routes on a map with the time, distance and estimated cost for each.
 
The backend is an ASP.NET Core minimal API that talks to [OSRM](https://project-osrm.org/) for the actual routing. The frontend is one HTML page using Leaflet, served by the same app, so there's nothing else to run.
 
Prices are in EGP because I built this around Egyptian cities (the presets are Alexandria and Cairo), but the numbers are just two inputs you can change.
 
## What it does
 
- Click the map to set the origin and destination, or paste `lat, lng`, or type a place name (it gets geocoded with Nominatim)
- Add as many intermediate stops as you want and reorder them by hand with the arrow buttons
- A **Keep my order / Best order** switch. Keep my order drives the stops exactly as listed. Best order lets the server shuffle the stops to cut total travel time (origin stays first, destination stays last), then labels the markers with the visiting order
- Shows up to three routes at once in different colors, each one can be toggled on and off
- Hover a result card and that route gets highlighted on the map
- Right-click anywhere on the map to copy the coordinates
- Three presets (Alexandria coast, Cairo pyramids, a 3-stop tour in Alexandria) so you can try it without typing anything
- Cost per km and base fare are editable. Defaults are 3.5 and 10

## Running it
 
You need a recent .NET SDK. The `.slnx` solution format needs 9.0.200 or newer.
 
```bash
git clone https://github.com/mohamed8905/VoyageMind.routes
cd VoyageMind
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
  "costPerKm": 3.5,
  "baseFare": 10,
  "optimizeOrder": false
}
```

`intermediateStops`, `costPerKm`, `baseFare` and `optimizeOrder` are optional. `optimizeOrder` defaults to `false`, so stops are visited in the order you send them. Set it to `true` and, if there are at least two stops, they get reordered first. Origin and destination are required, otherwise you get a 400.
 
The response has the same route in three slots plus everything OSRM returned:
 
```json
{
  "success": true,
  "fastest":  { "category": "FASTEST",  "distanceKm": 0, "durationMinutes": 0, "estimatedCostEgp": 0, "visitingOrder": [], "geometry": {} },
  "shortest": { "...": "same shape" },
  "cheapest": { "...": "same shape" },
  "allCandidates": [ { "...": "same shape" } ],
  "orderOptimized": false,
  "stopOrder": [1, 2]
}
```
 
`stopOrder` lists your original stop numbers (1-based) in the order they're visited, so `[2, 1, 3]` means the second stop you sent comes first. `orderOptimized` is `false` when you didn't ask for reordering.

`geometry` is a GeoJSON `LineString`, so you can drop it straight into Leaflet, Mapbox or whatever else.

Cost is calculated as `baseFare + distanceKm * costPerKm`.

## Project layout

```
VoyageMind.Api.csproj
Program.cs                              app setup, CORS, the endpoint
Models/RouteModels.cs                   request and response records
Services/IRouteOptimizationService.cs
Services/OsrmRouteOptimizationService.cs  builds the OSRM request and parses the result
wwwroot/index.html                      the whole frontend
```

The routing sits behind `IRouteOptimizationService`, so swapping OSRM for something else (Google, Mapbox, your own engine) only means writing a new implementation and changing one line in `Program.cs`.

## Things to know

- **Best order means quickest, not shortest.** The reordering is done by OSRM's trip service, which minimizes total travel time. It's a heuristic once you have a lot of stops, so it's not guaranteed to be perfect. It also runs as an extra request before the route request, so it's a bit slower than Keep my order.
- **Cheapest and shortest are usually the same route.** Cost is linear in distance, so the shortest route is the cheapest one unless you set the cost per km to zero.
- **It uses the public OSRM demo server** (`router.project-osrm.org`), which is driving only, has no uptime promise, and isn't meant for heavy traffic.
- Place-name search goes through Nominatim's public API, which has its own usage limits.
- CORS is wide open (`AllowAnyOrigin`). Fine for local use, tighten it before deploying anywhere.

## Ideas for later

- Time-of-day traffic instead of static durations
- Save and share routes

## Built with

ASP.NET Core, OSRM, Leaflet, OpenStreetMap tiles, Nominatim
