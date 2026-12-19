using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Difficulty;

namespace Pippi.PippiCode.Cards;

public sealed class PenPry() : PippiCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> StandardVars => [new DynamicVar("Percent", 100), new PryDamage()];

    private int? DamageFor(long removed) => !Light && removed <= 0 ? null
        : (int)Math.Min(int.MaxValue, Light ? removed + DynamicVars.Damage.IntValue : IsUpgraded ? 2 * removed : removed);

    private PryDamage? Aim => Pile?.Type == PileType.Hand &&
        DynamicVars["PryDamage"] is PryDamage { PreviewValue: >= 0 } preview ? preview : null;

    internal bool SkipsAttack => Aim?.SkipsAttack == true;

    protected override void AddExtraArgsToDescription(LocString description)
    {
        base.AddExtraArgsToDescription(description);
        description.Add("PryAimed", Aim is not null);
    }

    // ClearPreview restores -1. Zero is a real result when aiming at an unguarded enemy.
    private sealed class PryDamage() : DynamicVar("PryDamage", -1)
    {
        internal bool SkipsAttack { get; private set; }

        public override void UpdateCardPreview(CardModel card, CardPreviewMode mode, Creature? target, bool hooks)
        {
            ResetToBase();
            SkipsAttack = false;
            if (!hooks || mode == CardPreviewMode.Upgrade || card is not PenPry pry ||
                card.Pile?.Type != PileType.Hand || target is not { IsHittable: true } ||
                card.CombatState is not { } combat) return;

            long removed = HiddenCombat.StripBudget(target, card.DynamicVars["Percent"].IntValue);
            if (pry.DamageFor(removed) is not { } hit)
            {
                SkipsAttack = true;
                PreviewValue = EnchantedValue = 0;
                return;
            }

            var dealer = card.Owner.Creature;
            EnchantedValue = pry.Light ? card.DynamicVars.Damage.BaseValue : 0;
            decimal damage = Hook.ModifyDamage(combat.RunState, combat, target, dealer, hit, ValueProp.Move,
                card, null, ModifyDamageHookType.All, mode, out _);
            // The dry run still sees the old Block. Offset it after attack modifiers
            // so HP-loss limits apply to the full strike, without spending any Block.
            var results = CreatureCmd.GetDamageResultsPreview(combat.RunState, combat, target, damage + removed,
                ValueProp.Move, dealer, card, DamagePreviewTiming.Immediate);
            PreviewValue = Math.Max(0, results.Sum(r => (long)r.TotalDamage + r.OverkillDamage) - removed);
        }
    }

    protected override async Task OnPlay(PlayerChoiceContext context, CardPlay play)
    {
        ArgumentNullException.ThrowIfNull(play.Target);
        var target = play.Target;
        var stripped = await HiddenCombat.StripBlock(context, target, DynamicVars["Percent"].IntValue, Owner.Creature);
        if (DamageFor(stripped.Removed) is not { } damage)
        {
            PippiAttackAccents.Show(Owner.Creature, AttackAccent.PryGlance);
            return;
        }
        if (target.IsHittable)
        {
            if (stripped.Removed >= 1000 && target.Monster is Act4.Ppy boss)
                boss.Banter.Pried();
            int removed = (int)Math.Min(int.MaxValue, stripped.Removed);
            var attack = DamageCmd.Attack(damage).FromCard(this, play).Targeting(target).WithPippiHitEffect();
            using var motion = PippiSignatureAttack.Begin(Owner.Creature, SignatureAttack.PenPry,
                PippiCardAttacks.EnemyHitEffect, [target], attack, removed);
            if (stripped.BrokeHidden || (target.Block == 0 && HiddenCombat.VisibleLayer(target) == 0))
                VfxCmd.PlayOnCreatureCenter(target, "vfx/vfx_block_broken");
            else if (motion is null)
                PippiAttackAccents.Show(target, AttackAccent.ShieldChip, Math.Clamp(removed / 18f, 0.7f, 1.5f));
            await attack.Execute(context);
        }
    }

    protected override void UpgradeStandard() { }
}
