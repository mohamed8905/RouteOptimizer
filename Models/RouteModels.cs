namespace RouteOptimizer.Api.Models;

public record LocationPoint(double Lat, double Lng, string? Label = null);

public record GeoJsonLineString(
    string Type,
    List<List<double>> Coordinates
);

public record RouteOptimizationRequest(
    LocationPoint Origin,
    LocationPoint Destination,
    List<LocationPoint>? IntermediateStops = null,
    bool OptimizeOrder = false
);

public record RouteOptionDto(
    string Category,
    double DistanceKm,
    double DurationMinutes,
    List<LocationPoint> VisitingOrder,
    GeoJsonLineString Geometry
);

public record MultiRouteResponse(
    bool Success,
    RouteOptionDto Fastest,
    RouteOptionDto Shortest,
    List<RouteOptionDto> AllCandidates,
    bool OrderOptimized = false,
    List<int>? StopOrder = null
);