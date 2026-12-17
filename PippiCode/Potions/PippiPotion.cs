using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Extensions;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Potions;

[Pool(typeof(PippiPotionPool))]
public abstract class PippiPotion : CustomPotionModel
{
    private string FileName => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png";
    public override string? CustomPackedImagePath => FileName.PotionImagePath();
    public override string? CustomPackedOutlinePath => $"outline/{FileName}".PotionOutlineImagePath();
    public override string? CustomLargeImagePath => CustomPackedImagePath;

    public sealed override PotionUsage Usage => PotionUsage.CombatOnly;
    public sealed override TargetType TargetType => TargetType.Self;
    public override bool PassesCustomUsabilityCheck =>
        !IsMutable || Owner is null || (Owner.Character is PippiCharacter && LightMode.For(Owner));

    protected sealed override Task OnUse(PlayerChoiceContext choiceContext, Creature? target) =>
        PassesCustomUsabilityCheck && Owner.Creature is { IsAlive: true, CombatState: { } combat }
            ? Drink(choiceContext, combat)
            : Task.CompletedTask;

    protected abstract Task Drink(PlayerChoiceContext context, ICombatState combat);
}
