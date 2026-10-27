namespace VoyageMind.Api.Models;

public record LocationPoint(double Lat, double Lng, string? Label = null);

public record GeoJsonLineString(
    string Type,
    List<List<double>> Coordinates
);

public record RouteOptimizationRequest(
    LocationPoint Origin,
    LocationPoint Destination,
    List<LocationPoint>? IntermediateStops = null,
    double CostPerKm = 3.5,
    double BaseFare = 10.0,
    bool OptimizeOrder = false
);

public record RouteOptionDto(
    string Category,
    double DistanceKm,
    double DurationMinutes,
    double EstimatedCostEgp,
    List<LocationPoint> VisitingOrder,
    GeoJsonLineString Geometry
);

public record MultiRouteResponse(
    bool Success,
    RouteOptionDto Fastest,
    RouteOptionDto Shortest,
    RouteOptionDto Cheapest,
    List<RouteOptionDto> AllCandidates,
    bool OrderOptimized = false,
    List<int>? StopOrder = null
);