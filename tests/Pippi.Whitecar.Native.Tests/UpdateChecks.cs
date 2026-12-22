using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;

internal static class UpdateChecks
{
    private static void IgnoreLog(string text, int depth) { }
    private static IEnumerable<CodeInstruction> WithoutEngineLog(IEnumerable<CodeInstruction> code)
    {
        foreach (var instruction in code)
        {
            if (instruction.operand is MethodInfo { Name: "Debug", DeclaringType.Name: "Log" })
                instruction.operand = AccessTools.Method(typeof(UpdateChecks), nameof(IgnoreLog));
            yield return instruction;
        }
    }

    private static bool AllowHits(ref bool __result) { __result = true; return false; }
    private static bool NoVisuals() => false;
    private static bool LiveCombat(ref bool __result) { __result = false; return false; }

    internal static void Run(Assembly mod, Assembly game, Harmony harmony, Action<bool, string> check)
    {
        Type M(string name) => mod.GetType("Pippi.PippiCode." + name, true)!;
        Type G(string name) => game.GetType("MegaCrit.Sts2.Core." + name, true)!;
        static object Stub(Type type) => RuntimeHelpers.GetUninitializedObject(type);
        static void Set(object o, string field, object? value) => AccessTools.Field(o.GetType(), field).SetValue(o, value);
        static void Prop(object o, string name, object? value) => Set(o, "<" + name + ">k__BackingField", value);
        static object? Get(object o, string name) => AccessTools.PropertyGetter(o.GetType(), name).Invoke(o, null);
        static object? Call(Type type, string name, params object?[] args) => AccessTools.Method(type, name).Invoke(null, args);
        static IList Empty(object o, string name)
        {
            var f = AccessTools.Field(o.GetType(), name);
            var list = (IList)Activator.CreateInstance(f.FieldType)!;
            f.SetValue(o, list);
            return list;
        }

        foreach (var patch in new[] { "Character.PartyRelay", "Character.PartyReplay", "Powers.PlayerNemesis",
                     "Powers.ScoreV2ExtraTurn", "Progression.BeatmapKills", "Progression.LazerStory" })
            check(harmony.CreateClassProcessor(M(patch)).Patch()?.Count > 0, "Native hooks bind: " + patch);

        var keyword = G("Entities.Cards.CardKeyword");
        var delete = Enum.ToObject(keyword, 32010);
        AccessTools.Field(M("Cards.PippiCard"), "Delete").SetValue(null, delete);
        foreach (bool light in new[] { false, true })
        {
            var warmup = Stub(M("Cards.Warmup"));
            Prop(warmup, "IsMutable", true);
            Set(warmup, "_lightTemplate", light);
            var keywords = ((IEnumerable)Get(warmup, "Keywords")!).Cast<object>().ToArray();
            check(keywords.Contains(delete) == !light && keywords.Contains(Enum.Parse(keyword, "Exhaust")) == light,
                "Warmup selects the correct keyword for each mode");
            var destination = AccessTools.Method(warmup.GetType(), "GetResultLocationForCardPlay").Invoke(warmup, null)!;
            check(AccessTools.Field(destination.GetType(), "pileType").GetValue(destination)!.ToString() == (light?"Exhaust":"None"),
                "Warmup follows its printed keyword");
            var noFail = Stub(M("Cards.NoFailMod"));
            Prop(noFail,"IsMutable",true);
            Set(noFail, "_lightTemplate",light);
            var deletedLocation = AccessTools.Method(noFail.GetType(),"GetResultLocationForCardPlay").Invoke(noFail,null)!;
            check(AccessTools.Field(deletedLocation.GetType(),"pileType").GetValue(deletedLocation)!.ToString() == "None",
                "Deleted cards cannot be recovered from Exhaust in either mode");
        }
        object Template(string name, bool light)
        {
            var card = Stub(M("Cards." + name));
            Prop(card, "IsMutable", true);
            Set(card, "_lightTemplate", light);
            return card;
        }
        static int Value(object card, string key)
        {
            var vars = Get(card, "DynamicVars")!;
            var value = AccessTools.PropertyGetter(vars.GetType(), "Item").Invoke(vars, [key])!;
            return (int)Get(value, "IntValue")!;
        }
        static void Upgrade(object card)
        {
            AccessTools.Method(card.GetType(), "UpgradeInternal").Invoke(card, [true]);
            AccessTools.Method(card.GetType(), "FinalizeUpgradeInternal").Invoke(card, null);
        }
        foreach (bool light in new[] { false, true })
        {
            var approach = Template("WaitForApproach", light);
            var group = Array.CreateInstance(G("Models.CardModel"), 1);
            group.SetValue(approach, 0);
            for (int i = 0; i < 20; ++i)
                ((Task)AccessTools.Method(approach.GetType(), "AfterFlush").Invoke(approach, [null, null, group, group])!).GetAwaiter().GetResult();
            check(Value(approach, "Damage") == (light ? 254 : 840), "Twenty turns of retained damage");
            Upgrade(approach);
            check(Value(approach, "Damage") == (light ? 338 : 1260), "Mid-hand upgrade scales every stored turn");
            var use = Stub(G("Entities.Cards.CardPlay"));
            Prop(use, "Card", approach);
            Prop(use, "PlayCount", 2);
            var resolve = AccessTools.Method(approach.GetType(), "AfterCardPlayedLate");
            resolve.Invoke(approach, [null, use]);
            check(Value(approach, "Damage") == (light ? 338 : 1260), "Replay retains the charged hit");
            Prop(use, "PlayIndex", 1);
            resolve.Invoke(approach, [null, use]);
            check(Value(approach, "Damage") == (light ? 18 : 1260), "Only Light clears stored damage on the final play");
            var clover = Template("HarumachiClover", light);
            check(Value(clover, "Turns") == (light ? 3 : 4) && Value(clover, "Plays") == (light ? 1 : 2), "Clover rules");
            Upgrade(clover);
            check(Value(clover, "Turns") == 4 && Value(clover, "Plays") == (light ? 1 : 2), "Clover upgrade");
            var rotate = Template("HostRotate", light);
            bool Retains() => ((IEnumerable)Get(rotate, "Keywords")!).Cast<object>().Contains(Enum.Parse(keyword, "Retain"));
            check(light ? Value(rotate, "Cards") == 2 : !Retains(), "Host Rotate base draw or transfer");
            Upgrade(rotate);
            check(light ? Value(rotate, "Cards") == 3 : Retains(), "Host Rotate upgraded draw or Retain");
            foreach (var (name, key, normal, normalPlus, easy, easyPlus) in new[]
            {
                ("Mutual", "Guard", 6, 9, 5, 8),
                ("Spectate", "Combo", 25, 35, 8, 12), ("Multiplayer", "Damage", 30, 40, 15, 20),
                ("Ready", "Guard", 24, 32, 8, 12), ("Collab", "Plays", 2, 2, 1, 1),
                ("SlashAlt", light ? "Cards" : "Times", 1, 2, 2, 3),
                ("AddToCollection", "RetainCount", 1, 2, 1, 2), ("SeeYouNextTime", "Recovery", 8, 10, 24, 36)
            })
            {
                var card = Template(name, light);
                check(Value(card, key) == (light ? easy : normal), name + " base " + key);
                Upgrade(card);
                check(Value(card, key) == (light ? easyPlus : normalPlus), name + " upgraded " + key);
            }
        }
        var party = M("Cards.PartyCard");
        var cards = mod.GetTypes().Where(t => !t.IsAbstract && M("Cards.PippiCard").IsAssignableFrom(t)).ToArray();
        check(cards.Length == 157, "Pippi has 157 cards");
        foreach (var card in cards)
            check(Get(Stub(card), "MultiplayerConstraint")!.ToString() == (party.IsAssignableFrom(card) ? "MultiplayerOnly" : "None"),
                "Pool scope: " + card.Name);
        check(cards.Count(party.IsAssignableFrom) == 7, "Seven multiplayer cards");

        // No scenes, sound, network service or player save in this process.
        var skip = new HarmonyMethod(AccessTools.Method(typeof(UpdateChecks), nameof(NoVisuals)));
        foreach (string method in new[] { "Attach", "Pass" })
            harmony.Patch(AccessTools.Method(M("Character.PartyVisuals"), method), prefix: skip);
        var state = Stub(G("Combat.CombatState"));
        var allies = Empty(state, "_allies");
        var enemies = Empty(state, "_enemies");
        Prop(state, "CurrentSide", Enum.Parse(G("Combat.CombatSide"), "Player"));
        var manager = AccessTools.PropertyGetter(G("Combat.CombatManager"), "Instance").Invoke(null, null)!;
        var turnField = AccessTools.Field(manager.GetType(), "_turnState");
        var turn = Activator.CreateInstance(turnField.FieldType, state)!;
        turnField.SetValue(manager, turn);
        var relay = M("Character.PartyRelay");
        var replay = M("Character.PartyReplay");
        var ready = M("Powers.ReadyPower");
        // Include seats past four and non-contiguous network IDs in vote checks.
        foreach (int size in new[] { 2, 3, 4, 5, 8, 12, 16 })
        {
            var ids = Enumerable.Range(1, size).Select(i => (ulong)i * 10007).ToArray();
            var ballotType = M("Ancients.DanTrialBallot");
            var ballot = Activator.CreateInstance(ballotType, new object[] { ids })!;
            void Vote(ulong id) => AccessTools.Method(ballotType, "Record").Invoke(ballot, [id, true]);
            bool? Decide() => (bool?)AccessTools.Method(ballotType, "Decide").Invoke(ballot, [ids]);
            foreach (ulong id in ids.SkipLast(1)) Vote(id);
            Vote(ids[0]);
            Vote(5);
            check(Decide() == null, $"Dan Trial waits for seat {size}");
            Vote(ids[^1]);
            check(Decide() == true, $"Dan Trial accepts {size} distinct votes");
            uint?[] votes = Enumerable.Repeat<uint?>(1, size).ToArray();
            bool Skip() => (bool)Call(M("Act4.PpySkip"), "Unanimous", (object)votes)!;
            check(Skip(), $"Fourth-act skip with {size} votes");
            votes[^1] = null;
            check(!Skip(), $"Fourth-act skip waits for seat {size}");
            votes[^1] = 0;
            check(!Skip(), $"Fourth-act skip respects seat {size} declining");
        }
        var players = new object[8];
        for (int i = 0; i < players.Length; i++)
        {
            var player = players[i] = Stub(G("Entities.Players.Player"));
            var body = Stub(G("Entities.Creatures.Creature"));
            var pcs = Stub(G("Entities.Players.PlayerCombatState"));
            Prop(player, "NetId", (ulong)(i+1));
            Prop(player, "Creature", body);
            Prop(player, "PlayerCombatState", pcs);
            object Pile(string name) => Activator.CreateInstance(G("Entities.Cards.CardPile"), Enum.Parse(G("Entities.Cards.PileType"), name))!;
            Prop(player, "Deck", Pile("Deck"));
            Prop(pcs, "Hand", Pile("Hand"));
            foreach (string pile in new[] { "Draw", "Discard", "Exhaust", "Play" }) Prop(pcs, pile + "Pile", Pile(pile));
            Prop(body, "Player", player);
            Prop(body, "CombatState", state);
            Set(body, "_currentHp", 10);
            Empty(body, "_powers");
            allies.Add(body);
        }
        // The engine polls all seats before it starts a bonus turn. Only the
        // player with credit should be selected, and polling must not spend it.
        var scoreBody = Get(players[1], "Creature")!;
        var scorePower = Stub(M("Powers.ScoreV2Power"));
        Prop(scorePower, "IsMutable", true);
        Set(scorePower, "_owner", scoreBody);
        Set(scorePower, "_amount", 2);
        var scorePowers = (IList)Get(scoreBody, "Powers")!;
        scorePowers.Add(scorePower);
        var chooseExtra = AccessTools.Method(M("Powers.ScoreV2ExtraTurn"), "Postfix");
        for (int i = 0; i < players.Length; i++)
        {
            object?[] args = [players[i], true, null, false];
            chooseExtra.Invoke(null, args);
            check((bool)args[3]! == (i == 1) && args[2] == (i == 1 ? scorePower : null),
                "Score V2 extra turn stays with its owner, seat " + (i + 1));
        }
        check((int)Get(scorePower, "Amount")! == 2, "Polling preserves queued turns");
        scorePowers.Clear();
        Call(relay, "Start", state, players[2]);
        check(Call(relay, "Current", state) == players[2], "TAG caster takes the first play");
        for (int i=0; i<players.Length; ++i)
            check(Call(relay, "Next", state, players[i]) == players[(i+1)%players.Length], "Pass in seat order, including an empty hand");
        check((bool)Call(ready, "AllReady", state)!, "Ready accepts all empty energy pools");
        Set(Get(players[^1], "PlayerCombatState")!, "_energy", 1);
        check(!(bool)Call(ready, "AllReady", state)!, "One remaining energy disables Ready");
        Set(Get(players[^1], "Creature")!, "_currentHp", 0);
        check((bool)Call(ready, "AllReady", state)!, "Ready ignores a fallen player");
        check(Call(relay, "Next", state, players[^2]) == players[0], "TAG skips a fallen seat");
        var extra = (IList)Get(turn, "PlayersTakingExtraTurn")!;
        extra.Add(players[1]);
        check(Call(relay, "Current", state) == players[1], "Solo extra turn stays playable");
        extra.Clear();
        RuntimeHelpers.RunClassConstructor(replay.TypeHandle);
        // No prevention powers exist in this fixture. Keep the actual IsHittable
        // health check and combat target RNG, without scanning uninitialized relics.
        harmony.Patch(AccessTools.Method(G("Hooks.Hook"), "ShouldAllowHitting"),
            prefix: new HarmonyMethod(AccessTools.Method(typeof(UpdateChecks), nameof(AllowHits))));
        var run = Stub(G("Runs.RunState"));
        var rng = Activator.CreateInstance(game.GetTypes().Single(t => t.Name == "RunRngSet"), "FURIOSO");
        Prop(run, "Rng", rng!);
        Set(players[0], "_runState", run);
        object Enemy(int hp)
        {
            var enemy = Stub(G("Entities.Creatures.Creature"));
            Set(enemy, "_currentHp", hp);
            Prop(enemy, "CombatState", state);
            enemies.Add(enemy);
            return enemy;
        }
        var dead = Enemy(0);
        var live = Enemy(20);
        var attack = Stub(M("Cards.HardRockMod"));
        Prop(attack, "IsMutable", true);
        Prop(attack, "TargetType", Enum.Parse(G("Entities.Cards.TargetType"), "AnyEnemy"));
        Set(attack, "_owner", players[0]);
        Set(attack, "_currentTarget", dead);
        var play = Stub(G("Entities.Cards.CardPlay"));
        Prop(play, "Card", attack);
        Prop(play, "Player", players[0]);
        Prop(play, "Target", dead);
        Prop(play, "PlayIndex", 1);
        Call(replay, "Before", state, play);
        check(Get(play, "Target") == dead, "Unrelated native replays keep their original targeting");
        var scoped = AccessTools.Field(replay, "Retarget").GetValue(null)!;
        AccessTools.Method(scoped.GetType(), "Add").Invoke(scoped, [attack, new object()]);
        Call(replay, "Before", state, play);
        check(Get(play, "Target") == live && Get(attack, "CurrentTarget") == live,
            "Hard Rock switches to the surviving enemy on Furioso replay");
        Enemy(25);
        Prop(play, "Target", dead);
        Call(replay, "Before", state, play);
        check(Get(play, "Target") == live, "The next replay keeps its living replacement target");

        // The fixture has no monsters. Keep the native wrapper completion hook
        // on its live-combat path while passing the baton through all seats.
        harmony.Patch(AccessTools.PropertyGetter(manager.GetType(), "IsOverOrEnding"),
            prefix: new HarmonyMethod(AccessTools.Method(typeof(UpdateChecks), nameof(LiveCombat))));
        Set(Get(players[^1], "Creature")!, "_currentHp", 10);
        object InHand(object player)
        {
            var card = Stub(M("Cards.HostRotate"));
            Prop(card, "IsMutable", true);
            Set(card, "_owner", player);
            Set(card, "_lightTemplate", false);
            var pile = Get(Get(player, "PlayerCombatState")!, "Hand")!;
            ((IList)AccessTools.Field(pile.GetType(), "_cards").GetValue(pile)!).Add(card);
            return card;
        }
        var hands = players.Select(InHand).ToArray();
        bool Allowed(int index, string mode)
        {
            object?[] args = [state, Enum.Parse(G("Entities.Cards.AutoPlayType"), mode), hands[index], null, true];
            Call(relay, "TurnGate", args);
            return (bool)args[4]!;
        }
        foreach (int i in Enumerable.Range(0, players.Length).Select(k => (k+2)%players.Length))
        {
            check(Enumerable.Range(0,players.Length).All(j => Allowed(j, "None") == (i == j)), "Only the baton holder can play manually");
            check(Allowed((i+1)%players.Length, "Default"), "Automatic plays remain legal");
            object?[] auto = [hands[i], true, null];
            Call(relay, "Begin", auto);
            check(auto[2] == null, "Automatic play does not pass the baton");
            object?[] before = [hands[i], false, null];
            Call(relay, "Begin", before);
            var completion = new TaskCompletionSource();
            object?[] after = [before[2], completion.Task];
            Call(relay, "Finish", after);
            check(Call(relay, "Current", state) == players[i], "Keep the turn until the entire wrapper completes");
            completion.SetResult();
            ((Task)after[1]!).GetAwaiter().GetResult();
            check(Call(relay, "Current", state) == players[(i+1)%players.Length], "One completed manual play passes exactly once");
        }
        object?[] energy = [state, 3m];
        Call(relay, "Energy", energy);
        check((decimal)energy[1]! == 0, "TAG zeroes energy cost");
        object?[] outside = [Stub(state.GetType()), 3m];
        Call(relay, "Energy", outside);
        check((decimal)outside[1]! == 3, "TAG never affects another fight");
        var target = Get(players[1], "Creature");
        ((IList)Get(Get(Get(players[0], "PlayerCombatState")!, "Hand")!, "Cards")!).Remove(hands[0]);
        AccessTools.PropertySetter(G("Models.CardModel"), "CurrentTarget").Invoke(hands[0], [target]);
        var location = AccessTools.Method(hands[0].GetType(), "GetResultLocationForCardPlay").Invoke(hands[0], null)!;
        check(AccessTools.Field(location.GetType(), "player").GetValue(location) == players[1] &&
            AccessTools.Field(location.GetType(), "pileType").GetValue(location)!.ToString() == "Discard",
            "Host Rotate ends in the selected teammate's discard pile");
        harmony.Patch(AccessTools.PropertyGetter(G("Runs.RunManager"), "IsSingleplayerOrFakeMultiplayer"),
            prefix: new HarmonyMethod(AccessTools.Method(typeof(UpdateChecks), nameof(LiveCombat))));
        harmony.Patch(AccessTools.Method(manager.GetType(), "SetReadyToEndTurn"),
            transpiler: new HarmonyMethod(AccessTools.Method(typeof(UpdateChecks), nameof(WithoutEngineLog))));
        Call(G("Commands.PlayerCmd"), "EndTurn", players[1], true, null);
        check(players.All(p => (bool)AccessTools.Method(manager.GetType(), "IsPlayerReadyToEndTurn").Invoke(manager, [p])!),
            "A single end-turn request ends for the entire party");

    }
}
