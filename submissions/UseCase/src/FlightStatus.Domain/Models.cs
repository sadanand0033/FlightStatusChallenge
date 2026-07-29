namespace FlightStatus.Domain;

// ─────────────────────────────────────────────────
//  Enums
// ─────────────────────────────────────────────────

public enum UnifiedFlightStatus
{
    OnTime,
    Delayed,
    Cancelled,
    Diverted,
    Unknown
}

// ─────────────────────────────────────────────────
//  Request
// ─────────────────────────────────────────────────

public sealed record FlightStatusRequest(string FlightNumber, DateOnly Date);

// ─────────────────────────────────────────────────
//  Provider result (returned by IFlightStatusProvider)
// ─────────────────────────────────────────────────

public sealed class ProviderResult
{
    public string ProviderName { get; init; } = string.Empty;
    public string? RawStatus { get; init; }
    public DateTime? ScheduledDepartureUtc { get; init; }
    public DateTime? ActualDepartureUtc { get; init; }
    public DateTime? ScheduledArrivalUtc { get; init; }
    public DateTime? ActualArrivalUtc { get; init; }
    public string? Terminal { get; init; }
    public string? Gate { get; init; }
    public string? DelayReason { get; init; }
    public DateTime? LastUpdatedUtc { get; init; }
    public bool IsUsable { get; init; }
}

// ─────────────────────────────────────────────────
//  Unified result (API response shape)
// ─────────────────────────────────────────────────

public sealed class FlightStatusResult
{
    public string FlightNumber { get; init; } = string.Empty;
    public DateOnly Date { get; init; }
    public UnifiedFlightStatus UnifiedStatus { get; init; }
    public string? Message { get; init; }
    public DateTime? ScheduledDepartureUtc { get; init; }
    public DateTime? ActualDepartureUtc { get; init; }
    public DateTime? ScheduledArrivalUtc { get; init; }
    public DateTime? ActualArrivalUtc { get; init; }
    public string? Terminal { get; init; }
    public string? Gate { get; init; }
    public string? DelayReason { get; init; }
    public string? SourceProvider { get; init; }
    public DateTime? SourceTimestampUtc { get; init; }
}

// ─────────────────────────────────────────────────
//  Validation error
// ─────────────────────────────────────────────────

public sealed record ValidationError(string Field, string Message);
