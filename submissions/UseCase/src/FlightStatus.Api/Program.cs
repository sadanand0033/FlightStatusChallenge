using FlightStatus.Application;
using FlightStatus.Domain;
using FlightStatus.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// ─────────────────────────────────────────────────
// Services
// ─────────────────────────────────────────────────
builder.Services.AddScoped<INormalizer, FlightStatusNormalizer>();
builder.Services.AddScoped<FlightStatusService>();

// Register both providers via the shared abstraction
builder.Services.AddScoped<IFlightStatusProvider, AeroTrackProvider>();
builder.Services.AddScoped<IFlightStatusProvider, QuickFlightProvider>();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// CORS — allow the Angular dev server (localhost:4200)
builder.Services.AddCors(opt =>
    opt.AddPolicy("AllowUI", p =>
        p.WithOrigins("http://localhost:4200")
         .AllowAnyMethod()
         .AllowAnyHeader()));

var app = builder.Build();

app.UseCors("AllowUI");

// ─────────────────────────────────────────────────
// Endpoints
// ─────────────────────────────────────────────────

app.MapGet("/flights/status", async (
    [FromQuery] string? flightNumber,
    [FromQuery] string? date,
    FlightStatusService service,
    ILogger<Program> logger,
    CancellationToken ct) =>
{
    // Validate flightNumber
    if (string.IsNullOrWhiteSpace(flightNumber))
    {
        logger.LogWarning("Validation failed: flightNumber is missing.");
        return Results.BadRequest(new { error = "flightNumber is required." });
    }

    // Validate date present
    if (string.IsNullOrWhiteSpace(date))
    {
        logger.LogWarning("Validation failed: date is missing.");
        return Results.BadRequest(new { error = "date is required." });
    }

    // Validate date format
    if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", out var parsedDate))
    {
        logger.LogWarning("Validation failed: date '{Date}' is not in yyyy-MM-dd format.", date);
        return Results.BadRequest(new { error = "date must be in yyyy-MM-dd format." });
    }

    var request = new FlightStatusRequest(flightNumber.Trim().ToUpperInvariant(), parsedDate);
    var result = await service.GetFlightStatusAsync(request, ct);
    return Results.Ok(result);
});

app.Run();

// Required for WebApplicationFactory in integration tests
public partial class Program { }
