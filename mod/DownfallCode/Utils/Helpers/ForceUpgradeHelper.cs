using Downfall.DownfallCode.Compatibility;
using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.Models;

namespace Downfall.DownfallCode.Utils;

public static class ForceUpgradeHelper
{
    internal static readonly ConditionalWeakTable<CardModel, StrongBox<int>> ForceUpgraded = new();

    public static void ForceUpgrade(CardModel card, int times = 1)
    {
        var box = ForceUpgraded.GetOrCreateValue(card);
        for (var i = 0; i < times; i++)
        {
            box.Value = card.CurrentUpgradeLevel + 1;
            card.UpgradeInternalCompat();
            card.FinalizeUpgradeInternal();
            box.Value = card.CurrentUpgradeLevel;
        }
    }
}