using FlightStatus.Domain;

namespace FlightStatus.Application;

/// <summary>
/// Maps provider-specific rawStatus strings to UnifiedFlightStatus.
/// Rules are derived directly from spec.md section 14 (Normalization Rules).
/// </summary>
public sealed class FlightStatusNormalizer : INormalizer
{
    private static readonly HashSet<string> OnTimeValues = new(StringComparer.OrdinalIgnoreCase)
    {
        "ON_TIME", "ON_SCHEDULE", "ONTIME", "WITHIN_WINDOW", "SCHEDULED"
    };

    private static readonly HashSet<string> DelayedValues = new(StringComparer.OrdinalIgnoreCase)
    {
        "DELAYED", "LATE", "BEHIND_SCHEDULE", "DELAY"
    };

    private static readonly HashSet<string> CancelledValues = new(StringComparer.OrdinalIgnoreCase)
    {
        "CANCELLED", "CANCELED", "NOT_OPERATING", "CANCEL"
    };

    private static readonly HashSet<string> DivertedValues = new(StringComparer.OrdinalIgnoreCase)
    {
        "DIVERTED", "REROUTED", "DIVERT"
    };

    public UnifiedFlightStatus Normalize(string? rawStatus, ProviderResult providerResult)
    {
        if (string.IsNullOrWhiteSpace(rawStatus))
            return UnifiedFlightStatus.Unknown;

        if (OnTimeValues.Contains(rawStatus))  return UnifiedFlightStatus.OnTime;
        if (DelayedValues.Contains(rawStatus)) return UnifiedFlightStatus.Delayed;
        if (CancelledValues.Contains(rawStatus)) return UnifiedFlightStatus.Cancelled;
        if (DivertedValues.Contains(rawStatus))  return UnifiedFlightStatus.Diverted;

        return UnifiedFlightStatus.Unknown;
    }
}
