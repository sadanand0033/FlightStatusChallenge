using FlightStatus.Domain;
using Microsoft.Extensions.Logging;

namespace FlightStatus.Application;

/// <summary>
/// Orchestrates provider calls, applies selection logic and fallback rules.
/// Business rules from spec.md section 8 (Business Rules).
/// </summary>
public sealed class FlightStatusService
{
    private readonly IReadOnlyList<IFlightStatusProvider> _providers;
    private readonly INormalizer _normalizer;
    private readonly ILogger<FlightStatusService> _logger;

    public FlightStatusService(
        IEnumerable<IFlightStatusProvider> providers,
        INormalizer normalizer,
        ILogger<FlightStatusService> logger)
    {
        _providers = providers.ToList();
        _normalizer = normalizer;
        _logger = logger;
    }

    public async Task<FlightStatusResult> GetFlightStatusAsync(
        FlightStatusRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var usable = new List<ProviderResult>();

        foreach (var provider in _providers)
        {
            try
            {
                var result = await provider.GetStatusAsync(request.FlightNumber, request.Date, ct);

                if (result.IsUsable)
                {
                    _logger.LogInformation(
                        "Provider {Provider} returned usable data for {FlightNumber} on {Date}",
                        provider.ProviderName, request.FlightNumber, request.Date);
                    usable.Add(result);
                }
                else
                {
                    _logger.LogWarning(
                        "Provider {Provider} returned unusable data for {FlightNumber} on {Date}",
                        provider.ProviderName, request.FlightNumber, request.Date);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Provider {Provider} threw an exception for {FlightNumber} on {Date}",
                    provider.ProviderName, request.FlightNumber, request.Date);
            }
        }

        // spec rule: neither provider usable → Unknown
        if (usable.Count == 0)
        {
            _logger.LogWarning(
                "No usable provider data for {FlightNumber} on {Date}. Returning Unknown.",
                request.FlightNumber, request.Date);

            return new FlightStatusResult
            {
                FlightNumber = request.FlightNumber,
                Date = request.Date,
                UnifiedStatus = UnifiedFlightStatus.Unknown,
                Message = "No usable provider data available."
            };
        }

        // spec rule: prefer later lastUpdatedUtc when both usable
        var selected = usable
            .OrderByDescending(r => r.LastUpdatedUtc ?? DateTime.MinValue)
            .First();

        var status = _normalizer.Normalize(selected.RawStatus, selected);

        _logger.LogInformation(
            "Selected provider {Provider} with status {Status} for {FlightNumber} on {Date}",
            selected.ProviderName, status, request.FlightNumber, request.Date);

        return new FlightStatusResult
        {
            FlightNumber = request.FlightNumber,
            Date = request.Date,
            UnifiedStatus = status,
            Message = $"{selected.ProviderName} data selected.",
            ScheduledDepartureUtc = selected.ScheduledDepartureUtc,
            ActualDepartureUtc = selected.ActualDepartureUtc,
            ScheduledArrivalUtc = selected.ScheduledArrivalUtc,
            ActualArrivalUtc = selected.ActualArrivalUtc,
            Terminal = selected.Terminal,
            Gate = selected.Gate,
            DelayReason = selected.DelayReason,
            SourceProvider = selected.ProviderName,
            SourceTimestampUtc = selected.LastUpdatedUtc
        };
    }
}
