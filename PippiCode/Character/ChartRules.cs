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
        internal bool First, FirstAttack, AfterAttack, Sequence, Changed, DrawOtherSong;
        internal Creature? Previous;
        internal int ExtraHits, CompletedHits, TargetHits;
        internal bool FreeRepeat, Alternates, ChangeResolved;
        internal int BpmPaid, ComboPaid;
        internal AttackCommand? Attack;
    }

    private readonly ConditionalWeakTable<CardPlay, PlayInfo> _plays = new();
    internal PlayInfo Info(CardPlay play) => _plays.GetOrCreateValue(play);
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
    private int _cards, _attacks, _bpmPayments, _comboPaid, _comboBase, _heat, _doubleBlock;
    private int _extraHits, _doubleTime;
    private bool _playedChartThisTurn;
    private bool _bigNote, _magnetUsed;
    // DT+ and Big Note get the first reserved replays; Bancho DT owns the
    // last. Native replays in between remain ordinary paid plays.
    private readonly Dictionary<CardModel, (int Count, PlayInfo Initial)> _doubleTimePlays = [];
    private CardType _previous, _penultimate;
    private Creature? _lastTarget;
    private bool _changedThisTurn, _multiple, _blocked, _blockedLast;
    private readonly HashSet<Creature> _attacked = [];
    private readonly HashSet<CardModel> _handExhaust = [];
    private readonly Dictionary<CardModel,int> _ange = [];
    private readonly HashSet<CardModel> _auto = [];
    private readonly HashSet<CardModel> _redirected = [];
    private readonly HashSet<Creature> _countering = [];

    internal void StartTurn()
    {
        _cards = _attacks = _bpmPayments = _comboPaid = _extraHits = _doubleTime = 0;
        _bigNote = _magnetUsed = false;
        _playedChartThisTurn = false;
        _doubleTimePlays.Clear();
        _comboBase = Fight.ComboSpent;
        _penultimate = _previous = CardType.None;
        _lastTarget = null;
        _changedThisTurn = _multiple = false;
        _blockedLast = _blocked;
        _blocked = false;
        _attacked.Clear();
        _auto.Clear();
        _redirected.Clear();
    }

    internal bool Highlights(PippiCard card)
    {
        if (card is EndingSpike or FingerSwitch or Gumbarlzo)
            return _penultimate == CardType.Attack && _previous == CardType.Skill;
        if (card is BeatmapCard && IsChanging(card))
            return card is SidetrackedDay or CycleHit or SaveMe or KyouranHeyKids or DiscoPrince or Tsukinami;
        return card switch
        {
            Flow => _previous == CardType.Attack,
            Opener => _attacks == 0,
            FirstStorm => _cards == 0,
            FarmPp => _changedThisTurn,
            RepeatSlider => _multiple,
            SpeedChange => _bpmPayments > 0,
            _ => false
        };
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
        note.First = _cards++ == 0;
        note.AfterAttack = _previous == CardType.Attack;
        note.Sequence = play.Card.Type == CardType.Attack && _previous == CardType.Skill && _penultimate == CardType.Attack;
        note.Alternates = Alternates(play.Card);
        bool echo = play.IsFirstInSeries && BigBeat(play.Card);
        if (echo)
        {
            _bigNote = true;
            player.GetRelic<BigNote>()!.Flash();
        }
        if (Magnet(play.Card))
        {
            _magnetUsed = true;
            if (play.ResultPile == PileType.Hand) player.GetRelic<MagneticSwitch>()!.Flash();
        }
        _penultimate = _previous;
        _previous = play.Card.Type;
        bool attack = play.Card.Type == CardType.Attack;
        if (Light && play.IsFirstInSeries)
        {
            _doubleTimePlays.Remove(play.Card);
            int repeats = (attack ? _doubleTime : 0) + (echo ? 1 : 0);
            if (play.PlayCount > 1)
                _doubleTimePlays[play.Card] = (Math.Min(repeats, play.PlayCount - 1), note);
            if (attack) _doubleTime = 0;
        }
        else if (Light && _doubleTimePlays.TryGetValue(play.Card, out var dt) &&
            (play.PlayIndex <= dt.Count || Act4.BanchoDt.IsFreeReplay(play)))
        {
            note.FreeRepeat = true;
            note.ComboPaid = dt.Initial.ComboPaid;
            note.BpmPaid = dt.Initial.BpmPaid;
        }
        if (play.IsLastInSeries) _doubleTimePlays.Remove(play.Card);
        if (!attack) return;
        note.FirstAttack = _attacks++ == 0;
        note.Previous = _lastTarget;
        _lastTarget = play.Target;
        note.ExtraHits = _extraHits;
        _extraHits = 0;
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
        if (play != null && Info(play).FreeRepeat) return Info(play).BpmPaid == amount;
        if (!CanPay(player, amount) || Self.GetPower<BpmPower>() is not { } bpm) return false;
        if (play != null) Info(play).BpmPaid = amount;
        int charged = Light && Self.HasPower<FreedomDivePower>()
            ? Math.Min(amount, Math.Max(0, bpm.Amount - FreedomDivePower.Floor)) : amount;
        if (charged > 0) await PowerCmd.ModifyAmount(ctx, bpm, -charged, Self, card);
        // A payment against FREEDOM DiVE's floor still triggers spend effects exactly once.
        _bpmPayments++;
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

    private async Task<bool> SpendCombo(PlayerChoiceContext ctx, int amount, CardPlay play)
    {
        if (Info(play).FreeRepeat) return amount > 0 && Info(play).ComboPaid == amount;
        if (amount <= 0 || Fight.Combo < amount || await Fight.LoseCombo(Self, amount) != amount) return false;
        Info(play).ComboPaid = amount;
        if (HasGift<Tuning>())
        {
            player.GetRelic<Tuning>()!.Flash();
            await Tempo(ctx, play.Card, amount);
        }
        _comboPaid += amount;
        await BonusBlock(Amount<BreakGuardPower>());
        return true;
    }

    internal bool IsChanging(CardModel card) => _song != null && _song != card.GetType() && !IsDjGuest(card);
    internal async Task OpenSong(PlayerChoiceContext ctx, CardPlay play)
    {
        var song = play.Card.GetType();
        bool changed = IsChanging(play.Card) || Info(play).Alternates;
        if (!IsDjGuest(play.Card)) _song = song;
        // A guest still counts as a Beatmap played, e.g. for Rest Slider.
        bool first = _heard.Add(song);
        Info(play).Changed = changed;
        if (Light && !_playedChartThisTurn)
        {
            _playedChartThisTurn = true;
            // Reserve before any nested autoplay. Look in the pile only once this chart resolves.
            Info(play).DrawOtherSong = Peppy.Active(player) || player.GetRelic<OsuStable>() is { IsMelted: false };
        }
        if (changed) await TriggerSongChange(ctx,play);
        if (Amount<SliderEncorePower>() is > 0 and var layers)
        {
            await BonusBlock(layers * 4);
            if (first) await PlayerCmd.GainEnergy(layers, player);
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
        _changedThisTurn = true;
        if (Light && player.GetRelic<Headphones>() is { IsMelted: false } headphones)
        {
            headphones.Flash();
            await Tempo(ctx, play.Card, 10);
        }
        if (Light && player.GetRelic<Peppy>() is { IsMelted: false } peppy)
        {
            peppy.Flash();
            await ComboGain(ctx, play.Card, 20);
        }
        if (Light)
        {
            await BonusBlock(2);
            PippiCardFolio.Echo(Self,"song_change");
        }
        foreach (var card in Hand.OfType<AngeDuBlancPur>().ToArray())
        {
            _ange[card] = _ange.GetValueOrDefault(card) + 1;
            card.InvokeEnergyCostChanged();
        }
        if (Amount<GapChordPower>() is > 0 and var hit)
        {
            PippiCardFolio.Echo(Self,"ai_no_sukima");
            await Pulse(ctx, hit);
        }
        if (Amount<ChimeraPower>() is > 0 and var echo)
        {
            _extraHits += echo;
            PippiCardFolio.Echo(Self,"sound_chimera");
        }
        for (int i = 0; i < Amount<PrayerPower>() && Live; i++)
            if (await Recover(c => !Light || c.Type is not (CardType.Status or CardType.Curse)) != null) PippiCardFolio.Echo(Self,"yuuaku_no_inori");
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

    private static async Task<bool> Auto(PlayerChoiceContext ctx, CardPlay play, CardModel? card)
    {
        if (card == null || CombatManager.Instance.IsOverOrEnding || play.Player.Creature.IsDead) return false;
        using var queue = RareAutoQueue.Start(play,[card],1);
        return queue != null && await queue.Play(card, () => PartyReplay.Play(ctx, card, null));
    }
    private async Task<CardModel?> Choose(PlayerChoiceContext ctx, CardModel src, IEnumerable<CardModel> pool)
    {
        var list = pool.Where(c => c != src).ToList();
        if (list.Count < 2) return list.FirstOrDefault();
        return (await CardSelectCmd.FromSimpleGrid(ctx, list, player,
            new CardSelectorPrefs(new LocString("cards",src switch
            {
                Miss => "PIPPI-V7_BURN.selectionScreenPrompt",
                SkipIntro or SightRead or SidetrackedDay or DiscoPrince => "PIPPI-V7_STACK.selectionScreenPrompt",
                _ => src.Id.Entry + ".selectionScreenPrompt"
            }),1))).FirstOrDefault();
    }
    private async Task<int> Burn(PlayerChoiceContext ctx, CardModel src, bool many = false, bool discard = false)
    {
        if (discard)
        {
            var one = await Choose(ctx,src,Hand.Concat(Pile(PileType.Discard).Cards));
            return one != null && (await CardCmd.Exhaust(ctx,one))?.success == true ? 1 : 0;
        }
        if (!Hand.Any(c => c != src)) return 0;
        var prefs = new CardSelectorPrefs(CardSelectorPrefs.ExhaustSelectionPrompt, many ? 0 : 1,
            many ? Hand.Count : 1) { RequireManualConfirmation = many };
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
