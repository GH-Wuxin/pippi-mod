using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.ValueProps;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

public static partial class ReplayCheck
{
    private static async Task VerifyOoparts(Player player, string suite)
    {
        Engine.TimeScale = 1;
        if (suite.Contains("-quick-"))
            ModType("Settings.PippiAudioSettings").GetProperty("FastSolo")!.SetValue(null, true);
        SaveManager.Instance.PrefsSave.FastMode = suite.Contains("-instant-", StringComparison.Ordinal)
            ? FastModeType.Instant : FastModeType.Fast;
        var combat = ((CombatRoom)player.RunState.CurrentRoom!).CombatState;
        var enemies = combat.HittableEnemies.ToArray();
        Check("OOPARTS has a group of targets", enemies.Length > 1 ? 1 : 0, 1);
        bool resisted = suite.Contains("-resisted-", StringComparison.Ordinal);
        foreach (var enemy in enemies)
        {
            await CreatureCmd.SetMaxHp(enemy, 1500);
            await CreatureCmd.Heal(enemy, 1500);
            if (resisted)
            {
                var context = new ThrowingPlayerChoiceContext();
                await PowerCmd.Apply<ArtifactPower>(context, enemy, 100, enemy, null);
                await CreatureCmd.GainBlock(enemy, 300, MegaCrit.Sts2.Core.ValueProps.ValueProp.Unpowered, null);
            }
        }
        bool mixed = suite.Contains("-mixed-", StringComparison.Ordinal);
        bool artifact = suite.Contains("-artifact-", StringComparison.Ordinal);
        if (mixed || artifact)
        {
            var setup = new ThrowingPlayerChoiceContext();
            for (int i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                await PowerCmd.Apply<VulnerablePower>(setup, enemy, 2, player.Creature, null);
                if (artifact || i == 0)
                    await PowerCmd.Apply<WeakPower>(setup, enemy, 3, player.Creature, null);
                if (artifact)
                    await PowerCmd.Apply<ArtifactPower>(setup, enemy, i == 0 ? 2 : 1, enemy, null);
            }
        }
        var initial = enemies.Select(e => (Vulnerable: e.GetPowerAmount<VulnerablePower>(),
            Weak: e.GetPowerAmount<WeakPower>(), Artifact: e.GetPowerAmount<ArtifactPower>())).ToArray();
        await PlayerCmd.SetEnergy(10, player);
        var card = combat.CreateCard<Ooparts>(player);
        if (suite.Contains("-upgraded-", StringComparison.Ordinal))
            CardCmd.Upgrade(card);
        await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
        await WaitFor(() => player.PlayerCombatState?.Phase == PlayerTurnPhase.Play, "OOPARTS can be played");

        using var native = new NativePowerTrace();
        var bursts = enemies.Select(_ => new Dictionary<ulong, int>()).ToArray();
        int ObserveBursts()
        {
            int active = 0;
            for (int i = 0; i < enemies.Length; i++)
            {
                var enemy = enemies[i];
                if (enemy.GetCreatureNode() is not { } actor ||
                    enemy.GetVfxContainer()?.GetNodeOrNull<Node2D>($"PippiOopartsBurst_{actor.GetInstanceId()}") is not { } node)
                    continue;
                var count = node.Get("_sequence").AsInt32();
                bursts[i][node.GetInstanceId()] = count;
                active++;
            }
            return active;
        }
        await CaptureOopartsFrame("before", 2.15);
        if (!card.TryManualPlay(null))
            throw new InvalidOperationException("Could not queue OOPARTS.");
        await WaitFor(() => ObserveBursts() == enemies.Length, "OOPARTS blast on each target");
        await CaptureOopartsFrame("group-impact", 0.060);
        if (!resisted && (!artifact || suite.StartsWith("light")))
        {
            await WaitFor(() =>
            {
                ObserveBursts();
                return bursts.Any(sequence => sequence.Values.Sum() > 1);
            }, "OOPARTS plays a distinct debuff burst");
            await CaptureOopartsFrame("debuff-impact", 0.095);
        }
        await WaitFor(() => ObserveBursts() == 0 && CombatManager.Instance.History.Entries.OfType<CardPlayFinishedEntry>()
            .Any(entry => entry.CardPlay.Card == card), "OOPARTS resolves and retires its bursts");
        int times = suite.StartsWith("light") ? card.DynamicVars["Times"].IntValue : 0;
        for (int i = 0; i < enemies.Length; i++)
        {
            var enemy = enemies[i];
            var prior = initial[i];
            var shown = native.Applied.Where(x => x.Target == enemy).Select(x => x.Power).ToArray();
            // Artifact blocks OOPART once. A second charge stops only the first Vulnerable.
            int vulnerable = resisted || times == 0 ? 0 : times - (artifact && i == 0 ? 1 : 0);
            int weak = resisted ? 0 : times;
            bool batch = times > 0 && (mixed && i == 0 || artifact && i != 0);
            int stats = resisted || artifact ? 0 : 1;
            int vfxVulnerable = batch ? 1 : vulnerable;
            int vfxWeak = batch ? 1 : weak;
            Check("Final Vulnerable stacks", enemy.GetPowerAmount<VulnerablePower>(), prior.Vulnerable + vulnerable);
            Check("Final Weak stacks", enemy.GetPowerAmount<WeakPower>(), prior.Weak + weak);
            Check("Artifact consumed once per blocked application", enemy.GetPowerAmount<ArtifactPower>(),
                Math.Max(0, prior.Artifact - 1 - 2 * times));
            Check("Native Vulnerable applications", shown.Count(t => t == typeof(VulnerablePower)), vfxVulnerable);
            Check("Native Weak applications", shown.Count(t => t == typeof(WeakPower)), vfxWeak);
            Check("OOPART applications", shown.Count(t => t == typeof(OopartPower)), stats);
            Check("OOPART amount", enemy.GetPowerAmount<OopartPower>(), stats * (suite.StartsWith("light") ? 3 : 7));
            Check($"Enemy {i + 1} gets the group hit and one burst per successful application",
                bursts[i].Values.Sum(), 1 + stats + vfxVulnerable + vfxWeak);
        }

        if (!suite.Contains("-stack-")) return;
        await CaptureOopartsFrame("settled", .25);
        int expected = suite.StartsWith("light") ? 3 : 7;
        await PlayTestCard(player, combat.CreateCard<Ooparts>(player), null);
        await CaptureOopartsFrame("second-application", .45);
        foreach (var enemy in enemies)
        {
            Check("second OOPART amount", enemy.GetPowerAmount<OopartPower>(), expected);
            var attack = new SingleAttackIntent(100);
            int preview = attack.GetSingleDamage([player.Creature], enemy);
            int strength = enemy.GetPowerAmount<StrengthPower>();
            int dexterity = enemy.GetPowerAmount<DexterityPower>();
            decimal reduced = await CreatureCmd.GainBlock(enemy, 100m, ValueProp.Move, null);
            await PowerCmd.Remove<OopartPower>(enemy);
            decimal restored = await CreatureCmd.GainBlock(enemy, 100m, ValueProp.Move, null);
            Check("OOPART reduces actual block", (int)(restored - reduced), expected);
            Check("attack preview recovers after cleanse", attack.GetSingleDamage([player.Creature], enemy) > preview ? 1 : 0, 1);
            Check("no extra Strength on cleanse", enemy.GetPowerAmount<StrengthPower>(), strength);
            Check("no extra Dexterity on cleanse", enemy.GetPowerAmount<DexterityPower>(), dexterity);
        }
    }

    private static async Task CaptureOopartsFrame(string name, double delay = 0)
    {
        if (DisplayServer.GetName() == "headless" ||
            System.Environment.GetEnvironmentVariable("PIPPI_ACT4_FRAME_DIR") is not { Length: > 0 } directory)
            return;
        var tree = (SceneTree)Engine.GetMainLoop();
        if (delay > 0)
            await tree.ToSignal(tree.CreateTimer(delay), SceneTreeTimer.SignalName.Timeout);
        await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        using var frame = tree.Root.GetTexture().GetImage();
        Check("Rendered OOPARTS " + name, frame.SavePng(Path.Combine(directory, name + ".png")) == Error.Ok ? 1 : 0, 1);
    }
}
