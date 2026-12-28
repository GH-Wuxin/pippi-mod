using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Difficulty;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Ancients;

// Dialogue is local presentation. Never consume the event or shared run RNG.
[HarmonyPatch(typeof(NAncientEventLayout), nameof(NAncientEventLayout.SetDialogue))]
internal static class AncientChats
{
    private const string Bank = "ancients";
    private const string Root = MainFile.ResPath + "/audio/ancients/";
    private static readonly Dictionary<string, string> Voices = new()
    {
        ["middle"] = "ptp",
        ["both"] = "rpm",
        ["fingers"] = "pmr",
        ["loved"] = "tp",
        ["early"] = "pmr",
        ["lost"] = "mprp",
        ["win"] = "mprp",
        ["twins"] = "mrp",
        ["perfect"] = "rmp",
        ["stylus"] = "dp",
        ["don"] = "pdpd",
        ["act"] = "pdp",
        ["drums"] = "dpp",
        ["hurt"] = "d",
        ["sticks"] = "dpp",
        ["toss"] = "yp",
        ["lunch"] = "yp",
        ["again"] = "ypy",
        ["worm"] = "yp",
        ["seven"] = "yp",
        ["cherries"] = "ypy",
        ["above"] = "pyp",
        ["two"] = "ypy",
        ["rain"] = "pyy",
    };

    private static int Visits(AncientEventModel a) =>
        SaveManager.Instance.Progress.GetStatsForAncient(a.Id)?.GetVisitsAs(a.Owner!.Character.Id) ?? 0;

    // PippiGreetingHistory supplies the original greeting first. Keep the chosen
    // return visit from depending on Harmony's discovery order.
    [HarmonyPriority(Priority.Low)]
    private static void Prefix(AncientEventModel ____ancientEvent, ref IReadOnlyList<AncientDialogueLine> lines)
    {
        var a = ____ancientEvent;
        if (a is not (ManiMari or Mocha or Yuzu) || a.Owner?.Character is not PippiCharacter) return;
        var p = a.Owner;
        int visits = Visits(a);
        if (visits < 2)
        {
            if (visits == 1)
            {
                var intro = a switch
                {
                    ManiMari => new AncientDialogue(ManiMari.MariCue, "", ManiMari.ManiCue),
                    Yuzu => new AncientDialogue(Root + "yuzu_tick.wav", "", Root + "yuzu_tick.wav"),
                    _ => new AncientDialogue(Root + "mocha_rim.wav", "", Root + "mocha_hit.wav")
                };
                intro.PopulateLines(a.Id.Entry, p.Character.Id.Entry, 1);
                // PopulateLines resolves speakers. DialogueSet normally attaches the button labels.
                for (int i = 0; i < intro.Lines.Count - 1; i++)
                    intro.Lines[i].NextButtonText = new LocString(Bank,
                        $"{a.Id.Entry}.talk.{p.Character.Id.Entry}.1-{i}.next");
                lines = intro.Lines;
            }
            return;
        }
        bool copies = p.RunState.Players.Count(x => x.Character is PippiCharacter) >= 2;
        bool hurt = p.Creature.CurrentHp * 4 < p.Creature.MaxHp;
        bool loved = !LightMode.For(p);
        List<string> pool = [];
        if (a is ManiMari)
        {
            pool.AddRange(["middle", "both", "fingers"]);
            if (loved) pool.Add("loved");
            if (copies) pool.Add("twins");
            if (PippiChallengeModes.Perfect(p.RunState)) pool.Add("perfect");
            if (LastResult(a) is { } key) pool.Add(key);
        }
        else if (a is Mocha)
        {
            pool.AddRange(["stylus", "don", "act"]);
            if (hurt) pool.Add("hurt");
            if (copies) pool.Add("sticks");
            if (loved) pool.Add("drums");
        }
        else
        {
            pool.AddRange(["toss", "cherries", "above"]);
            if (hurt) pool.Add("worm");
            if (p.GetRelic<SevenKey>() != null) pool.Add("seven");
            if (p.RunState.Players.Count > 1) pool.Add("two");
            if (a.CurrentOptions.Any(o => o.Relic is BananaShower)) pool.Add("rain");
        }
        lines = Compose(Choose(a, pool));
    }

    private static AncientDialogueLine[] Compose(string chat)
    {
        string cast = Voices[chat];
        return cast.Select((actor, i) => new AncientDialogueLine(actor switch
        {
            'm' => ManiMari.ManiCue,
            'r' => ManiMari.MariCue,
            't' => ManiMari.TwinsCue,
            'd' => Root + (i == 0 ? "mocha_rim.wav" : "mocha_hit.wav"),
            'y' => Root + "yuzu_tick.wav",
            _ => ""
        })
        {
            LineText = new LocString(Bank, $"PIPPI.chat.{chat}.{i}"),
            NextButtonText = i + 1 == cast.Length ? null :
                new LocString(Bank, cast[i + 1] == 'p' ? "PIPPI.chat.answer" : "PIPPI.chat.next"),
            Speaker = actor == 'p' ? AncientDialogueSpeaker.Character : AncientDialogueSpeaker.Ancient
        }).ToArray();
    }

    private static string? LastResult(AncientEventModel a)
    {
        try
        {
            var saves = SaveManager.Instance;
            string? last = saves.GetAllRunHistoryNames().Max(StringComparer.Ordinal);
            if (last == null || saves.LoadRunHistory(last).SaveData is not { } game ||
                !game.Players.Any(p => p.Character == a.Owner!.Character.Id)) return null;
            var ppy = ModelDb.Encounter<PpyEncounter>().Id;
            if (game.KilledByEncounter == ppy) return "lost";
            var rooms = game.MapPointHistory.SelectMany(act => act).SelectMany(floor => floor.Rooms);
            if (game.Win && rooms.Any(room => room.ModelId == ppy)) return "win";
            if (!game.Win && !game.MapPointHistory.Skip(1).Any(x => x.Count > 0) &&
                rooms.Any(room => room.ModelId == a.Id)) return "early";
        }
        catch (Exception error)
        {
            GD.PushWarning($"Pippi could not read the last run for dialogue: {error.Message}");
        }
        return null;
    }

    internal static (string, string) Terminal(BanchoBot a)
    {
        if (a.Owner?.Character is not PippiCharacter || Visits(a) < 2)
            return ("!where peppy", "return Act4.BossRoom;");
        List<string> pool = ["kick", "abort"];
        if (a.Owner.RunState.Players.Count > 1) pool.Add("red");
        if (SaveManager.Instance.Progress.EncounterStats.TryGetValue(ModelDb.Encounter<PpyEncounter>().Id,
            out var stats) && stats.TotalWins > 0) pool.Add("where");
        return Choose(a, pool) switch
        {
            "kick" => ("!mp kick peppy", "You cannot kick the host."),
            "abort" => ("!mp abort", "The match hasn't started yet."),
            "red" => ("!mp team peppy red", "peppy is not a player."),
            _ => ("!where peppy", "You know where he is.")
        };
    }

    private static string Choose(AncientEventModel a, List<string> pool)
    {
        var saves = SaveManager.Instance;
        var section = a.Id.Entry;
        string path = $"user://pippi-dialogues-{saves.CurrentProfileId}.cfg";
        var config = new ConfigFile();
        config.Load(path);
        var player = a.Owner!;
        string key = $"{player.RunState.Rng.Seed}-{player.NetId}";
        var previous = config.GetValue(section, "last", "").AsString();
        if (a is Yuzu)
            pool.Add(config.GetValue(section, "lunch", false).AsBool() ? "again" : "lunch");
        if (config.GetValue(section, "run", "").AsString() == key &&
            (pool.Contains(previous) || (a is Yuzu && previous == "lunch"))) return previous;
        if (pool.Count > 1) pool.Remove(previous);
        var rng = new Rng(player.RunState.Rng.Seed ^ player.NetId, "Pippi.Chats." + section);
        string selected = pool[rng.NextInt(pool.Count)];
        config.SetValue(section, "run", key);
        config.SetValue(section, "last", selected);
        if (selected == "lunch") config.SetValue(section, "lunch", true);
        config.Save(path);
        return selected;
    }
}
