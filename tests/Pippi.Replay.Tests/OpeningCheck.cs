using BaseLib.Config;
using BaseLib.Config.UI;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Events;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;

public static partial class ReplayCheck
{
    private static void VerifyModeMenu(bool english)
    {
        var config = ModConfigRegistry.Get("Pippi")!;
        var panel = new VBoxContainer { Visible = false };
        ((SceneTree)Engine.GetMainLoop()).Root.AddChild(panel);
        config.SetupConfigUI(panel);
        var rows = panel.FindChildren("*", "", true, false).OfType<NConfigOptionRow>().ToArray();
        Check("No legacy checkbox", rows.Count(r => r.Name == "LightMode"), 0);
        var mode = rows.Single(r => r.Name == "PlayMode");
        var choices = mode.FindChildren("*", "", true, false).OfType<NConfigDropdownItem>().ToArray();
        Check("Ranked and Loved options", choices.Length, 2);
        var label = new LocString("settings_ui", "PIPPI-PLAY_MODE.title").GetFormattedText();
        Check("Localized mode label", label == (english ? "Pippi Mode" : "Pippi 模式") ? 1 : 0, 1);
        var tip = new LocString("settings_ui", "PIPPI-PLAY_MODE.hover.desc").GetFormattedText();
        Check("Both modes explained", tip.Contains("Ranked") && tip.Contains("Loved") ? 1 : 0, 1);
        var key = Option("LightMode");
        var display = Option("PlayMode");
        Check("Ranked by default", display.GetValue(null)!.ToString() == "Ranked" ? 1 : 0, 1);
        foreach (var name in new[] { "Loved", "Ranked" })
        {
            var item = choices.Single(c => c.Data.Text == name);
            item.Data.OnSet();
            bool ranked = name == "Ranked";
            Check("Dropdown maps to original setting " + name, (bool)key.GetValue(null)! == ranked ? 1 : 0, 1);
            config.Save();
            key.SetValue(null, !ranked);
            config.Load();
            config.ConfigReloaded();
            Check("Preference survives reload " + name, display.GetValue(null)!.ToString() == name ? 1 : 0, 1);
        }
        key.SetValue(null, false);
        AccessTools.Method(typeof(ModConfig), "RestoreDefaultsNoConfirm").Invoke(config, null);
        Check("Restore defaults selects Ranked", display.GetValue(null)!.ToString() == "Ranked" ? 1 : 0, 1);
        panel.Free();
    }

    private static void VerifyModeHud(Player player, bool ranked, bool english)
    {
        var run = player.RunState;
        var bar = ((SceneTree)Engine.GetMainLoop()).Root.FindChildren("*", "", true, false).OfType<NTopBar>().Single();
        var container = bar.GetNode<Control>("%Modifiers");
        var icons = container.GetChildren().OfType<MegaCrit.sts2.Core.Nodes.TopBar.NTopBarModifier>().ToArray();
        var heart = ResourceLoader.Load<Texture2D>("res://Pippi/images/ui/pippi_loved.svg");
        Check("Heart imported", heart?.GetWidth() ?? 0, 128);
        var hearts = icons.Where(i => i.GetNode<TextureRect>("Icon").Texture == heart).ToArray();
        bool hasPippi = run.Players.Any(p => p.Character is Pippi.PippiCode.Character.Pippi);
        bool showHeart = hasPippi && !ranked;
        Check("Only Loved with Pippi gets a heart", hearts.Length, showHeart ? 1 : 0);
        if (showHeart)
        {
            var badge = hearts.Single();
            var loved = (ModifierModel)AccessTools.Field(badge.GetType(), "_modifier").GetValue(badge)!;
            Check("Localized Loved tooltip", loved.Title.GetFormattedText() == (english ? "Loved Mode" : "Loved 模式")
                && loved.Description.GetFormattedText() == (english ? "A stronger Pippi" : "更强大的pippi") ? 1 : 0, 1);
            Check("Heart has no combat hooks", loved.ShouldReceiveCombatHooks ? 1 : 0, 0);
        }
        Check("Other badges remain visible", icons.Length, run.Modifiers.Count(m => m is not PippiLightRules) + (showHeart ? 1 : 0));
        Check("No hidden gap in top bar", container.Visible == (icons.Length > 0) ? 1 : 0, 1);
        Check("Only Ranked with Pippi has a rules modifier", run.Modifiers.OfType<PippiLightRules>().Count(), ranked && hasPippi ? 1 : 0);
        if (!hasPippi) return;
        Check("Original modifier stays Ranked", ModelDb.Modifier<PippiLightRules>().Title.GetFormattedText().Contains("Ranked") ? 1 : 0, 1);
        Option("LightMode").SetValue(null, !ranked);
        var save = RunManager.Instance.ToSave(null);
        Check("No added save marker", save.Modifiers.Count(m => m.Id == ModelDb.Modifier<PippiLightRules>().Id), ranked ? 1 : 0);
        var restored = RunState.FromSerializable(save);
        Check("Old mode flag wins over local setting", restored.Modifiers.OfType<PippiLightRules>().Count(), ranked ? 1 : 0);
        var combo = restored.Players[0].Deck.Cards.OfType<Combo>().First();
        Check("Starter follows saved mode", combo.DynamicVars.Any(v => v.Key == "Combo") ? 1 : 0, ranked ? 1 : 0);
    }

    private static async Task VerifyOpening(Player player, bool light, bool custom)
    {
        var run = player.RunState;
        var manager = RunManager.Instance;
        Check("Ranked rules flag", run.Modifiers.OfType<PippiLightRules>().Count(), light ? 1 : 0);
        if (light)
        {
            var mode = run.Modifiers.OfType<PippiLightRules>().Single();
            var key = mode.Id.Entry;
            Check("Saved rule title exists", LocString.Exists("modifiers", key + ".title") ? 1 : 0, 1);
            Check("Saved rule description exists", LocString.Exists("modifiers", key + ".description") ? 1 : 0, 1);
            Check("Ranked rule title", mode.Title.GetFormattedText().Contains("Ranked") ? 1 : 0, 1);
        }
        var starter = player.GetRelic<OneNote>()!;
        void CheckHint(IEnumerable<IHoverTip> hints, string name, string required)
        {
            string body = hints.OfType<HoverTip>().Single(t => t.Title == name).Description;
            bool good = body.Contains(required) && !body.Contains('{') && !body.Contains('}');
            Check(name + " hint includes " + required, good ? 1 : 0, 1);
            if (!good) ReportLine(body);
        }
        string bpmRule = light ? "600" : "150";
        string comboRule = light ? "15 Combo" : "20 Combo";
        CheckHint(starter.HoverTips, "BPM", bpmRule);
        CheckHint(starter.HoverTips, "Combo", comboRule);
        CheckHint(player.Deck.Cards.OfType<HandSpeed>().First().HoverTips, "BPM", bpmRule);
        var combo = player.Deck.Cards.OfType<Combo>().First();
        if (light) CheckHint(combo.HoverTips, "Combo", comboRule);
        else Check("Loved starter is Innate", combo.Keywords.Contains(MegaCrit.Sts2.Core.Entities.Cards.CardKeyword.Innate) ? 1 : 0, 1);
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
        CheckHint(bpm.HoverTips, "BPM", bpmRule);
        CheckHint(player.Creature.GetPower<ComboPower>()!.HoverTips, "Combo", comboRule);
        await RelicCmd.Obtain<Headphones>(player);
        CheckHint(player.GetRelic<Headphones>()!.HoverTips, "BPM", bpmRule);
        var reward = new LocString("relics", "PIPPI-HEADPHONES.description").GetFormattedText();
        Check("Headphones use the current mode", reward.Contains(light ? "10 BPM" : "25 BPM") ? 1 : 0, 1);
    }
}
