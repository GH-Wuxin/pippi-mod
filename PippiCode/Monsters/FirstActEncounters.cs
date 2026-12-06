using BaseLib.Patches.Content;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Encounters;
using MegaCrit.Sts2.Core.Models;

namespace Pippi.PippiCode.Monsters;

public abstract class SliderEncounter : PippiFirstActEncounter
{
    [CustomEnum] public static EncounterTag Sliders = default;
    public override IEnumerable<EncounterTag> Tags => [Sliders];
}

public sealed class ReturnSerpentWeak : SliderEncounter
{
    public override bool IsWeak => true;
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<ReturnSerpent>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<ReturnSerpent>().ToMutable(), null)];
}

public sealed class SliderNest : SliderEncounter
{
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<SliderLouse>(), ModelDb.Monster<ReturnSerpent>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        var right = (SliderLouse)ModelDb.Monster<SliderLouse>().ToMutable();
        right.OpensWithBounce = true;
        return [(ModelDb.Monster<SliderLouse>().ToMutable(), null),
            (ModelDb.Monster<ReturnSerpent>().ToMutable(), null), (right, null)];
    }
}

public sealed class StackedBugFight : PippiFirstActEncounter
{
    public override IEnumerable<EncounterTag> Tags => [ApproachBugEncounter.ApproachCircles];
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<StackedBug>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<StackedBug>().ToMutable(), null)];
}

public sealed class HitSoundBand : PippiFirstActEncounter
{
    [CustomEnum] public static EncounterTag Band = default;
    public override IEnumerable<EncounterTag> Tags => [Band];
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        [ModelDb.Monster<BeatMouse>(), ModelDb.Monster<WhistleBird>(), ModelDb.Monster<ClapMonkey>(), ModelDb.Monster<CymbalClam>()];

    // One encounter-pool ticket. The native encounter RNG is seeded from the
    // run, floor and encounter ID. Removing a single seat keeps turn order.
    internal static IReadOnlyList<(MonsterModel, string?)> Trio(int missing) =>
        ModelDb.Encounter<HitSoundBand>().AllPossibleMonsters.Where((_, i) => i != missing)
            .Select(m => (m.ToMutable(), (string?)null)).ToArray();
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() => Trio(Rng.NextInt(4));
}

public sealed class SpringCloverFight : PippiFirstActEncounter
{
    // Surviving the finale earns normal rewards even though the flower
    // leaves without a kill. Native escape proration would remove all gold.
    public override float CalculateGoldProportion(CombatState combatState) => 1f;
    [CustomEnum] public static EncounterTag Clover = default;
    public override IEnumerable<EncounterTag> Tags => [Clover];
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<SpringClover>()];
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<SpringClover>().ToMutable(), null)];
}
