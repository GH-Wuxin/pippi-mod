using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Relics;
using VoidCard = MegaCrit.Sts2.Core.Models.Cards.Void;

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
            if (suite == "light-145-gifts")
            {
                await RelicCmd.Obtain<FourKey>(player);
                await RelicCmd.Obtain<LongNote>(player);
                await RelicCmd.Obtain<Kiai>(player);
                await RunManager.Instance.EnterRoomDebug(RoomType.Elite, MapPointType.Elite,
                    ModelDb.Encounter<MegaCrit.Sts2.Core.Models.Encounters.KnightsElite>().ToMutable(), false);
                await WaitFor(() => Owner.CombatState != null && State.Phase == PlayerTurnPhase.Play, "elite combat");
                var hp = Owner.MaxHp;
                await player.GetRelic<FourKey>()!.AfterCombatVictory((CombatRoom)run.CurrentRoom!);
                Check("4k Elite victory", Owner.MaxHp, hp + 6);
                var note = player.GetRelic<LongNote>()!;
                int gold = player.Gold;
                Yes("Nonzero test floor", run.TotalFloor > 0);
                await note.AfterRoomEntered(new MerchantRoom());
                Check("First shop grants 12 per floor", player.Gold - gold, 12 * run.TotalFloor);
                await note.AfterRoomEntered(new MerchantRoom());
                Check("No second payout", player.Gold - gold, 12 * run.TotalFloor);

                await EmptyHand();
                var card = await Add<DefendPippi>();
                var type = typeof(Kiai).Assembly.GetType("Pippi.PippiCode.Character.ChartRules")!;
                var rules = AccessTools.Method(type, "For").Invoke(null, [player]);
                var change = AccessTools.Method(type, "TriggerSongChange");
                var rng = run.Rng.CombatCardGeneration;
                rng.LoadFromSerializable(new Rng(146).ToSerializable());
                int hits = 0, mismatches = 0;
                for (int i = 0; i < 48; i++)
                {
                    var play = new CardPlay { Card = card, Player = player, Target = null, ResultPile = PileType.Discard,
                        PlayCount = 1, PlayIndex = 0, IsAutoPlay = false, Resources = default! };
                    if (State.DrawPile.Cards.Count < 2) await Add<DefendPippi>(PileType.Draw);
                    int expected = new Rng(rng.ToSerializable()).NextInt(10) == 0 ? 1 : 0;
                    int energy = State.Energy, hand = State.Hand.Cards.Count;
                    await (Task)change.Invoke(rules, [_context, play])!;
                    await (Task)change.Invoke(rules, [_context, play])!;
                    if (State.Energy - energy != expected || State.Hand.Cards.Count - hand != expected) mismatches++;
                    if (i >= 3) hits += expected;
                    if (State.Hand.Cards.Count > 1) await CardPileCmd.Add(State.Hand.Cards.Last(), PileType.Discard);
                }
                Yes("Kiai can proc beyond the third change", hits > 0);
                Check("One 1-in-10 roll per change grants both rewards together", mismatches, 0);
                return;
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
                Yes("Co-op excludes Developer", gift.Banned is >= 1 and <= 3);
                gift.Banned = 0;
                Yes("Ban preview", gift.DynamicDescription.GetFormattedText() ==
                    new LocString("relics", "PIPPI-BANCHO_BAN.lightGift").GetFormattedText());
                var blocks = AccessTools.Method(typeof(BanchoBan), "Blocks");
                for (int i = 1; i <= 3; i++)
                {
                    gift.Banned = i;
                    string text = gift.DynamicDescription.GetFormattedText();
                    Yes("Only the disabled ability is named " + i, text ==
                        new LocString("relics", "PIPPI-BANCHO_BAN.ban" + i).GetFormattedText() &&
                        (text.Contains("无效") || text.Contains("immune")) && !text.Contains("阶段") && !text.Contains("phase"));
                    Yes("Only the holder is protected " + i, (bool)blocks.Invoke(null, [player, i])! &&
                        !(bool)blocks.Invoke(null, [peer, i])! && !(bool)blocks.Invoke(null, [player, i % 4 + 1])!);
                }
                gift.Banned = 4;
                int replacement = Enumerable.Range(1, 3).Single(i => (bool)blocks.Invoke(null, [player, i])!);
                Yes("Old co-op Developer roll matches its new tooltip", !(bool)blocks.Invoke(null, [player, 4])! &&
                    gift.DynamicDescription.GetFormattedText() == new LocString("relics", "PIPPI-BANCHO_BAN.ban" + replacement).GetFormattedText());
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
                string Effect(CardModel c) => new LocString("relics", "PIPPI-CATCHER_PLATTER." + icon.Invoke(null, [c])).GetFormattedText();
                Yes("Fruit printed once on marked cards and previews", fruits.All(c =>
                    c.GetDescriptionForPile(c.Pile!.Type).Split(Effect(c)).Length == 2 &&
                    c.GetDescriptionForUpgradePreview().Split(Effect(c)).Length == 2));
                Yes("Permanent cards are unmarked", deck.Cards.All(c => icon.Invoke(null, [c]) == null));
                var galaxy = all.Single(c => c is GalaxyCollapse);
                Check("Rare chart replays", galaxy.BaseReplayCount, 1);
                Yes("Opening shuffle is not a reshuffle", !galaxy.IsUpgraded);
                var f = fruits.First(c => c is DefendPippi or StrikePippi);
                if (f.Pile!.Type != PileType.Hand) await CardPileCmd.Add(f, PileType.Hand);
                var line = Effect(f);
                await WaitFor(() => NCard.FindOnTable(f, PileType.Hand)?.Body?
                    .GetNodeOrNull<Godot.TextureRect>("PippiFruit")?.Visible == true, "fruit on hand card");
                var face = NCard.FindOnTable(f, PileType.Hand)!;
                var badge = face.Body.GetNode<Godot.TextureRect>("PippiFruit");
                var bounds = badge.GetRect();
                float overlap = bounds.End.Y + NCard.defaultSize.Y / 2;
                Yes("Fruit centered above title, touching the rim", Math.Abs(bounds.GetCenter().X) < .1f &&
                    overlap is > 0 and <= 12 && bounds.GetCenter().Y < -NCard.defaultSize.Y / 2);
                Yes("Fruit does not intercept card input", badge.MouseFilter == Godot.Control.MouseFilterEnum.Ignore);
                var label = (Godot.Node)AccessTools.Field(typeof(NCard), "_descriptionLabel").GetValue(face)!;
                Yes("Effect visible on the in-game card", label.Get("text").AsString().Contains(line.Split("[gold]")[1].Split("[/gold]")[0]));
                var ui = NCombatRoom.Instance!.Ui;
                int bursts = 0;
                void Added(Godot.Node n) { if (n.Name.ToString().StartsWith("PippiFruitCatch")) bursts++; }
                ui.ChildEnteredTree += Added;
                try { await Play(f, 1); }
                finally { ui.ChildEnteredTree -= Added; }
                Check("Two plays with Replay 1", Plays(f), 2);
                Check("One catch animation even on replay", bursts, 1);
                Yes("Fruit consumed", icon.Invoke(null, [f]) == null);
                Yes("Consumed fruit no longer printed", !f.GetDescriptionForPile(PileType.Discard).Contains(line));
                await EmptyHand();
                var shower = player.GetRelic<BananaShower>()!;
                Check("Void and Banana hover previews", shower.HoverTipsExcludingRelic.OfType<CardHoverTip>().Count(), 2);
                await CardPileCmd.Shuffle(_context, player);
                Check("Three bananas added", State.DrawPile.Cards.OfType<Banana>().Count(), 3);
                Check("Three Voids added", State.DrawPile.Cards.OfType<VoidCard>().Count(), 3);
                var banana = State.DrawPile.Cards.OfType<Banana>().First();
                await CardPileCmd.Add(banana, PileType.Discard);
                var first = await Add<DefendPippi>(PileType.Discard);
                var second = await Add<StrikePippi>(PileType.Discard);
                await CardPileCmd.Add(second, PileType.Draw, CardPilePosition.Top);
                await CardPileCmd.Add(first, PileType.Draw, CardPilePosition.Top);
                await CardPileCmd.Add(banana, PileType.Draw, CardPilePosition.Top);
                int energy = State.Energy;
                int handBefore = State.Hand.Cards.Count;
                await CardPileCmd.Draw(_context, 1, player, false);
                Check("Banana pays 2", State.Energy, energy + 2);
                Check("Banana draws exactly two cards", State.Hand.Cards.Count, handBefore + 2);
                Yes("Banana draws the next two cards", first.Pile?.Type == PileType.Hand && second.Pile?.Type == PileType.Hand);
                Yes("Banana deleted", banana.Pile == null);
                var empty = State.DrawPile.Cards.OfType<VoidCard>().First();
                await CardPileCmd.Add(empty, PileType.Discard);
                await CardPileCmd.Add(empty, PileType.Draw, CardPilePosition.Top);
                await CardPileCmd.Draw(_context, 1, player, false);
                Check("Void costs one Energy on draw", State.Energy, energy + 1);
                await Add<DefendPippi>(PileType.Discard);
                await CardPileCmd.Shuffle(_context, player);
                Check("Three more bananas", State.DrawPile.Cards.OfType<Banana>().Count(), 5);
                Check("Three more Voids", State.DrawPile.Cards.OfType<VoidCard>().Count(), 5);
                Yes("Fruit animation cleaned up", ui.GetNodeOrNull<Godot.Node2D>("PippiFruitCatch") == null);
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
