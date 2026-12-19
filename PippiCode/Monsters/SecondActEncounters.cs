using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Rooms;

namespace Pippi.PippiCode.Monsters;

public abstract class PippiHiveEncounter() : CustomEncounterModel(RoomType.Monster)
{
    public override bool IsValidForAct(ActModel act) => act is Hive;
    protected static T New<T>() where T:MonsterModel => (T)ModelDb.Monster<T>().ToMutable();
}

public abstract class FruitEncounter : PippiHiveEncounter
{
    [CustomEnum] public static EncounterTag Fruit = default;
    public override IEnumerable<EncounterTag> Tags => [Fruit];
    protected static RollingOrange Orange(bool high=false)
    {
        var o=New<RollingOrange>();o.High=high;return o;
    }
}

public sealed class FruitPair : FruitEncounter
{
    public override bool IsWeak => true;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<DashCherry>(),ModelDb.Monster<RollingOrange>()];
    protected override IReadOnlyList<(MonsterModel,string?)> GenerateMonsters()
    {
        var c=New<DashCherry>();var o=Orange();c.Link=o;return [(c,null),(o,null)];
    }
}

public sealed class BananaRain : FruitEncounter
{
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<BananaBunch>(),ModelDb.Monster<RollingOrange>()];
    protected override IReadOnlyList<(MonsterModel,string?)> GenerateMonsters()
    {
        var right=New<BananaBunch>();right.Ripe=true;
        return [(New<BananaBunch>(),null),(Orange(),null),(right,null)];
    }
}

public sealed class FruitPack : FruitEncounter
{
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<DashCherry>(),ModelDb.Monster<RollingOrange>()];
    protected override IReadOnlyList<(MonsterModel,string?)> GenerateMonsters()
    {
        var left=Orange();var right=Orange();var c=New<DashCherry>();
        c.Link=Rng.NextInt(2)==0?left:right;
        c.Link.High=true;
        return [(left,null),(c,null),(right,null)];
    }
}

public sealed class BigDrumDuo : PippiHiveEncounter
{
    public override IEnumerable<EncounterTag> Tags => [DrumBeastPair.Drums];
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<FestivalDrum>(),
        ModelDb.Monster<RedDrumBeast>(),ModelDb.Monster<BlueDrumBeast>(),ModelDb.Monster<RollGrub>()];
    protected override IReadOnlyList<(MonsterModel,string?)> GenerateMonsters()
    {
        var partner=AllPossibleMonsters.ElementAt(1+Rng.NextInt(3)).ToMutable();
        if(partner is DrumBeast drum)drum.Festival=true;
        return [(New<FestivalDrum>(),null),(partner,null)];
    }
}

public sealed class KeyPair : PippiHiveEncounter
{
    [CustomEnum] public static EncounterTag Keyboard = default;
    public override IEnumerable<EncounterTag> Tags => [Keyboard];
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ZKey>(),ModelDb.Monster<XKey>()];
    protected override IReadOnlyList<(MonsterModel,string?)> GenerateMonsters() => [(New<ZKey>(),null),(New<XKey>(),null)];
}

public sealed class GraveyardPair : PippiHiveEncounter
{
    [CustomEnum] public static EncounterTag Graveyard = default;
    public override IEnumerable<EncounterTag> Tags => [Graveyard];
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<OldMapGhost>()];
    protected override IReadOnlyList<(MonsterModel,string?)> GenerateMonsters()
    {
        var right=New<OldMapGhost>();right.Right=true;
        return [(New<OldMapGhost>(),null),(right,null)];
    }
}
