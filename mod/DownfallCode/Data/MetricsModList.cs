using MegaCrit.Sts2.Core.Modding;

namespace Downfall.DownfallCode.Data;

/// <summary>
///     The mods loaded alongside Downfall, sent as the metrics envelope's <c>mods</c> field (a JSON array of
///     <c>"id@version"</c> strings), next to <c>mod_version</c>.
/// </summary>
internal static class MetricsModList
{
    /// <summary>Loaded mods as sorted, distinct <c>id@version</c> entries.</summary>
    internal static IReadOnlyList<string> LoadedMods()
    {
        return ModManager.GetLoadedMods()
            .Select(m => m.manifest)
            .Where(m => !string.IsNullOrWhiteSpace(m?.id))
            .Select(m => string.IsNullOrWhiteSpace(m!.version) ? m.id! : $"{m.id}@{m.version}")
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();
    }
}
