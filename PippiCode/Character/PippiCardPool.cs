using BaseLib.Abstracts;
using BaseLib.Patches.UI;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.CardLibrary;

namespace Pippi.PippiCode.Character;

public class PippiCardPool : CustomCardPoolModel
{
    public override string Title => Pippi.CharacterId; //This is not a display name.
    
    public override string BigEnergyIconPath => Pippi.EnergyIconPath;
    public override string TextEnergyIconPath => Pippi.TextEnergyIconPath;


    // The native shader shifts the red frame texture into Pippi's rose pink.
    public override float H => 0.947f;
    public override float S => 0.80f;
    public override float V => 1.35f;

    public override Color DeckEntryCardColor => new("ff66aa");
    
    public override bool IsColorless => false;

    // The catalogue uses the pool registry to resolve card visibility and unlocks.
    [HarmonyPatch(typeof(ModelDb), nameof(ModelDb.AllCardPools), MethodType.Getter)]
    private static class IncludePippiCardPool
    {
        private static void Postfix(ref IEnumerable<CardPoolModel> __result)
        {
            __result = __result.Concat(ModelDb.All.OfType<PippiCardPool>()).Distinct();
        }
    }

    [HarmonyPatch(typeof(CustomPoolFilters), nameof(CustomPoolFilters.GenerateCustomFilters))]
    private static class PippiLibraryFilter
    {
        private static void Postfix(Dictionary<NCardPoolFilter, Func<CardModel, bool>> filtering,
            Dictionary<CharacterModel, NCardPoolFilter> characterFilters)
        {
            if (characterFilters.TryGetValue(ModelDb.Character<Pippi>(), out var filter))
            {
                var pool = ModelDb.CardPool<PippiCardPool>();
                filtering[filter] = card => pool.AllCardIds.Contains(card.Id);
            }
        }
    }
}
