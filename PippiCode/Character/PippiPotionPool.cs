using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Unlocks;
using Pippi.PippiCode.Potions;

namespace Pippi.PippiCode.Character;

public class PippiPotionPool : CustomPotionPoolModel
{
    public override Color LabOutlineColor => Pippi.Color;
    public override string BigEnergyIconPath => Pippi.EnergyIconPath;
    public override string TextEnergyIconPath => Pippi.TextEnergyIconPath;

    // AllPotions and its IDs are cached process-wide. Filter only the live
    // reward/shop/generation query so switching modes never poisons the cache.
    public override IEnumerable<PotionModel> GetUnlockedPotions(UnlockState unlockState)
    {
        var unlocked = base.GetUnlockedPotions(unlockState);
        return LightMode.Current ? unlocked : unlocked.Where(p => p is not PippiPotion);
    }
}
