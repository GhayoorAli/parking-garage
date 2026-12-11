using System.Diagnostics;
using ParkingGarage.Api.Domain;
using ParkingGarage.Api.Services;

namespace ParkingGarage.Api.Endpoints;

public static class GarageEndpoints
{
    public static IEndpointRouteBuilder MapGarageEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/entries", EnterAsync)
            .WithSummary("A car enters the garage.")
            .Produces<EntryResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        app.MapPost("/exits", ExitAsync)
            .WithSummary("A car leaves the garage and gets its fee.")
            .Produces<ExitResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapGet("/status", GetStatusAsync)
            .WithSummary("Capacity, free spaces and the cars currently inside.")
            .Produces<StatusResponse>();

        return app;
    }

    private static async Task<IResult> EnterAsync(EntryRequest request, GarageService garage)
    {
        if (!LicensePlate.TryNormalize(request.LicensePlate, out var plate))
            return InvalidPlate();

        var outcome = await garage.EnterAsync(plate);

        return outcome.Result switch
        {
            // No Location header: a single stay has no URL of its own.
            EntryResult.Entered => Results.Created(
                (string?)null,
                new EntryResponse(outcome.Session!.Plate, outcome.Session.EnteredAt)),
            EntryResult.GarageFull => Problem(
                StatusCodes.Status409Conflict, "Garage full", "The garage is full."),
            EntryResult.AlreadyInside => Problem(
                StatusCodes.Status409Conflict, "Already inside", $"The car with plate '{plate}' is already inside."),
            _ => throw new UnreachableException(),
        };
    }

    private static async Task<IResult> ExitAsync(ExitRequest request, GarageService garage)
    {
        if (!LicensePlate.TryNormalize(request.LicensePlate, out var plate))
            return InvalidPlate();

        var outcome = await garage.ExitAsync(plate);

        if (outcome.Result == ExitResult.NotInside)
            return Problem(
                StatusCodes.Status404NotFound, "Car not found", $"The car with plate '{plate}' is not inside.");

        var session = outcome.Session!;
        var exitedAt = session.ExitedAt!.Value;

        return Results.Ok(new ExitResponse(
            session.Plate,
            session.EnteredAt,
            exitedAt,
            exitedAt - session.EnteredAt,
            session.Fee!.Value));
    }

    private static async Task<IResult> GetStatusAsync(GarageService garage)
    {
        var status = await garage.GetStatusAsync();

        var carsInside = status.CarsInside
            .Select(s => new CarInsideResponse(s.Plate, s.EnteredAt))
            .ToList();

        return Results.Ok(new StatusResponse(status.Capacity, status.FreeSpaces, carsInside));
    }

    private static IResult InvalidPlate() =>
        Problem(
            StatusCodes.Status400BadRequest, "Invalid license plate", "The license plate is missing or not valid.");

    // The title names the rule that failed (two rules share 409); the detail is the full sentence.
    private static IResult Problem(int statusCode, string title, string detail) =>
        Results.Problem(title: title, detail: detail, statusCode: statusCode);
}
