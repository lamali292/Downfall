using System.Reflection;
using System.Runtime.Loader;
using BaseLib.Config;
using BaseLib.Patches.Features;
using BaseLib.Patches.Saves;
using BaseLib.Utils;
using Downfall.DownfallCode.Abstract;
using Downfall.DownfallCode.Audio;
using Downfall.DownfallCode.Config;
using Downfall.DownfallCode.CustomEnums;
using Downfall.DownfallCode.Data;
using Downfall.DownfallCode.Localization;
using Downfall.DownfallCode.Nodes;
using Downfall.DownfallCode.Patches;
using Downfall.DownfallCode.Multiplayer;
using Downfall.DownfallCode.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;
using Logger = MegaCrit.Sts2.Core.Logging.Logger;

namespace Downfall.DownfallCode;

[ModInitializer(nameof(Initialize))]
public static class DownfallMainFile
{
    public const string ModId = "Downfall"; //At the moment, this is used only for the Logger and harmony names.

    public static Logger Logger { get; } =
        new(ModId, LogType.Generic);

    public static void Initialize()
    {
        DisabledCharacterSync.CaptureStartupState();
        BundledSubmodLocRegistry.Register(ModId);
        PostInitRegistry.Register(PostModelInit);
        CustomLocTableManager.Register("card_modifiers");
        CustomLocTableManager.Register("artists");
        ExtendedSaveTypes.RegisterListSaveType<SerializableCard>();
        ModConfigRegistry.Register(ModId, new DownfallConfig());

        ScriptRegistration.Register(Assembly.GetExecutingAssembly());
        DownfallPatchManager.HarmonyPatches();
        //Patch(Assembly.GetExecutingAssembly(), ModId);


        NCustomCardHolder.InitPool();
        ModManager.OnMetricsUpload += DownfallMetrics.OnMetricsUpload;
        WorkshopPlaytime.Register();

        CardTitleHooks.Register((card, title) =>
        {
            // Echo is only ever added to the card itself (ToEcho). Keywords would allocate a set and run every global keyword
            // modifier on each Title read, so ask for the local keywords only.
            if (!card.GetKeywordsWithSources(KeywordSources.Local).Contains(DownfallKeyword.Echo)) return title;
            var echoLoc = new LocString("card_keywords", "DOWNFALL-ECHO.card_title");
            echoLoc.Add("card", title);
            return echoLoc.GetFormattedText();
        });

        // mention downfall sts1 credits somewhere
        ModCredits.Register(ModId,
            new ModCredits.Section("TEAM", ModCredits.Layout.Roles),
            new ModCredits.Section("HELP", ModCredits.Layout.Roles),
            new ModCredits.Section("ART"),
            new ModCredits.Section("SOUND"),
            new ModCredits.Section("LOC", Children:
            [
                new ModCredits.Section("LOC_ZHS"),
                new ModCredits.Section("LOC_FRA"),
                new ModCredits.Section("LOC_ITA"),
                new ModCredits.Section("LOC_RUS"),
                new ModCredits.Section("LOC_KOR"),
                //     new ModCredits.Section("LOC_PTB"),
                //     new ModCredits.Section("LOC_DEU"),
                new ModCredits.Section("LOC_JPN")
            ]),
            new ModCredits.Section("STS1")
        );
        //FmodStudioDeferredBankRegistration.RegisterBank("res://Downfall/audio/Master.bank");
        FmodStudio.RegisterBank("res://Downfall/audio/Master.strings.bank");
        FmodStudio.RegisterBank("res://Downfall/audio/Downfall.bank");

        List<string> list =
            ["Automaton", "Awakened", "Champ", "SlimeBoss", "Hermit", "Guardian", "Snecko", "Hexaghost"];

        foreach (var se in list) InitializeSubmod(se);
    }

    private static void InitializeSubmod(string name)
    {
        if (DownfallConfig.IsDisabled(name))
        {
            Logger.Info($"{name} is hidden via config - skipping load.");
            ExcludeFromModelScan(name);
            return;
        }

        if (ReplaceableSubmod.IsSupersededBy($"{name}Beta"))
        {
            ExcludeFromModelScan(name);
            return;
        }

        InitializeSubmod(name, $"{name}.{name}Code.{name}MainFile");
    }

    /// <summary>Character assemblies the game loaded but this mod left out (hidden or superseded); not scanned for tests.</summary>
    internal static readonly HashSet<Assembly> ExcludedSubmodAssemblies = [];

    private static Assembly? FindGameLoadedSubmod(string name)
    {
        var loadContext = AssemblyLoadContext.GetLoadContext(typeof(DownfallMainFile).Assembly);
        return loadContext?.Assemblies.FirstOrDefault(a => a.GetName().Name == name);
    }

    /// <summary>
    ///     A superseded character's dll is still loaded by the game (it is listed in the manifest), and the game builds its
    ///     model database from the mod's assemblies - so take it out of that list, or the never-initialized character would show up anyway.
    /// </summary>
    private static void ExcludeFromModelScan(string name)
    {
        var assembly = FindGameLoadedSubmod(name);
        if (assembly == null) return;
        ExcludedSubmodAssemblies.Add(assembly);
        foreach (var mod in ModManager.Mods.Where(m => m.manifest?.id == ModId))
            mod.assemblies.Remove(assembly);
    }

    private static void InitializeSubmod(string name, string mainTypeName)
    {
        try
        {
            // The game loads the character dll/pck itself, from the manifest's extra_dlls / extra_pcks (Workshop rules
            // forbid loading dlls or packs from mod code).
            var assembly = FindGameLoadedSubmod(name);
            if (assembly == null)
            {
                Logger.Error($"{name}.dll was not loaded by the game (manifest extra_dlls) - internal {name} submod will not be loaded.");
                return;
            }

            DownfallMetrics.AllowAssembly(assembly);

            var mainFile = assembly.GetType(mainTypeName);
            var initialize = mainFile?.GetMethod(
                "Initialize",
                BindingFlags.Public | BindingFlags.Static);

            if (initialize == null)
            {
                Logger.Error(
                    $"Loaded {name}.dll but could not find {mainTypeName}.Initialize() via reflection.");
                return;
            }

            initialize.Invoke(null, null);
        }
        catch (Exception ex)
        {
            Logger.Error($"Failed to initialize the internal {name} submod:\n{ex}");
        }
    }

    private static void PostModelInit()
    {
        CharacterOrderRegistry.Apply();
        CustomTargetType.RegisterMultiTargetType(DownfallTargetType.MeAndEnemies,
            (target, player) =>
                target is { IsAlive: true, IsPet: false, IsEnemy: true } || target == player.Creature);
        LogRegisteredCounts();
        CustomPowerInstanceType.RegisterAll();
    }

    public static string GetDownfallVersion()
    {
        var mod = ModManager.GetLoadedMods().FirstOrDefault(m => m.manifest?.id == "Downfall");

        return mod?.manifest?.version ?? "unknown";
    }


    private static void LogRegisteredCounts()
    {
        var modAssembly = typeof(DownfallMainFile).Assembly;
        var characters = ModelDb.AllCharacters
            .Where(c => c.GetType().Assembly == modAssembly)
            .ToList();
        foreach (var character in characters.OrderBy(c => c.Id.Entry))
        {
            var charName = character.GetType().Name;
            var cards = ModelDb.AllCards.Count(c => c.Pool == character.CardPool);
            var relics = ModelDb.AllRelics.Count(r => r.Pool == character.RelicPool);
            var potions = ModelDb.AllPotions.Count(p => p.Pool == character.PotionPool);
            Logger.Info($"{charName}: {cards} cards, {relics} relics, {potions} potions");
        }

        var powers = ModelDb.AllPowers.Count(p => p.GetType().Assembly == modAssembly);
        Logger.Info($"Powers: {powers}");
    }
}