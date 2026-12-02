using RouteOptimizer.Api.Models;
using RouteOptimizer.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddHttpClient<IRouteOptimizationService, OsrmRouteOptimizationService>();

var app = builder.Build();

app.UseCors("AllowAll");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapPost("/api/v1/routes/optimize-multi", async (
    RouteOptimizationRequest request,
    IRouteOptimizationService routeService) =>
{
    if (request.Origin == null || request.Destination == null)
    {
        return Results.BadRequest(new { error = "Origin and Destination coordinates are required." });
    }

    var result = await routeService.CalculateMapRoutesAsync(request);

    if (result == null)
    {
        return Results.Problem("Unable to calculate routes with the provided waypoints.", statusCode: 500);
    }

    return Results.Ok(result);
})
.WithName("OptimizeMultiRoute")
.WithTags("Route Optimization");

app.Run();