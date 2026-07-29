using Microsoft.Extensions.Logging;

namespace FlightStatus.Infrastructure;

/// <summary>
/// Reads from data/quickflight.json. Returns lightweight records:
/// rawStatus + scheduled times only (no terminal/gate/delayReason).
/// </summary>
public sealed class QuickFlightProvider : FileBasedProvider
{
    public QuickFlightProvider(ILogger<QuickFlightProvider> logger)
        : base(ResolveDataPath("quickflight.json"), logger) { }

    public override string ProviderName => "QuickFlight";

    private static string ResolveDataPath(string fileName)
    {
        var baseDir = AppContext.BaseDirectory;
        return Path.Combine(baseDir, "data", fileName);
    }
}
