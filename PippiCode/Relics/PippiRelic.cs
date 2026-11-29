using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Extensions;

namespace Pippi.PippiCode.Relics;

/// <summary>
/// This is the base class for your mod's relics, which is set up to load the relic's images from your mod's resources.
/// When creating a relic, right click the Relics folder and create a new file with the Custom Relic template.
/// This will generate a class that extends this one.
/// You can also just create the class manually; just make sure to inherit from this class.
///
/// The [Pool] annotation marks this relic as being tied to your specific character. Inheriting from this class means
/// that your relics don't need to invidually say which pool they should be in.
/// </summary>
[Pool(typeof(PippiRelicPool))]
public abstract class PippiRelic : CustomRelicModel
{
    public override Task AfterCardPlayed(MegaCrit.Sts2.Core.GameActions.Multiplayer.PlayerChoiceContext context, MegaCrit.Sts2.Core.Entities.Cards.CardPlay play)
    {
        if (this is not (OsuStable or Peppy) || Owner != play.Player || !LightMode.For(Owner) ||
            play.Card is not Cards.BeatmapCard || !PippiBalance.IsManual(play) ||
            !Powers.CommonCardBudget.TryUseTurn(Owner.Creature, "LightOsuBeatmap", 1)) return Task.CompletedTask;
        Flash();
        int gain = 20 + (Owner.Creature.HasPower<Powers.BpmPower>() ? 0 : Powers.BpmPower.StartingBpm);
        return MegaCrit.Sts2.Core.Commands.PowerCmd.Apply<Powers.BpmPower>(context, Owner.Creature, gain, Owner.Creature, play.Card);
    }

    public override string PackedIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".RelicImagePath();
    protected override string PackedIconOutlinePath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}_outline.png".RelicImagePath();
    protected override string BigIconPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigRelicImagePath();
}