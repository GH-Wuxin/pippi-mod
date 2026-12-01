using BaseLib.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Exceptions;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using Pippi.PippiCode.Ancients;

namespace Pippi.PippiCode.Character;

[HarmonyPatch(typeof(AncientEventModel), nameof(AncientEventModel.DialogueSet), MethodType.Getter)]
internal static class PippiAncientDialogue
{
    private static void Postfix(AncientEventModel __instance, ref AncientDialogueSet __result)
    {
        if (__instance.Owner?.Character is not Pippi pippi ||
            __instance is not (Neow or Darv or Orobas or Pael or Tezcatara or Nonupeipe or Tanx or Vakuu or ManiMari or Mocha) ||
            !__result.CharacterDialogues.TryGetValue(pippi.Id.Entry, out var dialogues) ||
            !dialogues.Any(dialogue => dialogue.IsRepeating))
            return;

        // The native selector prioritizes the profile-wide introduction and mixes generic lines into later visits.
        // Give this Pippi encounter its character sequences while leaving the shared catalogue intact.
        __result = new AncientDialogueSet
        {
            FirstVisitEverDialogue = null,
            CharacterDialogues = __result.CharacterDialogues,
            AgnosticDialogues = []
        };
    }
}

[HarmonyPatch(typeof(NAncientEventLayout), nameof(NAncientEventLayout.SetDialogue))]
internal static class PippiGreetingHistory
{
    private static readonly AccessTools.FieldRef<SaveManager, ISaveStore> Store =
        AccessTools.FieldRefAccess<SaveManager, ISaveStore>("_saveStore");
    private static readonly AccessTools.FieldRef<RunManager, long> RunStart =
        AccessTools.FieldRefAccess<RunManager, long>("_startTime");
    private static readonly SpireField<IRunState, ConfigFile> SessionHistory = new(() => new ConfigFile());

    private static void Prefix(AncientEventModel ____ancientEvent, ref IReadOnlyList<AncientDialogueLine> lines)
    {
        var ancient = ____ancientEvent;
        if (ancient?.Owner?.Character is not Pippi pippi ||
            ancient is not (Neow or Darv or Orobas or Pael or Tezcatara or Nonupeipe or Tanx or Vakuu or ManiMari or Mocha) ||
            !ancient.DialogueSet.CharacterDialogues.TryGetValue(pippi.Id.Entry, out var dialogues) || dialogues.Count == 0)
            return;

        var run = ancient.Owner.RunState;
        var encounter = $"{RunStart(RunManager.Instance)}/{run.Rng.Seed}/{run.CurrentActIndex}/{run.TotalFloor}/{run.CurrentMapCoord}";
        int lastVisit = dialogues.Max(d => d.VisitIndex ?? 0);
        // Continue from the native visit count for ancients previously shipped without greeting history.
        int completed = ancient is (Neow or ManiMari) && SaveManager.Instance.IsProfileInitialized
            ? SaveManager.Instance.Progress.GetStatsForAncient(ancient.Id)?.GetVisitsAs(pippi.Id) ?? 0 : 0;
        int visit = lastVisit == 0 ? 0 : VisitFor(run, ancient.Id.Entry, encounter, lastVisit, completed);
        var choices = dialogues.Where(d => d.VisitIndex == visit).ToArray();
        if (choices.Length == 0)
            return;

        // The same encounter always reopens on the same branch, including after loading the run.
        int branch = (int)(StringHelper.GetDeterministicHashCode(ancient.Id.Entry + encounter) % (ulong)choices.Length);
        lines = choices[branch].Lines;
        foreach (var line in lines)
            line.LineText?.Add("Act1Name", run.Acts[0].Title);
    }

    private static int VisitFor(IRunState run, string ancient, string encounter, int lastVisit, int completed)
    {
        var saves = SaveManager.Instance;
        var history = SessionHistory[run]!;
        if (!RunManager.Instance.ShouldSave || RunManager.Instance.NetService?.Type == NetGameType.Replay || !saves.IsProfileInitialized)
            return RecordVisit(history, ancient, encounter, lastVisit, 0, out _);
        try
        {
            string path = $"{UserDataPathProvider.GetProfileDir(saves.CurrentProfileId)}/saves/pippi_greetings.cfg";
            var store = Store(saves);
            if (store.FileExists(path) && store.ReadFile(path) is { } text)
            {
                var saved = new ConfigFile();
                if (saved.Parse(text) != Error.Ok)
                    return RecordVisit(history, ancient, encounter, lastVisit, completed, out _);
                SessionHistory[run] = history = saved;
            }
            int visit = RecordVisit(history, ancient, encounter, lastVisit, completed, out bool changed);
            if (changed)
                store.WriteFile(path, history.EncodeToText());
            return visit;
        }
        catch (Exception ex) when (ex is SaveException or IOException or UnauthorizedAccessException)
        {
            MainFile.Logger.Warn($"Could not persist Pippi dialogue history: {ex.Message}");
            return RecordVisit(history, ancient, encounter, lastVisit, completed, out _);
        }
    }

    private static int RecordVisit(ConfigFile history, string ancient, string encounter, int lastVisit, int completed, out bool changed)
    {
        changed = false;
        var seen = history.GetValue("introductions", ancient, Array.Empty<string>()).AsStringArray();
        int prior = history.GetValue("prior_visits", ancient, 0).AsInt32();
        if (seen.Length == 0 && completed > 0 && !history.HasSectionKey("prior_visits", ancient))
        {
            prior = Math.Min(completed, lastVisit);
            history.SetValue("prior_visits", ancient, prior);
            changed = true;
        }
        int index = Array.IndexOf(seen, encounter);
        if (index >= 0)
            return Math.Min(prior + index, lastVisit);
        if (prior + seen.Length >= lastVisit)
            return lastVisit;

        // Only introductions need identities so reopening an encounter cannot advance it.
        history.SetValue("introductions", ancient, seen.Append(encounter).ToArray());
        changed = true;
        return prior + seen.Length;
    }
}
