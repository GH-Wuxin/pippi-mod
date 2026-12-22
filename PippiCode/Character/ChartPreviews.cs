using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;

namespace Pippi.PippiCode.Character;

internal sealed partial class ChartRules
{
    private bool _previewQueued, _attackBonusRefreshQueued;

    // Update only preview values. The native combat/target modifiers still run
    // against the computed base without changing the printed or upgraded values.
    internal static IEnumerable<DynamicVar> PreviewVars(PippiCard card, IEnumerable<DynamicVar> vars)
    {
        foreach (var v in vars)
            yield return (card, v.Name) switch
            {
                (HighAr or EndingSpike or SnapStop, "Damage") => new ContextDamageVar(v.BaseValue),
                (BreakSection or MyLove, "Block") => new ContextBlockVar(v.BaseValue),
                (TempoBrake, "Extra") => new BlockVar("Extra", v.BaseValue, ValueProp.Move),
                _ => v,
            };
    }

    private static ChartRules? ForPreview(CardModel card) => !card.IsCanonical
        && card.CombatState is not null && CombatManager.Instance.IsInProgress
        && card.Owner.PlayerCombatState is not null ? For(card.Owner) : null;

    private sealed class ContextDamageVar(decimal value) : DamageVar(value, ValueProp.Move)
    {
        public override void UpdateCardPreview(CardModel card, CardPreviewMode mode, Creature? target, bool hooks)
        {
            decimal value = ForPreview(card)?.CurrentDamage((PippiCard)card, BaseValue) ?? BaseValue;
            if (value == BaseValue)
            {
                base.UpdateCardPreview(card, mode, target, hooks);
                return;
            }
            var calc = new DamageVar(value, Props);
            calc.UpdateCardPreview(card, mode, target, hooks);
            PreviewValue = calc.PreviewValue;
        }
    }

    private sealed class ContextBlockVar(decimal value) : BlockVar(value, ValueProp.Move)
    {
        public override void UpdateCardPreview(CardModel card, CardPreviewMode mode, Creature? target, bool hooks)
        {
            var chart = ForPreview(card);
            decimal value = chart == null ? BaseValue : card is MyLove
                ? BaseValue + (chart._turnChanges + (chart.WillChangeSong(card) ? 1 : 0)) * card.DynamicVars["PerChange"].IntValue
                : chart.RetainedBlock(card, BaseValue);
            if (value == BaseValue)
            {
                base.UpdateCardPreview(card, mode, target, hooks);
                return;
            }
            var calc = new BlockVar(value, Props);
            calc.UpdateCardPreview(card, mode, target, hooks);
            PreviewValue = calc.PreviewValue;
        }
    }

    private decimal CurrentDamage(PippiCard card, decimal printed) => card switch
    {
        HighAr => printed + 8 * _bpmPayments,
        EndingSpike when CompletesSequence(card) => card.DynamicVars["Finish"].BaseValue,
        SnapStop => Self.Block,
        _ => printed,
    };

    private int RetainedOthers(CardModel card) => Hand.Count(c => c != card && c.ShouldRetainThisTurn);
    private decimal RetainedBlock(CardModel card, decimal printed) => printed + 3 * RetainedOthers(card);
    private bool CompletesSequence(CardModel card) =>
        card.Type == CardType.Attack && _previous == CardType.Skill && _penultimate == CardType.Attack;
    private bool WillChangeSong(CardModel card) => (card is BeatmapCard && IsChanging(card)) || Alternates(card);
    private static int AscentHits(int bpm) => bpm / 50;
    private int ReuploadHits() => 1 + Pile(PileType.Exhaust).Cards.Count;
    private int StackBlocks() => _blockedLast ? 4 : 3;
    private int BpmOnNextChart(CardModel card)
    {
        int bpm = Light ? Amount<BpmPower>() : BpmPayment.AfterPayment(card, Amount<BpmPower>());
        int doubles = !Light && Self.HasPower<SlashAltPower>() ?
            Self.Powers.OfType<SlashAltPower>().Max(p => p.Amount) - CommonCardBudget.TurnUses(Self, "SlashAlt") : 0;
        // Keep Slash Alt's actual per-turn budget untouched while hovering.
        void Gain(int amount) => bpm += doubles-- > 0 ? amount * 2 : amount;
        if (WillChangeSong(card) && player.GetRelic<Headphones>() is { IsMelted: false })
            Gain(Light ? 10 : 25);
        return Math.Min(BpmPower.Cap(Self), bpm);
    }

    private static bool HasContextText(PippiCard card) => card is AscensionToHeaven or MyLove
        or RepeatSlider or FingerSwitch or Stack or SliderTail or SnapStop or EndingSpike;

    // Begin snapshots pending hits before the song changes. AdditionalHits spends
    // them on the first attack command only. Never invoke either from a preview.
    internal int PreviewHitCount(PippiCard card, int count)
    {
        if (count <= 0) return 0;
        int bonus = Self.HasPower<ComboPower>() ? PendingAttackHits : 0;
        if (count == 1 && player.GetRelic<TwinSticks>()?.CanBoost(card, count) == true) bonus++;
        return count + bonus;
    }

    // Each count belongs to one damage clause. Splash damage, a second target,
    // a follow-up volley and a replay are independent of the first command.
    internal int PreviewPrimaryHits(PippiCard card) => PreviewHitCount(card, PrimaryHits(card));

    private int PrimaryHits(PippiCard card) => card switch
    {
        PenPry { SkipsAttack: true } => 0,
        Mmmmmmm => Mmmmmmm.RandomHits,
        StrikePippi { RiceActive: true } or Down or CantDefeatAirman => 2,
        YomiYori => 2,
        Combo when !Light => Combo.Hits,
        DoubleNote => 2,
        AFoolMoonNight => 3,
        ImageMaterial => 4,
        BassdropFreaks when !Light => 1,
        ThroughTheFireAndFlames when !Light => 1 + _normalExhausts,
        BassdropFreaks or TheBigBlack or Cards.Stream => card.DynamicVars["Hits"].IntValue,
        AscensionToHeaven => AscentHits(BpmOnNextChart(card)),
        FirstStorm => _cards == 0 ? 2 : 1,
        RepeatSlider when Light => _multiple ? 3 : 2,
        FingerSwitch when Light => CompletesSequence(card) ? 4 : 2,
        FingerSwitch => _previous == CardType.Skill ? 5 : 3,
        RepeatSlider => card.DynamicVars["Hits"].IntValue,
        FullScreenJump => FullScreenJump.HitsFor(Fight.Combo),
        SideToSide when Combat.HittableEnemies.Count == 1 => 2,
        ChordSnap chord => chord.PreviewHits(Combat.HittableEnemies.Count == 1 ? Combat.HittableEnemies.First() : null),
        Reupload => ReuploadHits(),
        _ => 1,
    };

    private static void AddNormalArgs(PippiCard card, LocString description, ChartRules? chart)
    {
        if (card is not (BoxSelect or NewCombo or TearRain or AngeDuBlancPur or SliderTail or TowerOfHeaven or Circles or
            Gumbarlzo or ImageMaterial or ComboX2 or BackhandFlick)) return;

        bool held = chart != null && card.Pile?.Type == PileType.Hand;
        description.Add("Held", held);
        int value = 0;
        CardModel? linked = null;
        if (held && chart != null)
        {
            switch (card)
            {
                case BoxSelect:
                    value = chart.Hand.Count(c => c.Type == CardType.Attack) * card.DynamicVars["Combo"].IntValue;
                    break;
                case NewCombo:
                    value = Math.Min(100 - chart.Fight.Combo % 100, ComboPower.MaximumCombo - chart.Fight.Combo);
                    break;
                case TearRain or AngeDuBlancPur or SliderTail:
                    int block = card.DynamicVars.Block.IntValue;
                    if (card is TearRain) block *= chart.Hand.Count(c => c != card);
                    if (card is AngeDuBlancPur && chart.IsChanging(card)) block = card.IsUpgraded ? 40 : 30;
                    var preview = new BlockVar(block, ValueProp.Move);
                    preview.UpdateCardPreview(card, CardPreviewMode.Normal, null, true);
                    value = (int)preview.PreviewValue;
                    if (card is SliderTail) value *= chart.RetainedOthers(card);
                    break;
                case Circles:
                    linked = chart.LastExhaustedSong();
                    break;
                case Gumbarlzo when chart._previousPlay is { Card.Type: CardType.Skill } previous:
                    if (previous.Card.Pile?.Type != PileType.Play && RareAutoQueue.CanAutoPlay(chart.Combat, previous.Card))
                        linked = previous.Card;
                    break;
                case BackhandFlick:
                    linked = BackhandFlickPower.LastAttack(card.Owner);
                    break;
                case ComboX2:
                    value = PippiTurnBonuses.For(card.Owner.PlayerCombatState!).RefundableCombo;
                    break;
                case ImageMaterial:
                    value = card.EnergyCost.GetWithModifiers(CostModifiers.All);
                    break;
            }
        }
        description.Add("Result", value);
        description.Add("HasResult", value > 0);
        description.Add("FreeNow", held && value == 0);
        description.Add("HasLink", linked != null);
        description.Add("LinkedCard", linked?.Title ?? "");
    }

    internal static void AddPreviewArgs(PippiCard card, LocString description)
    {
        bool context = card.Light && HasContextText(card);
        var chart = ForPreview(card);
        if (!card.Light || card is ImageMaterial) AddNormalArgs(card, description, chart);
        if (!context && card.Type != CardType.Attack) return;
        int hits = 0;
        if (card.Type == CardType.Attack)
        {
            int primary = chart?.PrimaryHits(card) ?? card switch
            {
                Mmmmmmm => Mmmmmmm.RandomHits,
                Combo when !card.Light => Combo.Hits,
                FingerSwitch when !card.Light => 3,
                YomiYori => 2,
                _ => 1
            };
            hits = chart?.PreviewHitCount(card, primary) ?? primary;
            bool showHits = hits > primary || (chart is not null && card switch
            {
                FingerSwitch or AscensionToHeaven or FullScreenJump => !card.Light,
                Reupload or FirstStorm => primary > 1,
                ThroughTheFireAndFlames => !card.Light && primary > 1,
                SideToSide => !card.Light && primary == 2,
                ChordSnap => primary > 2,
                _ => false,
            });
            if (!card.Light || card is FirstStorm or Reupload or ChordSnap or FullScreenJump)
            {
                description.Add("NormalLive", chart is not null && (card is not Lionheart || card.Pile?.Type == PileType.Hand));
                if (card is ChordSnap chord)
                    description.Add("KnowTarget", chart != null && (chart.Combat.HittableEnemies.Count == 1 || chord.Aiming));
            }
            if (card is ComboX2 && !card.Light) description.Add("ComboHits", hits + 1);
            description.Add("ShowHits", showHits);
            description.Add("AttackHits", hits);
            if (card is SideToSide) description.Add("SplitTargets", primary == 1);
            if (card is TouchDeviceMod)
                description.Add("TotalHits", card.DynamicVars["Taps"].IntValue + hits - 1);
        }
        if (!context) return;
        description.Add("LightLive", chart is not null);
        if (chart is null)
        {
            description.Add("LiveCount", 0);
            return;
        }
        int n = card switch
        {
            Stack => chart.StackBlocks(),
            SliderTail => chart.RetainedOthers(card) * 4,
            _ => hits,
        };
        if (n > 0 && card is SliderTail)
        {
            var block = new BlockVar(n, ValueProp.Move);
            block.UpdateCardPreview(card, CardPreviewMode.Normal, null, true);
            n = (int)block.PreviewValue;
        }
        description.Add("LiveCount", n);
    }

    internal void RefreshLightPreviews(bool refreshAttackBonus = false)
    {
        if (!Light || !CombatManager.Instance.IsInProgress) return;
        _attackBonusRefreshQueued |= refreshAttackBonus;
        if (_previewQueued) return;
        _previewQueued = true;
        Callable.From(() =>
        {
            _previewQueued = false;
            bool attackBonus = _attackBonusRefreshQueued;
            _attackBonusRefreshQueued = false;
            if (!CombatManager.Instance.IsInProgress || player.PlayerCombatState is null || !Self.IsAlive)
                return;
            foreach (var card in Hand.Where(c => (attackBonus && c.Type == CardType.Attack) ||
                (c is PippiCard p && (p is OperationZenithfall or HighAr or BreakSection or TempoBrake or StreamAttack ||
                    HasContextText(p)))).ToArray())
                NCard.FindOnTable(card, PileType.Hand)?.UpdateVisuals(PileType.Hand, CardPreviewMode.Normal);
        }).CallDeferred();
    }

    private bool HasTargets(CardModel card, Func<Creature, bool> condition) =>
        card.CurrentTarget is { IsHittable: true } target ? condition(target) : Combat.HittableEnemies.Any(condition);
    private bool CardsToDraw() => (Pile(PileType.Draw).Cards.Count != 0 || Pile(PileType.Discard).Cards.Count != 0)
        && !Self.HasPower<NoDrawPower>();
    internal static int DistinctDebuffs(Creature target) =>
        target.Powers.Where(p => p.TypeForCurrentAmount == PowerType.Debuff).Select(p => p.Id).Distinct().Count();
    private Creature? NextEnemy(Creature target) =>
        PippiFight.EnemiesFromLeft(Combat).SkipWhile(e => e != target).Skip(1).FirstOrDefault(e => e.IsHittable);

    // Only conditional payoffs printed on the card, not general gameplay
    // triggers. A target-specific branch requires an eligible current target
    // (or an eligible choice before the player aims).
    internal bool Highlights(PippiCard card) => card switch
    {
        EndingSpike or FingerSwitch or Gumbarlzo => CompletesSequence(card),
        SidetrackedDay => WillChangeSong(card) && Pile(PileType.Discard).Cards.Any(c => c is BeatmapCard),
        SaveMe => WillChangeSong(card) && Hand.Any(c => c != card && !c.ShouldRetainThisTurn),
        KyouranHeyKids => WillChangeSong(card) && CardsToDraw(),
        Tsukinami => WillChangeSong(card),
        MyLove => _turnChanges > 0 || WillChangeSong(card),
        OperationZenithfall => _turnChanges > 0 || WillChangeSong(card),
        Flow => _previous == CardType.Attack && CardsToDraw(),
        Opener => _attacks == 0 && CardsToDraw(),
        FirstStorm => _cards == 0,
        FarmPp => _changedThisTurn || Alternates(card),
        RepeatSlider => _multiple,
        HighAr or SpeedChange => _bpmPayments > 0,
        FullScreenJump => Fight.Combo >= 200,
        Stack => _blockedLast,
        BreakSection or SliderTail => RetainedOthers(card) > 0,
        Reupload => ReuploadHits() > 1,
        GuideRing => HasTargets(card, t => t.HasPower<WeakPower>()),
        OffBeat => Combat.HittableEnemies.Count > 1 && HasTargets(card, t => t.HasPower<VulnerablePower>()),
        ChordSnap => HasTargets(card, t => DistinctDebuffs(t) > 0),
        AimLock => _lastTarget is not null && HasTargets(card, t => t != _lastTarget) && CardsToDraw(),
        Overaim => HasTargets(card, t => NextEnemy(t) is not null),
        SideToSide => PippiFight.EnemiesFromLeft(Combat).Where(t => t.IsHittable).ToArray() is { Length: > 1 } ends
            && (ends[0].HasPower<WeakPower>() || ends[^1].HasPower<WeakPower>()),
        SliderTick => Pile(PileType.Draw).Cards.FirstOrDefault()?.Type == CardType.Attack,
        TempoBrake => CanPay(player, 40),
        HitThreeHundred => Fight.HealthLost > 0 && Self.CurrentHp < Self.MaxHp,
        DeleteBeatmap => Hand.Any(c => c != card && c is BeatmapCard) && CardsToDraw(),
        ComboX2 => Math.Max(_comboPaid, Fight.ComboSpent - _comboBase) > 0,
        _ => false,
    };
}
