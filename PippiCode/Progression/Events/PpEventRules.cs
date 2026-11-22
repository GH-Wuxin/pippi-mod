using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Models.Relics;
using WispEvent = MegaCrit.Sts2.Core.Models.Events.LostWisp;
using static Pippi.PippiCode.Progression.PpWaiver;

namespace Pippi.PippiCode.Progression;

internal sealed partial class PpEventPage
{
    private static bool IsIncluded(EventModel e) => e is BrainLeech or CrystalSphere or DollRoom or MuseumOfTorture
        or RanwidTheElder or RelicTrader or RoomFullOfCheese or SlipperyBridge or StoneOfAllTime or TeaMaster
        or TheLegendsWereTrue or ThisOrThat or WarHistorianRepy or WelcomeToWongos or SunkenStatue or AromaOfChaos
        or DenseVegetation or JungleMazeAdventure or LuminousChoir or MorphicGrove or TabletOfTruth or UnrestSite
        or Wellspring or WhisperingHollow or AbyssalBaths or DrowningBeacon or EndlessConveyor or PunchOff
        or SunkenTreasury or TrashHeap or WaterfallOfObviousSecrets or WuppyInTrouble or Amalgamator
        or ColossalFlower or FieldOfManSizedHoles or InfestedAutomaton or WispEvent or SpiritGrafter
        or TheLanternKey or ZenWeaver or GraveOfTheForgotten or HungryForMushrooms or Reflections
        or RoundTeaParty or ShrineOfTheWarlord or ThermaeNonupeipe or Trial or Vakuu;

    private static Task Nothing() => Task.CompletedTask;
    private string StringValue(string variable) => ((StringVar)room.DynamicVars[variable]).StringValue;
    private void Build(string pageKey)
    {
        bool initial = pageKey.EndsWith(".pages.INITIAL.description", StringComparison.Ordinal);
        switch (room)
        {
            case BrainLeech: Native("BARGAIN", "RIP", 100, Damage); break;
            case CrystalSphere: Native("SETTLE", "PAYMENT_PLAN", 400, Curse); break;
            case DollRoom:
                Native("PAIR", "TAKE_SOME_TIME", 100, Damage);
                Native("TRIO", "EXAMINE", 300, Damage);
                break;
            case MuseumOfTorture when Has("TAKE"):
                var display = Property<RelicModel>(room, "OfferedRelic");
                Reward("BUY", 400, async () => { await RelicCmd.Obtain(display.ToMutable(), Owner); }, ("Relic", display.Title.GetFormattedText()));
                Reward("EXIT", 240, Nothing);
                break;
            case RanwidTheElder: Native("FEED", "GOLD", 240, Gold); break;
            case RelicTrader:
                foreach (var position in new[] { "Top", "Middle", "Bottom" })
                    if (Has(position.ToUpperInvariant()))
                        Native("BUY", position.ToUpperInvariant(), 350, Relic,
                            ("Relic", StringValue(position + "RelicNew")), ("Old", StringValue(position + "RelicOwned")));
                break;
            case RoomFullOfCheese cheese when Has("SEARCH"): PpCheeseEvent.AddOption(this, cheese); break;
            case SlipperyBridge when HasPrefix("HOLD_ON"):
                var hold = originals.First(o => o.TextKey.Contains(".options.HOLD_ON"));
                int loss = room.DynamicVars["HpLoss"].IntValue;
                Add("HOLD", checked(loss * 15), async () => { visit.PaidHolds++; await NativeMethod(room, "HoldOn")(); },
                    false, Damage, hold, visit.PaidHolds == 0 ? "result" : "repeat", [("Hp", loss)]);
                break;
            case StoneOfAllTime:
                if (Has("PUSH")) Enchant<Vigorous>("PUSH", 50, room.DynamicVars["PushVigorousAmount"].IntValue);
                if (Has("LIFT")) Native("LIFT", "LIFT", 120, Potion, ("Potion", StringValue("DrinkRandomPotion")));
                break;
            case TeaMaster when initial:
                Reward("LEAVE", 100, Nothing);
                Reward("FIGHT", 500, async () =>
                {
                    await RelicCmd.Obtain<BoneTea>(Owner);
                    await RelicCmd.Obtain<EmberTea>(Owner);
                    await PlayerCmd.GainGold(100, Owner);
                });
                break;
            case TheLegendsWereTrue: Native("GUIDE", "SLOWLY_FIND_AN_EXIT", 90, Damage); break;
            case ThisOrThat:
                Native("GOLD", "PLAIN", 50, Damage, ("Gold", room.DynamicVars.Gold.IntValue));
                Native("RELIC", "ORNATE", 160, Curse);
                break;
            case WarHistorianRepy when initial: OfferSecondUnlock(); break;
            case WelcomeToWongos when Has("LEAVE") && Owner.Deck.Cards.Any(c => c.IsUpgraded):
                Reward("LEAVE", 80, Nothing); break;
            case SunkenStatue: Native("DIVE", "DIVE_INTO_WATER", 70, Damage, ("Gold", room.DynamicVars.Gold.IntValue)); break;
            case AromaOfChaos when Has("LET_GO"): PreviewTransformation(); break;
            case DenseVegetation: Native("CUT", "TRUDGE_ON", 80, Damage, ("Gold", room.DynamicVars.Gold.IntValue)); break;
            case JungleMazeAdventure: Native("GUIDE", "SOLO_QUEST", 180, Damage); break;
            case LuminousChoir when Has("REACH_INTO_THE_FLESH"): RemoveCards("GLOVES", 180, 2); break;
            case MorphicGrove when Has("GROUP"):
                TransformCards("BARGAIN", (int)Math.Min(int.MaxValue, Math.Ceiling(Owner.Gold * 1.5m)), 2, Original("GROUP")); break;
            case TabletOfTruth when !visit.TabletProtected && HasPrefix("DECIPHER"):
                int tier = Property<int>(room, "DecipherCount");
                if (tier >= 4) break;
                var decipher = originals.First(o => o.TextKey.Contains(".options.DECIPHER"));
                int maxHp = room.DynamicVars["DecipherMaxHpLoss"].IntValue;
                Add("GUARD", 60 << tier, async () => { visit.TabletProtected = true; await NativeMethod(room, "Decipher")(); },
                    false, MaxHp, decipher, "result" + (tier + 1), [("Hp", maxHp)]);
                break;
            case UnrestSite:
                Native("REST", "REST", 400, Curse);
                Native("FELL", "KILL", 200, MaxHp);
                break;
            case Wellspring when Has("BATHE"): RemoveCards("FILTER", 70, 1); break;
            case WhisperingHollow when Has("HUG"): TransformCards("HUG", 90, 1); break;
            case AbyssalBaths:
                int heat = room.DynamicVars.Damage.IntValue;
                Native("IMMERSE", "IMMERSE", checked(heat * 30), Damage, ("Hp", heat));
                Native("LINGER", "LINGER", checked(heat * 30), Damage, ("Hp", heat));
                break;
            case DrowningBeacon: Native("LADDER", "CLIMB", 450, MaxHp); break;
            case EndlessConveyor: AddDish(); break;
            case PunchOff: Native("BUY", "NAB", 200, Curse); break;
            case SunkenTreasury: Native("CLEANSE", "SECOND_CHEST", 350, Curse); break;
            case TrashHeap: Native("TONGS", "DIVE_IN", 80, Damage); break;
            case WaterfallOfObviousSecrets when Has("BEAT_UP"):
                Native("APOLOGIZE", "BEAT_UP", 180, Curse);
                Add("TRADE", 140, NativeMethod(room, "Negotiate"), false, Gold);
                break;
            case WuppyInTrouble when Has("HELP_IMMEDIATELY"):
                Add("RESCUE", 180, async () =>
                {
                    var wuppy = (Wuppy)ModelDb.Relic<Wuppy>().ToMutable();
                    wuppy.MaxHp = room.DynamicVars["ImmediateWuppyHp"].IntValue;
                    await RelicCmd.Obtain(wuppy, Owner);
                }, true, origin: Original("HELP_IMMEDIATELY"));
                break;
            case Amalgamator when Has("COMBINE_STRIKES") && Has("COMBINE_DEFENDS"): ForgeBoth(); break;
            case ColossalFlower:
                Native("OUTER", "REACH_DEEPER_1", 60, Damage);
                Native("INNER", "REACH_DEEPER_2", 70, Damage);
                Native("CORE", "POLLINOUS_CORE", 80, Damage);
                break;
            case FieldOfManSizedHoles when Has("RESIST"): RemoveCards("SEAL", 350, 2); break;
            case InfestedAutomaton when initial: Reward("LEAVE", 150, Nothing); break;
            case WispEvent: Native("LANTERN", "CLAIM", 200, Curse); break;
            case SpiritGrafter when Has("REJECTION"): UpgradeOne(); break;
            case TheLanternKey when Has("KEEP_THE_KEY"): AddLanternChoice(); break;
            case ZenWeaver when initial:
                Native("BREATHE", "BREATHING_TECHNIQUES", 50, Gold);
                RemoveCards("AWARE", 300, 1);
                RemoveCards("NEEDLE", 700, 2);
                break;
            case GraveOfTheForgotten when Has("CONFRONT"): Enchant<SoulsPower>("BURY", 300, 1); break;
            case HungryForMushrooms: Native("COOK", "FRAGRANT_MUSHROOM", 300, Damage); break;
            case Reflections when Has("SHATTER"):
                ProtectReflections();
                Native("SHATTER", "SHATTER", 600, Curse);
                break;
            case RoundTeaParty when Has("ENJOY_TEA"):
                Reward("TEA", 400, () => CreatureCmd.Heal(Owner.Creature, Owner.Creature.MaxHp - Owner.Creature.CurrentHp)); break;
            case ShrineOfTheWarlord: Native("WINGS", "TAKE_WINGS", 240, Curse); break;
            case ThermaeNonupeipe spa:
                string relicName = spa.DrinkRelic.Title.GetFormattedText();
                Native("FILTER", "DRINK_WATERS", 500, Damage, ("Relic", relicName));
                Native("PERMIT", "DRINK_WATERS", 700, Curse, ("Relic", relicName));
                Native("BOTH", "DRINK_WATERS", 1500, Damage | Curse, ("Relic", relicName));
                if (offers.FirstOrDefault(o => o.Button.TextKey == Prefix(room, "PERMIT")) is { } permit)
                    permit.Button.ThatDoesDamage(room.DynamicVars["DrinkHpLoss"].BaseValue);
                break;
            case Trial when Has("ACCEPT") && Has("REJECT"): Reward("LEAVE", 200, Nothing); break;
            case Vakuu when originals.Any(o => o.Relic != null):
                var leave = HarmonyLib.AccessTools.Method(typeof(AncientEventModel), "Done").CreateDelegate<Action>(room);
                Add("DECLINE", 100, () => { leave(); return Task.CompletedTask; }, false);
                break;
        }
    }

    private void AddDish()
    {
        var option = originals.FirstOrDefault(o => o.TextKey.Contains(".pages.ALL.options."));
        if (option == null) return;
        string id = option.TextKey.Split('.').Last();
        if (id == "LOCKED")
        {
            var dish = Property<object>(room, "CurrentDish");
            id = (string)HarmonyLib.AccessTools.Field(dish.GetType(), "id").GetValue(dish)!;
            if (id == "GOLDEN_FYSH")
            {
                var tips = (IEnumerable<MegaCrit.Sts2.Core.HoverTips.IHoverTip>)HarmonyLib.AccessTools.Field(dish.GetType(), "hoverTips").GetValue(dish)!;
                originals[originals.IndexOf(option)] = new EventOption(room, NativeMethod(room, "GrabSomethingOffTheBelt"),
                    "ENDLESS_CONVEYOR.pages.ALL.options.GOLDEN_FYSH", tips);
            }
        }
        if (id == "GOLDEN_FYSH") return;
        Add(id, 100, NativeMethod(room, "GrabSomethingOffTheBelt"), false, Gold, option, vars: [("Dish", StringValue("CurrentDishTitle"))]);
    }
}
