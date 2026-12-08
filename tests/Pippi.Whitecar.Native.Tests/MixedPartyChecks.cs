using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;

internal static class MixedPartyChecks
{
    private static bool SkipShaderName() => false;

    // Exercise the real player identity and relic description hooks without constructing Godot nodes.
    internal static void Run(Assembly mod, Assembly game, Harmony harmony, Action<bool, string> check)
    {
        Type M(string name) => mod.GetType("Pippi.PippiCode." + name, true)!;
        Type G(string name) => game.GetType("MegaCrit.Sts2.Core." + name, true)!;
        static object Stub(Type type) => RuntimeHelpers.GetUninitializedObject(type);
        static void Set(object o, string field, object value) => AccessTools.Field(o.GetType(), field).SetValue(o, value);
        var state = Stub(G("Runs.RunState"));
        IList EmptyList(string name)
        {
            var field = AccessTools.Field(state.GetType(), name);
            var list = (IList)Activator.CreateInstance(field.FieldType)!;
            field.SetValue(state, list);
            return list;
        }
        var players = EmptyList("_players");
        EmptyList("_mapPointHistory");
        EmptyList("_allCards");
        object Player(Type character, ulong id)
        {
            var player = Stub(G("Entities.Players.Player"));
            Set(player, "<Character>k__BackingField", Stub(character));
            Set(player, "<NetId>k__BackingField", id);
            Set(player, "_runState", state);
            players.Add(player);
            return player;
        }
        var pippi = Player(M("Character.Pippi"), 1);
        var defect = Player(G("Models.Characters.Defect"), 2);
        var partner = Player(M("Character.Pippi"), 3);
        var local = AccessTools.Property(G("Context.LocalContext"), "NetId");
        var saved = local.GetValue(null);
        var story = M("Progression.LazerStory");
        var speaker = AccessTools.Method(story, "IsLocalPippi");
        bool Speaks(object? player) => (bool)speaker.Invoke(null, [player])!;
        check(PatchProcessor.GetOriginalInstructions(AccessTools.Method(story, "Greet")).Any(i => i.Calls(speaker)),
            "Merchant checks the shopper before playing Pippi dialogue");
        try
        {
            local.SetValue(null, 2UL);
            check(!Speaks(defect) && !Speaks(pippi) && !Speaks(null), "Defect with a Pippi teammate gets native dialogue");
            local.SetValue(null, 3UL);
            check(Speaks(partner) && !Speaks(pippi) && !Speaks(defect), "A guest Pippi gets her own dialogue");
            local.SetValue(null, 1UL);
            check(Speaks(pippi) && !Speaks(partner), "Two Pippis each speak locally");

            // RelicModel initializes three shader parameter names. Only those need a
            // stand-in in this CLR-only process, where Godot's native API is absent.
            var constructor = AccessTools.Constructor(AccessTools.TypeByName("Godot.StringName"), [typeof(string)]);
            var skip = AccessTools.Method(typeof(MixedPartyChecks), nameof(SkipShaderName));
            harmony.Patch(constructor, prefix: new HarmonyMethod(skip));
            try { RuntimeHelpers.RunClassConstructor(G("Models.RelicModel").TypeHandle); }
            finally { harmony.Unpatch(constructor, skip); }
            harmony.CreateClassProcessor(M("Ancients.TwinGiftText")).Patch();
            var description = AccessTools.PropertyGetter(G("Models.RelicModel"), "Description");
            var idType = G("Models.ModelId");
            var pools = new[] { "Defect", "Ironclad", "Silent", "Regent", "Necrobinder" }
                .Select(name => G("Models.CardPools." + name + "CardPool")).ToArray();
            var cards = pools.SelectMany(pool => PatchProcessor.GetOriginalInstructions(AccessTools.Method(pool, "GenerateAllCards")))
                .Select(i => i.operand).OfType<MethodInfo>()
                .Where(m => m.Name == "Card" && m.IsGenericMethod).Select(m => m.GetGenericArguments()[0]);
            AccessTools.Method(G("Models.ModelDb"), "Init").Invoke(null, [pools.Concat(cards).Distinct().ToArray()]);
            // UnlockState.all normally enumerates every room. This test only registers card models.
            AccessTools.Field(G("Models.ModelDb"), "_allEncounters").SetValue(null, Array.CreateInstance(G("Models.EncounterModel"), 0));
            object Gift(string name, string entry, object owner)
            {
                var gift = Stub(M("Ancients." + name));
                Set(gift, "<Id>k__BackingField", Activator.CreateInstance(idType, "RELIC", "PIPPI-" + entry)!);
                Set(gift, "<IsMutable>k__BackingField", true);
                Set(gift, "_owner", owner);
                return gift;
            }
            var twin = M("Ancients.TwinRelic");
            var roll = AccessTools.Method(twin, "RollCards");
            var giftCards = AccessTools.Method(twin, "GiftCards");
            var cardType = G("Entities.Cards.CardType");
            var cardOwner = AccessTools.PropertyGetter(G("Models.CardModel"), "Owner");
            var cardId = AccessTools.PropertyGetter(G("Models.CardModel"), "Id");
            void CheckPool(object recipient, string name, object choices, int count, HashSet<Type> pool, string label)
            {
                var gift = Gift(name, name, recipient);
                var rng = Activator.CreateInstance(G("Random.Rng"), 461030UL);
                var dealt = ((IEnumerable)roll.Invoke(gift, [rng, choices, count])!).Cast<object>().ToArray();
                check(dealt.Length == count && dealt.All(c => pool.Contains(c.GetType()) && cardOwner.Invoke(c, null) == recipient)
                    && dealt.Select(c => cardId.Invoke(c, null)).Distinct().Count() == count, label);
            }
            foreach (bool light in new[] { false, true })
            {
                var modifiers = Array.CreateInstance(G("Models.ModifierModel"), light ? 1 : 0);
                if (light) modifiers.SetValue(Stub(M("Character.PippiLightRules")), 0);
                Set(state, "<Modifiers>k__BackingField", modifiers);
                var seven = Gift("SevenKey", "SEVEN_KEY", pippi);
                var allowed = AccessTools.Method(seven.GetType(), "IsAllowedAtNeow");
                check((bool)allowed.Invoke(seven, [pippi])! && !(bool)allowed.Invoke(seven, [defect])!,
                    $"7k is offered only to Pippi (Light={light})");
                foreach (var pool in pools)
                {
                    string character = pool.Name.Replace("CardPool", "");
                    var recipient = Player(G("Models.Characters." + character), 4);
                    var model = AccessTools.PropertyGetter(recipient.GetType(), "Character").Invoke(recipient, null)!;
                    var catalogue = AccessTools.PropertyGetter(model.GetType(), "CardPool").Invoke(model, null)!;
                    foreach (var progress in new[] { "none", "all" })
                    {
                        var unlocks = AccessTools.Field(G("Unlocks.UnlockState"), progress).GetValue(null)!;
                        Set(recipient, "<UnlockState>k__BackingField", unlocks);
                        var constraint = Enum.Parse(G("Entities.Cards.CardMultiplayerConstraint"), "MultiplayerOnly");
                        var unlocked = (IEnumerable)AccessTools.Method(pool, "GetUnlockedCards").Invoke(catalogue, [unlocks, constraint])!;
                        var types = unlocked.Cast<object>().Select(c => c.GetType()).ToHashSet();
                        string label = $"{character}, unlocks={progress}, Light={light}";
                        foreach (var (name, count) in new[] { ("FourKey", 4), ("Rice", light ? 1 : 2), ("LongNote", 1) })
                        {
                            if (light && name == "LongNote") continue;
                            var choices = AccessTools.Method(M("Ancients." + name), "Candidates").Invoke(null, [recipient])!;
                            CheckPool(recipient, name, choices, count, types, $"{name} for {label}");
                        }
                        if (!light)
                            foreach (string type in new[] { "Attack", "Skill" })
                                CheckPool(recipient, "MissingKeys", giftCards.Invoke(null, [recipient, Enum.Parse(cardType, type)])!,
                                    3, types, $"MissingKeys {type} for {label}");
                    }
                    players.Remove(recipient);
                }
                foreach (var (name, entry) in new[] { ("MagneticSwitch", "MAGNETIC_SWITCH"), ("Stacking", "STACKING"),
                             ("JudgmentLine", "JUDGMENT_LINE"), ("PracticeTicket", "PRACTICE_TICKET") })
                foreach (var owner in new[] { pippi, defect })
                {
                    var text = description.Invoke(Gift(name, entry, owner), null)!;
                    bool other = owner == defect && (light || name is "JudgmentLine" or "PracticeTicket");
                    string expected = "PIPPI-" + entry + ".description";
                    if (other) expected += light ? ".other.light" : ".other";
                    check((string)AccessTools.Property(text.GetType(), "LocEntryKey").GetValue(text)! == expected,
                        $"Gift description follows recipient (Light={light}, Defect={owner == defect}): {expected}");
                }
            }
        }
        finally
        {
            local.SetValue(null, saved);
        }
    }
}
