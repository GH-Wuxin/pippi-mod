using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using Godot;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace Pippi.PippiCode.Progression;

internal sealed class PpCombatReward(Player player, PpResult result) : CustomReward(player)
{
    [CustomEnum] public static RewardType PerformancePoints = default;
    // These indexes are part of the reward's save and multiplayer formats.
    private static readonly string[] GradeCodes = ["SS", "S", "A", "B", "C", "D", "SSH", "SH", "Blue Zenith"];
    private bool _claimed;

    protected override RewardType RewardType => PerformancePoints;
    public override int RewardsSetIndex => 2;
    public override bool IsPopulated => true;
    public override CreateRewardFromSave<CustomReward> DeserializeMethod => FromSave;

    public override LocString Description
    {
        get
        {
            var text = new LocString("gameplay_ui", "PIPPI_PP_REWARD");
            text.Add("Grade", result.Grade);
            text.Add("Amount", result.Points);
            return text;
        }
    }

    public override Control CreateIcon()
    {
        var icon = new TextureRect
        {
            Texture = GD.Load<Texture2D>(PpWallet.IconPath),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        icon.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        return icon;
    }

    public override void Populate() { }
    public override void MarkContentAsSeen() { }

    protected override Task<bool> OnSelect()
    {
        if (!_claimed)
        {
            _claimed = true;
            RemoveFromRoom();
            PpWallet.Award(Player, result);
        }
        return Task.FromResult(true);
    }

    public override void OnSkipped() => RemoveFromRoom();

    private void RemoveFromRoom()
    {
        if (Player.RunState.CurrentRoom is CombatRoom room && room.ExtraRewards.TryGetValue(Player, out var rewards))
            rewards.Remove(this);
    }

    public override SerializableReward ToSerializable() => new()
    {
        RewardType = PerformancePoints,
        GoldAmount = result.Points,
        OptionCount = Array.IndexOf(GradeCodes, result.Grade)
    };

    private static PpCombatReward FromSave(SerializableReward save, Player player) =>
        new(player, new PpResult(GradeCodes[save.OptionCount], save.GoldAmount));
}
