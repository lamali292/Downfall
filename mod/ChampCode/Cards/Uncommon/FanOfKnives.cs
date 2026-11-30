using BaseLib.Utils;
using Champ.ChampCode.Core;
using Champ.ChampCode.Extensions;
using Downfall.DownfallCode.Artists;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace Champ.ChampCode.Cards.Uncommon;

[Pool(typeof(ChampCardPool))]
public class FanOfKnives : ChampCardModel
{
    public FanOfKnives() : base(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
    {
        WithDamage(4, 2);
        WithHitCount(2);
        WithBerserkerCombo();
    }

    protected override Artist Artist => Artist.Get<Opal>();
    
    protected override async Task OnPlayInternal(PlayerChoiceContext ctx, CardPlay cardPlay)
    {
        // One multi-hit attack (not a second CardAttack) so Vigor and Thumbscrew treat the extra hit as part of it.
        // Each combo trigger adds its hits, so a future effect that applies the combo twice just stacks. No combo = 1 hit.
        var count = 0;
        await ChampCmd.BerserkerCombo(cardPlay, () =>
        {
            count += DynamicVars.HitCountCompat.IntValue;
            return Task.CompletedTask;
        });
        if (count == 0) count = 1;
        await CommonActions.CardAttack(this, cardPlay, count).Execute(ctx);
    }
}
