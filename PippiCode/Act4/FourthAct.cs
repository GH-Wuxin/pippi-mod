using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using BaseLib.Abstracts;
using BaseLib.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Dread;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Managers;
using MegaCrit.Sts2.Core.Saves.Runs;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Settings;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Act4;

public sealed class PippiFourthAct() : CustomActModel(4, autoAdd: false)
{
    internal const string Images = MainFile.ResPath + "/images/act4/";
    protected override int BaseNumberOfRooms => 4;
    protected override int NumberOfWeakEncounters => 0;
    protected override string CustomMapTopBgPath => Images + "map_top.png";
    protected override string CustomMapMidBgPath => Images + "map_mid.png";
    protected override string CustomMapBotBgPath => Images + "map_bottom.png";
    protected override string CustomRestSiteBackgroundPath => ModelDb.Act<Glory>().RestSiteBackgroundPath;
    public override Color MapBgColor => new("ac8968");
    public override Color MapTraveledColor => new("35232c");
    public override Color MapUntraveledColor => new("5f4247");
    public override IEnumerable<EventModel> AllEvents => [ModelDb.Event<Act4Settings>()];
    public override IEnumerable<AncientEventModel> AllAncients => [ModelDb.AncientEvent<BanchoBot>()];
    public override IEnumerable<EncounterModel> GenerateAllEncounters() => [ModelDb.Encounter<PpyEncounter>()];

    protected override ActMap? CustomCreateMap(RunState runState, bool replaceTreasureWithElites) => new PippiFourthMap();

    protected override BackgroundAssets CustomGenerateBackgroundAssets(Rng rng) => Arena();

    internal const string RecitalStage = MainFile.ResPath + "/scenes/act4/recital_bg_0.tscn";
    internal static BackgroundAssets Arena(bool recital = false) =>
        new CustomBackgroundAssets(ModelDb.Act<PippiFourthAct>().CustomBackgroundScenePath,
            [recital ? RecitalStage : MainFile.ResPath + "/scenes/act4/arena_bg_0.tscn"], null!);

    internal static PippiFourthAct ForRun()
    {
        var act = (PippiFourthAct)ModelDb.Act<PippiFourthAct>().ToMutable();
        var rooms = new RoomSet
        {
            Ancient = ModelDb.AncientEvent<BanchoBot>(),
            Boss = ModelDb.Encounter<PpyEncounter>()
        };
        rooms.events.Add(ModelDb.Event<Act4Settings>());
        act.SetRooms(rooms);
        return act;
    }

    [HarmonyPatch(typeof(ActModel), nameof(ActModel.FromSave))]
    private static class RestoreEmptyEncounterLists
    {
        private static void Prefix(SerializableActModel save)
        {
            if (save.Id != ModelDb.Act<PippiFourthAct>().Id)
                return;

            // JSON omits empty lists. The native room loader expects both lists to exist.
            save.SerializableRooms.NormalEncounterIds ??= [];
            save.SerializableRooms.EliteEncounterIds ??= [];
        }
    }

    [HarmonyPatch(typeof(DreadRunModel), "ApplyCurrentDominion")]
    private static class FourthActDominion
    {
        private static bool Prefix()
        {
            if (RunManager.Instance.DebugOnlyGetState() is not { Act: PippiFourthAct } run)
                return true;

            run.SetDominion(null);
            return false;
        }
    }

    // The initial spawn and each new ppy bar both scale from the solo HP here.
    [HarmonyPatch(typeof(Creature), nameof(Creature.ScaleHpForMultiplayer))]
    private static class FourthActBossHealth
    {
        private static readonly MethodInfo ScalingMethod = AccessTools.DeclaredMethod(
            typeof(MultiplayerScalingModel), nameof(MultiplayerScalingModel.GetMultiplayerScaling));

        [HarmonyPriority(Priority.Last)]
        private static void Postfix(decimal hp, EncounterModel? encounter, int playerCount, int actIndex,
            MethodBase __originalMethod, bool __runOriginal, ref decimal __result)
        {
            if (!__runOriginal || actIndex != 3 || encounter is not PpyEncounter || playerCount <= 1)
                return;

            // Only replace the vanilla Act III boss fallback. Check both hooks at runtime
            // so even a later-loaded mod that deliberately uses 1.30 keeps its multiplier.
            if (__result != hp * playerCount * 1.30m ||
                HasOtherPatch(__originalMethod) || HasOtherPatch(ScalingMethod))
                return;

            __result = hp * playerCount * 1.35m;
        }

        private static bool HasOtherPatch(MethodBase method) =>
            Harmony.GetPatchInfo(method)?.Owners.Any(owner => owner != MainFile.ModId) == true;
    }

    [HarmonyPatch(typeof(MultiplayerScalingModel), nameof(MultiplayerScalingModel.GetMultiplayerScaling))]
    private static class FourthActMultiplayerScaling
    {
        [HarmonyPriority(Priority.Last)]
        private static void Prefix(EncounterModel? encounter, ref int actIndex)
        {
            // Give other prefixes the real act first. Vanilla only handles indices 0–2.
            if (actIndex == 3 && (encounter is PpyEncounter or PpyDialogueEncounter ||
                RunManager.Instance.DebugOnlyGetState()?.Act is PippiFourthAct))
                actIndex = 2;
        }
    }

    [HarmonyPatch(typeof(ProgressSaveManager), "ObtainCharUnlockEpoch")]
    private static class FourthActUnlocks
    {
        private static bool Prefix(Player localPlayer, int act) =>
            act != 3 || localPlayer.RunState.Act is not PippiFourthAct;
    }
}

internal sealed class PippiFourthMap : ActMap
{
    private const int Center = 3;
    public override MapPoint StartingMapPoint { get; } = Point(Center, 0, MapPointType.Ancient);
    public override MapPoint BossMapPoint { get; } = Point(Center, 5, MapPointType.Boss);
    protected override MapPoint?[,] Grid { get; } = new MapPoint?[7, 5];

    public PippiFourthMap()
    {
        // The single route bends across the center of the parchment.
        Grid[2, 1] = Point(2, 1, MapPointType.RestSite);
        Grid[3, 2] = Point(3, 2, MapPointType.Unknown);
        Grid[4, 3] = Point(4, 3, MapPointType.Shop);
        Grid[3, 4] = Point(3, 4, MapPointType.RestSite);
        MapPoint[] path = [StartingMapPoint, Grid[2, 1]!, Grid[3, 2]!, Grid[4, 3]!, Grid[3, 4]!, BossMapPoint];
        startMapPoints.Add(path[1]);
        for (int i = 1; i < path.Length; i++)
            path[i - 1].AddChildPoint(path[i]);
    }

    private static MapPoint Point(int column, int row, MapPointType kind) =>
        new(column, row) { PointType = kind, CanBeModified = false };
}

public sealed class PpyEncounter() : CustomEncounterModel(RoomType.Boss, autoAdd: false)
{
    public override bool IsValidForAct(ActModel act) => act is PippiFourthAct;
    // The two dialogue events keep their original, still arena.
    public override BackgroundAssets? CustomEncounterBackground(ActModel parentAct, Rng rng) =>
        PippiFourthAct.Arena(recital: true);
    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<Ppy>()];
    public override IEnumerable<string> ExtraAssetPaths => PpyPresentation.CombatArt
        .Append(PippiFourthAct.RecitalStage).Append(PippiFourthAct.Images + "big/ready.png");
    public override string BossNodePath => PippiFourthAct.Images + "ppy_map";
    public override string CustomRunHistoryIconPath => BossNodePath + ".png";
    public override string CustomRunHistoryIconOutlinePath => BossNodePath + "_outline.png";
    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<Ppy>().ToMutable(), null)];
}

internal static class FourthActRoute
{
    private static readonly Action<RunState, IReadOnlyList<ActModel>> SetActs =
        AccessTools.PropertySetter(typeof(RunState), nameof(RunState.Acts))
            .CreateDelegate<Action<RunState, IReadOnlyList<ActModel>>>();
    private static readonly Action<RunManager> ClearScreens =
        AccessTools.DeclaredMethod(typeof(RunManager), "ClearScreens").CreateDelegate<Action<RunManager>>();

    internal static bool Eligible(RunState run) =>
        run.GameMode is GameMode.Standard or GameMode.Dread &&
        !run.IsCustomGame && run.Players.Any(player => player.Character is PippiCharacter);

    [HarmonyPatch(typeof(NMapBg), "OnVisibilityChanged")]
    private static class MapArtwork
    {
        private sealed record StretchModes(TextureRect.StretchModeEnum Top, TextureRect.StretchModeEnum Mid, TextureRect.StretchModeEnum Bottom);
        private static readonly ConditionalWeakTable<NMapBg, StretchModes> OriginalModes = new();

        private static void Postfix(NMapBg __instance, IRunState ____runState,
            TextureRect ____mapTop, TextureRect ____mapMid, TextureRect ____mapBot)
        {
            if (____runState.Act is PippiFourthAct)
            {
                OriginalModes.GetValue(__instance, _ => new(____mapTop.StretchMode, ____mapMid.StretchMode, ____mapBot.StretchMode));
                ____mapTop.StretchMode = ____mapMid.StretchMode = ____mapBot.StretchMode = TextureRect.StretchModeEnum.Scale;
            }
            else if (OriginalModes.TryGetValue(__instance, out var original))
            {
                ____mapTop.StretchMode = original.Top;
                ____mapMid.StretchMode = original.Mid;
                ____mapBot.StretchMode = original.Bottom;
                OriginalModes.Remove(__instance);
            }
        }
    }

    [HarmonyPatch(typeof(NMapScreen), "GetLineEndpoint")]
    private static class FourthActPathAnchors
    {
        private static void Postfix(NMapPoint point, IRunState ____runState, ref Vector2 __result)
        {
            if (____runState.Act is not PippiFourthAct)
                return;

            // Keep the dotted path out of the transparent terminal screen and hooded portrait.
            __result.Y += point switch
            {
                NAncientMapPoint => -point.Size.Y * 0.41f,
                NBossMapPoint => point.Size.Y * 0.43f,
                _ => 0f,
            };
        }
    }

    [HarmonyPatch(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter._Ready))]
    private static class RestSiteAnimations
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var getAct = AccessTools.PropertyGetter(typeof(IRunState), nameof(IRunState.CurrentActIndex));
            var animationActIndex = AccessTools.DeclaredMethod(typeof(RestSiteAnimations), nameof(AnimationActIndex));
            foreach (var instruction in instructions)
            {
                yield return instruction;
                if (instruction.Calls(getAct))
                    yield return new CodeInstruction(OpCodes.Call, animationActIndex);
            }
        }

        private static int AnimationActIndex(int actIndex) =>
            RunManager.Instance.DebugOnlyGetState()?.Act is PippiFourthAct ? 2 : actIndex;
    }

    [HarmonyPatch(typeof(RunManager), nameof(RunManager.EnterNextAct))]
    private static class Transition
    {
        private static bool Prefix(RunManager __instance, ref Task __result)
        {
            if (__instance.DebugOnlyGetState() is not { } run)
                return true;

            if (run.CurrentRoom is EventRoom { CanonicalEvent: PpyBeforeFourthAct })
            {
                // Add the act after the original third-act bosses and rewards. Native room generation
                // has already applied Double Boss to act three with the original act list.
                if (run.Acts.Count == 3)
                    SetActs(run, [..run.Acts, PippiFourthAct.ForRun()]);
                return true;
            }

            // The fourth-act exit now plays inside the fight. Let native Proceed
            // open the Architect directly. Keep the old event loadable for saves.

            if (run.CurrentActIndex == 2 && run.Acts.Count == 3 && Eligible(run) &&
                !EncounterSettings.Blocks(run, ExcludedEncounter.Ppy))
            {
                __result = Show<PpyBeforeFourthAct>(__instance);
                return false;
            }

            return true;
        }

        private static async Task Show<T>(RunManager manager) where T : PpyTransition
        {
            using var loading = new NetLoadingHandle(manager.NetService);
            await manager.FadeOut();
            ClearScreens(manager);
            var room = new EventRoom(ModelDb.Event<T>());
            await manager.EnterRoom(room);
            await SaveManager.Instance.SaveRun(room);
            await manager.FadeIn();
        }
    }

    [HarmonyPatch(typeof(RunManager), "RollRoomTypeFor")]
    private static class SettingsRoom
    {
        private static bool Prefix(RunManager __instance, MapPointType pointType, ref RoomType __result)
        {
            if (pointType != MapPointType.Unknown || __instance.DebugOnlyGetState()?.Act is not PippiFourthAct)
                return true;

            __result = RoomType.Event;
            return false;
        }
    }
}
