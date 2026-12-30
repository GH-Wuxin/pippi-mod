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
using BaseLib.Utils;
using Pippi.PippiCode.Character;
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
    // These records belong to the run, long before the player can choose this gift.
    private static readonly SavedSpireField<Player, int> BestBpm = new(() => 0, "PippiFirstActBpm");
    private static readonly SavedSpireField<Player, int> BestCombo = new(() => 0, "PippiFirstActCombo");
    internal static void InitializeRecords()
    {
        _ = BestBpm.Name;
        _ = BestCombo.Name;
    }

    internal static void Record(Player player, int bpm = 0, int combo = 0)
    {
        if (player.RunState.CurrentActIndex != 0 || !LightHandLimit.Enabled(player)) return;
        if (bpm > BestBpm[player]) BestBpm[player] = bpm;
        if (combo > BestCombo[player]) BestCombo[player] = combo;
    }

    public override async Task BeforeCombatStartLate()
    {
        if (!Reworked || IsMelted || !Owner.Creature.IsAlive) return;
        var context = new ThrowingPlayerChoiceContext();
        var self = Owner.Creature;
        // An older save that predates the counters keeps its normal opening values.
        if (BestBpm[Owner] > 0)
        {
            int delta = BestBpm[Owner] - self.GetPowerAmount<BpmPower>();
            if (delta != 0) await PowerCmd.Apply<BpmPower>(context, self, delta, self, null);
        }
        if (BestCombo[Owner] > 0)
        {
            var combo = self.GetPower<ComboPower>() ?? await PowerCmd.Apply<ComboPower>(context, self, 1, self, null);
            if (combo == null) return;
            int delta = BestCombo[Owner] - combo.DisplayAmount;
            if (delta > 0) await combo.GainCombo(context, delta);
            else if (delta < 0 && PippiFight.For(self) is { } fight)
            {
                fight.Combo = BestCombo[Owner];
                combo.NotifyComboChanged(delta);
                PippiFight.RefreshHandCosts(Owner);
            }
        }
        Flash();
    }
}

public sealed partial class BanchoHr
{
    public override async Task BeforeCombatStartLate()
    {
        if (!Reworked || IsMelted || !Owner.Creature.IsAlive) return;
        Flash();
        await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Owner.Creature,
            3 + Owner.RunState.Rng.CombatCardGeneration.NextInt(4), Owner.Creature, null);
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext context, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (!Reworked || amount <= 0 || power is not StrengthPower || power.Owner.Monster is not Ppy ||
            !Owner.Creature.IsAlive) return;
        Flash();
        await PowerCmd.Apply<StrengthPower>(context, Owner.Creature, amount, Owner.Creature, null);
    }
}

public sealed partial class BanchoKick
{
    private int _usedTurn = -1;
    public override Task BeforeCombatStart()
    {
        _usedTurn = -1;
        return Task.CompletedTask;
    }

    public override async Task AfterCardDrawnEarly(PlayerChoiceContext context, CardModel card, bool fromHandDraw)
    {
        if (!Reworked || IsMelted || card.Owner != Owner || _usedTurn == Turn ||
            card.Type is not (CardType.Status or CardType.Curse) || card.Pile?.Type != PileType.Hand) return;
        _usedTurn = Turn;
        Flash();
        SongDeletion.Track(card, PileType.Hand);
        await CardPileCmd.RemoveFromCombat(card);
        await CardPileCmd.Draw(context, 2, Owner, fromHandDraw);
    }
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
        var powers = draw.Cards.Where(c => c.Type == CardType.Power).ToArray();
        if (powers.Length == 0) return;
        Flash();
        await CardPileCmd.Add(powers, PileType.Hand);
    }
}

public sealed partial class BanchoDt
{
    private bool _next;

    public override Task BeforeCombatStart()
    {
        _next = false;
        return Task.CompletedTask;
    }

    internal static void ChangedPhase(ICombatState combat)
    {
        foreach (var player in combat.Players)
            if (player.GetRelic<BanchoDt>() is { Reworked: true, IsMelted: false } dt && player.Creature.IsAlive)
            {
                dt._next = true;
                dt.Flash();
            }
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int count) =>
        _next && Reworked && !IsMelted && card.Owner == Owner ? count + 1 : count;

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        _next = false;
        Flash();
        return Task.CompletedTask;
    }
}

public sealed partial class BanchoMap : ILightActiveRelic
{
    private int _usedTurn;

    internal override bool CanOffer(Player player) =>
        !LightHandLimit.Enabled(player) || player.Deck.Cards.Any(card => RankedGifts.Chart(card) && card.Type != CardType.Power);

    public override Task BeforeCombatStart()
    {
        _usedTurn = 0;
        return Task.CompletedTask;
    }

    public bool CanActivate => Reworked && !IsMelted && Turn > 0 && Turn != _usedTurn &&
        PileType.Hand.GetPile(Owner).Cards.Count < LightHandLimit.For(Owner) &&
        PileType.Discard.GetPile(Owner).Cards.Any(c => RankedGifts.Chart(c));

    public async Task Activate(PlayerChoiceContext context)
    {
        if (!CanActivate) return;
        var discard = PileType.Discard.GetPile(Owner);
        var prompt = new CardSelectorPrefs(new LocString("relics", Id.Entry + ".lightPrompt"), 0, 1)
            { Cancelable = true, RequireManualConfirmation = true };
        var card = (await CardSelectCmd.FromCombatPile(context, discard, Owner,
            prompt, c => RankedGifts.Chart(c))).SingleOrDefault();
        if (card == null || !RankedGifts.Chart(card) || card.Pile != discard || !CanActivate) return;
        _usedTurn = Turn;
        Flash();
        await CardPileCmd.Add(card, PileType.Hand);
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
        if (target.ActivePower<NoFailModPower>() != null) return false;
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
