using System.Text.Json.Nodes;
using MegaCrit.Sts2.Core.Modding;

namespace Downfall.DownfallCode.Data;

/// <summary>One loaded mod, as far as the manifest says: nothing but these five fields leaves the game.</summary>
public sealed record ModEntry(string Id, string? Name, string? Author, string? Version, bool AffectsGameplay);

/// <summary>
///     The mods loaded alongside Downfall, sent as the metrics envelope's <c>mods</c> field: a JSON array of
///     <c>{"id","name","author","version","affects_gameplay"}</c> objects, next to <c>mod_version</c>.
/// </summary>
public static class MetricsModList
{
    private const int MaxText = 100; // a manifest string longer than this is not a name

    /// <summary>Loaded mods, one entry per distinct id, sorted by id.</summary>
    public static IReadOnlyList<ModEntry> LoadedMods()
    {
        return ModManager.GetLoadedMods()
            .Select(m => m.manifest)
            .Where(m => !string.IsNullOrWhiteSpace(m?.id))
            .Select(m => new ModEntry(Clip(m!.id)!, Clip(m.name), Clip(m.author), Clip(m.version), m.affectsGameplay))
            .DistinctBy(m => m.Id, StringComparer.Ordinal)
            .OrderBy(m => m.Id, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>The wire form. Built node by node (no reflection serializer), absent text fields are left out.</summary>
    public static string ToJson(IEnumerable<ModEntry> mods)
    {
        var array = new JsonArray();
        foreach (var mod in mods)
        {
            var entry = new JsonObject { ["id"] = mod.Id };
            if (mod.Name != null) entry["name"] = mod.Name;
            if (mod.Author != null) entry["author"] = mod.Author;
            if (mod.Version != null) entry["version"] = mod.Version;
            entry["affects_gameplay"] = mod.AffectsGameplay;
            array.Add(entry);
        }

        return array.ToJsonString();
    }

    private static string? Clip(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = text.Trim();
        return text.Length <= MaxText ? text : text[..MaxText];
    }
}
