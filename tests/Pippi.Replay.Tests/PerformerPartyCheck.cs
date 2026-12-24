using BaseLib.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Cards;

public static partial class ReplayCheck
{
    // Every peer checks the same action queue, including plays it did not submit.
    // The transport in DanTrialPartyCheck uses local files and no Steam session.
    private static async Task CheckPerformerParty(RunState run, Player me, Func<string,Task> barrier, bool light)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        var manager = RunManager.Instance;
        Engine.TimeScale = 2.2;
        await barrier("started");
        await manager.EnterRoomDebug(RoomType.Monster, MapPointType.Monster, ModelDb.Encounter<BowlbugsWeak>().ToMutable(), false);
        await WaitFor(() => run.Players.All(p => p.PlayerCombatState?.Phase == PlayerTurnPhase.Play), "party turn");
        var combat = me.Creature.CombatState!;
        var enemy = combat.HittableEnemies.First();
        foreach (var mob in combat.HittableEnemies.ToArray())
        {
            await CreatureCmd.GainMaxHp(mob, 9000);
            await CreatureCmd.Heal(mob, 9000);
        }
        var actors = run.Players.Select(p =>
            ((Node2D)p.Creature.GetCreatureNode()!.Body!).GetNode<Node2D>("Stylus/Pippi")).ToArray();
        var plays = actors.Select(n=>n.Get("play").AsGodotObject()).ToArray();
        var bones = actors.Select(n=>n.Get("rig").AsGodotObject()).ToArray();
        var seen = actors.Select(_=>new HashSet<string>()).ToArray();
        var away = actors.Select(_=>new HashSet<string>()).ToArray();
        Check("independent skeletons", bones.Select(b=>b.GetInstanceId()).Distinct().Count(), run.Players.Count);
        Check("independent controllers", plays.Select(p=>p.GetInstanceId()).Distinct().Count(), run.Players.Count);
        int wrongMode = 0, wrongSeats = 0;
        var directions = actors.Select(actor => actor.Get("direction").AsGodotObject()).ToArray();
        var teamFx = new HashSet<string>();
        var maxima = new Dictionary<string,float>();
        var relays = actors.Select(actor => actor.Get("relay").AsGodotObject()).ToArray();
        var relayOwners = new HashSet<int>();
        bool crownPass = false;
        void ReadPoses()
        {
            for (int i = 0; i < actors.Length; i++)
            {
                var power = relays[i].Get("s").AsSingle();
                if (power >= .62f)
                {
                    teamFx.Add("collab");
                    relayOwners.Add(i);
                    maxima["collab"] = Math.Max(power, maxima.GetValueOrDefault("collab"));
                    if (relays[i].Get("seats").AsInt32() != actors.Length) wrongSeats++;
                }
                var key = plays[i].Get("id").AsStringName().ToString();
                if (key.Length == 0) continue;
                if (plays[i].Get("light").AsBool() != light) wrongMode++;
                if (seen[i].Add(key)) ReportLine($"POSE {i+1} {key}");
                if (bones[i].Get("afloat").AsBool())
                    away[i].Add(key);
                float opacity = directions[i].Get("weight").AsSingle();
                maxima[key] = Math.Max(opacity, maxima.GetValueOrDefault(key));
                if (opacity < .62f) continue;
                if (key is "spectate" or "mutual" or "multiplayer" or "ready" or "tag_co_op")
                {
                    teamFx.Add(key);
                    if (plays[i].Get("participants").AsInt32() != actors.Length) wrongSeats++;
                }
                if (key == "host_rotate" && i == actors.Length - 1 &&
                    bones[i].Get("stowed").AsSingle() > .9f && !bones[i].Get("afloat").AsBool())
                    crownPass = true;
            }
        }
        async Task Wait(double secs) => await tree.ToSignal(tree.CreateTimer(secs), SceneTreeTimer.SignalName.Timeout);
        int step = 0;
        async Task Send<T>(int index) where T : CardModel
        {
            var caster = run.Players[index];
            var other = run.Players[(index + 1) % run.Players.Count];
            // Standard Combo can refill a hand during Collab. Make room for
            // the next fixture card identically on all peers.
            foreach (var held in caster.PlayerCombatState!.Hand.Cards.ToArray())
                await CardPileCmd.Add(held, PileType.Discard);
            var card = combat.CreateCard<T>(caster);
            var key = card.Id.Entry.RemovePrefix().ToLowerInvariant();
            var phase = $"card-{step++}-{key}";
            await PlayerCmd.GainEnergy(4, caster);
            var added = await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, caster);
            if (!added.success || card.Pile?.Type != PileType.Hand) throw new Exception("Could not deal " + key);
            var target = card.TargetType switch {
                TargetType.AnyEnemy => enemy,
                TargetType.AnyAlly => other.Creature,
                _ => null
            };
            await barrier(phase);
            if (caster == me)
                manager.ActionQueueSynchronizer.RequestEnqueue(new PlayCardAction(card, target));
            await WaitFor(() => card.Pile?.Type is not (PileType.Hand or PileType.Play) &&
                    CombatManager.Instance.History.CardPlaysStarted.Any(e=>e.CardPlay.Card==card), "played " + key);
            await Wait(.26);
            Check("seat " + (index+1) + " " + key, seen[index].Contains(key) ? 1 : 0, 1);
            if (card is PartyCard)
                Check("only the caster used " + key, seen.Count(set=>set.Contains(key)), 1);
            await barrier(phase + "-done");
        }
        tree.ProcessFrame += ReadPoses;
        try
        {
            await barrier("onstage");
            int last = run.Players.Count - 1;
            await Send<Spectate>(0);
            await Send<Mutual>(last);
            await Send<Overaim>(last);
            await Send<RepeatSlider>(0);
            await Send<Collab>(0);
            await Send<Multiplayer>(last);
            await Send<Ready>(0);
            if (last > 1)
                for (int i = 1; i < last; i++) await Send<HandSpeed>(i);
            await Send<HostRotate>(last);
            await Send<TagCoOp>(0);
            await Wait(2.6);
            Check("no mode changes", wrongMode, 0);
            Check("all players acted", seen.Count(set=>set.Count>0), actors.Length);
            Check("only one slider owner", away.Count(set=>set.Contains("repeat_slider")), 1);
            Check("only one Overaim owner", away.Count(set=>set.Contains("overaim")), 1);
            Check("crown passed with the pen stowed", crownPass ? 1 : 0, 1);
            ReportLine($"PARTY PEAKS {string.Join(", ", maxima.Select(p=>$"{p.Key}={p.Value:F2}"))}");
            Check("only the caster owns the collab effect", relayOwners.SetEquals([0]) ? 1 : 0, 1);
            Check("collab released", relays.Count(r=>r.Get("running").AsBool()), 0);
            Check("party effects observed", teamFx.Count, 6);
            Check("correct local seat counts", wrongSeats, 0);
            Check("all controllers idle", plays.Count(p=>!p.Call("active").AsBool()), actors.Length);
            Check("no external pens left", bones.Count(b=>b.Get("air_prop").AsBool()), 0);
            ReportLine($"PERFORMER PARTY seats={seen.Length} mode={(light ? "Light" : "normal")} actions={step} hp={enemy.CurrentHp}");
            await barrier("verified");
        }
        finally { tree.ProcessFrame -= ReadPoses; }
    }
}
