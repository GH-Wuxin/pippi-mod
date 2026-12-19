using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Difficulty;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Monsters;

public abstract class HiveActor : RhythmMonster
{
    internal static SecondActRules R => new(Rules);
    public override string CustomVisualPath => MainFile.ResPath+"/scenes/monsters/act2/"+Art+".tscn";
    public override float DeathAnimLengthOverride => 1.06f;
    internal virtual bool Alternate => false;
    internal virtual bool Paired => false;
    internal virtual Creature? LinkTarget => null;
    internal virtual int GainAfter(string id) => 0;
    internal virtual int BonusHits(string id,int hits) => hits;
    internal virtual bool Updated => false;
    protected virtual Task AddRule() => Task.CompletedTask;

    public override async Task AfterAddedToRoom()
    {
        await base.AfterAddedToRoom();
        await AddRule();
        Sync(Stage);
    }

    public override Task BeforeCombatStart()
    {
        Sync(Stage);
        return Task.CompletedTask;
    }

    public override Task AfterSideTurnStart(CombatSide side,IReadOnlyList<Creature> participants,ICombatState state)
    {
        Sync(Stage);
        return Task.CompletedTask;
    }

    internal override void Sync(Node2D? stage)
    {
        if(stage==null || !stage.IsInsideTree() || !IsMutable || Creature.CombatState==null)return;
        bool hidden=FlashlightDisplay.MaskIntent(Creature);
        var target=LinkTarget?.GetCreatureNode()?.Visuals?.GetNodeOrNull<Node2D>("%Visuals");
        stage.Set("heroes",CombatState.PlayerCreatures.Select(c=>c.GetCreatureNode()).Where(n=>n!=null).Select(n=>stage.ToLocal(n!.VfxSpawnPosition)).ToArray());
        stage.Call("state",Alternate,Paired,Updated,Count,hidden?"":NextMove?.Id??"",R.White,target==null?default(Variant):Variant.From(target));
    }

    protected Task Rule<T>() where T:PowerModel => PowerCmd.Apply<T>(Context(),Creature,1,Creature,null);
    protected async Task RemoveRule<T>() where T:PowerModel
    {
        if(Creature.GetPower<T>() is {} p)await PowerCmd.Remove(p);
    }

    public override async Task AfterDeath(PlayerChoiceContext context,Creature dead,CardModel? source,bool prevented,float duration)
    {
        if(prevented || !Creature.IsAlive || !dead.IsEnemy)return;
        await OnLoss(dead);
        Sync(Stage);
        await Refresh();
    }
    protected virtual Task OnLoss(Creature dead) => Task.CompletedTask;
}

public abstract class HiveRulePower : PippiPower
{
    protected abstract string ArtIcon { get; }
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomPackedIconPath => MainFile.ResPath+"/images/monsters/act2/"+ArtIcon+".tres";
    public override string CustomBigIconPath => CustomPackedIconPath;
    protected virtual int Value => 0;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Value",0),new DynamicVar("Gain",0)];
    public override Task AfterApplied(Creature? applier,CardModel? cardSource)
    {
        DynamicVars["Value"].BaseValue=Value;
        DynamicVars["Gain"].BaseValue=HiveActor.R.GhostGain;
        return Task.CompletedTask;
    }
}

public sealed class DashLinkPower : HiveRulePower
{
    protected override string ArtIcon=>"link";
    protected override int Value=>HiveActor.R.Beats;
}
public sealed class DrumPartnerPower : HiveRulePower
{
    protected override string ArtIcon=>"mallet";
    protected override int Value=>HiveActor.R.Beats;
}
public sealed class BananaCatchPower : HiveRulePower
{
    protected override string ArtIcon=>"catch";
    protected override int Value=>HiveActor.R.BananaBlock;
    protected override string SmartDescriptionLocKey=>IsMutable && Owner?.CombatState?.Players.Count>1
        ? Id.Entry+".party" : base.SmartDescriptionLocKey;
}
public sealed class KeyPartnerPower : HiveRulePower { protected override string ArtIcon=>"key"; }
public sealed class GraveUpdatePower : HiveRulePower
{
    protected override string ArtIcon=>"stone";
    protected override int Value=>HiveActor.R.ReturnPercent;
    protected override string SmartDescriptionLocKey {
        get {
            if(IsMutable && Owner?.Monster is OldMapGhost ghost && ghost.ReturnHp>0){
                DynamicVars["Value"].BaseValue=ghost.ReturnHp;
                return Id.Entry+".revive";
            }
            return base.SmartDescriptionLocKey;
        }
    }
}
public sealed class PendingMapPower : HiveRulePower { protected override string ArtIcon=>"star"; }


public sealed class DrumrollPower : HiveRulePower
{
    protected override string ArtIcon=>"roll_tick";
    protected override int Value=>HiveActor.R.White?2:1;
}
