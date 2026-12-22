using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Difficulty;
using Pippi.PippiCode.Powers;

namespace Pippi.PippiCode.Act4;

public sealed partial class BanchoStats
{
    // Called by the actual Rise move, not by combat setup, a damage threshold
    // or a scripted re-entry into the same phase.
    internal static async Task PhaseChanged(ICombatState combat)
    {
        foreach (var player in combat.Players)
        {
            if (player.GetRelic<BanchoStats>() is not { Reworked: true, IsMelted: false } gift ||
                !player.Creature.IsAlive) continue;
            gift.Flash();
            var context = new ThrowingPlayerChoiceContext();
            await gift.GainBpm(context, 100);
            if (player.Creature.GetPower<ComboPower>() is { } combo)
                await combo.GainCombo(context, 200);
        }
    }
}

public sealed partial class BanchoHr
{
    public override async Task AfterPowerAmountChanged(PlayerChoiceContext context, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (!Reworked || amount <= 0 || power is not StrengthPower || power.Owner.Monster is not Ppy ||
            !Owner.Creature.IsAlive) return;
        Flash();
        await PowerCmd.Apply<StrengthPower>(context, Owner.Creature, amount, Owner.Creature, null);
    }
}

public sealed partial class BanchoKick : ILightActiveRelic
{
    private int _usedTurn;
    private CardModel? _kicked;
    internal bool IsDeleting(CardModel card) => card == _kicked;

    public override Task BeforeCombatStart()
    {
        _kicked = null;
        _usedTurn = 0;
        return Task.CompletedTask;
    }

    private bool Eligible(CardModel card)
    {
        if (card.Owner != Owner || card.Pile?.Type != PileType.Exhaust ||
            Owner.Creature.CombatState is not { } combat ||
            card.TargetType == TargetType.AnyEnemy && combat.HittableEnemies.Count == 0) return false;
        // Only waive energy. In particular, Yomi Yori still requires 100 Combo.
        card.CanPlay(out var reason, out _);
        return (reason & ~UnplayableReason.EnergyCostTooHigh) == 0 &&
               Hook.ShouldPlay(combat, card, out _, AutoPlayType.Default);
    }

    public bool CanActivate => Reworked && Turn > 0 && _usedTurn != Turn && _kicked == null &&
                               PileType.Exhaust.GetPile(Owner).Cards.Any(Eligible);

    public async Task Activate(PlayerChoiceContext context)
    {
        if (!CanActivate) return;
        var selected = (await CardSelectCmd.FromCombatPile(context, PileType.Exhaust.GetPile(Owner),
            Owner, Choose(0, 1), Eligible)).SingleOrDefault();
        if (selected == null || !CanActivate || !Eligible(selected)) return;
        _usedTurn = Turn;
        _kicked = selected;
        Flash();
        try { await CardCmd.AutoPlay(context, selected, null); }
        finally { _kicked = null; }
    }

    // One native play series, one result location. No second exhaust event.
    public override CardLocation ModifyCardPlayResultLocation(CardModel card, bool isAutoPlay, ResourceInfo resources,
        CardLocation location) => card == _kicked && isAutoPlay
            ? new CardLocation(Owner, PileType.None, CardPilePosition.Bottom) : location;
}

public sealed partial class BanchoRoll : ILightActiveRelic
{
    private int _usedTurn;
    public override Task BeforeCombatStart()
    {
        _usedTurn = 0;
        return Task.CompletedTask;
    }

    public bool CanActivate => Reworked && Turn > 0 && _usedTurn != Turn &&
                               PileType.Hand.GetPile(Owner).Cards.Count > 0;

    public async Task Activate(PlayerChoiceContext context)
    {
        if (!CanActivate) return;
        _usedTurn = Turn;
        var cards = PileType.Hand.GetPile(Owner).Cards.ToArray();
        Flash();
        await CardCmd.DiscardAndDraw(context, cards, cards.Length);
    }
}

public sealed partial class BanchoStart
{
    private bool _started;
    private async Task OpeningHand(PlayerChoiceContext context)
    {
        if (_started) return;
        _started = true;
        var draw = PileType.Draw.GetPile(Owner);
        var hand = PileType.Hand.GetPile(Owner);
        int count = Math.Min(3, Math.Min(draw.Cards.Count, LightHandLimit.For(Owner) - hand.Cards.Count));
        if (count <= 0) return;
        Flash();
        var selected = draw.Cards.Count == count ? draw.Cards.ToArray() :
            (await CardSelectCmd.FromCombatPile(context, draw, Owner, Choose(count, count))).ToArray();
        await CardPileCmd.Add(selected.Where(c => c.Pile == draw).ToArray(), PileType.Hand);
    }
}

public sealed partial class BanchoDt
{
    private int _usedTurn;

    public override Task BeforeCombatStart()
    {
        _usedTurn = 0;
        return Task.CompletedTask;
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int count) =>
        card.Owner == Owner && Reworked && Turn > 0 && _usedTurn != Turn &&
        Owner.Creature.CombatState?.CurrentSide == CombatSide.Player ? count + 1 : count;

    // Only the engine's actual series creation commits the charge. Tooltip
    // queries don't, and nested cards see an already consumed turn.
    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        _usedTurn = Turn;
        Flash();
        return Task.CompletedTask;
    }

}

public sealed partial class BanchoMap
{
    private CardModel? _song;
    private static bool CanCopy(CardModel card) =>
        card is BeatmapCard { Type: CardType.Attack or CardType.Skill };

    internal override bool CanOffer(Player player) =>
        !LightHandLimit.Enabled(player) || player.Deck.Cards.Any(CanCopy);

    public override Task BeforeCombatStart()
    {
        _song = null;
        return Task.CompletedTask;
    }

    private async Task CopySong(PlayerChoiceContext context)
    {
        if (_song == null)
        {
            var pool = Owner.Deck.Cards.Where(CanCopy).ToArray();
            if (pool.Length == 0) return;
            _song = pool.Length == 1 ? pool[0] :
                (await CardSelectCmd.FromSimpleGrid(context, pool, Owner,
                    new CardSelectorPrefs(new LocString("relics", Id.Entry + ".lightPrompt"), 1) { RequireManualConfirmation = true })).SingleOrDefault();
            if (_song == null) return;
        }
        // Clone the permanent template, never yesterday's combat copy. A purge
        // on the generated card must not remove the deck card it came from.
        var copy = Owner.Creature.CombatState!.CloneCard(_song);
        copy.DeckVersion = null;
        Flash();
        await CardPileCmd.AddGeneratedCardToCombat(copy, PileType.Hand, Owner);
    }
}

public sealed partial class BanchoFreemod
{
    private async Task ChooseChallenge(IReadOnlyList<BanchoMod> active)
    {
        if (active.Count == 0) return;
        var chosen = active[0];
        if (active.Count > 1)
        {
            var cards = active.Select(mod => mod switch
            {
                BanchoMod.Hr => Owner.RunState.CreateCard<HardRockMod>(Owner),
                BanchoMod.Hd => Owner.RunState.CreateCard<HiddenMod>(Owner),
                BanchoMod.Dt => (CardModel)Owner.RunState.CreateCard<DoubleTimeMod>(Owner),
                _ => throw new ArgumentOutOfRangeException(nameof(mod))
            }).ToArray();
            var selected = (await CardSelectCmd.FromSimpleGrid(new BlockingPlayerChoiceContext(),
                cards, Owner, Choose(1, 1))).Single();
            chosen = active[Array.IndexOf(cards, selected)];
        }
        BanchoCombat.SetCancel(Owner, chosen);
    }
}

public sealed partial class BanchoAbort
{
    private bool _spent;
    private Creature? _attacker;

    public override Task BeforeCombatStart()
    {
        _spent = false;
        _attacker = null;
        return Task.CompletedTask;
    }

    // Run once at the start of each actual enemy attack, after turn-end effects
    // and intent replacements, before any of that attack's hits are committed.
    // HP loss previews must spend one *shared* Block pool over a multi-hit move.
    private static bool Lethal(Creature target, Creature dealer, IEnumerable<decimal> hits, ValueProp props)
    {
        if (target.HasPower<NoFailModPower>()) return false;
        var combat = dealer.CombatState!;
        int hp = target.CurrentHp;
        int spent = 0;
        foreach (decimal hit in hits)
        {
            decimal damage = Hook.ModifyDamage(combat.RunState, combat, target, dealer, hit, props, null, null,
                ModifyDamageHookType.All, CardPreviewMode.None, out _);
            // Native dry runs see the unchanged Block. Feed the already absorbed
            // portion back in once to preserve the remaining Block for each hit.
            var results = CreatureCmd.GetDamageResultsPreview(combat.RunState, combat, target, damage + spent,
                props, dealer, null, DamagePreviewTiming.Immediate);
            foreach (var result in results.Where(r => r.Receiver == target))
            {
                spent = result.BlockedDamage;
                hp -= result.UnblockedDamage;
                if (hp <= 0) return true;
            }
        }
        return false;
    }

    internal static async Task<IReadOnlyList<BanchoAbort>> Guard(Creature dealer,
        IEnumerable<Creature> targets, IEnumerable<decimal> hits, ValueProp props)
    {
        if (dealer.CombatState is not { } combat || dealer.Monster is not Ppy ||
            PippiChallengeModes.Perfect(combat.RunState)) return [];
        // Decide against the same pre-attack state. Healing one owner must not
        // change which other owners would've been killed by this attack.
        var damage = hits.ToArray();
        var guarded = new List<BanchoAbort>();
        foreach (var target in targets)
        {
            if (!target.IsAlive || target.Player?.GetRelic<BanchoAbort>() is not
                { Reworked: true, IsMelted: false, _spent: false } gift ||
                !Lethal(target, dealer, damage, props)) continue;
            guarded.Add(gift);
        }
        try
        {
            foreach (var gift in guarded)
            {
                gift._spent = true;
                gift._attacker = dealer;
                gift.Flash();
                await CreatureCmd.Heal(gift.Owner.Creature, 100);
            }
            return guarded;
        }
        catch
        {
            foreach (var gift in guarded) gift.Release();
            throw;
        }
    }

    internal void Release() => _attacker = null;

    public override decimal ModifyDamageCap(Creature? target, ValueProp props, Creature? dealer,
        CardModel? cardSource, CardPlay? cardPlay) =>
        _attacker != null && dealer == _attacker && target == Owner.Creature ? 0 : decimal.MaxValue;
}
