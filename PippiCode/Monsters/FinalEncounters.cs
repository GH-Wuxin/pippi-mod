using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Difficulty;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Monsters;

public abstract class LateEncounter(RoomType type) : CustomEncounterModel(type)
{
    public override bool IsValidForAct(ActModel act) => act is Glory;
    protected static T New<T>() where T:MonsterModel => (T)ModelDb.Monster<T>().ToMutable();
    public override IEnumerable<MonsterModel> AllPossibleMonsters => Cast;
    protected abstract MonsterModel[] Cast {get;}
    protected override IReadOnlyList<(MonsterModel,string?)> GenerateMonsters() =>
        Cast.Select(x=>(x.ToMutable(),(string?)null)).ToArray();
}
public abstract class NoteEncounter() : LateEncounter(RoomType.Monster)
{
    [CustomEnum] public static EncounterTag Lane = default;
    public override IEnumerable<EncounterTag> Tags => [Lane];
}
public sealed class NotePair : NoteEncounter
{
    public override bool IsWeak => true;
    protected override MonsterModel[] Cast => [ModelDb.Monster<ShortNote>(),ModelDb.Monster<LongNote>()];
}
public sealed class NoteSwarm : NoteEncounter
{
    protected override MonsterModel[] Cast => [ModelDb.Monster<LongNote>(),ModelDb.Monster<ShortNote>()];
    protected override IReadOnlyList<(MonsterModel,string?)> GenerateMonsters()
    {
        var right=New<LongNote>();right.TailFirst=true;
        var shortNote=New<ShortNote>();shortNote.Swarm=true;
        return [(New<LongNote>(),null),(shortNote,null),(right,null)];
    }
}
public sealed class OffsetFight() : LateEncounter(RoomType.Monster)
{
    [CustomEnum] public static EncounterTag Timing = default;
    public override IEnumerable<EncounterTag> Tags => [Timing];
    protected override MonsterModel[] Cast => [ModelDb.Monster<OffsetMage>()];
}
public sealed class ModeMedley : NoteEncounter
{
    public override IEnumerable<EncounterTag> Tags =>
        [Lane,ApproachBugEncounter.ApproachCircles,DrumBeastPair.Drums,FruitEncounter.Fruit];
    protected override MonsterModel[] Cast =>
        [ModelDb.Monster<ApproachBug>(),ModelDb.Monster<BlueDrumBeast>(),ModelDb.Monster<RollingOrange>(),ModelDb.Monster<ShortNote>()];
    protected override IReadOnlyList<(MonsterModel,string?)> GenerateMonsters()
    {
        var a=New<ApproachBug>();a.Medley=true;
        var b=New<BlueDrumBeast>();b.Medley=true;
        var c=New<RollingOrange>();c.Medley=c.High=true;
        var d=New<ShortNote>();d.Medley=true;
        return [(a,null),(b,null),(c,null),(d,null)];
    }
}
public sealed class FourKeys() : LateEncounter(RoomType.Elite)
{
    public override IEnumerable<EncounterTag> Tags => [NoteEncounter.Lane];
    protected override MonsterModel[] Cast =>
        [ModelDb.Monster<GuardD>(),ModelDb.Monster<GuardF>(),ModelDb.Monster<GuardJ>(),ModelDb.Monster<GuardK>()];
}
public sealed class OuendanFight() : LateEncounter(RoomType.Elite)
{
    [CustomEnum] public static EncounterTag Cheer = default;
    public override IEnumerable<EncounterTag> Tags => [Cheer];
    protected override MonsterModel[] Cast => [ModelDb.Monster<Ippongi>()];
}
public sealed class AgentsFight() : LateEncounter(RoomType.Elite)
{
    public override IEnumerable<EncounterTag> Tags => [OuendanFight.Cheer];
    protected override MonsterModel[] Cast => [ModelDb.Monster<AgentJay>()];
}
public abstract class FestivalBossFight() : LateEncounter(RoomType.Boss)
{
    protected abstract string Portrait {get;}
    public override string BossNodePath => MainFile.ResPath+"/images/monsters/finale/map_"+Portrait;
    public override string CustomRunHistoryIconPath => BossNodePath+".png";
    public override string CustomRunHistoryIconOutlinePath => BossNodePath+"_outline.png";
}
public sealed class ChirouFight : FestivalBossFight
{
    private const string StageScene = MainFile.ResPath + "/scenes/monsters/chirou_lab/theatre.tscn";

    // The backdrop and rig load these at runtime, outside the encounter's dependency graph.
    public override IEnumerable<string> ExtraAssetPaths =>
        [StageScene, MainFile.ResPath + "/images/monsters/finale/chirou.png",
            MainFile.ResPath + "/images/monsters/finale/icon_chirou.png"];
    public override bool IsValidForAct(ActModel act) => act is Hive;
    public override BackgroundAssets? CustomEncounterBackground(ActModel parentAct, MegaCrit.Sts2.Core.Random.Rng rng) =>
        new BaseLib.Utils.CustomBackgroundAssets("res://BaseLib/scenes/dynamic_background.tscn",
            [StageScene], null!);
    protected override string Portrait=>"chirou";
    protected override MonsterModel[] Cast=>[ModelDb.Monster<Chirou>()];
    public override DominionModel GetDominion()=>ModelDb.Dominion<ChirouDominion>();
}
public sealed class TaikoFinalFight : FestivalBossFight
{
    private const string StageScene = MainFile.ResPath + "/scenes/monsters/taiko_works/drum_loft.tscn";

    // The backdrop and rig load these at runtime, outside the encounter's dependency graph.
    public override IEnumerable<string> ExtraAssetPaths =>
        [StageScene, MainFile.ResPath + "/images/monsters/finale/taiko.png",
            MainFile.ResPath + "/images/monsters/finale/icon_taiko.png"];
    public override BackgroundAssets? CustomEncounterBackground(ActModel parentAct, MegaCrit.Sts2.Core.Random.Rng rng) =>
        new BaseLib.Utils.CustomBackgroundAssets("res://BaseLib/scenes/dynamic_background.tscn",
            [StageScene], null!);
    protected override string Portrait=>"taiko";
    protected override MonsterModel[] Cast=>[ModelDb.Monster<Taikonator>()];
    public override DominionModel GetDominion()=>ModelDb.Dominion<TaikoDominion>();
}
public abstract class FestivalDominion : DominionModel,ICustomModel
{
    // Taking another player turn can reuse the round number. Count each
    // combat round once, without retaining finished rooms on the canonical model.
    private sealed class Stamp { internal int Round; }
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ICombatState,Stamp> Rounds = new();
    private static DominionRules Rules(IRunState? run)=>new(
        run==null ? Character.LightMode.Current : Character.LightMode.Active(run),
        PippiChallengeModes.Whitecar(run));
    protected abstract string Key {get;}
    public override LocString Description=>new("monsters","PIPPI-"+Key+"."+Rules(RunManager.Instance.DebugOnlyGetState()).TextKey);
    private protected abstract Task Grant(ICombatState combat,DominionRules rules);
    public override Task AfterSideTurnStart(CombatSide side,IReadOnlyList<Creature> units,ICombatState combat)
    {
        if(side!=CombatSide.Player)return Task.CompletedTask;
        var stamp=Rounds.GetValue(combat,_=>new Stamp());
        if(stamp.Round==combat.RoundNumber)return Task.CompletedTask;
        stamp.Round=combat.RoundNumber;
        return Grant(combat,Rules(combat.RunState));
    }
    protected static async Task GiveAll<TPower>(ICombatState combat,int amount) where TPower:PowerModel
    {
        var enemies=combat.Enemies.Where(c=>c.IsAlive).ToArray();
        if(enemies.Length>0)
            await PowerCmd.Apply<TPower>(new ThrowingPlayerChoiceContext(),enemies,amount,null,null);
    }
}

public sealed class ChirouDominion : FestivalDominion
{
    protected override string Key=>"CHIROU";
    public override IEnumerable<IHoverTip> ExtraHoverTips=>[HoverTipFactory.FromPower<PlatingPower>()];
    private protected override Task Grant(ICombatState combat,DominionRules rules)=>GiveAll<PlatingPower>(combat,rules.Plating);
}
public sealed class TaikoDominion : FestivalDominion
{
    protected override string Key=>"TAIKONATOR";
    public override IEnumerable<IHoverTip> ExtraHoverTips=>[HoverTipFactory.FromPower<RitualPower>()];
    private protected override Task Grant(ICombatState combat,DominionRules rules)=>
        rules.Ritual(combat.RoundNumber)?GiveAll<RitualPower>(combat,1):Task.CompletedTask;
}
