using System.Reflection;
using BaseLib.Config;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;
using Pippi.PippiCode.Progression;
using Pippi.PippiCode.Settings;

namespace Pippi.PippiCode;

//You're recommended but not required to keep all your code in this package and all your assets in the Pippi folder.
[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    public const string ModId = "Pippi"; //Used for resource filepath
    public const string ResPath = $"res://{ModId}";

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } = new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        ModConfigRegistry.Register(ModId, new PippiAudioSettings());
        EncounterSettings.Initialize();
        Character.FastPresentation.Initialize();
        PpWallet.Initialize();
        Act4.BanchoCombat.Initialize();
        Act4.Act4Settings.Initialize();
        Ancients.TwinDeckMarks.Initialize();
        Cards.BlueZenith.Initialize();
        PpMerchant.Initialize();
        PpRestOption.Initialize();
        Progression.Events.RoomEventProgress.Initialize();
        var assembly = Assembly.GetExecutingAssembly();

        //If you want to use scripts defined in your mod for Godot scenes, uncomment the following line.
        //Godot.Bridge.ScriptManagerBridge.LookupScriptsInAssembly(assembly);
     
        Harmony harmony = new(ModId);

        harmony.PatchAll(assembly);
        PippiModCompatibility.Install(harmony);
        Difficulty.HardRockLobby.Install(harmony);
        PippiChallengeEvents.Initialize();
    }
}
