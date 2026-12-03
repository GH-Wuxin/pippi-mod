using BaseLib.Hooks;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Progression;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Powers;

public sealed class FreedomDivePower : RareBuff
{
    public const int Floor = 222;
    public override PowerStackType StackType => PowerStackType.Single;
}

public sealed class BlueZenithPower : RareBuff
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DynamicVar("NormalPp", BlueZenith.NormalPp), new DynamicVar("ElitePp", BlueZenith.ElitePp),
         new DynamicVar("BossPp", BlueZenith.BossPp)];

    internal static async Task Sync(PlayerChoiceContext context, Player player, CardModel? source = null)
    {
        int total = PpWallet.BlueZenithCount(player);
        int missing = total - player.Creature.GetPowerAmount<BlueZenithPower>();
        if (missing > 0)
            await PowerCmd.Apply<BlueZenithPower>(context, player.Creature, missing, player.Creature, source);
        if (player.Creature.GetPower<BlueZenithPower>() is { } power)
        {
            var payout = PpWallet.ZenithPayout(player);
            power.DynamicVars["NormalPp"].BaseValue = payout.Normal;
            power.DynamicVars["ElitePp"].BaseValue = payout.Elite;
            power.DynamicVars["BossPp"].BaseValue = payout.Boss;
        }
    }
}

public sealed class GalaxyCollapsePower : RareBuff, IMaxHandSizeModifier
{
    public int ModifyMaxHandSizeLate(Player player, int currentMaxHandSize) =>
        player == Owner.Player ? currentMaxHandSize + (LightMode.For(player) ? 2 : 3) * Amount : currentMaxHandSize;

    private int _drawnThisTurn;
    private int _normalDraws;
    private bool _extraDrawApplied;

    public override decimal ModifyHandDraw(Player player, decimal count)
    {
        if (player != Owner.Player)
            return count;
        _normalDraws = Math.Max(0, (int)count);
        return count + Amount;
    }

    public override Task AfterModifyingHandDraw()
    {
        _drawnThisTurn = 0;
        _extraDrawApplied = true;
        return Task.CompletedTask;
    }

    public override async Task AfterEnergyReset(Player player)
    {
        if (player != Owner.Player)
            return;
        _extraDrawApplied = false;
        int before = player.PlayerCombatState!.Energy;
        await PlayerCmd.GainEnergy(Amount, player);
        if (player.PlayerCombatState.Energy > before)
            PippiPowerDisplay.Signal(Owner, PowerStyle.GalaxyCollapse, PowerBeat.Energy);
    }

    public override Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
    {
        if (fromHandDraw && card.Owner == Owner.Player && _extraDrawApplied &&
            ++_drawnThisTurn > _normalDraws && _drawnThisTurn <= _normalDraws + Amount)
            PippiPowerDisplay.Signal(Owner, PowerStyle.GalaxyCollapse, PowerBeat.Draw);
        return Task.CompletedTask;
    }
}

public sealed class AiNoSukimaPower : TurnLimitedPippiPower
{
    private readonly HashSet<CardPlay> _pending = new(ReferenceEqualityComparer.Instance);
    internal int VisualRemaining => Math.Max(0, Amount - TriggersThisTurn);
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Bpm", 5)];

    internal int Gain
    {
        get => DynamicVars["Bpm"].IntValue;
        set => DynamicVars["Bpm"].BaseValue = value;
    }

    public override Task BeforeCardPlayed(CardPlay play)
    {
        if (play.Player == Owner.Player && play.IsFirstInSeries && (!LightMode.For(play.Player) || PippiBalance.IsManual(play)) && TriggersThisTurn < Amount)
        {
            TriggersThisTurn++;
            _pending.Add(play);
        }
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (!_pending.Remove(play))
            return;
        int before = Owner.GetPowerAmount<BpmPower>();
        int gain = Gain + (Owner.HasPower<BpmPower>() ? 0 : BpmPower.StartingBpm);
        await PowerCmd.Apply<BpmPower>(context, Owner, gain, Owner, play.Card);
        if (Owner.GetPowerAmount<BpmPower>() > before)
            PippiPowerDisplay.Signal(Owner, PowerStyle.AiNoSukima);
        else
            PippiPowerDisplay.Refresh(Owner);
    }
}

public sealed class HarumachiCloverPower : InstancedPippiPower
{
    private int _playedOn;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(2), new CardsVar(2)];
    internal int Energy
    {
        get => DynamicVars.Energy.IntValue;
        set => DynamicVars.Energy.BaseValue = value;
    }
    internal int Cards
    {
        get => DynamicVars.Cards.IntValue;
        set => DynamicVars.Cards.BaseValue = value;
    }

    public override Task AfterApplied(Creature? applier, CardModel? source)
    {
        _playedOn = Owner.Player!.PlayerCombatState!.TurnNumber;
        return Task.CompletedTask;
    }

    public override decimal ModifyMaxEnergy(Player player, decimal energy) =>
        player == Owner.Player ? energy + Energy : energy;

    public override decimal ModifyHandDraw(Player player, decimal count) =>
        player == Owner.Player ? count + Cards : count;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner) || Owner.IsDead || Owner.Player?.PlayerCombatState?.TurnNumber == _playedOn)
            return;
        var owner = Owner;
        PippiPowerDisplay.Signal(owner, PowerStyle.Harumachi, PowerBeat.Spent, value: Amount);
        if (Amount > 1)
            await PowerCmd.Decrement(this);
        else
        {
            await PowerCmd.Remove(this);
            await CreatureCmd.Kill(owner);
        }
    }
}
