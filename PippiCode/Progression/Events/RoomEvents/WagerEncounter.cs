using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Progression.Events;

// A complete two-group encounter. The children retain their native move seeds,
// synchronized opening states and roster order. Scene markers belong to the
// original room only, so let the generic battle layout position the combined cast.
public sealed class WagerEncounter() : CustomEncounterModel(RoomType.Elite)
{
    public override bool IsValidForAct(ActModel act) => false;
    public override IEnumerable<MonsterModel> AllPossibleMonsters =>
        new ActModel[] { ModelDb.Act<Hive>(), ModelDb.Act<Glory>() }
            .SelectMany(a => a.AllEliteEncounters).Where(e => e is not WagerEncounter)
            .SelectMany(e => e.AllPossibleMonsters).DistinctBy(m => m.Id);

    internal static EncounterModel[] Pair(Player player, bool timed)
    {
        var run = player.RunState;
        var choices = run.Acts[timed ? 2 : 1].AllEliteEncounters
            .Where(e => e is not WagerEncounter && !BannedEncounter.Matches(player, e, timed ? 2 : 1))
            .DistinctBy(e => e.Id).OrderBy(e => e.Id.Entry, StringComparer.Ordinal).ToList();
        if (choices.Count < 2) return [];
        var rng = RoomEventBattle.SharedRng(player, timed ? "fc/3" : "fc/2");
        var first = choices[rng.NextInt(choices.Count)];
        choices.Remove(first);
        return [first, choices[rng.NextInt(choices.Count)]];
    }

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters()
    {
        var run = EventEncounterSource.Run(this);
        var player = run.Players[0];
        var save = RoomEventProgress.Get(player);
        var result = new List<(MonsterModel, string?)>();
        foreach (var source in Pair(player, save.TimedWager))
        {
            var group = source.ToMutable();
            group.GenerateMonstersWithSlots(run);
            result.AddRange(group.MonstersWithSlots.Select(m => (m.Item1, (string?)null)));
        }
        return result;
    }

    public override float GetCameraScaling() => 0.74f;
}

internal static class WagerGifts
{
    // Explicit pools avoid replaying an ancient's encounter, changing the act map
    // or replacing a starter relic in a later act. Non-stackable duplicates stay out.
    private static IEnumerable<RelicModel> Pool(Player p, bool second)
    {
        if (second)
        {
            yield return ModelDb.Relic<AlchemicalCoffer>();
            yield return ModelDb.Relic<ArchaicTooth>();
            yield return ModelDb.Relic<Driftwood>();
            yield return ModelDb.Relic<ElectricShrymp>();
            yield return ModelDb.Relic<GlassEye>();
            yield return ModelDb.Relic<PrismaticGem>();
            yield return ModelDb.Relic<RadiantPearl>();
            yield return ModelDb.Relic<SandCastle>();
            yield return ModelDb.Relic<SeaGlass>();
            yield return ModelDb.Relic<PaelsBlood>();
            yield return ModelDb.Relic<PaelsClaw>();
            yield return ModelDb.Relic<PaelsFlesh>();
            yield return ModelDb.Relic<PaelsGrowth>();
            yield return ModelDb.Relic<PaelsHorn>();
            yield return ModelDb.Relic<PaelsLegion>();
            yield return ModelDb.Relic<PaelsTears>();
            yield return ModelDb.Relic<PaelsWing>();
            yield return ModelDb.Relic<BiiigHug>();
            yield return ModelDb.Relic<NutritiousSoup>();
            yield return ModelDb.Relic<PumpkinCandle>();
            yield return ModelDb.Relic<SealOfGold>();
            yield return ModelDb.Relic<Storybook>();
            yield return ModelDb.Relic<ToastyMittens>();
            yield return ModelDb.Relic<VeryHotCocoa>();
            yield return ModelDb.Relic<YummyCookie>();
            if (p.Character is Character.Pippi)
                foreach (var gift in ModelDb.AllRelics.OfType<MochaRelic>())
                    yield return gift;
        }
        else
        {
            foreach (var gift in Act4.PurifiedGifts.Candidates(true).Concat(Act4.PurifiedGifts.Candidates(false)))
                yield return gift;
            yield return ModelDb.Relic<FurCoat>();
            yield return ModelDb.Relic<Claws>();
            yield return ModelDb.Relic<Crossbow>();
            yield return ModelDb.Relic<IronClub>();
            yield return ModelDb.Relic<MeatCleaver>();
            yield return ModelDb.Relic<Sai>();
            yield return ModelDb.Relic<SpikedGauntlets>();
            yield return ModelDb.Relic<TanxsWhistle>();
            yield return ModelDb.Relic<ThrowingAxe>();
            yield return ModelDb.Relic<TriBoomerang>();
            yield return ModelDb.Relic<WarHammer>();
            if (p.Character is Character.Pippi)
                foreach (var gift in ModelDb.AllRelics.OfType<YuzuRelic>())
                    yield return gift;
        }
    }

    internal static List<RelicModel> Available(Player p, bool second) => Pool(p, second)
        .Where(r => r.IsAllowed(p.RunState) && (r.IsStackable || p.Relics.All(old => old.Id != r.Id)))
        .DistinctBy(r => r.Id).OrderBy(r => r.Id.Entry, StringComparer.Ordinal).ToList();

    internal static IEnumerable<RelicModel> Roll(Player player, bool second)
    {
        var pool = Available(player, second);
        for (int i = 0; i < 3 && pool.Count > 0; ++i)
        {
            int index = player.PlayerRng.Rewards.NextInt(pool.Count);
            yield return pool[index].ToMutable();
            pool.RemoveAt(index);
        }
    }
}
