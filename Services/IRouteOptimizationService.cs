using RouteOptimizer.Api.Models;

namespace RouteOptimizer.Api.Services;

public interface IRouteOptimizationService
{
    Task<MultiRouteResponse?> CalculateMapRoutesAsync(RouteOptimizationRequest request);
}