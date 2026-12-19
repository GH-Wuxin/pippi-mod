using BaseLib.Abstracts;
using BaseLib.Patches.Content;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Progression;

internal sealed class PpCombatReward(Player player, PpResult result, bool hasFarmTicket = false,
    bool hasGradeBonus = false, bool hasScoreBonus = false, PowerStyle[]? powerStamps = null) : CustomReward(player)
{
    [CustomEnum] public static RewardType PerformancePoints = default;
    // These indexes are part of the reward's save and multiplayer formats.
    private static readonly string[] GradeCodes = ["SS", "S", "A", "B", "C", "D", "SSH", "SH", "Blue Zenith"];
    private bool _claimed;
    private bool _ticketAnimated;
    private bool _scoreAnimated;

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
            text.Add("Amount", PpWallet.EarnedAmount(Player, result.Points));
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
        if (hasFarmTicket)
            icon.Ready += () => Callable.From(() => AnimateTicket(icon)).CallDeferred();
        if (hasGradeBonus || hasScoreBonus)
            icon.Ready += () => Callable.From(() => AnimateScore(icon)).CallDeferred();
        if (powerStamps is { Length: > 0 })
            icon.Ready += () => Callable.From(() =>
            {
                if (!GodotObject.IsInstanceValid(icon) || !icon.IsInsideTree())
                    return;
                for (int i = 0; i < powerStamps.Length; i++)
                    PippiPowerDisplay.Reward(icon, powerStamps[i], i);
            }).CallDeferred();
        return icon;
    }

    private void AnimateScore(TextureRect icon)
    {
        if (_scoreAnimated || !GodotObject.IsInstanceValid(icon) || !icon.IsInsideTree())
            return;
        _scoreAnimated = true;
        var center = icon.GetGlobalRect().GetCenter();
        if (hasGradeBonus)
            PippiSkillDisplay.UiAccent(icon, center + new Vector2(-18, 0), SkillStyle.BonusPp);
        if (hasScoreBonus)
            PippiSkillDisplay.UiAccent(icon, center + new Vector2(17, 8), SkillStyle.ScoreV2);
    }

    private void AnimateTicket(TextureRect icon)
    {
        if (_ticketAnimated || !GodotObject.IsInstanceValid(icon) || !icon.IsInsideTree())
            return;
        _ticketAnimated = true;
        var ticket = new TextureRect
        {
            Name = "PippiFarmTicket",
            Texture = icon.Texture,
            Size = new Vector2(34, 34),
            Position = new Vector2(40, -24),
            PivotOffset = new Vector2(17, 17),
            RotationDegrees = -31f,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Modulate = new Color(1f, 0.91f, 0.76f)
        };
        icon.AddChild(ticket);
        var tween = ticket.CreateTween().SetParallel();
        tween.TweenProperty(ticket, "position", new Vector2(4, 4), 0.32)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        tween.TweenProperty(ticket, "rotation_degrees", 0f, 0.32);
        tween.Chain().TweenProperty(ticket, "modulate:a", 0f, 0.16);
        tween.Chain().TweenCallback(Callable.From(ticket.QueueFree));
    }

    internal void AnimateAt(TextureRect icon)
    {
        if (!GodotObject.IsInstanceValid(icon) || !icon.IsInsideTree()) return;
        if (hasFarmTicket) AnimateTicket(icon);
        if (hasGradeBonus || hasScoreBonus) AnimateScore(icon);
        if (powerStamps is { Length: > 0 })
            for (int i = 0; i < powerStamps.Length; i++) PippiPowerDisplay.Reward(icon, powerStamps[i], i);
        var pulse = icon.CreateTween();
        icon.SelfModulate = new Color(1.55f, 1.4f, 0.75f);
        pulse.TweenProperty(icon, "self_modulate", Colors.White, .65);
    }

    internal void AutoClaim(CombatRoom room)
    {
        if (_claimed) return;
        _claimed = true;
        if (room.ExtraRewards.TryGetValue(Player, out var extras)) extras.Remove(this);
        PpWallet.Award(Player, result);
        PpWallet.PlaySettlementFx(Player, this);
    }

    // Upgrade a previously saved Light reward at the room boundary, before the
    // native reward screen is constructed. Nothing else in ExtraRewards is removed.
    [HarmonyPatch(typeof(CombatRoom), nameof(CombatRoom.EnterInternal))]
    private static class RestoreUnclaimed
    {
        private static void Prefix(CombatRoom __instance)
        {
            if (!__instance.IsPreFinished) return;
            foreach (var (player, entries) in __instance.ExtraRewards)
                if (PpWallet.AutoFor(player))
                    foreach (var legacy in entries.OfType<PpCombatReward>().ToArray()) legacy.AutoClaim(__instance);
        }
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
