using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Rooms;

public static partial class ReplayCheck
{
    private sealed partial class CombatCheck
    {
        private async Task VerifyLockInputs(NCombatRoom room, AudioStreamPlayer cue, Button button, Label title,
            Func<bool> locked, Func<bool> progress, string chart)
        {
            var tree = (SceneTree)Engine.GetMainLoop();
            button.GrabFocus();
            foreach (bool down in new[] {true,false})
            {
                room.GetViewport().PushInput(new InputEventAction { Action = "ui_accept", Pressed = down },true);
                await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            }
            Check("Keyboard/controller can lock the song", locked() ? 1 : 0, 1);
            Check("The lock tooltip starts with its accessible action",
                button.TooltipText.StartsWith(button.AccessibilityName + "\n", StringComparison.Ordinal) ? 1 : 0, 1);
            if (locked()) button.EmitSignal(Button.SignalName.Pressed);
            button.ReleaseFocus();

            // A missing stream cannot change playback or show a different song's progress.
            var active = cue.Stream;
            var original = (string)AccessTools.Field(cue.GetType(), "_trackPath").GetValue(cue)!;
            void Submit(string path, string label) => AccessTools.Method(cue.GetType(), "PlayPlayerTrack")
                .Invoke(cue, [Combat, path, label, player]);
            Submit("res://Pippi/audio/beatmaps/__no_audio__.ogg", "Missing");
            Check("Missing audio leaves previous stream running", cue.Stream == active && cue.Playing &&
                title.Text == "Missing" && !progress() ? 1 : 0, 1);
            Submit(original, chart);
            Check("Same audio recovers progress", title.Text == chart && progress() ? 1 : 0, 1);
        }
    }
}
