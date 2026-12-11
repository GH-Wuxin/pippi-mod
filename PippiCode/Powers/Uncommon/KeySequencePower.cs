using Pippi.PippiCode.Character;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Pippi.PippiCode.Powers;

public sealed class KeySequencePower : TurnLimitedPippiPower
{
    private int _step;
    private int _drawPerInstance;
    private int AvailableInstances => Math.Max(0, Amount - (LightMode.For(Owner.Player) ? TriggersThisTurn : 0));
    internal bool VisualAvailable => AvailableInstances > 0;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("SequenceDraw", 1)];

    internal void UpgradeDraw(int cards)
    {
        if (cards <= _drawPerInstance) return;
        _drawPerInstance = cards;
        DynamicVars["SequenceDraw"].BaseValue = cards;
        InvokeDisplayAmountChanged();
    }
    internal int VisualProgress => VisualAvailable ? _step : 0;
    private readonly HashSet<CardPlay> _pending = new(ReferenceEqualityComparer.Instance);

    public override Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combat)
    {
        if (participants.Contains(Owner))
        {
            _step = 0;
            TriggersThisTurn = 0;
        }
        return Task.CompletedTask;
    }

    public override Task BeforeCardPlayed(CardPlay play)
    {
        if (play.Player != Owner.Player || !play.IsFirstInSeries || LightMode.For(play.Player) && !PippiBalance.IsManual(play))
            return Task.CompletedTask;
        bool completes = _step == 2 && play.Card.Type == CardType.Attack;
        if (completes)
            _pending.Add(play);
        _step = play.Card.Type switch
        {
            CardType.Attack => 1,
            CardType.Skill when _step == 1 => 2,
            _ => 0
        };
        if (VisualAvailable && _step > 0)
            PippiPowerDisplay.Signal(Owner, PowerStyle.KeySequence, PowerBeat.Input, value: completes ? 3 : _step);
        else
            PippiPowerDisplay.Refresh(Owner);
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (!_pending.Remove(play))
            return;
        int instances = AvailableInstances;
        if (instances == 0) return;
        if (LightMode.For(play.Player)) TriggersThisTurn += instances;
        Flash();
        PippiPowerDisplay.Signal(Owner, PowerStyle.KeySequence);
        int energy = play.Player.PlayerCombatState!.Energy;
        int draw = (int)Math.Min(int.MaxValue, (long)instances * Math.Max(1, _drawPerInstance));
        await PlayerCmd.GainEnergy(Math.Min(instances, int.MaxValue - Math.Max(0, energy)), play.Player);
        if (play.Player.PlayerCombatState.Energy > energy)
            PippiPowerDisplay.Signal(Owner, PowerStyle.KeySequence, PowerBeat.Energy);
        if ((await CardPileCmd.Draw(context, draw, play.Player)).Any())
            PippiPowerDisplay.Signal(Owner, PowerStyle.KeySequence, PowerBeat.Draw);
    }
}
