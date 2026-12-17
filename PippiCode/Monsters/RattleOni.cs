using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Rooms;
using Pippi.PippiCode.Difficulty;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Monsters;

public sealed class RattleOniFight() : CustomEncounterModel(RoomType.Elite)
{
    [CustomEnum] public static EncounterTag Rattle = default;
    public override bool IsValidForAct(ActModel act) => act is Overgrowth or Underdocks;
    public override IEnumerable<EncounterTag> Tags => [Rattle];
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<RattleOni>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<RattleOni>().ToMutable(),null)];
}

public sealed class AlternatingBeatsPower : PippiPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomPackedIconPath => MainFile.ResPath + "/images/monsters/rattle/beats.png";
    public override string CustomBigIconPath => CustomPackedIconPath;
}

public sealed class RattleOni : RhythmMonster
{
    internal const string Opening = "OPENING_MOVE", Roll = "ROLL_MOVE", Finish = "FINISH_MOVE";
    internal static RattleRules Drum => new(Rules);
    protected override string Art => "rattle_oni";
    public override int MinInitialHp => Drum.Health;
    public override float DeathAnimLengthOverride => 1.13f;
    // PowerModel.SetAmount clamps to this range. Forecasts must obey the same cap.
    private const int MaxPowerAmount = 999_999_999;
    private RattlePattern? pattern;
    private bool gained;
    private int tiedStrengthLost;
    private bool Tangled => pattern?.Tangled == true;
    private int CurrentStrength => Creature.GetPowerAmount<StrengthPower>();

    private static int StrengthAfter(int before, int delta) =>
        (int)Math.Clamp((long)before + delta, -MaxPowerAmount, MaxPowerAmount);

    private static int AddLoss(int accrued, int loss) => (int)Math.Min(int.MaxValue, (long)accrued + loss);

    internal override int GainBeforeBonus(string move)
    {
        // DT/NC's extra attack doesn't use DisplayIntents: project the hovered
        // tap here too, and on the closing beat include the post-attack refund.
        var view = Local();
        if (move != Finish || gained) return view.StrengthShift;
        int before = CurrentStrength;
        int afterGain = StrengthAfter(before + view.StrengthShift, Drum.Gain);
        return StrengthAfter(afterGain, view.PendingRefund) - before;
    }

    private async Task StartCycle()
    {
        pattern = new RattlePattern(Drum.Goal,CombatState.Players.Where(p=>p.Creature.IsAlive).Select(p=>p.NetId));
        await RefundTiedStrength();
        Sync(Stage);
    }

    private async Task RefundTiedStrength()
    {
        int refund = tiedStrengthLost;
        tiedStrengthLost = 0;
        if (refund == 0 || !Creature.IsAlive || Creature.CombatState is not { } combat) return;

        // A refund reverses only our temporary loss. It is not a fresh Strength
        // grant to multiply, and must not reset Strength from other sources.
        var power = Creature.GetPower<StrengthPower>();
        int before = power?.Amount ?? 0;
        int after = StrengthAfter(before, refund);
        if (after == before) return;
        var context = Context();
        if (power == null)
        {
            power = (StrengthPower)ModelDb.Power<StrengthPower>().ToMutable();
            power.Applier = Creature;
            power.ApplyInternal(Creature, after);
        }
        else
        {
            power.SetAmount(after);
        }
        int restored = after - before;
        CombatManager.Instance.History.PowerReceived(combat, power, restored, Creature);
        await Hook.AfterPowerAmountChanged(combat, context, power, restored, Creature, null);
        if (Creature.GetPower<StrengthPower>() == power && power.ShouldRemoveDueToAmount())
            await PowerCmd.Remove(power);
    }

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await StartCycle();
        await PowerCmd.Apply<AlternatingBeatsPower>(Context(),Creature,1,Creature,null);
    }

    private DrumSide hover;
    private static DrumSide Side(CardType? type) => type switch
    {
        CardType.Attack=>DrumSide.Red, CardType.Skill=>DrumSide.Blue, _=>DrumSide.Either
    };
    internal void Aim(CardType? type)
    {
        var next=Side(type);
        if(hover==next)return;
        hover=next;
        Sync(Stage);
        _=Refresh();
    }
    private (int Pins,int Beats,DrumSide Next,int StrengthShift,int PendingRefund) Local()
    {
        if (pattern == null) return default;
        ulong id=LocalContext.GetMe(CombatState)?.NetId??0;
        var side=FlashlightDisplay.MaskIntent(Creature)||IsPerformingMove?DrumSide.Either:hover;
        var (pins,beats,next)=pattern.Preview(id,side);
        int before = CurrentStrength;
        bool untying = Tangled && pins != pattern.Goal;
        bool weakens = pattern.WeakensOnTap(id,side) && !Creature.HasPower<ArtifactPower>();
        int after = StrengthAfter(before, untying ? tiedStrengthLost : weakens ? -1 : 0);
        return (pins,beats,next,after-before,pins==pattern.Goal ? AddLoss(tiedStrengthLost, Math.Max(0,before-after)) : 0);
    }

    internal override void Sync(Node2D? stage)
    {
        if(stage==null || !stage.IsInsideTree() || pattern==null || Creature.CombatState==null)return;
        var view=Local();
        bool masked=FlashlightDisplay.MaskIntent(Creature);
        stage.Call("pattern",pattern.Goal-view.Pins,pattern.Goal,(int)view.Next,view.Pins==pattern.Goal,
            masked && Rules.White,masked?0:view.Beats,hover!=DrumSide.Either);
    }

    internal override IReadOnlyList<AbstractIntent> DisplayIntents(MoveState move)
    {
        if(pattern==null || move.Id is not (Opening or Roll or Finish))return move.Intents;
        var view=Local();
        bool tied=view.Pins==pattern.Goal;
        var intents=new List<AbstractIntent>();
        int ForecastTap(int damage) => damage + view.StrengthShift;
        if(move.Id==Opening)intents.Add(One(ForecastTap(Drum.Opening)));
        else if(move.Id==Roll)intents.Add(Many(ForecastTap(Drum.Roll),()=>Drum.Strikes));
        else
        {
            intents.Add(One(ForecastTap(Drum.Finish(tied))));
            if(Rules.White && !tied)intents.Add(One(ForecastTap(Drum.Bounce)));
        }
        if(view.Beats!=0)intents.Add(view.Beats==1?One(ForecastTap(Drum.Echo)):Many(ForecastTap(Drum.Echo),()=>view.Beats));
        if(move.Id==Roll)intents.Add(new StatusIntent(Drum.Dazed));
        if(move.Id==Finish)intents.Add(new BuffIntent());
        return intents;
    }

    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if(pattern==null || !Creature.IsAlive || !PippiBalance.IsManual(cardPlay))return;
        hover=DrumSide.Either;
        var side=Side(cardPlay.Card.Type);
        // Read the shared lock and this seat's last color before counting the tap.
        // The card that finishes tying him up, or re-ties him, does not drain Strength.
        var playerId=cardPlay.Player.NetId;
        bool wasTangled = Tangled;
        bool weakens=pattern.WeakensOnTap(playerId,side);
        if(!pattern.Tap(playerId,side))return;
        if (wasTangled && !Tangled)
        {
            await RefundTiedStrength();
        }
        else if (weakens)
        {
            int before = CurrentStrength;
            await Strength(Creature,-1);
            // Artifact, the native floor or another prevention can leave this tap
            // with no actual Strength loss. Never grant an unearned refund.
            tiedStrengthLost = AddLoss(tiedStrengthLost, Math.Max(0,before-CurrentStrength));
        }
        Stage?.Call("tap",(int)side,Tangled);
        Sync(Stage);
        await Refresh();
    }

    public override async Task AfterDeath(PlayerChoiceContext context,Creature creature,CardModel? source,
        bool wasRemovalPrevented,float deathAnimLength)
    {
        if (pattern==null || !Creature.IsAlive || creature.Player is not { } player || creature.IsAlive) return;
        bool was=Tangled;
        if (!pattern.LostPlayer(player.NetId)) return;
        Sync(Stage);
        if (!was && Tangled) await Refresh();
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var first=new MoveState(Opening,async t=>{
            await Attack(t,"opening",Drum.Opening);
            await Extras(t);
        },One(Drum.Opening));
        var roll=new MoveState(Roll,async t=>{
            await Attack(t,"roll_red",Drum.Roll,Drum.Strikes,i=>i%2==0?"roll_red":"roll_blue");
            await Extras(t);
            if(Creature.IsAlive)
                await CardPileCmd.AddToCombatAndPreview<Dazed>(t.Where(c=>c.IsAlive),PileType.Draw,Drum.Dazed,null,CardPilePosition.Top);
        },Many(Drum.Roll,()=>Drum.Strikes),new StatusIntent(Drum.Dazed));
        var finish=new MoveState(Finish,CloseCycle,new SingleAttackIntent(()=>Drum.Finish(Tangled)),new BuffIntent());
        var echo=new MoveState("EXTRA_MOVE",t=>Attack(t,"opening",Drum.Opening),One(Drum.Opening));
        first.FollowUpState=roll;roll.FollowUpState=finish;finish.FollowUpState=first;
        return new MonsterMoveStateMachine([first,roll,finish,echo],first);
    }

    private async Task Extras(IReadOnlyList<Creature> t)
    {
        if(pattern==null || !Creature.IsAlive)return;
        Creature[] Recipients(int min)=>t.Where(c=>c.IsAlive && c.Player!=null && pattern.Extra(c.Player.NetId)>=min).ToArray();
        for(int i=1;i<=2;i++)
        {
            var targets=Recipients(i);
            if(targets.Length==0 || !Creature.IsAlive)break;
            await Volley(t,new Part(Drum.Echo,1,i==1?"roll_red":"roll_blue",targets));
        }
    }

    private async Task CloseCycle(IReadOnlyList<Creature> targets)
    {
        gained=false;
        bool tangled=Tangled;
        await Attack(targets,tangled?"muffle":"thunder",Drum.Finish(tangled));
        if(Creature.IsAlive && !tangled && Rules.White)await Attack(targets,"roll_blue",Drum.Bounce);
        await Extras(targets);
        if(!Creature.IsAlive)return;
        await Gesture("unwind",[],async ()=>{
            gained=true;
            await Strength(Creature,Drum.Gain);
            // The finisher and stored extra beats have already hit at the
            // reduced Strength. Refund only now, when the knot unwinds.
            if(Creature.IsAlive)await StartCycle();
        });
    }

    public override async Task AfterSideTurnStart(CombatSide side,IReadOnlyList<Creature> units,ICombatState combat)
    {
        hover=DrumSide.Either;
        if(side==CombatSide.Player){gained=false;pattern?.NewTurn();}
        Sync(Stage);
        await Refresh();
    }
}
