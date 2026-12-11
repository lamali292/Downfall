using BaseLib.Utils;
using Downfall.DownfallCode.Artists;
using Guardian.GuardianCode.Core;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Guardian.GuardianCode.Cards.Uncommon;

[Pool(typeof(GuardianCardPool))]
public class GuardianWhirl : GuardianCardModel
{
    public GuardianWhirl() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
    {
        WithDamage(4, 2);
        WithVar("Threshold", 16);
        WithTip(StaticHoverTip.Block);
        WithCalculatedHitCountVar("Hits", 2, 2, Calc);
    }

    private static decimal Calc(CardModel card, Creature? _)
    {
        return card is GuardianWhirl { HasEnoughBlock: true } ? 1 : 0;
    }

    private bool HasEnoughBlock => Owner.Creature.Block >= DynamicVars["Threshold"].IntValue;

    protected override Artist Artist => Artist.Get<CartesianCanvas>();

    protected override bool ShouldGlowGoldInternal => HasEnoughBlock;

    protected override async Task OnPlayInternal(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        var hits = (int)DynamicVars["Hits"].Calculate(cardPlay.Target);
        await CommonActions.CardAttack(this, cardPlay, hits).Execute(ctx);
    }
}