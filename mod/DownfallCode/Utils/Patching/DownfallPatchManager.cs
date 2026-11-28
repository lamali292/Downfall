using Downfall.DownfallCode.Abstract;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using Downfall.DownfallCode.Compatibility;
using Downfall.DownfallCode.Patches;
using Downfall.DownfallCode.Patches.KaleidoscopePatch;

namespace Downfall.DownfallCode.Utils;

public class DownfallPatchManager
{
    public static void HarmonyPatches()
    {
        var patcher = ModPatcher.Create(DownfallMainFile.ModId, DownfallMainFile.Logger)
            .Add(typeof(ModelDbInitPatch))
            .Add(typeof(AfterDeathSourceCompatPatch))
            .Add(typeof(DynamicVarConvertibleValuePatch))
            .Add(typeof(CombatUiActivatePatch))
            .Add(typeof(CustomAfflictionModel.AfflictionModelOverlayPathPatch))
            .Add(typeof(CardDescriptionPatch))
            .Add(typeof(GetCardTextPatch))
            .Add(typeof(SetCardContextPatch))
            .Add(typeof(PatchCardTitle))
            .Add(typeof(ReplayCountPatch))
            .Add(typeof(VigorRetainPatch))
            .Add(typeof(KeywordColorPatch))
            .Add(typeof(AddArtistHoverTipPatch))
            .Add(typeof(RichTextEffectRegistryPatch))
            .Add(typeof(MaxUpgradeLevelPatch))
            .Add(typeof(AddExtraHpBarPatch))
            .Add(typeof(CustomIntentLabelPatch))
            .Add(typeof(CardOverlayPatch))
            .Add(typeof(CardColorPatch))
            .Add(typeof(ColorfulPhilosophersPatch))
            .Add(typeof(FindOnTablePatch))
            .Add(typeof(FromChooseACardScreenPatch))
            .Add(typeof(GetModdedLocTablesPatch))
            .Add(typeof(ModifyCardDescriptionPatch))
            .Add(typeof(PowerShouldRemoveDueToZeroPatch))
            .Add(typeof(DeferredInitializationFmodFlushPatch))
            .Add(typeof(NCardUpdateTypePlaquePatch))
            .Add(typeof(PluralRulesPatch))
            .Add(typeof(TranscendenceTransformationPatch))
            .Add(typeof(CardModifierGlowGoldPatch))
            .Add(typeof(ForceVisitIndexConsolePatch))
            .Add(typeof(TopBarInitializePatch))
            .Add(typeof(CombatPilesContainerPatch))
            .Add(typeof(OnClearBlockPatch))
            .Add(typeof(NewRunPatch))
            .Add(typeof(DeathInterceptPatch))
            .Add(typeof(CustomPowerIconPatch))
            .Add(typeof(RelicPullFromFrontPlayerFilterPatch))
            .Add(typeof(RelicPullFromBackPlayerFilterPatch))
            .Add(typeof(CardOverlayPatches))
            .Add(typeof(CreatureNavigationLinkPatch))
            .Add(typeof(FindExistingInstanceForStackingPatch))
            .Add(typeof(IgnoreDexterityPatch))
            .Add(typeof(InvokeSilentDisplayAmountChangedPatch))
            //.Add(typeof(EnchantmentModelCanEnchantCardVeto))
            .Add(typeof(CardCmdTransformTransformHook))
            .Add(typeof(AfterPowerAmountChangedLateHook))
            .Add(typeof(DeferredInitializationFmodFlushPatch))
            .Add(typeof(MainMenuButtonsPatch))
            .Add(typeof(MainMenuButtonsVisibilityPatch))
            .Add(typeof(CustomSubmenuPatch))
            .Add(typeof(UnsettlingLampRegisterAllCardDebuffs))
            .Add(typeof(PersonalHivePowerExemptPatch))
            .Add(typeof(ScrollBoxesCustomBundlePatch))
            .Add(typeof(RelicCollectionFilterPatch))
            .Add(typeof(PotionLabFilterPatch))
            .Add(typeof(SingleplayerCardsFilterPatch));

        // Newer game builds (DowngradeInternal(int downgradeAmount)) already remove just one level themselves.
        if (AccessTools.Method(typeof(CardModel), nameof(CardModel.DowngradeInternal))?.GetParameters().Length == 0)
            patcher.Add(typeof(StackingUpgradeDowngradePatch));

        patcher.Add(typeof(KaleidoscopePoolFilter))
            .Add(typeof(RunConfigSyncHook))
            .Add(typeof(PrismaticGemPoolFilter));

        patcher.Add(typeof(ReturnToHandAfterTurnEndPatch))
            .Add(typeof(NCardUpdatePortraitPatch));

        patcher.Add(typeof(AdvertiseDisabledCharactersPatch))
            .Add(typeof(CaptureFailedJoinLobbyPatch))
            .Add(typeof(CharacterMismatchPopupPatch))
            .Add(typeof(CharacterMismatchPopupButtonsPatch));

        patcher.Add(typeof(IsEditorPatches));

        patcher.Add(typeof(VoidFormBonePatch))
            .Add(typeof(SerpentFormBonePatch))
            .Add(typeof(ReaperFormBonePatch))
            .Add(typeof(EchoFormBonePatch));

        patcher.PatchAll();
    }
}