using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;

public static partial class ReplayCheck
{
    private static async Task VerifyOpening(Player player, bool light, bool custom)
    {
        var run = player.RunState;
        var manager = RunManager.Instance;
        Check("Light rules flag", run.Modifiers.OfType<PippiLightRules>().Count(), light ? 1 : 0);
        if (light)
        {
            var mode = run.Modifiers.OfType<PippiLightRules>().Single();
            var key = mode.Id.Entry;
            Check("Top-bar mode title exists", LocString.Exists("modifiers", key + ".title") ? 1 : 0, 1);
            Check("Top-bar mode description exists", LocString.Exists("modifiers", key + ".description") ? 1 : 0, 1);
            if (LocString.Exists("modifiers", key + ".description"))
                Check("Mode hover text", mode.Description.GetFormattedText() == "更平衡的pippi" ? 1 : 0, 1);
            var setting = new LocString("settings_ui", "PIPPI-LIGHT_MODE.hover.desc");
            Check("Settings hover text", setting.Exists() && setting.GetFormattedText() == "更平衡的pippi" ? 1 : 0, 1);
        }
        var starter = player.GetRelic<OneNote>()!;
        void CheckHint(IEnumerable<IHoverTip> hints, string name, string required)
        {
            string body = hints.OfType<HoverTip>().Single(t => t.Title == name).Description;
            bool good = body.Contains(required) && !body.Contains('{') && !body.Contains('}');
            Check(name + " hint includes " + required, good ? 1 : 0, 1);
            if (!good) ReportLine(body);
        }
        CheckHint(starter.HoverTips, "BPM", light ? "400" : "600");
        CheckHint(starter.HoverTips, "Combo", light ? "25 Combo" : "10 Combo");
        CheckHint(player.Deck.Cards.OfType<HandSpeed>().First().HoverTips, "BPM", light ? "400" : "600");
        CheckHint(player.Deck.Cards.OfType<Combo>().First().HoverTips, "Combo", light ? "25 Combo" : "10 Combo");
        if (run.CurrentRoom is not EventRoom { LocalMutableEvent: Neow })
            await manager.EnterMapCoord(run.Map.StartingMapPoint.coord);
        var neow = manager.EventSynchronizer.GetLocalEvent() as Neow
            ?? throw new InvalidOperationException("The starting map point did not open Neow");
        var options = neow.CurrentOptions.ToList();
        ReportLine("Neow choices: " + string.Join(", ", options.Select(o => o.TextKey)));
        if (custom)
        {
            Check("Native custom modifier gift", options.Count(o => o.Relic == null && !o.IsProceed &&
                o.Title?.GetFormattedText() == run.Modifiers.Single(m => m is MegaCrit.Sts2.Core.Models.Modifiers.AllStar).NeowOptionTitle.GetFormattedText()), 1);
            return;
        }
        Check("Neow offers three relics", options.Count(o => o.Relic != null), 3);
        if (options.Any(o => o.Relic != null))
        {
            var chosen = options.First(o => o.Relic != null && o.Relic.GetType().Name != "Pomander");
            var id = chosen.Relic!.Id;
            int before = player.Relics.Count(r => r.Id == id);
            manager.EventSynchronizer.ChooseLocalOption(options.IndexOf(chosen));
            await manager.EventSynchronizer.AwaitPendingOptionTasks();
            Check("Selected Neow relic enters the inventory exactly once", player.Relics.Count(r => r.Id == id), before + 1);
            Check("Neow finishes after selection", neow.IsFinished ? 1 : 0, 1);
        }
        await manager.EnterRoomDebug(RoomType.Monster, MapPointType.Monster, ModelDb.Encounter<BowlbugsWeak>().ToMutable(), false);
        await WaitFor(() => CombatManager.Instance.IsInProgress && player.PlayerCombatState?.Hand.Cards.Count > 0, "First fight");
        var bpm = player.Creature.GetPower<BpmPower>()!;
        CheckHint(bpm.HoverTips, "BPM", light ? "60 BPM" : "25");
        CheckHint(player.Creature.GetPower<ComboPower>()!.HoverTips, "Combo", light ? "25 Combo" : "10 Combo");
        await RelicCmd.Obtain<Headphones>(player);
        CheckHint(bpm.HoverTips, "BPM", light ? "10或25 BPM" : "30 BPM");
    }
}
