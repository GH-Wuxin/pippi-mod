using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Nodes.Vfx.Ui;

public static partial class ReplayCheck
{
    private static async Task VerifyNativeFeedback(Player player)
    {
        Engine.TimeScale = 1;
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        AudioServer.SetBusMute(0, false);
        AudioServer.SetBusVolumeDb(0, 0);
        var tree = (SceneTree)Engine.GetMainLoop();
        var combat = ((CombatRoom)player.RunState.CurrentRoom!).CombatState;
        var me = player.Creature;
        var target = combat.HittableEnemies.First();
        var context = new BlockingPlayerChoiceContext();
        async Task Hold(double seconds) => await tree.ToSignal(tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        await CreatureCmd.SetMaxHp(target, 300);
        await CreatureCmd.Heal(target, 300);
        await Hold(1.3);
        using var trace = new NativePowerTrace();

        async Task Play<T>(Creature? aim = null) where T : CardModel
        {
            var card = combat.CreateCard<T>(player);
            await PlayerCmd.SetEnergy(10, player);
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
            await Hold(.44);
            ReportLine($"PLAY {Engine.GetProcessFrames()} {typeof(T).Name}");
            if (!card.TryManualPlay(aim)) throw new InvalidOperationException("Could not play " + card.Id);
            await WaitFor(() => CombatManager.Instance.History.Entries.OfType<CardPlayFinishedEntry>()
                .Any(e => e.CardPlay.Card == card), "played " + card.Id);
            await Hold(1.36);
        }

        ReportLine("VIDEO_BEGIN " + Engine.GetProcessFrames());
        await Play<DefendPippi>();
        Check("Native shield during the dedicated block pose", trace.Block, 1);
        await Play<Warmup>();
        Check("Native BPM on Warmup", trace.Applied.Count(x => x.Target == me && x.Power == typeof(BpmPower)), 1);
        await Play<AimLock>(target);
        Check("Native Artifact and the worn seal", trace.Applied.Count(x => x.Target == me && x.Power == typeof(ArtifactPower)), 1);
        await Play<HiddenMod>();
        Check("Native Intangible on Hidden", trace.Applied.Count(x => x.Target == me && x.Power == typeof(IntangiblePower)), 1);
        Check("Native buff particles", trace.Buff >= 3 ? 1 : 0, 1);
        int flashes = trace.Flash;
        await CreatureCmd.Damage(context, me, 12, ValueProp.Move | ValueProp.Unblockable, target, null, null);
        await Hold(1.45);
        Check("Native trigger while Hidden reacts", trace.Flash > flashes ? 1 : 0, 1);
        int removals = trace.Removal;
        await PowerCmd.Remove(me.GetPower<IntangiblePower>()!);
        await Hold(1.42);
        Check("Native removal on losing Intangible", trace.Removal > removals ? 1 : 0, 1);
        ReportLine("VIDEO_END " + Engine.GetProcessFrames());
    }

    private sealed class NativePowerTrace : IDisposable
    {
        private readonly SceneTree _tree = (SceneTree)Engine.GetMainLoop();
        public List<(Creature Target, Type Power)> Applied { get; } = [];
        public int Buff, Debuff, Flash, Removal, Block;

        public NativePowerTrace() => _tree.NodeAdded += OnAdded;
        public void Dispose() => _tree.NodeAdded -= OnAdded;
        private void OnAdded(Node node)
        {
            string detail = "";
            switch (node)
            {
                case NPowerAppliedVfx:
                    var power = (PowerModel)AccessTools.Field(typeof(NPowerAppliedVfx), "_power").GetValue(node)!;
                    Applied.Add((power.Owner, power.GetType()));
                    detail = power.GetType().Name + " " + power.Owner.Monster?.Id.Entry;
                    break;
                case NPowerAppliedBuffVfx: Buff++; break;
                case NPowerAppliedDebuffVfx: Debuff++; break;
                case NPowerFlashVfx: Flash++; break;
                case NPowerRemovedVfx: Removal++; break;
                default:
                    if (!node.SceneFilePath.EndsWith("/vfx_block.tscn", StringComparison.Ordinal)) return;
                    Block++;
                    break;
            }
            ReportLine($"NATIVE {Engine.GetProcessFrames()} {node.GetType().Name} {detail} {node.SceneFilePath}");
        }
    }
}
