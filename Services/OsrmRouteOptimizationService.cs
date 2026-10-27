using System.Text.Json;
using VoyageMind.Api.Models;

namespace VoyageMind.Api.Services;

public class OsrmRouteOptimizationService : IRouteOptimizationService
{
    private const string OsrmBaseUrl = "http://router.project-osrm.org";

    private readonly HttpClient _httpClient;

    public OsrmRouteOptimizationService(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.DefaultRequestHeaders.UserAgent.Clear();
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("VoyageMindApi/1.0");
    }

    public async Task<MultiRouteResponse?> CalculateMapRoutesAsync(RouteOptimizationRequest request)
    {
        var stops = request.IntermediateStops ?? new List<LocationPoint>();

        var stopOrder = Enumerable.Range(1, stops.Count).ToList();
        var orderOptimized = false;

        if (request.OptimizeOrder && stops.Count >= 2)
        {
            var best = await TryFindBestStopOrderAsync(request.Origin, stops, request.Destination);
            if (best != null)
            {
                stopOrder = best;
                orderOptimized = true;
            }
        }

        var waypoints = new List<LocationPoint> { request.Origin };
        waypoints.AddRange(stopOrder.Select(n => stops[n - 1]));
        waypoints.Add(request.Destination);

        string url = $"{OsrmBaseUrl}/route/v1/driving/{ToCoordString(waypoints)}?overview=full&geometries=geojson&alternatives=true";

        var response = await _httpClient.GetAsync(url);
        if (!response.IsSuccessStatusCode) return null;

        string json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (root.GetProperty("code").GetString() != "Ok") return null;

        var candidates = new List<RouteOptionDto>();
        int index = 1;

        foreach (var r in root.GetProperty("routes").EnumerateArray())
        {
            double distKm = Math.Round(r.GetProperty("distance").GetDouble() / 1000.0, 2);
            double durMins = Math.Round(r.GetProperty("duration").GetDouble() / 60.0, 1);
            double cost = Math.Round(request.BaseFare + (distKm * request.CostPerKm), 2);

            var rawCoords = r.GetProperty("geometry").GetProperty("coordinates");
            var coordList = new List<List<double>>();

            foreach (var point in rawCoords.EnumerateArray())
            {
                coordList.Add(new List<double> { point[0].GetDouble(), point[1].GetDouble() });
            }

            var geometry = new GeoJsonLineString("LineString", coordList);

            candidates.Add(new RouteOptionDto(
                Category: $"Option {index++}",
                DistanceKm: distKm,
                DurationMinutes: durMins,
                EstimatedCostEgp: cost,
                VisitingOrder: waypoints,
                Geometry: geometry
            ));
        }

        if (candidates.Count == 0) return null;

        return new MultiRouteResponse(
            Success: true,
            Fastest: candidates.MinBy(c => c.DurationMinutes)! with { Category = "FASTEST" },
            Shortest: candidates.MinBy(c => c.DistanceKm)! with { Category = "SHORTEST" },
            Cheapest: candidates.MinBy(c => c.EstimatedCostEgp)! with { Category = "CHEAPEST" },
            AllCandidates: candidates,
            OrderOptimized: orderOptimized,
            StopOrder: stopOrder
        );
    }

    private async Task<List<int>?> TryFindBestStopOrderAsync(
        LocationPoint origin, List<LocationPoint> stops, LocationPoint destination)
    {
        var all = new List<LocationPoint> { origin };
        all.AddRange(stops);
        all.Add(destination);

        string url = $"{OsrmBaseUrl}/trip/v1/driving/{ToCoordString(all)}?source=first&destination=last&roundtrip=false&overview=false";

        try
        {
            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode) return null;

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var root = doc.RootElement;

            if (root.GetProperty("code").GetString() != "Ok") return null;

            var positions = root.GetProperty("waypoints").EnumerateArray()
                .Select(w => w.GetProperty("waypoint_index").GetInt32())
                .ToList();

            if (positions.Count != all.Count) return null;
            if (positions[0] != 0 || positions[^1] != all.Count - 1) return null;

            return Enumerable.Range(1, stops.Count)
                .OrderBy(n => positions[n])
                .ToList();
        }
        catch (Exception ex) when (
            ex is HttpRequestException or TaskCanceledException or JsonException
               or KeyNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }

    private static string ToCoordString(IEnumerable<LocationPoint> points) =>
        string.Join(";", points.Select(p => FormattableString.Invariant($"{p.Lng},{p.Lat}")));
}