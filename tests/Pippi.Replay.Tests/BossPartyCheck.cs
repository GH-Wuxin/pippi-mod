using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Monsters;
using Pippi.PippiCode.Powers;

public static partial class ReplayCheck
{
    // All seats run this script. Card plays and end-turn requests use the game's
    // action queue. Fixture setup and fixed damage are identical on every peer.
    private static async Task CheckBossParty(RunState run,Player me,string scenario,Func<string,Task> barrier)
    {
        Engine.TimeScale=5;
        var manager=RunManager.Instance;
        int seats=run.Players.Count;
        bool chirou=scenario=="chirou";
        await barrier("started");
        if (!chirou)
        {
            var fourth=(ActModel)AccessTools.Method(typeof(PippiFourthAct),"ForRun").Invoke(null,null)!;
            AccessTools.PropertySetter(typeof(RunState),nameof(RunState.Acts)).Invoke(run,[run.Acts.Append(fourth).ToArray()]);
        }
        await manager.EnterAct(chirou?1:3,false);
        foreach (var member in run.Players)
        {
            await CreatureCmd.SetMaxHp(member.Creature,5000);
            await CreatureCmd.Heal(member.Creature,5000);
        }
        if (seats>4)
        {
            var owner=run.Players.Last();
            await RelicCmd.Obtain<DanTrial>(owner);
            var trial=owner.GetRelic<DanTrial>()!;
            var vote=(MegaCrit.Sts2.Core.Localization.LocString)AccessTools.Method(typeof(DanTrial),"VoteDetails")
                .Invoke(null,[run,new[]{trial}])!;
            var lines=vote.GetFormattedText().Split('\n');
            Check("expanded rematch prompt rows",lines.Length,4);
            Check("last seat gets double rewards",lines.Any(line=>line.Contains(seats.ToString()) && line.Contains("×2"))?1:0,1);
            Check("all other seats shown",lines.Any(line=>line.Contains(string.Join(", ",Enumerable.Range(1,seats-1))) && line.Contains("×1"))?1:0,1);
            var color=AccessTools.Method(ModType("Character.PartyVisuals"),"SeatColor");
            Check("different multiplayer cursor colors",Enumerable.Range(0,seats)
                .Select(i=>((Color)color.Invoke(null,[i])!).ToHtml()).Distinct().Count(),seats);
        }
        await barrier("map");
        EncounterModel encounter=chirou?ModelDb.Encounter<ChirouFight>():ModelDb.Encounter<PpyEncounter>();
        await manager.EnterRoomDebug(RoomType.Boss,MapPointType.Boss,encounter.ToMutable(),false);
        await WaitFor(()=>me.PlayerCombatState?.Phase==PlayerTurnPhase.Play,"party combat ready");
        var combat=me.Creature.CombatState!;
        var boss=combat.Enemies.Single();
        var ctx=new ThrowingPlayerChoiceContext();
        int round=0;
        int Hp(int solo)=>(int)(solo*seats*(chirou?1.2m:1.3m));
        int Guard(int solo)=>seats==2?solo*2:Hp(solo);
        Check("roster",combat.Players.Count,seats);
        Check("act index",run.CurrentActIndex,chirou?1:3);
        Check("native boss health",boss.MaxHp,Hp(chirou?416:300));

        async Task Turn(string move)
        {
            Check("move "+move,boss.Monster!.NextMove.Id==move?1:0,1);
            int turn=me.PlayerCombatState!.TurnNumber;
            await barrier("before-"+(++round));
            manager.ActionQueueSynchronizer.RequestEnqueue(new EndPlayerTurnAction(me,turn));
            await WaitFor(()=>me.PlayerCombatState!.TurnNumber>turn &&
                me.PlayerCombatState.Phase==PlayerTurnPhase.Play,"next turn "+move);
            await barrier("after-"+round);
        }
        Task Hurt(Creature dealer,int n)=>CreatureCmd.Damage(ctx,new[]{boss},n,
            ValueProp.Unpowered|ValueProp.Unblockable,dealer,null,null);
        if (chirou)
        {
            await Turn("DON_MOVE");await Turn("RIM_MOVE");await Turn("CUT_MOVE");
            Check("first cut scales once",boss.Block,Guard(50));
            await CreatureCmd.SetCurrentHp(boss,boss.MaxHp-Hp(60));
            var chart=(Chirou)boss.Monster!;
            var next=AccessTools.Method(typeof(Chirou),"NextFor");
            bool Done(Player p)=>next.Invoke(chart,[p.NetId])==null;
            var notes=new List<CardModel>();
            foreach(var member in run.Players)
            {
                await PlayerCmd.GainEnergy(4,member);
                for(int i=0;i<4;i++)
                {
                    CardModel c=i==1?combat.CreateCard<DefendPippi>(member):combat.CreateCard<StrikeIronclad>(member);
                    await CardPileCmd.AddGeneratedCardToCombat(c,PileType.Hand,member);
                    if(member==me)notes.Add(c);
                }
            }
            await barrier("notes");
            async Task Play(CardModel c)
            {
                var a=new PlayCardAction(c,c.Type==CardType.Attack?boss:null);
                manager.ActionQueueSynchronizer.RequestEnqueue(a);
                // A client receives a reconstructed action from the host.
                // Observe the authoritative card, not the original request object.
                await WaitFor(()=>c.Pile?.Type==PileType.Discard || a.State.ToString()=="Canceled","party note");
                Check("manual note",c.Pile?.Type==PileType.Discard?1:0,1);
            }
            bool last=me.NetId==(ulong)seats;
            foreach(var note in notes.Take(last?3:4))await Play(note);
            await WaitFor(()=>run.Players.Take(seats-1).All(Done),"other charts complete");
            await barrier("one-left");
            Check("last seat still required",boss.HasPower<GemJudgementPower>()?1:0,1);
            await barrier("verified-last");
            if(last)await Play(notes[3]);
            await WaitFor(()=>!boss.HasPower<GemJudgementPower>(),"all charts complete");
            await barrier("complete");
            int before=boss.CurrentHp;
            await Turn("FACET_MOVE");
            Check("one shared perfect heal",boss.CurrentHp-before,Hp(30));
            await CreatureCmd.SetCurrentHp(boss,boss.MaxHp/2);
            await Turn("DON_MOVE");await Turn("RIM_MOVE");await Turn("CUT_MOVE");
            Check("second cut scales once",boss.Block,Guard(100));
            before=boss.CurrentHp;
            await Turn("FACET_MOVE");
            Check("unfinished charts do not heal",boss.CurrentHp,before);
        }
        else
        {
            var dealer=run.Players[0].Creature;
            await Turn("WARMUP");await Turn("CALIBRATE");
            Check("calibrate block",boss.Block,Guard(30));
            await Hurt(dealer,100000);
            await Turn("RISE");
            Check("Reading present",boss.HasPower<PpyReadingPower>()?1:0,1);
            var firstCard=combat.CreateCard<DefendPippi>(run.Players[0]);
            var lastCard=combat.CreateCard<DefendPippi>(run.Players.Last());
            await CardPileCmd.AddGeneratedCardToCombat(firstCard,PileType.Hand,run.Players[0]);
            await CardPileCmd.AddGeneratedCardToCombat(lastCard,PileType.Hand,run.Players.Last());
            await barrier("reading");
            if(me==run.Players[0])
                manager.ActionQueueSynchronizer.RequestEnqueue(new PlayCardAction(firstCard,null));
            await WaitFor(()=>firstCard.Pile?.Type==PileType.Discard,"first seat plays");
            Check("Reading raises first seat's cost",firstCard.EnergyCost.GetWithModifiers(CostModifiers.All),2);
            Check("Reading leaves last seat alone",lastCard.EnergyCost.GetWithModifiers(CostModifiers.All),1);
            await Turn("TIMING_STREAM");await Turn("TIMING_HEAVY");await Turn("ENERGY_DOWN");
            Check("slow beat block",boss.Block,Guard(40));
            await Hurt(dealer,100000);
            await Turn("RISE");
            Check("spinner max HP",boss.MaxHp,Hp(500));
            Check("no numeric hint",boss.GetPower<PpySpinnerPower>()!.DisplayAmount,0);
            await Turn("SPIN_ACCELERATE");
            for(int i=0;i<9;i++)await Hurt(run.Players[i%seats].Creature,1);
            string[] Effects(Player p)=>p.Creature.Powers.Select(power=>power.Id.Entry+"="+power.DisplayAmount).ToArray();
            var counts=run.Players.Select(Effects).ToArray();
            await Hurt(run.Players.Last().Creature,1);
            for(int i=0;i<seats;i++)
            {
                var after=Effects(run.Players[i]);
                ReportLine($"SPIN {i} [{string.Join(",",counts[i])}] -> [{string.Join(",",after)}]");
                var changed=counts[i].Except(after).ToArray();
                Check("shared lap removes or resets one effect per player "+i,changed.Length,1);
                if(changed.Any(s=>s.StartsWith("PIPPI-BPM_POWER=")))
                    Check("BPM meter survives",run.Players[i].Creature.GetPowerAmount<BpmPower>(),120);
                if(changed.Any(s=>s.StartsWith("PIPPI-COMBO_POWER=")))
                    Check("Combo meter survives",run.Players[i].Creature.GetPower<ComboPower>()?.DisplayAmount??-1,0);
            }
            await Turn("SPIN_WILD");await Turn("SPIN_HEAVY");
            await Hurt(dealer,100000);
            await Turn("RISE");await Turn("DEV_STREAM");
            await Hurt(dealer,Hp(200));
            int before=boss.CurrentHp;
            await Turn("DEV_RECOVER");
            Check("single shared heal",boss.CurrentHp-before,(int)Math.Ceiling(boss.MaxHp*.15m));
            Check("Artifact scales once",boss.GetPowerAmount<ArtifactPower>(),6*seats);
            Check("Ritual stays at one",boss.GetPowerAmount<RitualPower>(),1);
            await Turn("DEV_HEAVY");
        }
        await barrier("passed");
    }
}
