using BaseLib.Cards.Variables;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Downfall.DownfallCode.DynamicVars;

/// <summary>
///     A calculated hit-count variable whose preview also runs <c>Hook.ModifyAttackHitCount</c>, so relics that change
///     the number of hits (Thumbscrew, ...) show up in the card text. Create it with <c>DownfallCardModel.WithCalculatedHitCountVar</c>.
/// </summary>
public class DownfallCalculatedHitCountVar(string name) : CustomCalculatedVar(name)
{
    public override void UpdateCardPreview(CardModel card, CardPreviewMode previewMode, Creature? target,
        bool runGlobalHooks)
    {
        base.UpdateCardPreview(card, previewMode, target, runGlobalHooks);
        PreviewValue = HitCountPreview.Modify(card, (int)PreviewValue, runGlobalHooks);
    }
}

public static class HitCountPreview
{
    /// <summary>The hit count after hooks such as Thumbscrew's, as the attack itself will apply them.</summary>
    public static decimal Modify(CardModel card, int hits, bool runGlobalHooks)
    {
        if (!runGlobalHooks || card.CombatState == null) return hits;
        return Hook.ModifyAttackHitCount(card.CombatState, DamageCmd.Attack(0m).FromCard(card, null), hits);
    }
}
