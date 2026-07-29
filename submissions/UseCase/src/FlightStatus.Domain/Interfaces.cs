namespace FlightStatus.Domain;

/// <summary>
/// Abstraction for a flight-data provider. Concrete implementations must not call real APIs.
/// Registered in DI so the endpoint never references concrete types directly.
/// </summary>
public interface IFlightStatusProvider
{
    string ProviderName { get; }
    Task<ProviderResult> GetStatusAsync(string flightNumber, DateOnly date, CancellationToken ct = default);
}

/// <summary>
/// Translates a provider-specific rawStatus value into the unified enum.
/// Must be deterministic and side-effect free.
/// </summary>
public interface INormalizer
{
    UnifiedFlightStatus Normalize(string? rawStatus, ProviderResult providerResult);
}
