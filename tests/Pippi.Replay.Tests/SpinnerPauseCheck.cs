using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        private async Task CheckSpinnerPause()
        {
            void Yes(string name,bool value)=>Check(name,value?1:0,1);
            bool Active(PowerModel power)=>Combat.IterateHookListeners().Contains(power);
            Task Hit(int amount=1)=>CreatureCmd.Damage(_context,new[]{Enemy},amount,
                ValueProp.Unpowered|ValueProp.Unblockable,Owner,null,null);
            async Task Hits(int count)
            {
                for (int i=0;i<count;i++) await Hit();
            }
            async Task Rise()
            {
                await Hit(5000);
                await AdvanceBalance();
            }
            await CreatureCmd.SetMaxHp(Owner,2000);
            await CreatureCmd.Heal(Owner,2000);
            await AdvanceBalance();
            await Rise();
            await Rise();
            Yes("Real phase 3",Enemy.HasPower<PpySpinnerPower>());
            await EmptyHand();
            foreach (var other in Owner.Powers.Where(p=>p is not (ComboPower or BpmPower)).ToArray())
                await PowerCmd.Remove(other);
            // Stay below the 200 Combo and 240 BPM milestones. Reaching either
            // would inject a real Strength or Dexterity candidate into this roll.
            SetReviewedCombo(131);
            await Tempo29(190);
            Yes("Only resource powers",Owner.Powers.All(p=>p is ComboPower or BpmPower));
            await Hits(10);
            Check("Meters alone, Combo kept",ComboAmount,131);
            Check("Meters alone, BPM kept",Bpm,190);
            Yes("Both meters still listening",Owner.Powers.All(Active));
            var echo=await PowerCmd.Apply<ChimeraPower>(_context,Owner,2,Owner,null);
            await Hits(9);
            Yes("Nine hits do not touch Chimera",Active(echo!));
            await Hit();
            Yes("Only Chimera muted",!Active(echo!) && Owner.Powers.Count(p=>!Active(p))==1);
            Check("Both stacks survive",Owner.GetPowerAmount<ChimeraPower>(),2);
            await Frames148(4);
            var hud=((SceneTree)Engine.GetMainLoop()).Root;
            Label? Indicator()=>hud.FindChildren("PippiSpinnerPause","",true,false).OfType<Label>()
                .FirstOrDefault(n=>n.GetParent() is NPower row && row.Model==echo);
            Yes("Pause countdown visible",Indicator()?.Text=="3");
            await Play<Circles>();
            await Play<Quaver>();
            int hp=Enemy.CurrentHp;
            var strike=await Play<StrikePippi>();
            Check("No bonus from a paused chart",hp-Enemy.CurrentHp,strike.DynamicVars.Damage.IntValue);
            await PowerCmd.Apply<ChimeraPower>(_context,Owner,1,Owner,null);
            Yes("New stack remains on the same muted instance",Owner.GetPower<ChimeraPower>()==echo &&
                echo!.Amount==3 && !Active(echo));
            var weak=await PowerCmd.Apply<WeakPower>(_context,Owner,1,Enemy,null);
            weak!.SkipNextDurationTick=false;
            await Hits(10);
            Yes("Next lap mutes Weak, never rerolls Chimera",!Active(weak) && !Active(echo!));
            var strength=await PowerCmd.Apply<StrengthPower>(_context,Owner,4,Owner,null);
            await Hits(10);
            Yes("Native buff paused",!Active(strength!));
            hp=Enemy.CurrentHp;
            await Play<StrikePippi>();
            Check("Paused Strength and Weak both inactive",hp-Enemy.CurrentHp,strike.DynamicVars.Damage.IntValue);
            await PowerCmd.Remove(strength!);
            var fresh=await PowerCmd.Apply<StrengthPower>(_context,Owner,2,Owner,null);
            Yes("Fresh application active after removal",Active(fresh!));
            await PowerCmd.Remove(fresh!);
            var marathon=await PowerCmd.Apply<MarathonBlockPower>(_context,Owner,6,Owner,null);
            await Hits(10);
            Yes("Marathon muted",!Active(marathon!));
            await Rise();
            Yes("Phase 4 does not release it",Enemy.HasPower<PpyDeveloperPower>() && !Active(echo!));
            Yes("Weak expired while paused",!Owner.HasPower<WeakPower>());
            for(int turn=1;turn<=3;turn++)
            {
                Yes("Inactive on full turn "+turn,!Active(echo!));
                Yes("Correct counter "+turn,Indicator()?.Text==(4-turn).ToString());
                Check("Marathon ticks while paused "+turn,marathon!.Amount,6-turn);
                Check("No block from muted Marathon "+turn,Owner.Block,0);
                await AdvanceBalance();
            }
            await Frames148(4);
            Yes("Restored before fourth turn",Active(echo!) && Indicator()==null);
            Yes("Same instance and stacks",Owner.GetPower<ChimeraPower>()==echo && echo!.Amount==3);
            Check("Marathon resumes with remaining turns",marathon!.Amount,2);
            Check("Restored Marathon pays out immediately",Owner.Block,9);
            Yes("Expired debuff not resurrected",!Owner.HasPower<WeakPower>() || Owner.GetPower<WeakPower>()!=weak);
            await EmptyHand();
            foreach(var effect in Owner.Powers.OfType<WeakPower>().ToArray()) await PowerCmd.Remove(effect);
            await Play<Circles>();
            await Play<Quaver>();
            hp=Enemy.CurrentHp+Enemy.Block;
            await Play<StrikePippi>();
            Yes("Restored bonus hits",hp-Enemy.CurrentHp-Enemy.Block>=4*strike.DynamicVars.Damage.IntValue);
        }
    }
}
