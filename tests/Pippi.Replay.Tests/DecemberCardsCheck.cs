using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        private void SetReviewedCombo(int value)
        {
            var type = ModType("Character.PippiFight");
            var fight = AccessTools.Method(type, "For").Invoke(null, [Owner]);
            AccessTools.Property(type,"Combo").SetValue(fight,value);
        }

        internal async Task VerifyDecemberCards(bool light)
        {
            void Yes(string label,bool value) => Check(label,value?1:0,1);
            await CreatureCmd.GainMaxHp(Owner,200);
            await CreatureCmd.GainMaxHp(Enemy,2000);
            await CreatureCmd.Heal(Enemy,2000);
            await EmptyHand();
            await PowerCmd.Remove<StrengthPower>(Owner);
            await PowerCmd.Remove<WeakPower>(Owner);
            SetReviewedCombo(0);
            foreach(bool upgraded in new[]{false,true})
            {
                if(Enemy.Block>0)await CreatureCmd.LoseBlock(_context,Enemy,Enemy.Block,null);
                await CreatureCmd.GainBlock(Enemy,100,ValueProp.Unpowered,null);
                int hp=Enemy.CurrentHp;
                SetReviewedCombo(0);
                var pry=await Play<PenPry>(upgraded);
                Check("Pry remaining block "+upgraded,Enemy.Block,0);
                Check("Pry hit "+upgraded,hp-Enemy.CurrentHp,light?(upgraded?40:0):(upgraded?200:100));
                ReportLine(pry.GetDescriptionForPile(PileType.Discard,Enemy));
            }

            await CreatureCmd.Heal(Owner,Owner.MaxHp);
            await EmptyHand();
            await Add<DefendPippi>(PileType.Draw);
            await Play<DiscoPrince>();
            Check("Disco draws even at full HP",State.Hand.Cards.Count,1);
            await CreatureCmd.SetCurrentHp(Owner,Owner.MaxHp-50);
            int wounded=Owner.CurrentHp;
            await Play<DiscoPrince>(upgrade:true);
            Check("Disco+ heal",Owner.CurrentHp-wounded,light?8:20);

            await EmptyHand();
            int block=Owner.Block, before=CardPp(), bpm=Bpm;
            SetReviewedCombo(0);
            var baseCard=await Add<Composure>();
            Check("Composure BPM",baseCard.DynamicVars["Bpm"].IntValue,60);
            Check("Composure Combo",baseCard.DynamicVars["Combo"].IntValue,100);
            Check("Composure pp",baseCard.DynamicVars["Pp"].IntValue,light?50:150);
            Yes("No Composure block tag",!baseCard.GainsBlock);
            await Play<Composure>(upgrade:true);
            Check("Composure+ Combo",ComboAmount,140);
            Check("Composure+ BPM",Bpm-bpm,80);
            Check("Composure+ pp",CardPp()-before,light?75:200);
            Check("Composure grants no block",Owner.Block,block);

            await EmptyHand();
            var blue=await Add<BlueZenith>();
            Check("Blue Zenith costs zero",blue.EnergyCost.Canonical,0);
            Yes("Unupgradable keyword",blue.Keywords.Contains(PippiCard.Unupgradable) && !blue.IsUpgradable);
            CardCmd.Upgrade(blue);
            Yes("No upgrade",!blue.IsUpgraded);
            var legacy=blue.ToSerializable();
            legacy.CurrentUpgradeLevel=1;
            var loaded=CardModel.FromSerializable(legacy);
            Yes("Legacy Blue Zenith+ loads as base",loaded is BlueZenith && !loaded.IsUpgraded && legacy.CurrentUpgradeLevel==1);
            foreach(int combo in new[]{999,1000,1001,0}){
                SetReviewedCombo(combo);
                Yes("Zenith manual "+combo,blue.CanPlay()==(combo>1000));
                Yes("Zenith auto "+combo,Hook.ShouldPlay(Combat,blue,out _,AutoPlayType.Default)==(combo>1000));
            }
            SetReviewedCombo(1001);
            await Play(blue);
            Check("Zenith does not spend Combo",ComboAmount,1001);
            Yes("Zenith activates",Owner.HasPower<BlueZenithPower>());

            await EmptyHand();
            int beforeHeal=Owner.CurrentHp;
            await Play<SeeYouNextTime>();
            await Play<SeeYouNextTime>(upgrade:true);
            Check("No immediate heal",Owner.CurrentHp,beforeHeal);
            Check("Stacked healing",light?Owner.GetPowerAmount<RegenPower>():Owner.GetPowerAmount<SeeYouNextTimePower>(),light?14:18);
            if(!light){
                await Owner.GetPower<SeeYouNextTimePower>()!.BeforeSideTurnStart(_context,CombatSide.Player,[Owner],Combat);
                Check("Stacked start heal",Owner.CurrentHp-beforeHeal,18);
            }
            await Play<CinemaMod>();
            await Play<CinemaMod>(upgrade:true);
            Yes("Cinema mode",light?Owner.GetPower<CinemaLightPower>()?.Amount==30:Owner.HasPower<BarricadePower>());
            await CreatureCmd.GainBlock(Owner,100,ValueProp.Unpowered,null);
            int held=Owner.Block;
            await AdvanceBalance();
            if(light){
                Check("Regen ticks and decays",Owner.GetPowerAmount<RegenPower>(),13);
                Check("Cinema cap",Owner.Block,30);
            } else {
                Yes("Normal Cinema retains over 30",Owner.Block>30 && Owner.Block<=held);
                Yes("Normal healing persists",Owner.GetPowerAmount<SeeYouNextTimePower>()==18);
            }

            await EmptyHand();
            await PowerCmd.Remove<RegenPower>(Owner);
            await PowerCmd.Remove<SeeYouNextTimePower>(Owner);
            await PowerCmd.Apply<BufferPower>(_context,Owner,2,Owner,null);
            if(Owner.Block>0)await CreatureCmd.LoseBlock(_context,Owner,Owner.Block,null);
            var song=await Add<TheUnforgiving>(upgrade:true);
            Yes("Retain and delete",song.Keywords.Contains(CardKeyword.Retain) && song.Keywords.Contains(PippiCard.Delete));
            Check("Unforgiving+ cost",song.EnergyCost.GetWithModifiers(CostModifiers.All),1);
            ReportLine("SHELL "+song.GetDescriptionForPile(PileType.Hand,null)+" "+Tips(song.HoverTips));
            Yes("Shell tooltip uses the actual limit",Tips(song.HoverTips).Contains(light?"[blue]1[/blue]":"[blue]0[/blue]"));
            var guard=await PowerCmd.Apply<UnforgivingShellPower>(_context,Owner,1,Owner,song,silent:true)
                ?? throw new InvalidOperationException("No shell");
            Check("Shell cap",guard.DisplayAmount,light?1:0);
            Yes("Uses native icon",guard.IconPath==ModelDb.Power<HardenedShellPower>().IconPath && guard.Icon!=null);
            ReportLine("SHELL POWER "+Tips(guard.HoverTips));
            await PowerCmd.Remove<BufferPower>(Owner);
            int health=Owner.CurrentHp;
            for(int i=0;i<5;i++)
                await CreatureCmd.Damage(_context,Owner,20,ValueProp.Unblockable|ValueProp.Unpowered,Enemy);
            Check("Five hits share one cap",health-Owner.CurrentHp,light?1:0);
            Check("Spent shell reads zero",guard.DisplayAmount,0);
            await guard.BeforeSideTurnStart(_context,CombatSide.Enemy,[Enemy],Combat);
            Check("Budget resets for enemy side",guard.DisplayAmount,light?1:0);
            await PowerCmd.Apply<BufferPower>(_context,Owner,2,Owner,null);
            await PowerCmd.Apply<HardenedShellPower>(_context,Owner,50,Owner,null);
            int turn=State.TurnNumber;
            await Play(song);
            await WaitFor(()=>State.TurnNumber>turn && State.Phase==PlayerTurnPhase.Play,"Unforgiving ends turn");
            Yes("Temporary shell expired",!Owner.HasPower<UnforgivingShellPower>());
            Yes("Native shell preserved",Owner.GetPowerAmount<HardenedShellPower>()==50);
            Yes("Existing Buffer not removed by expiry",Owner.HasPower<BufferPower>());

            await EmptyHand();
            var cards=new List<CardModel>();
            foreach(var pile in new[]{PileType.Hand,PileType.Draw,PileType.Discard,PileType.Exhaust}){
                var card=await Add<StrikePippi>(pile);
                card.BaseReplayCount=1;
                cards.Add(card);
            }
            await Play<HarumachiClover>(upgrade:true);
            foreach(var card in cards)Check("Clover "+card.Pile!.Type,card.BaseReplayCount,light?2:3);
            Check("Clover+ timer",Owner.GetPowerAmount<HarumachiCloverPower>(),4);
            Check("Later card unchanged",(await Add<StrikePippi>()).BaseReplayCount,0);
        }
    }
}
