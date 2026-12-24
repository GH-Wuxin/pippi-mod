using System.Runtime.CompilerServices;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;
using Pippi.PippiCode.Ancients;

namespace Pippi.PippiCode.Character;

// Song state belongs to the player, never to the local audio player. A muted client,
// a track ending, or a different player's turn cannot change the rules.
internal sealed partial class ChartRules(Player player)
{
    private static readonly ConditionalWeakTable<PlayerCombatState, ChartRules> Scores = new();
    internal static ChartRules For(Player owner) =>
        Scores.GetValue(owner.PlayerCombatState!, _ => new ChartRules(owner));

    internal sealed class PlayInfo
    {
        internal bool First, FirstAttack, AfterAttack, AfterSkill, Sequence, Changed, DrawOtherSong;
        internal Creature? Previous;
        internal CardPlay? PreviousSkill;
        internal int ExtraHits, CompletedHits, TargetHits, OtherHandCards;
        internal bool Alternates, ChangeResolved;
        internal SeriesPayments? Payments;
        internal AttackCommand? Attack;
    }

    internal sealed class SeriesPayments
    {
        // Zero means the first resolution did not pay (including a failed attempt).
        internal int BpmPaid, ComboPaid;
        internal bool NewComboGain;
    }

    private readonly ConditionalWeakTable<CardPlay, PlayInfo> _plays = new();
    private readonly Dictionary<CardModel, SeriesPayments> _seriesPayments = new(ReferenceEqualityComparer.Instance);

    internal PlayInfo Info(CardPlay play) => _plays.GetOrCreateValue(play);

    private SeriesPayments PaymentsFor(CardPlay play)
    {
        var info = Info(play);
        if (info.Payments is { } assigned) return assigned;
        // Register only while executing a play. A tooltip can never create,
        // consume or replace an actual replay's payment transaction.
        var payments = new SeriesPayments();
        if (play.IsFirstInSeries)
        {
            // A separate use of the same card always starts a new transaction.
            if (play.IsLastInSeries) _seriesPayments.Remove(play.Card);
            else _seriesPayments[play.Card] = payments;
        }
        else if (_seriesPayments.TryGetValue(play.Card, out var existing))
        {
            payments = existing;
            if (play.IsLastInSeries) _seriesPayments.Remove(play.Card);
        }
        return info.Payments = payments;
    }
    private Creature Self => player.Creature;
    private ICombatState Combat => Self.CombatState!;
    // A non-Pippi player may receive a card via an external card generator.
    private readonly PippiFight _guest = new();
    private PippiFight Fight => PippiFight.For(Self) ?? _guest;
    private bool Light => LightMode.For(player);
    private readonly HashSet<Type> _heard = [];
    private Type? _song;
    // Only the exact card borrowed from the discard pile is a guest, including
    // native repeats. Any further card it plays still gets its own song rules.
    private readonly HashSet<CardModel> _djGuests = new(ReferenceEqualityComparer.Instance);
    internal bool IsDjGuest(CardModel card) => _djGuests.Contains(card);
    internal int Changes { get; private set; }
    private int _turnChanges;
    private int _wootingSpent;
    private int _cards, _attacks, _bpmPayments, _comboHalvings, _heat, _doubleBlock;
    private int _extraHits, _doubleTime;
    private int PendingAttackHits => NextExtraHits + (Light ? 0 : _normalChimeraHits);
    private int NextExtraHits
    {
        get => _extraHits;
        set
        {
            if (_extraHits == value) return;
            _extraHits = value;
            if (Light) RefreshLightPreviews(refreshAttackBonus: true);
        }
    }
    private bool _drewOtherChartThisTurn, _drawingOtherChart;
    private bool _bigNote, _magnetUsed;
    private CardModel? _magnetReturning;
    private CardType _previous, _penultimate;
    private Creature? _lastTarget;
    private bool _changedThisTurn, _multiple, _blocked, _blockedLast;
    private readonly Dictionary<CardModel,int> _ange = [];
    private readonly HashSet<CardModel> _auto = [];
    private readonly HashSet<CardModel> _redirected = [];
    private readonly HashSet<Creature> _countering = [];

    internal void StartTurn()
    {
        bool clearedChimera = _normalChimeraHits != 0;
        _normalChimeraHits = 0;
        _normalExhausts = 0;
        _previousPlay = null;
        SetQuaver(false);
        if (!Light || clearedChimera) RefreshNormalPreviews();
        _turnChanges = 0;
        _cards = _attacks = _bpmPayments = NextExtraHits = _doubleTime = 0;
        _bigNote = _magnetUsed = false;
        _drewOtherChartThisTurn = _drawingOtherChart = false;
        _magnetReturning = null;
        _penultimate = _previous = CardType.None;
        _lastTarget = null;
        _changedThisTurn = _multiple = false;
        _blockedLast = _blocked;
        _blocked = false;
        _auto.Clear();
        _redirected.Clear();
        RefreshLightPreviews(refreshAttackBonus: HasGift<TwinSticks>());
    }

    private bool HasGift<T>() where T : RelicModel =>
        LightHandLimit.Enabled(player) && player.GetRelic<T>() is { IsMelted: false };

    private bool Alternates(CardModel card) =>
        !IsDjGuest(card) && ((_previous == CardType.Attack && card.Type == CardType.Skill) ||
         (_previous == CardType.Skill && card.Type == CardType.Attack)) && HasGift<DonKat>();
    private bool Magnet(CardModel card) =>
        !_magnetUsed && card.Type == CardType.Attack && HasGift<MagneticSwitch>() &&
        ((card is BeatmapCard && IsChanging(card)) || Alternates(card));
    private bool BigBeat(CardModel card) =>
        !_bigNote && card.Type == CardType.Attack && _previous == CardType.Attack && HasGift<BigNote>();

    internal void Begin(CardPlay play)
    {
        var note = Info(play);
        if (Light || play.Card is Jump or ScorePush or MouIiKai or Quaver or TempoBrake)
            PaymentsFor(play);
        note.First = _cards++ == 0;
        note.AfterAttack = _previous == CardType.Attack;
        note.AfterSkill = _previous == CardType.Skill;
        if (!Light)
        {
            // A song change can draw or return cards after the player commits the hand.
            if (play.Card is TearRain) note.OtherHandCards = Hand.Count(c => c != play.Card);
            if (note.AfterSkill) note.PreviousSkill = _previousPlay;
            _previousPlay = play;
            if (FreeFromQuaver(play.Card)) SetQuaver(false);
        }
        if (!Light && (note.First || note.AfterSkill || play.Card.Type == CardType.Skill)) RefreshNormalPreviews();
        note.Sequence = play.Card.Type == CardType.Attack && _previous == CardType.Skill && _penultimate == CardType.Attack;
        note.Alternates = Alternates(play.Card);
        bool echo = play.IsFirstInSeries && BigBeat(play.Card);
        if (echo)
        {
            _bigNote = true;
            player.GetRelic<BigNote>()!.Flash();
        }
        _penultimate = _previous;
        _previous = play.Card.Type;
        bool attack = play.Card.Type == CardType.Attack;
        if (Light && attack && play.IsFirstInSeries) _doubleTime = 0;
        if (!attack) return;
        note.FirstAttack = _attacks++ == 0;
        note.Previous = _lastTarget;
        _lastTarget = play.Target;
        note.ExtraHits = PendingAttackHits;
        NextExtraHits = 0;
        PippiFight.RefreshHandCosts(player);
    }

    private CardPile Pile(PileType type) => type.GetPile(player);
    private IReadOnlyList<CardModel> Hand => Pile(PileType.Hand).Cards;
    private bool Live => !CombatManager.Instance.IsOverOrEnding && Self.IsAlive;
    private int Amount<T>() where T : PowerModel => Self.GetPowerAmount<T>();
    private Task BonusBlock(int amount) => amount > 0
        ? CreatureCmd.GainBlock(Self, amount, ValueProp.Unpowered, null, fast:true)
        : Task.CompletedTask;
    private Task Pulse(PlayerChoiceContext ctx, int amount) => amount > 0 && Live
        ? CreatureCmd.Damage(ctx, Combat.HittableEnemies.ToArray(), amount, ValueProp.Unpowered, Self)
        : Task.CompletedTask;
    private Task Tempo(PlayerChoiceContext ctx, CardModel? source, int amount) =>
        amount > 0 ? PowerCmd.Apply<BpmPower>(ctx, Self, amount + (Self.HasPower<BpmPower>() ? 0 : BpmPower.StartingBpm), Self, source)
        : Task.CompletedTask;
    private Task ComboGain(PlayerChoiceContext ctx, CardModel? card, int amount) =>
        Self.GetPower<ComboPower>()?.GainCombo(ctx, amount, card) ?? Task.CompletedTask;

    internal static bool CanPay(Player p, int amount) => p.Creature.GetPowerAmount<BpmPower>() - amount >=
        (!LightMode.For(p) && p.Creature.HasPower<FreedomDivePower>() ? FreedomDivePower.Floor : 0);

    internal async Task<bool> SpendBpm(PlayerChoiceContext ctx, CardModel card, int amount, CardPlay? play = null)
    {
        var payments = play is not null ? PaymentsFor(play) : null;
        if (payments is not null && !play!.IsFirstInSeries) return payments.BpmPaid > 0;
        if (!CanPay(player, amount) || Self.GetPower<BpmPower>() is not { } bpm) return false;
        if (payments is not null) payments.BpmPaid += amount;
        int charged = Light && Self.HasPower<FreedomDivePower>()
            ? Math.Min(amount, Math.Max(0, bpm.Amount - FreedomDivePower.Floor)) : amount;
        if (charged > 0) await PowerCmd.ModifyAmount(ctx, bpm, -charged, Self, card);
        // A payment against FREEDOM DiVE's floor still triggers spend effects exactly once.
        _bpmPayments++;
        if (Light && player.GetRelic<WootingKeyboard>() is { IsMelted: false } keyboard)
        {
            _wootingSpent += amount;
            if (_wootingSpent >= 120)
            {
                int energy = _wootingSpent / 120;
                _wootingSpent %= 120;
                keyboard.Flash();
                await PlayerCmd.GainEnergy(energy, player);
            }
        }
        RefreshLightPreviews();
        if (HasGift<Tuning>())
        {
            player.GetRelic<Tuning>()!.Flash();
            await ComboGain(ctx, card, amount);
        }
        if (Amount<AltDrawPower>() is > 0 and var draw)
            await CardPileCmd.Draw(ctx, draw, player);
        if (Amount<SpinWavePower>() is > 0 and var damage)
        {
            PippiCardFolio.Echo(Self, "spun_out_mod");
            await Pulse(ctx, damage);
        }
        return true;
    }

    internal async Task<bool> SpendCombo(PlayerChoiceContext ctx, int amount, CardPlay play)
    {
        var payments = PaymentsFor(play);
        if (!play.IsFirstInSeries) return payments.ComboPaid > 0;
        if (amount <= 0 || Fight.Combo < amount || await Fight.LoseCombo(Self, amount) != amount) return false;
        payments.ComboPaid = amount;
        if (HasGift<Tuning>())
        {
            player.GetRelic<Tuning>()!.Flash();
            await Tempo(ctx, play.Card, amount);
        }
        await BonusBlock(Amount<BreakGuardPower>());
        return true;
    }

    internal bool IsChanging(CardModel card) => _song != null && _song != card.GetType() && !IsDjGuest(card);

    private int ResolvedZenithfallHits(OperationZenithfall card) => card.LightHits(_turnChanges);

    internal int PreviewZenithfallHits(OperationZenithfall card)
    {
        int upcomingChange = WillChangeSong(card) ? 1 : 0;
        return PreviewHitCount(card, card.LightHits(_turnChanges + upcomingChange));
    }

    internal async Task OpenSong(PlayerChoiceContext ctx, CardPlay play)
    {
        var song = play.Card.GetType();
        bool actualChange = IsChanging(play.Card);
        bool changed = actualChange || Info(play).Alternates;
        if (!IsDjGuest(play.Card) && _song != song)
        {
            _song = song;
            if (!Light) RefreshNormalPreviews();
            if (Light) RefreshLightPreviews();
        }
        // A guest still counts as a Beatmap played, e.g. for Rest Slider.
        bool first = _heard.Add(song);
        Info(play).Changed = changed;
        if (Light && !_drewOtherChartThisTurn && !_drawingOtherChart && play.IsLastInSeries)
            Info(play).DrawOtherSong = Peppy.Active(player);
        if (changed) await TriggerSongChange(ctx,play);
        if (!Light && actualChange && Live)
        {
            RefreshNormalPreviews();
            if (first) await PlayerCmd.GainEnergy(1, player);
            await CardPileCmd.Draw(ctx, 1, player);
            if (player.GetRelic<Headphones>() is { IsMelted:false } headphones)
            {
                headphones.Flash();
                await Tempo(ctx, play.Card, 25);
            }
        }
        if (Light && Live)
        {
            await BonusBlock(Amount<SliderEncorePower>());
            for (int i = 0; i < Amount<PrayerPower>() && Live && Hand.Count < LightHandLimit.For(player); i++)
                if (await Recover(_ => true) != null)
                    PippiCardFolio.Echo(Self, "yuuaku_no_inori");
        }
    }

    internal Task ResolveAlternation(PlayerChoiceContext ctx, CardPlay play) =>
        Info(play).Alternates && !Info(play).ChangeResolved
            ? TriggerSongChange(ctx, play) : Task.CompletedTask;

    // Synthetic changes grant change bonuses, never touch the audio or
    // first-song ledger, and coalesce with a real change on the same play.
    private async Task TriggerSongChange(PlayerChoiceContext ctx, CardPlay play)
    {
        var note = Info(play);
        if (note.ChangeResolved) return;
        note.Changed = note.ChangeResolved = true;
        if (note.Alternates) player.GetRelic<DonKat>()?.Flash();
        if (HasGift<Kiai>()) await player.GetRelic<Kiai>()!.Changed();
        Changes++;
        if (Light) _turnChanges++;
        BeatmapCue.ShowChangeCount(player, Combat, Changes);
        _changedThisTurn = true;
        if (Light && player.GetRelic<Headphones>() is { IsMelted: false } headphones)
        {
            headphones.Flash();
            await Tempo(ctx, play.Card, 10);
        }
        if (player.GetRelic<Peppy>() is { IsMelted: false } peppy)
        {
            peppy.Flash();
            await ComboGain(ctx, play.Card, 20);
        }
        if (Light)
        {
            await BonusBlock(1);
            if (player.GetRelic<OsuStable>() is { IsMelted: false } stable && !Peppy.Active(player))
            {
                stable.Flash();
                await Pulse(ctx, 2);
            }
            PippiCardFolio.Echo(Self,"song_change");
            foreach (var card in Hand.OfType<AngeDuBlancPur>().ToArray())
            {
                _ange[card] = _ange.GetValueOrDefault(card) + 1;
                card.InvokeEnergyCostChanged();
            }
        }

        if (Amount<GapChordPower>() is > 0 and var hit)
        {
            PippiCardFolio.Echo(Self,"ai_no_sukima");
            if (!Light) await Pulse(ctx, hit);
            else if (Live && Combat.HittableEnemies.Count > 0 &&
                player.RunState.Rng.CombatTargets.NextItem(Combat.HittableEnemies) is { } victim)
                await CreatureCmd.Damage(ctx, victim, hit, ValueProp.Unpowered, Self);
        }
        if (Amount<ChimeraPower>() is > 0 and var echo)
        {
            if (Light) NextExtraHits += echo;
            else
            {
                _normalChimeraHits = (int)Math.Min(10_000_000L, (long)_normalChimeraHits + echo);
                RefreshNormalPreviews();
            }
            PippiCardFolio.Echo(Self,"sound_chimera");
        }
        if (!Light && Live)
        {
            // Resolve attack encores before recovering skills.
            await NormalAuto(ctx, play, Pile(PileType.Exhaust).Cards.OfType<KiaiTime>(), PileType.Exhaust);
        }
        if (!Light && Amount<PrayerPower>() > 0)
        {
            var exhausted = Pile(PileType.Exhaust);
            var last = exhausted.Cards.Reverse().Where(c => c.Type == CardType.Skill)
                .Take(Amount<PrayerPower>()).ToArray();
            foreach (var c in last)
            {
                if (!Live || Hand.Count >= CardPile.MaxCardsInHand) break;
                if (c.Pile == exhausted) await CardPileCmd.Add(c, PileType.Hand);
            }
            if (last.Length > 0) PippiCardFolio.Echo(Self,"yuuaku_no_inori");
        }
        int draw = Self.Powers.OfType<SupporterPower>().Count();
        if (Light && draw > 0 && Live) await CardPileCmd.Draw(ctx, draw, player);
    }

    internal int HeldDiscount(CardModel c) => c is ImageMaterial ? _attacks : _ange.GetValueOrDefault(c);

    private async Task<CardModel?> Recover(Func<CardModel,bool> accept)
    {
        var pile = Pile(PileType.Exhaust);
        var pool = pile.Cards.Where(accept).ToArray();
        if (pool.Length == 0) return null;
        var card = pool.Length == 1 ? pool[0] : player.RunState.Rng.CombatCardGeneration.NextItem(pool);
        if (card == null || card.Pile != pile) return null;
        await CardPileCmd.Add(card, PileType.Hand);
        return card.Pile?.Type == PileType.Hand ? card : null;
    }

    internal static async Task<bool> Auto(PlayerChoiceContext ctx, CardPlay play, CardModel? card)
    {
        if (card == null || CombatManager.Instance.IsOverOrEnding || play.Player.Creature.IsDead) return false;
        using var queue = RareAutoQueue.Start(play,[card],1);
        return queue != null && await queue.Play(card, () => PartyReplay.Play(ctx, card, null));
    }

    internal async Task ChooseAndPlay(PlayerChoiceContext ctx, CardPlay play, IEnumerable<CardModel> candidates)
    {
        if (!Live) return;
        var selected = await Choose(ctx, play.Card, candidates.Where(c => RareAutoQueue.CanAutoPlay(Combat, c)));
        if (selected == null || selected.Owner != player || !candidates.Contains(selected)) return;
        PippiSkillDisplay.Confirm(play.Card);
        await Auto(ctx, play, selected);
    }

    internal async Task<CardModel?> Choose(PlayerChoiceContext ctx, CardModel src, IEnumerable<CardModel> pool)
    {
        var list = pool.Where(c => c != src).ToList();
        if (list.Count < 2) return list.FirstOrDefault();
        return (await CardSelectCmd.FromSimpleGrid(ctx, list, player,
            new CardSelectorPrefs(new LocString("cards",src switch
            {
                Miss => "PIPPI-V7_BURN.selectionScreenPrompt",
                SkipIntro or SightRead or SidetrackedDay or DiscoPrince when Light => "PIPPI-V7_STACK.selectionScreenPrompt",
                _ => src.Id.Entry + ".selectionScreenPrompt"
            }),1))).FirstOrDefault();
    }
    internal async Task<int> Burn(PlayerChoiceContext ctx, CardModel src, bool many = false, bool discard = false, int count = 1)
    {
        if (discard)
        {
            var one = await Choose(ctx,src,Hand.Concat(Pile(PileType.Discard).Cards));
            return one != null && (await CardCmd.Exhaust(ctx,one))?.success == true ? 1 : 0;
        }
        int available = Hand.Count(c => c != src);
        if (available == 0) return 0;
        int limit = many ? available : Math.Min(count, available);
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, many ? 0 : limit, limit)
            { RequireManualConfirmation = many };
        var chosen = (await CardSelectCmd.FromHand(ctx,player,prefs,c => c != src,src)).ToArray();
        int n = 0;
        foreach (var card in chosen)
        {
            if (card.Pile?.Type != PileType.Hand) continue;
            using var fx = src is BoxSelect ? PippiSkillDisplay.TrackExhaust(card, SkillStyle.BoxSelect) : null;
            if ((await CardCmd.Exhaust(ctx,card))?.success == true) n++;
        }
        return n;
    }
    private async Task RetainOne(PlayerChoiceContext ctx, CardModel source)
    {
        if (!Hand.Any(c => c != source)) return;
        var prefs = new CardSelectorPrefs(new LocString("cards","PIPPI-V7_RETAIN.selectionScreenPrompt"),1);
        foreach (var c in await CardSelectCmd.FromHand(ctx,player,prefs,c => c != source,source))
            c.GiveSingleTurnRetain();
    }
    private async Task Top(PlayerChoiceContext ctx, CardModel source, PileType from, Func<CardModel,bool> accept)
    {
        var card = await Choose(ctx,source,Pile(from).Cards.Where(accept));
        if (card?.Pile?.Type == from)
            await CardPileCmd.Add(card,PileType.Draw,CardPilePosition.Top);
    }
    private async Task Hit(PlayerChoiceContext ctx, CardPlay play, decimal damage, int hits = 1, Creature? target = null)
    {
        if (!Live || hits < 1) return;
        var card = (PippiCard)play.Card;
        var hit = card is YomiYori ? "vfx/vfx_big_slash_impact" : PippiCardAttacks.EnemyHitEffect;
        var command = DamageCmd.Attack(damage).FromCard(card,play).WithPippiHitEffect(hit);
        if (target is { IsHittable:true }) command.Targeting(target);
        else if (target != null) return;
        else if (card.TargetType == TargetType.AllEnemies) command.TargetingAllOpponents(Combat);
        else if (card.TargetType == TargetType.RandomEnemy) command.TargetingRandomOpponents(Combat);
        else if (play.Target is { IsHittable:true } enemy) command.Targeting(enemy);
        else return;
        command.WithHitCount(hits).OnlyPlayAnimOnce();
        await command.ExecutePresented(ctx, card, target:target ?? play.Target);
    }
}
