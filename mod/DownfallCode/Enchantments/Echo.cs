using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Cards;

namespace Downfall.DownfallCode.Enchantments;

/// <summary>
/// Marks a card as an Echo: a generated copy that is Ethereal and Exhausts. Applied through <c>CardModel.ToEcho()</c>.
/// </summary>
public class Echo : CustomEnchantmentModel
{
    protected override string CustomIconPath => $"res://{DownfallMainFile.ModId}/images/enchantments/echo.png";

    protected override void OnEnchant()
    {
        Card.AddKeyword(CardKeyword.Ethereal);
        Card.AddKeyword(CardKeyword.Exhaust);
    }
}
