using BaseLib.Utils;
using Champ.ChampCode.Core;
using Champ.ChampCode.CustomEnums;
using Downfall.DownfallCode.Artists;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Champ.ChampCode.Cards.Common;

[Pool(typeof(ChampCardPool))]
public class RisingStrike : ChampCardModel
{
    public RisingStrike() : base(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
    {
        WithDamage(7, 3);
        WithTags(CardTag.Strike);
        WithTip(ChampTip.Finisher);
        WithHitCount(2);
    }

    protected override Artist Artist => Artist.Get<Opal>();

    private bool WasLastCardPlayedFinisher => CombatManager.Instance.History.CardPlaysStarted
        .LastOrDefault(e =>
            e.CardPlay.Card.Owner == Owner &&
            e.CardPlay.Card != this)?
        .CardPlay.Card.Tags.Contains(ChampTag.Finisher) ?? false;

    protected override bool ShouldGlowGoldInternal => WasLastCardPlayedFinisher;

    protected override async Task OnPlayInternal(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        var hits = WasLastCardPlayedFinisher ? DynamicVars.HitCountCompat.IntValue : 1;
        await CommonActions.CardAttack(this, cardPlay, hits).Execute(ctx);
    }
}