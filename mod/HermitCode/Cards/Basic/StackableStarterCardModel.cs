using BaseLib.Utils;
using Downfall.DownfallCode.Interfaces;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace Hermit.HermitCode.Cards.Basic;

/// <summary>
/// A Strike/Defend that cards like High Caliber and Take Cover can upgrade several times. A normal copy stays capped at
/// +1; only once <see cref="StackedUpgrades"/> is set does the max level follow the current level. The flag is a saved
/// property, so clones, multiplayer syncs and saves keep it, and the game's own upgrade code works unchanged.
/// </summary>
public abstract class StackableStarterCardModel(int cost, CardType type, TargetType targetType)
    : HermitCardModel(cost, type, CardRarity.Basic, targetType), IStackingUpgradeCard
{
    [SavedProperty]
    public bool StackedUpgrades
    {
        get;
        set
        {
            AssertMutable();
            field = value;
        }
    }

    public override int MaxUpgradeLevel => StackedUpgrades ? 1 + CurrentUpgradeLevel : 1;

    /// <summary>Upgrades this card <paramref name="times"/> times, past the usual +1.</summary>
    public void StackUpgrades(int times)
    {
        StackedUpgrades = true;
        for (var i = 0; i < times; i++)
        {
            UpgradeInternal();
            FinalizeUpgradeInternal();
        }
    }
}
