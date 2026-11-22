using BaseLib.Abstracts;
using Godot;

namespace Pippi.PippiCode.Character;

public class PippiPotionPool : CustomPotionPoolModel
{
    public override Color LabOutlineColor => Pippi.Color;
    

    public override string BigEnergyIconPath => Pippi.EnergyIconPath;
    public override string TextEnergyIconPath => Pippi.TextEnergyIconPath;
}
