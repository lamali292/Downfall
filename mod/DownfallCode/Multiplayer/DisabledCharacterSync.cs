using Downfall.DownfallCode.Config;

namespace Downfall.DownfallCode.Multiplayer;

/// <summary>
/// Which characters a player has disabled decides which models exist, and therefore the multiplayer model-ID hash.
/// The handshake only carries mod names, so the disabled set rides along as one extra non-gameplay "mod" entry; a
/// client that fails to join because of a hash mismatch can then read the host's set and tell the player what differs.
/// </summary>
internal static class DisabledCharacterSync
{
    private const string MarkerPrefix = "DownfallDisabled:";

    internal static readonly string[] Characters =
    [
        "Automaton", "Awakened", "Champ", "Guardian", "Hermit", "Hexaghost", "SlimeBoss", "Snecko"
    ];

    /// <summary>What was disabled when the game started: the config can change afterwards, the loaded models cannot.</summary>
    private static List<string>? _startupDisabled;

    internal static void CaptureStartupState()
    {
        _startupDisabled = Characters.Where(DownfallConfig.IsDisabled).ToList();
    }

    internal static List<string> LocalDisabled()
    {
        return _startupDisabled ?? Characters.Where(DownfallConfig.IsDisabled).ToList();
    }

    internal static bool IsMarker(string mod) => mod.StartsWith(MarkerPrefix, StringComparison.Ordinal);

    internal static string BuildMarker(IEnumerable<string> disabled)
    {
        return MarkerPrefix + string.Join(",", disabled.OrderBy(static c => c, StringComparer.Ordinal));
    }

    /// <returns>false when the peer does not advertise a disabled set (older build), so nothing can be compared.</returns>
    internal static bool TryParse(IEnumerable<string>? mods, out List<string> disabled)
    {
        disabled = [];
        var marker = mods?.FirstOrDefault(IsMarker);
        if (marker == null) return false;

        disabled = marker[MarkerPrefix.Length..]
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Where(static c => Characters.Contains(c))
            .OrderBy(static c => c, StringComparer.Ordinal)
            .ToList();
        return true;
    }
}
