using MegaCrit.Sts2.Core.Entities.Creatures;
using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Rooms;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Monsters;

public abstract class HiveEliteEncounter() : CustomEncounterModel(RoomType.Elite)
{
    public override bool IsValidForAct(ActModel act) => act is Hive;
}

public sealed class HungryPlatterFight : HiveEliteEncounter
{
    public override IEnumerable<EncounterTag> Tags => [FruitEncounter.Fruit];
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<HungryPlatter>(), ModelDb.Monster<HangingCherry>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<HungryPlatter>().ToMutable(), null), (ModelDb.Monster<HangingCherry>().ToMutable(), null)];

    // Eaten or dismissed fruit leaves without a kill. Preserve the elite reward.
    public override float CalculateGoldProportion(CombatState combatState) => 1f;
}

public sealed class GhostCursorFight : HiveEliteEncounter
{
    [CustomEnum] public static EncounterTag Replay = default;
    public override IEnumerable<EncounterTag> Tags => [Replay];
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<GhostCursor>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<GhostCursor>().ToMutable(), null)];
}

public abstract class HiveEliteActor : HiveActor
{
    internal static HiveEliteRules Values => new(Rules);
    public override string CustomVisualPath => MainFile.ResPath + "/scenes/monsters/hive_elites/" + Art + ".tscn";
    public override float DeathAnimLengthOverride => .94f;
    protected virtual int Progress => 0;
    internal override void Sync(Node2D? stage)
    {
        if (stage == null || !stage.IsInsideTree() || !IsMutable || Creature.CombatState == null) return;
        stage.Call("status", Progress, Values.Limit, Rules.White);
    }
}

public abstract class HiveElitePower : PippiPower
{
    protected abstract string ArtIcon { get; }
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomPackedIconPath => MainFile.ResPath + "/images/monsters/hive_elites/" + ArtIcon + ".tres";
    public override string CustomBigIconPath => CustomPackedIconPath;
}

public sealed class FruitMealPower : HiveElitePower { protected override string ArtIcon => "meal"; }
public sealed class PickCherryPower : HiveElitePower
{
    protected override string ArtIcon => "cherry";
    protected override string SmartDescriptionLocKey => IsMutable && Owner?.CombatState?.Players.Count>1
        ? Id.Entry+".party" : base.SmartDescriptionLocKey;
}
public sealed class ReplayComboPower : HiveElitePower { protected override string ArtIcon => "orb"; }
