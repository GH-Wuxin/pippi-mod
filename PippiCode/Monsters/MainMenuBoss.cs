using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using Pippi.PippiCode.Difficulty;
using Pippi.PippiCode.Powers;
using PippiCharacter=Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Monsters;

public sealed class MainMenuEncounter() : CustomEncounterModel(RoomType.Boss)
{
    private const string StageScene = MainFile.ResPath + "/scenes/monsters/main_menu/backstage.tscn";

    // Name the stage for the camp warmup without generating a mutable encounter.
    // The room loader deduplicates the background path when entering combat.
    public override IEnumerable<string> ExtraAssetPaths =>
        [StageScene, MainFile.ResPath + "/images/monsters/main_menu/cookie.png"];

    public override bool IsValidForAct(ActModel act) => act is Overgrowth or Underdocks;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<MainMenuBoss>()];
    protected override IReadOnlyList<(MonsterModel,string?)> GenerateMonsters() =>
        [(ModelDb.Monster<MainMenuBoss>().ToMutable(),null)];
    public override BackgroundAssets? CustomEncounterBackground(ActModel parentAct, MegaCrit.Sts2.Core.Random.Rng rng) =>
        new BaseLib.Utils.CustomBackgroundAssets("res://BaseLib/scenes/dynamic_background.tscn",
            [StageScene], null!);
    public override string BossNodePath => MainFile.ResPath+"/images/monsters/main_menu/map";
    public override string CustomRunHistoryIconPath => BossNodePath+".png";
    public override string CustomRunHistoryIconOutlinePath => BossNodePath+"_outline.png";
    public override DominionModel GetDominion() => ModelDb.Dominion<MainMenuDominion>();
}

public sealed class MainMenuDominion : FestivalDominion
{
    protected override string Key=>"MAIN_MENU_BOSS";
    public override IEnumerable<IHoverTip> ExtraHoverTips=>[HoverTipFactory.FromPower<RegenPower>()];
    private protected override Task Grant(ICombatState combat,DominionRules rules) =>
        combat.RoundNumber==1 ? GiveAll<RegenPower>(combat,rules.Regen) : Task.CompletedTask;
}

public sealed class MenuSelectionPower : PippiPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomPackedIconPath => MainFile.ResPath+"/images/monsters/main_menu/cookie.png";
    public override string CustomBigIconPath => CustomPackedIconPath;
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("Guard",0),new DynamicVar("Gain",0),new DynamicVar("Vigor",0)];
    protected override string SmartDescriptionLocKey =>
        IsMutable && Owner?.CombatState is { } combat && PippiChallengeModes.Whitecar(combat.RunState)
            ? Id.Entry+".white" : base.SmartDescriptionLocKey;
    public override Task AfterApplied(Creature? applier,CardModel? cardSource)
    {
        var r=MainMenuBoss.Values;
        DynamicVars["Guard"].BaseValue=r.Block;
        DynamicVars["Gain"].BaseValue=r.Strength;
        DynamicVars["Vigor"].BaseValue=r.Vigor;
        return Task.CompletedTask;
    }
}

public sealed class MainMenuBoss : RhythmMonster
{
    protected override string Art => "main_menu";
    public override string CustomVisualPath => MainFile.ResPath+"/scenes/monsters/main_menu/menu.tscn";
    internal static MenuRules Values => new(Rules,RunManager.Instance.DebugOnlyGetState()?.GameMode==GameMode.Dread);
    public override int MinInitialHp => Values.Health;
    public override float DeathAnimLengthOverride => 3.12f;
    private int switchedRound=-1;
    private int selections;
    private bool commented;
    private bool entered;
    internal bool CanSwitch => IsMutable && Creature.CombatState is { CurrentSide:CombatSide.Player } c &&
        Creature.IsAlive && !IsPerformingMove && switchedRound!=c.RoundNumber && MenuRules.Index(NextMove.Id)>=0;

    internal static bool DirectAttack(CardModel card) => card.Type==CardType.Attack && card.TargetType==TargetType.AnyEnemy;
    internal MoveState Shifted => (MoveState)MoveStateMachine!.States[MenuRules.Next(NextMove.Id)];

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await PowerCmd.Apply<MenuSelectionPower>(Context(),Creature,1,Creature,null);
    }

    public override Task BeforeCombatStart()
    {
        entered=true;
        SyncTempo();
        // The native combat banner sounds on this frame. Leave room for its
        // attack before the greeting, without delaying the action queue.
        var speed=SaveManager.Instance.PrefsSave.FastMode;
        // The backdrop watches this live actor, never the bestiary or the projected intent.
        Stage?.AddToGroup("pippi_osu_performer");
        Stage?.Call("enter_menu",speed==FastModeType.Normal ? .98 : speed==FastModeType.Instant ? 0 : .58,
            speed!=FastModeType.Normal);
        return Task.CompletedTask;
    }

    private void SyncTempo()
    {
        if(Creature.CombatState is not { } combat)return;
        var local=LocalContext.GetMe(combat);
        var pippi=local?.Character is PippiCharacter ? local :
            combat.Players.FirstOrDefault(p=>p.Character is PippiCharacter);
        int bpm=pippi?.Creature.GetPowerAmount<BpmPower>() ?? 120;
        // Use half-time pulses at very high BPM to keep the menu readable.
        while(bpm>240)bpm/=2;
        Stage?.Call("set_bpm",bpm);
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext context,PowerModel power,decimal amount,
        Creature? applier,CardModel? source)
    {
        if(power is BpmPower && Creature.IsAlive)SyncTempo();
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnStart(CombatSide side,IReadOnlyList<Creature> participants,ICombatState combatState)
    {
        Sync(Stage);
        return Task.CompletedTask;
    }

    internal override void Sync(Node2D? stage)
    {
        if(stage==null || !stage.IsInsideTree() || !IsMutable || Creature.CombatState==null)return;
        bool hidden=FlashlightDisplay.MaskIntent(Creature);
        bool aim=!hidden && CanSwitch && MainMenuAim.IsAiming(Creature);
        int current=MenuRules.Index(NextMove.Id);
        if(NextMove.Id==MenuRules.ExitId)current=3;
        else if(current<0)current=MenuRules.Index(Values.First);
        stage.Call("select_row",hidden?-1:current,aim,!hidden&&CanSwitch,Values.Wounds==2,!entered,hidden?0:selections);
    }

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if(!CanSwitch || cardPlay.Target!=Creature || !DirectAttack(cardPlay.Card) || !PippiBalance.IsManual(cardPlay))
            return Task.CompletedTask;
        // This hook runs in the synchronized action queue. Commit exactly once
        // for the whole party, even if a card repeats or deals no HP damage.
        switchedRound=CombatState.RoundNumber;
        bool toEditor=NextMove.Id==MenuRules.PlayId;
        var move=Shifted;
        MainMenuAim.Forget(Creature);
        SetMoveImmediate(move,forceTransition:true);
        Sync(Stage);
        Stage?.Call("commit_row");
        if(toEditor && !commented)
        {
            commented=true;
            var local=LocalContext.GetMe(CombatState);
            var pippi=local?.Character is PippiCharacter && local.Creature.IsAlive ? local :
                CombatState.Players.FirstOrDefault(p=>p.Character is PippiCharacter && p.Creature.IsAlive);
            if(pippi!=null && pippi.Creature.GetCreatureNode()!=null && !FlashlightDisplay.MaskIntent(Creature))
                TalkCmd.Play(new LocString("monsters","PIPPI-MAIN_MENU_BOSS.quip"),pippi.Creature,
                    pippi.Character.SpeechBubbleColor,VfxDuration.Standard);
        }
        return Task.CompletedTask;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var r=Values;
        MoveState Item(string id,Func<IReadOnlyList<Creature>,Task> action,params AbstractIntent[] intents) =>
            new(id,async t=>{
                await action(t);
                if(Creature.IsAlive) Follow(++selections==3?MenuRules.ExitId:MenuRules.Next(id));
            },intents);
        var play=Item(MenuRules.PlayId,t=>Attack(t,"hit1",r.Play,r.Hits,i=>"hit"+(i+1)),Many(r.Play,()=>r.Hits));
        var edit=Item(MenuRules.EditId,Edit,One(r.Edit),new StatusIntent(r.Wounds));
        var options=Item(MenuRules.OptionsId,Options,new DefendIntent(),new BuffIntent());
        var click=new MoveState(MenuRules.ClickId,t=>Attack(t,"click",r.Click),One(r.Click));
        var exit=new MoveState(MenuRules.ExitId,async t=>{
            await Attack(t,"exit_hit",r.Exit,r.ExitHits);
            if(!Creature.IsAlive)return;
            selections=0;
            await Strength(Creature,r.Strength);
        },r.ExitHits==1?(AbstractIntent)One(r.Exit):Many(r.Exit,()=>2),new BuffIntent());
        play.FollowUpState=edit;
        edit.FollowUpState=options;
        options.FollowUpState=play;
        exit.FollowUpState=play;
        return new MonsterMoveStateMachine([play,edit,options,exit,click],r.Dread?edit:play);
    }

    private async Task Edit(IReadOnlyList<Creature> targets)
    {
        await Attack(targets,"edit",Values.Edit);
        if(!Creature.IsAlive)return;
        var live=targets.Where(c=>c.IsAlive).ToArray();
        if(live.Length==0)return;
        await CardPileCmd.AddToCombatAndPreview<Wound>(live,PileType.Discard,1,null);
        if(Values.Wounds==2)
            await CardPileCmd.AddToCombatAndPreview<Wound>(live.Where(c=>c.IsAlive),PileType.Draw,1,null,CardPilePosition.Top);
    }

    private Task Options(IReadOnlyList<Creature> _) => Gesture("options",[],async ()=>{
        var r=Values;
        await Block(Creature,r.Block);
        if(r.Vigor>0)await PowerCmd.Apply<VigorPower>(Context(),Creature,r.Vigor,Creature,null);
    });
}
