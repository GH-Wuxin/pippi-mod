using MegaCrit.Sts2.Core.Localization;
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
    protected override IEnumerable<MegaCrit.Sts2.Core.HoverTips.IHoverTip> ExtraHoverTips=>[ManualPlayTip.Create()];
    private RattleOni? Monster => IsMutable && Owner?.CombatState!=null ? Owner.Monster as RattleOni : null;
    public override LocString Title => Monster?.Beat.Tangled==true ? new("powers",Id.Entry+".tiedTitle") : base.Title;
    protected override string SmartDescriptionLocKey => Monster?.Beat is { } p ?
        Id.Entry+(p.Tangled?".tied":p.Next(LocalContext.GetMe(Owner.CombatState!)?.NetId??0) switch {
            DrumSide.Red=>".attack", DrumSide.Blue=>".skill", _=>".smartDescription"}) : base.SmartDescriptionLocKey;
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
    internal RattlePattern Beat {get;private set;}=new();
    private int RollHits => Drum.Strikes(Beat.Players);
    protected override void DeepCloneFields(){base.DeepCloneFields();Beat=new();}
    public override async Task AfterAddedToRoom()
    {
        Beat = new(CombatState.Players.Count);
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<AlternatingBeatsPower>(Context(),Creature,1,Creature,null);
        Sync(Stage);
    }
    internal override void Sync(Node2D? stage)
    {
        if(stage==null || !stage.IsInsideTree() || Creature.CombatState==null)return;
        ulong id=LocalContext.GetMe(CombatState)?.NetId??0;
        bool masked=FlashlightDisplay.MaskIntent(Creature);
        stage.Call("pattern",Beat.Left,Beat.Goal,(int)Beat.Next(id),Beat.Tangled,masked,0,false);
    }
    public override async Task BeforeCardPlayed(CardPlay play)
    {
        if(!Creature.IsAlive || !PippiBalance.IsManual(play))return;
        var side=play.Card.Type switch {CardType.Attack=>DrumSide.Red,CardType.Skill=>DrumSide.Blue,_=>DrumSide.Either};
        if(!Beat.Tap(play.Player.NetId,side))return;
        Stage?.Call("tap",(int)side,Beat.Tangled);
        Sync(Stage);
        await Refresh();
    }
    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var first=new MoveState(Opening,t=>Attack(t,"opening",Drum.Opening),One(Drum.Opening));
        var roll=new MoveState(Roll,async t=>{
            await Attack(t,"roll_red",Drum.Roll,RollHits,i=>i%2==0?"roll_red":"roll_blue");
            if(Creature.IsAlive)
                await CardPileCmd.AddToCombatAndPreview<Dazed>(t.Where(c=>c.IsAlive),PileType.Draw,Drum.Dazed,null,CardPilePosition.Top);
        },Many(Drum.Roll,()=>RollHits),new StatusIntent(Drum.Dazed));
        var finish=new MoveState(Finish,async t=>{
            await Attack(t,Beat.Tangled?"muffle":"thunder",Drum.Roll,Beat.Hits);
            if(Creature.IsAlive)await Gesture("unwind",[],()=>{
                Beat.Reset(); Sync(Stage); return Task.CompletedTask;
            });
        },Many(Drum.Roll,()=>Beat.Hits));
        var echo=new MoveState("EXTRA_MOVE",t=>Attack(t,"opening",Drum.Opening),One(Drum.Opening));
        first.FollowUpState=roll;roll.FollowUpState=finish;finish.FollowUpState=first;
        return new MonsterMoveStateMachine([first,roll,finish,echo],first);
    }
    public override Task AfterSideTurnStart(CombatSide side,IReadOnlyList<Creature> units,ICombatState combat)
    {
        Sync(Stage);return Task.CompletedTask;
    }
}
