using VoyageMind.Api.Models;

namespace VoyageMind.Api.Services;

public interface IRouteOptimizationService
{
    Task<MultiRouteResponse?> CalculateMapRoutesAsync(RouteOptimizationRequest request);
}