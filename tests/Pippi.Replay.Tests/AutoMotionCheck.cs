using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using Pippi.PippiCode.Cards;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        private async Task VerifyAutoMotion(bool light, bool fast, Node2D rig, GodotObject play, GodotObject bones, SceneTree clock)
        {
            await CardPileCmd.RemoveFromCombat(State.AllCards.ToArray(), skipVisuals: true);
            List<CardModel> queued = [
                await Add<DefendPippi>(PileType.Draw),
                await Add<Overaim>(PileType.Draw),
                await Add<HitSound>(PileType.Draw),
                await Add<TouchDeviceMod>(PileType.Draw)
            ];
            if (!light)
            {
                queued.Add(await Add<StrikePippi>(PileType.Discard));
                queued.Add(await Add<DefendPippi>(PileType.Exhaust));
                if (fast) queued.Add(await Add<AutoMod>());
            }
            CardModel[] templates = [];
            if (light)
            {
                // Add high-cost cards only to the run deck. The draw pile above is a decoy.
                var run=player.RunState;
                var taps=run.CreateCard<TouchDeviceMod>(player);
                CardCmd.Upgrade(taps);
                var ange=run.CreateCard<AngeDuBlancPur>(player);
                CardCmd.Upgrade(ange);
                await CardPileCmd.Add([run.CreateCard<AutoMod>(player),taps,run.CreateCard<SoundChimera>(player),
                    ange,run.CreateCard<FullScreenJump>(player)],PileType.Deck);
                templates=player.Deck.Cards.Where(c=>c is not AutoMod)
                    .OrderByDescending(c=>c.EnergyCost.Canonical).Take(fast?3:4).ToArray();
            }
            var deck=player.Deck.Cards.ToArray();
            var start=CombatManager.Instance.History.CardPlaysStarted.Count();
            var auto = await Add<AutoMod>(upgrade: light && !fast);
            int block = Owner.Block, hp = Combat.HittableEnemies.Sum(e => e.CurrentHp);
            int token = -1, releases = 0, catches = 0, pulses = 0, interruptions = 0;
            int writing = 0, openHands = 0, pauses = 0, longestPause = 0;
            bool airborne = false, finished = false;
            Vector2 previous = default;
            float travel = 0;
            void Probe()
            {
                var id = play.Get("id").AsStringName().ToString();
                bool held = rig.Call("is_auto_active").AsBool();
                if (held)
                {
                    int current = rig.Get("_skill_id").AsInt32();
                    if (token < 0) token = current;
                    if (finished || token != current || id != "auto_mod" ||
                        rig.Get("_signature").AsGodotObject().Get("kind").AsInt32() != 0 ||
                        rig.Get("_power_card").AsGodotObject().Get("kind").AsInt32() != 0 ||
                        rig.HasNode("TouchDeviceTablet"))
                        interruptions++;
                }
                else if (token >= 0) finished = true;
                if (id != "auto_mod") return;
                pulses = Math.Max(pulses, play.Get("auto_cards").AsInt32());
                bool air = bones.Get("afloat").AsBool();
                if (air && !airborne) releases++;
                if (!air && airborne) catches++;
                airborne = air;
                if (!held || play.Get("tick").AsSingle() < 21) return;
                var nib = bones.Get("data").AsGodotDictionary()["nib"].AsVector2();
                if (writing > 0)
                {
                    float distance = previous.DistanceTo(nib);
                    travel += distance;
                    pauses = distance < .001f ? pauses + 1 : 0;
                    longestPause = Math.Max(pauses, longestPause);
                }
                if (bones.Get("palms").AsSingle() > .99f) openHands++;
                writing++;
                previous = nib;
            }
            clock.ProcessFrame += Probe;
            try
            {
                await Play(auto);
                await clock.ToSignal(clock.CreateTimer(1.45), SceneTreeTimer.SignalName.Timeout);
            }
            finally { clock.ProcessFrame -= Probe; }
            int blocked = Owner.Block - block, damage = hp - Combat.HittableEnemies.Sum(e => e.CurrentHp);
            if(light)
            {
                foreach(var card in queued)
                    Check("Draw pile unchanged "+card.Id,Plays(card)==0 && card.Pile?.Type==PileType.Draw?1:0,1);
                queued=CombatManager.Instance.History.CardPlaysStarted.Skip(start).Select(e=>e.CardPlay.Card)
                    .Where(c=>c!=auto).ToList();
                ReportLine("AUTO played "+string.Join(", ",queued.Select(c=>c.Title)));
                Check("Deck size and order retained",player.Deck.Cards.SequenceEqual(deck)?1:0,1);
                Check("Duplicate count",queued.Count,templates.Length);
                Check("Deck order and upgrades",queued.Select(c=>(c.Id,c.IsUpgraded))
                    .SequenceEqual(templates.Select(c=>(c.Id,c.IsUpgraded)))?1:0,1);
                Check("Permanent originals remain untouched",templates.All(c=>Plays(c)==0&&c.Pile?.Type==PileType.Deck)?1:0,1);
                Check("Copies vanish",queued.All(c=>c.IsDupe && c.Pile==null)?1:0,1);
                Check("No recursive Auto",queued.Any(c=>c is AutoMod)?1:0,0);
                Check("Auto deletes itself",auto.Pile==null?1:0,1);
            }
            ReportLine($"AUTO child={queued.Count} pulses={pulses} token={token} interruptions={interruptions} release={releases} catch={catches} writing={writing} open={openHands} travel={travel:F2} longestPause={longestPause} block={blocked} damage={damage}");
            // A second Auto resolves the eligible piles before the outer queue
            // continues. Hit Sound leaves the piles as a power. Both Autos delete.
            foreach (var card in queued)
            {
                int expected = !light && fast && card is not (AutoMod or HitSound) ? 2 : 1;
                Check("played " + card.Id, Plays(card), expected);
            }
            Check("automatic attacks", damage > 0 ? 1 : 0, 1);
            Check("automatic block", blocked > 0 ? 1 : 0, 1);
            Check("Auto cues", pulses, queued.Sum(Plays));
            Check("Auto interruptions", interruptions, 0);
            Check("pen releases", releases, 1);
            Check("pen catches", catches, 1);
            Check("continuous drawing", openHands > 0 && travel > 8 && longestPause < 3 ? 1 : 0, 1);
            Check("Auto released", finished && !rig.Call("is_auto_active").AsBool() ? 1 : 0, 1);
            Check("pen home", bones.Get("air_prop").AsBool() ? 0 : 1, 1);
        }
    }
}
