using FlightStatus.Application;
using FlightStatus.Domain;
using Microsoft.Extensions.Logging.Abstractions;

// ─────────────────────────────────────────────────────────────────────────────
// Normalizer Tests — spec.md section 14 (Normalization Rules)
// ─────────────────────────────────────────────────────────────────────────────

public class FlightStatusNormalizerTests
{
    private readonly FlightStatusNormalizer _sut = new();

    private static ProviderResult ResultWith(string? rawStatus) =>
        new() { ProviderName = "Test", RawStatus = rawStatus, IsUsable = true };

    [Theory]
    [InlineData("ON_SCHEDULE")]
    [InlineData("ON_TIME")]
    [InlineData("ONTIME")]
    [InlineData("WITHIN_WINDOW")]
    [InlineData("SCHEDULED")]
    public void Normalize_OnTimeValues_ReturnsOnTime(string raw)
    {
        var result = _sut.Normalize(raw, ResultWith(raw));
        Assert.Equal(UnifiedFlightStatus.OnTime, result);
    }

    [Theory]
    [InlineData("DELAYED")]
    [InlineData("LATE")]
    [InlineData("BEHIND_SCHEDULE")]
    public void Normalize_DelayedValues_ReturnsDelayed(string raw)
    {
        var result = _sut.Normalize(raw, ResultWith(raw));
        Assert.Equal(UnifiedFlightStatus.Delayed, result);
    }

    [Theory]
    [InlineData("CANCELLED")]
    [InlineData("CANCELED")]
    [InlineData("NOT_OPERATING")]
    public void Normalize_CancelledValues_ReturnsCancelled(string raw)
    {
        var result = _sut.Normalize(raw, ResultWith(raw));
        Assert.Equal(UnifiedFlightStatus.Cancelled, result);
    }

    [Theory]
    [InlineData("DIVERTED")]
    [InlineData("REROUTED")]
    public void Normalize_DivertedValues_ReturnsDiverted(string raw)
    {
        var result = _sut.Normalize(raw, ResultWith(raw));
        Assert.Equal(UnifiedFlightStatus.Diverted, result);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("UNKNOWN_CODE")]
    public void Normalize_UnrecognisedOrEmpty_ReturnsUnknown(string? raw)
    {
        var result = _sut.Normalize(raw, ResultWith(raw));
        Assert.Equal(UnifiedFlightStatus.Unknown, result);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Provider Selection Tests — spec.md section 8 (Business Rules)
// ─────────────────────────────────────────────────────────────────────────────

public class FlightStatusServiceTests
{
    private static FlightStatusService BuildService(IEnumerable<IFlightStatusProvider> providers)
        => new(providers, new FlightStatusNormalizer(), NullLogger<FlightStatusService>.Instance);

    private static FlightStatusRequest Request(string flightNumber = "SR123")
        => new(flightNumber, new DateOnly(2026, 7, 28));

    [Fact]
    public async Task BothProviders_Usable_LaterTimestampWins()
    {
        var earlier = new StubProvider("AeroTrack", new ProviderResult
        {
            ProviderName = "AeroTrack", RawStatus = "DELAYED", IsUsable = true,
            LastUpdatedUtc = new DateTime(2026, 7, 28, 12, 20, 0, DateTimeKind.Utc)
        });
        var later = new StubProvider("QuickFlight", new ProviderResult
        {
            ProviderName = "QuickFlight", RawStatus = "ON_SCHEDULE", IsUsable = true,
            LastUpdatedUtc = new DateTime(2026, 7, 28, 12, 45, 0, DateTimeKind.Utc)
        });

        var service = BuildService([earlier, later]);
        var result = await service.GetFlightStatusAsync(Request());

        Assert.Equal("QuickFlight", result.SourceProvider);
        Assert.Equal(UnifiedFlightStatus.OnTime, result.UnifiedStatus);
    }

    [Fact]
    public async Task OneProvider_Unusable_UsesOtherProvider()
    {
        var unusable = new StubProvider("AeroTrack", new ProviderResult
        {
            ProviderName = "AeroTrack", IsUsable = false
        });
        var usable = new StubProvider("QuickFlight", new ProviderResult
        {
            ProviderName = "QuickFlight", RawStatus = "DELAYED", IsUsable = true,
            LastUpdatedUtc = new DateTime(2026, 7, 28, 12, 0, 0, DateTimeKind.Utc)
        });

        var service = BuildService([unusable, usable]);
        var result = await service.GetFlightStatusAsync(Request());

        Assert.Equal("QuickFlight", result.SourceProvider);
        Assert.Equal(UnifiedFlightStatus.Delayed, result.UnifiedStatus);
    }

    [Fact]
    public async Task BothProviders_Unusable_ReturnsUnknown()
    {
        var providers = new[]
        {
            new StubProvider("AeroTrack", new ProviderResult { ProviderName = "AeroTrack", IsUsable = false }),
            new StubProvider("QuickFlight", new ProviderResult { ProviderName = "QuickFlight", IsUsable = false })
        };

        var service = BuildService(providers);
        var result = await service.GetFlightStatusAsync(Request("SR999"));

        Assert.Equal(UnifiedFlightStatus.Unknown, result.UnifiedStatus);
        Assert.NotNull(result.Message);
    }

    [Fact]
    public async Task ProviderThrowsException_FallsBackToOtherProvider()
    {
        var throwing = new ThrowingProvider("AeroTrack");
        var usable = new StubProvider("QuickFlight", new ProviderResult
        {
            ProviderName = "QuickFlight", RawStatus = "ON_SCHEDULE", IsUsable = true,
            LastUpdatedUtc = new DateTime(2026, 7, 28, 12, 0, 0, DateTimeKind.Utc)
        });

        var service = BuildService([throwing, usable]);
        var result = await service.GetFlightStatusAsync(Request());

        Assert.Equal("QuickFlight", result.SourceProvider);
        Assert.Equal(UnifiedFlightStatus.OnTime, result.UnifiedStatus);
    }

    [Fact]
    public async Task AeroTrackSelected_SurfacesGateTerminalDelayReason()
    {
        var aerotrack = new StubProvider("AeroTrack", new ProviderResult
        {
            ProviderName = "AeroTrack", RawStatus = "DELAYED", IsUsable = true,
            Terminal = "T2", Gate = "A12", DelayReason = "ATC restrictions",
            LastUpdatedUtc = new DateTime(2026, 7, 28, 12, 45, 0, DateTimeKind.Utc)
        });
        var quickflight = new StubProvider("QuickFlight", new ProviderResult
        {
            ProviderName = "QuickFlight", RawStatus = "ON_SCHEDULE", IsUsable = true,
            LastUpdatedUtc = new DateTime(2026, 7, 28, 12, 20, 0, DateTimeKind.Utc)
        });

        var service = BuildService([aerotrack, quickflight]);
        var result = await service.GetFlightStatusAsync(Request());

        Assert.Equal("AeroTrack", result.SourceProvider);
        Assert.Equal("T2", result.Terminal);
        Assert.Equal("A12", result.Gate);
        Assert.Equal("ATC restrictions", result.DelayReason);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// API Validation Tests — spec.md section 13 (Validation Rules)
// ─────────────────────────────────────────────────────────────────────────────

public class FlightStatusApiValidationTests : IClassFixture<Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program>>
{
    private readonly System.Net.Http.HttpClient _client;

    public FlightStatusApiValidationTests(Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task MissingFlightNumber_ReturnsBadRequest()
    {
        var response = await _client.GetAsync("/flights/status?date=2026-07-28");
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task MissingDate_ReturnsBadRequest()
    {
        var response = await _client.GetAsync("/flights/status?flightNumber=SR123");
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task InvalidDateFormat_ReturnsBadRequest()
    {
        var response = await _client.GetAsync("/flights/status?flightNumber=SR123&date=28-07-2026");
        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ValidRequest_ReturnsOkWithUnifiedStatus()
    {
        var response = await _client.GetAsync("/flights/status?flightNumber=SR123&date=2026-07-28");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Helpers
// ─────────────────────────────────────────────────────────────────────────────

file sealed class StubProvider : IFlightStatusProvider
{
    private readonly ProviderResult _result;
    public StubProvider(string providerName, ProviderResult result)
    {
        ProviderName = providerName;
        _result = result;
    }
    public string ProviderName { get; }
    public Task<ProviderResult> GetStatusAsync(string flightNumber, DateOnly date, CancellationToken ct = default)
        => Task.FromResult(_result);
}

file sealed class ThrowingProvider : IFlightStatusProvider
{
    public ThrowingProvider(string providerName) => ProviderName = providerName;
    public string ProviderName { get; }
    public Task<ProviderResult> GetStatusAsync(string flightNumber, DateOnly date, CancellationToken ct = default)
        => throw new InvalidOperationException("Simulated provider failure.");
}
