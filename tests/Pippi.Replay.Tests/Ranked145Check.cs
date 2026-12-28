using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Relics;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        internal async Task Check145(string suite)
        {
            void Yes(string label, bool value) => Check(label, value ? 1 : 0, 1);
            var run = player.RunState;
            var deck = player.Deck;
            async Task Start()
            {
                await RunManager.Instance.EnterRoomDebug(RoomType.Boss, MapPointType.Boss,
                    ModelDb.Encounter<PpyEncounter>().ToMutable(), false);
                await WaitFor(() => player.Creature.CombatState?.Encounter is PpyEncounter &&
                    State.Phase == PlayerTurnPhase.Play, "145 combat started");
            }
            if (suite == "light-145-deck")
            {
                int hp = Owner.CurrentHp, count = deck.Cards.Count;
                Yes("Missing Keys can be offered", ModelDb.Relic<MissingKeys>().IsAllowedAtNeow(player));
                var old = deck.Cards.ToArray();
                await RelicCmd.Obtain<MissingKeys>(player);
                Check("Price 34", Owner.CurrentHp, hp - 34);
                Check("Four replacements", old.Except(deck.Cards).Count(), 4);
                Check("No cards lost", deck.Cards.Count, count);
                Yes("All four non-power charts", deck.Cards.Except(old).All(c => c is BeatmapCard &&
                    c.Type != CardType.Power && c.Rarity is CardRarity.Common or CardRarity.Uncommon));
                await RelicCmd.Obtain<Chord>(player);
                Check("Price 16", Owner.CurrentHp, hp - 50);
                Check("Starter pair upgraded", deck.Cards.Count(c => c.IsUpgraded && c is Combo or HandSpeed), 2);
                Yes("Magnetic Switch has three targets", ModelDb.Relic<MagneticSwitch>().IsAllowedAtNeow(player));
                old = deck.Cards.ToArray();
                await RelicCmd.Obtain<MagneticSwitch>(player);
                Check("All three cards kept", deck.Cards.Count, count + 3);
                Yes("Upgraded Common zeroes", deck.Cards.Except(old).All(c => c.IsUpgraded &&
                    c.Rarity == CardRarity.Common && c.EnergyCost.GetWithModifiers(CostModifiers.None) == 0));
                choices.Preferred = deck.Cards.OfType<StrikePippi>().First();
                await RelicCmd.Obtain<Pitting>(player);
                Check("No Strikes left", deck.Cards.OfType<StrikePippi>().Count(), 0);
                Check("Defends intact", deck.Cards.OfType<DefendPippi>().Count(), 2);
                return;
            }
            if (suite == "light-145-reward")
            {
                await RelicCmd.Obtain<FirstPick>(player);
                await RelicCmd.Obtain<Rice>(player);
                int rare = 0, common = 0;
                for (int i = 0; i < 40; i++)
                {
                    var opts = CardCreationOptions.ForRoom(player, RoomType.Monster).WithFlags(CardCreationFlags.IsCardReward);
                    var cards = CardFactory.CreateForReward(player, 3, opts).ToList();
                    Check("Reward size " + i, cards.Count, i < 3 ? 3 : 2);
                    common += cards.Count(c => c.Card.Rarity == CardRarity.Common);
                    rare += cards.Count(c => c.Card.Rarity == CardRarity.Rare);
                    if (i < 3) Yes("Multi-hit added", cards[^1].Card.Type == CardType.Attack);
                    foreach (var card in cards) run.RemoveCard(card.Card);
                }
                Check("First Pick has no Commons", common, 0);
                Yes("Rares and Uncommons both present", rare is > 0 and < 80);
                Check("Rice expires", player.GetRelic<Rice>()!.RiceRewards, 3);
                int before = deck.Cards.Count;
                await RelicCmd.Obtain<BigNote>(player);
                Check("Three foreign attacks offered", choices.LastPool, 3);
                Check("One reward taken", deck.Cards.Count, before + 1);
                var selected = deck.Cards.Last();
                Yes("Rare Replay 1 Attack", selected.Rarity == CardRarity.Rare && selected.Type == CardType.Attack &&
                    selected.BaseReplayCount >= 1);
                Check("Replay saved", CardModel.FromSerializable(selected.ToSerializable()).BaseReplayCount, selected.BaseReplayCount);
                return;
            }
            if (suite == "light-145-kick")
            {
                await RelicCmd.Obtain<BanchoKick>(player);
                await Start();
                await EmptyHand();
                async Task<CardModel> Top<T>() where T : CardModel
                {
                    var added = await Add<T>(PileType.Discard);
                    await CardPileCmd.Add(added, PileType.Draw, CardPilePosition.Top);
                    return added;
                }
                await Top<DefendPippi>();
                var kept = await Top<MegaCrit.Sts2.Core.Models.Cards.AscendersBane>();
                var kicked = await Top<MegaCrit.Sts2.Core.Models.Cards.Dazed>();
                await CardPileCmd.Draw(_context, 1, player, false);
                Check("Kick draws exactly two cards", State.Hand.Cards.Count, 2);
                Yes("Kick deletes the first Status only", kicked.Pile == null && kept.Pile?.Type == PileType.Hand);
                Yes("Second bad card remains", kept.Pile?.Type == PileType.Hand);
                return;
            }
            if (suite == "light-145-ban")
            {
                var peer = run.Players.Single(p => p != player);
                await RelicCmd.Obtain<BanchoBan>(player);
                var gift = player.GetRelic<BanchoBan>()!;
                Yes("Eligible ban selected", gift.Banned is >= 1 and <= 4);
                var blocks = AccessTools.Method(typeof(BanchoBan), "Blocks");
                for (int i = 1; i <= 4; i++)
                {
                    gift.Banned = i;
                    Yes("Only the holder is protected " + i, (bool)blocks.Invoke(null, [player, i])! &&
                        !(bool)blocks.Invoke(null, [peer, i])! && !(bool)blocks.Invoke(null, [player, i % 4 + 1])!);
                }
                gift.Banned = 1;
                await Start();
                var target = await Add<DefendPippi>();
                var reserve = Combat.CreateCard<DefendPippi>(peer);
                await CardPileCmd.AddGeneratedCardToCombat(reserve, PileType.Hand, peer);
                await Play<DefendPippi>();
                var used = Combat.CreateCard<DefendPippi>(peer);
                await CardPileCmd.AddGeneratedCardToCombat(used, PileType.Hand, peer);
                await CardCmd.AutoPlay(_context, used, null);
                Check("Reading ignored for owner", target.EnergyCost.GetWithModifiers(CostModifiers.All), 1);
                Check("Reading still charges peer", reserve.EnergyCost.GetWithModifiers(CostModifiers.All), 2);
                return;
            }
            if (suite == "light-145-map")
            {
                await RelicCmd.Obtain<Harvest>(player);
                var harvest = player.GetRelic<Harvest>()!;
                Check("Twelve unique rooms", harvest.PippiBerryRooms.Distinct().Count(), 12);
                Yes("Room coordinates exist", harvest.PippiBerryRooms.All(k =>
                    run.Map!.GetAllMapPoints().Any(p => p.coord.row * 100 + p.coord.col == k)));
                var old = harvest.PippiBerryRooms.ToArray();
                harvest.ModifyGeneratedMapLate(run, run.Map!, run.CurrentActIndex);
                Yes("Room assignments stay stable", old.SequenceEqual(harvest.PippiBerryRooms));
                await RelicCmd.Obtain<FreshBox>(player);
                Check("Attack Skill Power choice", choices.LastPool, 3);
                Check("Retention type saved", player.GetRelic<FreshBox>()!.PippiKeptKind, 1);
                return;
            }
            if (suite == "light-145-fruit")
            {
                int priorCurses = deck.Cards.OfType<MegaCrit.Sts2.Core.Models.Cards.AscendersBane>().Count();
                await RelicCmd.Obtain<CatcherPlatter>(player);
                await RelicCmd.Obtain<BananaShower>(player);
                await RelicCmd.Obtain<Hyperdash>(player);
                await RelicCmd.Obtain<UraChart>(player);
                await CardPileCmd.Add(run.CreateCard<GalaxyCollapse>(player), PileType.Deck);
                await RelicCmd.Obtain<Rehearsal>(player);
                Check("Platter adds one curse", deck.Cards.OfType<MegaCrit.Sts2.Core.Models.Cards.AscendersBane>().Count(), priorCurses + 1);
                await Start();
                var icon = AccessTools.Method(typeof(CatcherPlatter), "FruitIcon");
                var all = State.Hand.Cards.Concat(State.DrawPile.Cards).ToArray();
                var fruits = all.Where(c => icon.Invoke(null, [c]) != null).ToArray();
                Check("Six marked cards", fruits.Length, 6);
                var galaxy = all.Single(c => c is GalaxyCollapse);
                Check("Rare chart replays", galaxy.BaseReplayCount, 1);
                Yes("Opening shuffle is not a reshuffle", !galaxy.IsUpgraded);
                var f = fruits.First(c => !c.Keywords.Contains(CardKeyword.Exhaust));
                await Play(f);
                Yes("Fruit consumed", icon.Invoke(null, [f]) == null);
                await EmptyHand();
                await player.GetRelic<BananaShower>()!.AfterShuffle(_context, player);
                Check("Three bananas added", State.DrawPile.Cards.OfType<Banana>().Count(), 3);
                var banana = State.DrawPile.Cards.OfType<Banana>().First();
                await CardPileCmd.Add(banana, PileType.Discard);
                await CardPileCmd.Add(banana, PileType.Draw, CardPilePosition.Top);
                int energy = State.Energy;
                await CardPileCmd.Draw(_context, 1, player, false);
                Check("Banana pays 2", State.Energy, energy + 2);
                Yes("Banana deleted", banana.Pile == null);
                var attack = await Add<DefendPippi>();
                attack.AddKeyword(CardKeyword.Exhaust);
                await Play(attack);
                Yes("Hyperdash recovers first Exhaust", attack.Pile?.Type == PileType.Hand);
                Check("Recovered card free this turn", attack.EnergyCost.GetWithModifiers(CostModifiers.Local), 0);
                await Play(attack);
                Yes("Second play exhausts normally", attack.Pile?.Type == PileType.Exhaust);
                return;
            }
            if (suite == "light-145-chart")
            {
                var strike = deck.Cards.First(c => c is StrikePippi);
                choices.Preferred = strike;
                await RelicCmd.Obtain<ScoreSwap>(player);
                Yes("Score Swap upgrades its target", strike.IsUpgraded);
                var marked = AccessTools.Method(ModType("Ancients.TwinDeckMarks"), "IsChart");
                Yes("Score Swap saves its tag", (bool)marked.Invoke(null, [CardModel.FromSerializable(strike.ToSerializable())])!);
                await RelicCmd.Obtain<DrumRoll>(player);
                await RelicCmd.Obtain<Rehearsal>(player);
                await CardPileCmd.Add(run.CreateCard<GalaxyCollapse>(player), PileType.Deck);
                await Start();
                var all = State.DrawPile.Cards.Concat(State.Hand.Cards).ToArray();
                var tagged = all.Single(c => c.DeckVersion == strike);
                Yes("Tag present in combat", (bool)marked.Invoke(null, [tagged])!);
                int before = ComboAmount;
                await Play<RepeatSlider>();
                Check("Opening two hits grant 30 Combo", ComboAmount - before, 30);
                await Play<RepeatSlider>();
                Check("Follow-up three hits add 45 Combo", ComboAmount - before, 75);
                var gal = all.OfType<GalaxyCollapse>().First();
                var rehearsal = player.GetRelic<Rehearsal>()!;
                await rehearsal.AfterShuffle(_context, player);
                Yes("First shuffle upgrades Beatmaps", gal.IsUpgraded);
                var next = await Add<GalaxyCollapse>(PileType.Draw);
                await rehearsal.AfterShuffle(_context, player);
                Yes("Second shuffle does not upgrade new cards", !next.IsUpgraded);
                return;
            }
            if (suite is "light-145-chat" or "light-145-english-chat")
            {
                var progress = SaveManager.Instance.Progress;
                var prefix = AccessTools.Method(ModType("Ancients.AncientChats"), "Prefix");
                foreach (var model in new AncientEventModel[] { ModelDb.AncientEvent<ManiMari>(),
                    ModelDb.AncientEvent<Mocha>(), ModelDb.AncientEvent<Yuzu>(), ModelDb.AncientEvent<BanchoBot>() })
                {
                    var ancient = (AncientEventModel)model.ToMutable();
                    AccessTools.Property(typeof(EventModel), "Owner").SetValue(ancient, player);
                    var stats = progress.GetOrCreateAncientStats(ancient.Id);
                    if (stats.GetVisitsAs(player.Character.Id) == 0) stats.IncrementLoss(player.Character.Id);
                    string[] Dialogue()
                    {
                        object[] args = [ancient, Array.Empty<AncientDialogueLine>()];
                        prefix.Invoke(null, args);
                        var lines = (IReadOnlyList<AncientDialogueLine>)args[1];
                        Yes("Continue button on every non-final line", lines.Count > 0 &&
                            lines.Take(lines.Count - 1).All(l => !string.IsNullOrWhiteSpace(l.NextButtonText?.GetFormattedText()))
                            && lines.Last().NextButtonText == null);
                        return lines.Select(l => l.LineText!.GetFormattedText()).ToArray();
                    }
                    if (ancient is BanchoBot)
                    {
                        stats.IncrementWin(player.Character.Id);
                        var result = AccessTools.Method(ModType("Ancients.AncientChats"), "Terminal").Invoke(null, [ancient]);
                        Yes("Bancho terminal command and reply", result!.ToString()!.Contains("!mp"));
                        continue;
                    }
                    var second = Dialogue();
                    Check("Second visit " + ancient.Id, second.Length, 3);
                    stats.IncrementWin(player.Character.Id);
                    var third = Dialogue();
                    ReportLine("Dialogue " + ancient.Id + " " + string.Join(" / ", third));
                    Yes("Dialogue is localized and stable on reload", third.Length >= 2 &&
                        !third.Any(l => string.IsNullOrWhiteSpace(l) || l.Contains("PIPPI.") || l.Contains("华彩"))
                        && third.SequenceEqual(Dialogue()));
                }
                return;
            }
            if (suite == "light-145-basket")
            {
                await RelicCmd.Obtain<Stacking>(player);
                var reward = new CardReward(CardCreationOptions.ForRoom(player, RoomType.Monster), 3, player);
                reward.Populate();
                var offer = reward.Cards.ToArray();
                int count = deck.Cards.Count;
                var hook = ModType("Progression.Events.FavoriteHistory+OnSelect");
                object[] args = [reward, null!];
                AccessTools.Method(hook, "Prefix").Invoke(null, args);
                await CardPileCmd.Add(offer[0], PileType.Deck);
                object[] after = [reward, args[1], Task.FromResult(true)];
                AccessTools.Method(hook, "Postfix").Invoke(null, after);
                await (Task<bool>)after[2];
                Check("Stacking gives exactly one extra", deck.Cards.Count, count + 2);
                Yes("Upgraded duplicate", deck.Cards.Any(c => c != offer[0] && c.Id == offer[0].Id && c.IsUpgraded));
                await RelicCmd.Obtain<FruitBasket>(player);
                await Start();
                var gift = State.Hand.Cards.SingleOrDefault(c => offer.Skip(1).Any(o => o.Id == c.Id));
                Yes("One previously missed card", gift != null);
                if (gift != null && !gift.EnergyCost.CostsX)
                    Check("Basket card is free", gift.EnergyCost.GetWithModifiers(CostModifiers.Local), 0);
                return;
            }
            if (suite == "light-145-tablet")
            {
                await RelicCmd.Obtain<DrawingTablet>(player);
                await Start();
                var start = (ComboAmount, Bpm);
                await Play<DefendPippi>();
                Check("Tablet Combo", ComboAmount - start.ComboAmount, 5);
                Check("Defend gives 5 natural BPM plus 5 from Tablet", Bpm - start.Bpm, 10);
                int before = Bpm;
                await Play<StrikePippi>();
                Check("Tablet adds 5 BPM on a Strike", Bpm - before, 5);
                return;
            }
            throw new InvalidOperationException(suite);
        }
    }
}
