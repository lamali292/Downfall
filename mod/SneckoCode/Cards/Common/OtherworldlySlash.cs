using BaseLib.Utils;
using Downfall.DownfallCode.Commands;
using Downfall.DownfallCode.CustomEnums;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using Snecko.SneckoCode.Core;
using Snecko.SneckoCode.Interfaces;

namespace Snecko.SneckoCode.Cards.Common;

[Pool(typeof(SneckoCardPool))]
public class OtherworldlySlash : SneckoCardModel, IHasGift
{
    public OtherworldlySlash() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
        WithGift(new Gift
        {
            Rarity = CardRarity.Common
        });
        WithTip(DownfallTip.Offclass);
        WithDamage(7, 2);
        WithCalculatedHitCountVar("Hits", 1, Calc);
    }

    private static decimal Calc(CardModel card, Creature? _)
    {
        return card is { CombatState: not null } and OtherworldlySlash { PlayedOffClassThisTurn: true } ? 1 : 0;
    }

    protected override bool ShouldGlowGoldInternal => PlayedOffClassThisTurn;

    private bool PlayedOffClassThisTurn => CombatManager.Instance.History.CardPlaysFinished.Any(e =>
        e.Actor == Owner.Creature && e.HappenedThisTurn(CombatState) && DownfallCmd.IsOffclass(e.CardPlay.Card));

    public Gift? Gift { get; set; }

    protected override async Task OnPlayInternal(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        var hits = (int)DynamicVars["Hits"].Calculate(cardPlay.Target);
        await CommonActions.CardAttack(this, cardPlay, hits).Execute(ctx);
    }
}