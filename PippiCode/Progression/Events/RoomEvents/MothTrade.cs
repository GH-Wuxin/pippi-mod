using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using Pippi.PippiCode.Cards;

namespace Pippi.PippiCode.Progression.Events;

public sealed partial class MapForMap
{
    private sealed record Offer(CardModel Song, EnchantmentModel Enchantment);
    private readonly List<Offer> _moths = [];
    protected override bool HasRankedIntro => true;

    private static (EnchantmentModel Effect, int Amount)[] Effects(Player player)
    {
        (EnchantmentModel Effect, int Amount)[] choices = [
            (ModelDb.Enchantment<Sharp>(), 3), (ModelDb.Enchantment<Nimble>(), 3),
            (ModelDb.Enchantment<Swift>(), 1), (ModelDb.Enchantment<Vigorous>(), 6),
            (ModelDb.Enchantment<Adroit>(), 3), (ModelDb.Enchantment<Steady>(), 1)
        ];
        return choices.Where(pair => player.Deck.Cards.Any(c => Valid(pair.Effect, c))).ToArray();
    }

    private static bool Valid(EnchantmentModel effect, CardModel card) =>
        card.Enchantment == null && !card.Keywords.Contains(CardKeyword.Unplayable) && effect.CanEnchant(card);

    private IReadOnlyList<EventOption> TradeOptions()
    {
        if (_moths.Count == 0)
        {
            var songs = Wip.Songs(Player, CardRarity.Common);
            var effects = Effects(Player).ToList();
            if (songs.Count < 2 || effects.Count == 0) return [Leave()];
            for (int i = 0; i < 2; i++)
            {
                int index = Rng.NextInt(songs.Count);
                var song = Player.RunState.CreateCard(songs[index], Player);
                songs.RemoveAt(index);
                var pair = effects[Rng.NextInt(effects.Count)];
                var enchant = pair.Effect.ToMutable();
                enchant.Amount = pair.Amount;
                enchant.RecalculateValues();
                if (effects.Count > 1) effects.Remove(pair);
                _moths.Add(new Offer(song, enchant));
            }
        }
        var options = _moths.Select((o,i) => Choice(i == 0 ? "LEFT" : "RIGHT", () => Trade(o),
            Text("TRADE", ("Card", o.Song.Title), ("Effect", o.Enchantment.Title.GetFormattedText())),
            [new CardHoverTip(o.Song), o.Enchantment.HoverTip])).ToList();
        options.Add(Leave());
        return options;
    }

    private async Task Trade(Offer offer)
    {
        var target = (await CardSelectCmd.FromDeckGeneric(Player, Select(Text("ENCHANT"), 0, 1),
            c => Valid(offer.Enchantment, c))).FirstOrDefault();
        if (target == null) { Show("INTRO", TradeOptions()); return; }
        CardCmd.Enchant(offer.Enchantment, target, offer.Enchantment.Amount);
        await DeckPreview.Add([offer.Song]);
        Finish("TRADE");
    }

    protected override void OnEventFinished() => RemoveUnused(_moths.Select(m => m.Song));
}
