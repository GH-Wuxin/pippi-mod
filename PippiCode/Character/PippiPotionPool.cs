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

    // The character pool is the ownership boundary in both rulesets.
}
