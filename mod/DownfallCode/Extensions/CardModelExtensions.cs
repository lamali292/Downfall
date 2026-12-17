using Downfall.DownfallCode.Enchantments;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models;

namespace Downfall.DownfallCode.Extensions;

public static class CardModelExtensions
{
    extension(CardModel card)
    {
        public bool IsEcho => card.Enchantment is Echo;

        public CardModel CreateEcho()
        {
            return card.CreateClone().ToEcho();
        }

        public CardModel ToEcho()
        {
            if (card.IsEcho)
                throw new InvalidOperationException($"Card {card.Id} is already an Echo.");
            // Same rules as any enchantment: skipped when the card already has one (or can't be enchanted).
            if (!ModelDb.Enchantment<Echo>().CanEnchant(card)) return card;

            CardCmd.Enchant<Echo>(card, 1);
            return card;
        }
    }
}
