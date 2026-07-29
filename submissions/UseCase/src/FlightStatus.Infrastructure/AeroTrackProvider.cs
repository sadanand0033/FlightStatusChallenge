using Microsoft.Extensions.Logging;

namespace FlightStatus.Infrastructure;

/// <summary>
/// Reads from data/aerotrack.json. Returns richer records including
/// terminal, gate, and delayReason where applicable.
/// </summary>
public sealed class AeroTrackProvider : FileBasedProvider
{
    public AeroTrackProvider(ILogger<AeroTrackProvider> logger)
        : base(ResolveDataPath("aerotrack.json"), logger) { }

    public override string ProviderName => "AeroTrack";

    private static string ResolveDataPath(string fileName)
    {
        // Resolve relative to the executing assembly location so it works
        // both during dotnet run and dotnet test.
        var baseDir = AppContext.BaseDirectory;
        return Path.Combine(baseDir, "data", fileName);
    }
}
