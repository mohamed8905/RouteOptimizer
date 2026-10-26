using System.Text.Json;
using VoyageMind.Api.Models;

namespace VoyageMind.Api.Services;

public class OsrmRouteOptimizationService : IRouteOptimizationService
{
    private readonly HttpClient _httpClient;

    public OsrmRouteOptimizationService(HttpClient httpClient)
    {
        _httpClient = httpClient;
        _httpClient.DefaultRequestHeaders.UserAgent.Clear();
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("VoyageMindApi/1.0");
    }

    public async Task<MultiRouteResponse?> CalculateMapRoutesAsync(RouteOptimizationRequest request)
    {
        var waypoints = new List<LocationPoint> { request.Origin };
        if (request.IntermediateStops != null && request.IntermediateStops.Count > 0)
        {
            waypoints.AddRange(request.IntermediateStops);
        }
        waypoints.Add(request.Destination);

        string coords = string.Join(";", waypoints.Select(p => $"{p.Lng},{p.Lat}"));
        string url = $"http://router.project-osrm.org/route/v1/driving/{coords}?overview=full&geometries=geojson&alternatives=true";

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

        return new MultiRouteResponse(
            Success: true,
            Fastest: candidates.MinBy(c => c.DurationMinutes)! with { Category = "FASTEST" },
            Shortest: candidates.MinBy(c => c.DistanceKm)! with { Category = "SHORTEST" },
            Cheapest: candidates.MinBy(c => c.EstimatedCostEgp)! with { Category = "CHEAPEST" },
            AllCandidates: candidates
        );
    }
}