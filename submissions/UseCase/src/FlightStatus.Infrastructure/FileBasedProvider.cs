using System.Text.Json;
using FlightStatus.Domain;
using Microsoft.Extensions.Logging;

namespace FlightStatus.Infrastructure;

// ─────────────────────────────────────────────────────────────────────────────
// Internal fixture record — matches the JSON file shape exactly.
// Fields map to ProviderResult after deserialization.
// ─────────────────────────────────────────────────────────────────────────────
internal sealed class ProviderFixtureRecord
{
    public string FlightNumber { get; init; } = string.Empty;
    public string Date { get; init; } = string.Empty;          // yyyy-MM-dd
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

// ─────────────────────────────────────────────────────────────────────────────
// Base class — reads a JSON fixture file and performs deterministic lookup
// by FlightNumber + Date.  Per LLD section 14.4.
// ─────────────────────────────────────────────────────────────────────────────
public abstract class FileBasedProvider : IFlightStatusProvider
{
    private static readonly JsonSerializerOptions JsonOpts =
        new() { PropertyNameCaseInsensitive = true };

    private readonly string _dataFilePath;
    private readonly ILogger _logger;

    protected FileBasedProvider(string dataFilePath, ILogger logger)
    {
        _dataFilePath = dataFilePath;
        _logger = logger;
    }

    public abstract string ProviderName { get; }

    public async Task<ProviderResult> GetStatusAsync(
        string flightNumber,
        DateOnly date,
        CancellationToken ct = default)
    {
        try
        {
            if (!File.Exists(_dataFilePath))
            {
                _logger.LogWarning(
                    "Provider {Provider}: fixture file {File} not found.",
                    ProviderName, _dataFilePath);
                return Unusable();
            }

            var json = await File.ReadAllTextAsync(_dataFilePath, ct);
            var records = JsonSerializer.Deserialize<ProviderFixtureRecord[]>(json, JsonOpts);

            if (records is null || records.Length == 0)
            {
                _logger.LogWarning("Provider {Provider}: fixture file is empty.", ProviderName);
                return Unusable();
            }

            var dateStr = date.ToString("yyyy-MM-dd");
            var match = records.FirstOrDefault(r =>
                string.Equals(r.FlightNumber, flightNumber, StringComparison.OrdinalIgnoreCase)
                && string.Equals(r.Date, dateStr, StringComparison.Ordinal));

            if (match is null)
            {
                _logger.LogWarning(
                    "Provider {Provider}: no record found for {FlightNumber} on {Date}.",
                    ProviderName, flightNumber, dateStr);
                return Unusable();
            }

            return new ProviderResult
            {
                ProviderName = ProviderName,
                RawStatus = match.RawStatus,
                ScheduledDepartureUtc = match.ScheduledDepartureUtc,
                ActualDepartureUtc = match.ActualDepartureUtc,
                ScheduledArrivalUtc = match.ScheduledArrivalUtc,
                ActualArrivalUtc = match.ActualArrivalUtc,
                Terminal = match.Terminal,
                Gate = match.Gate,
                DelayReason = match.DelayReason,
                LastUpdatedUtc = match.LastUpdatedUtc,
                IsUsable = match.IsUsable
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Provider {Provider}: unexpected error reading fixture file {File}.",
                ProviderName, _dataFilePath);
            return Unusable();
        }
    }

    private ProviderResult Unusable() =>
        new() { ProviderName = ProviderName, IsUsable = false };
}
