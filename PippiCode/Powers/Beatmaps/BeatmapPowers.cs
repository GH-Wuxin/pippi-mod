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
        [new DynamicVar("ElitePp", BlueZenith.ElitePp), new DynamicVar("BossPp", BlueZenith.BossPp)];

    internal static async Task Sync(PlayerChoiceContext context, Player player, CardModel? source = null)
    {
        int total = PpWallet.BlueZenithCount(player);
        if (total == 0)
            return;
        var creature = player.Creature;
        int missing = total - creature.GetPowerAmount<BlueZenithPower>();
        if (missing > 0)
            await PowerCmd.Apply<BlueZenithPower>(context, creature, missing, creature, source);
        if (creature.GetPower<BlueZenithPower>() is { } power)
        {
            var payout = PpWallet.ZenithPayout(player);
            power.DynamicVars["ElitePp"].BaseValue = payout.Elite;
            power.DynamicVars["BossPp"].BaseValue = payout.Boss;
        }
    }
}

public sealed class GalaxyCollapsePower : RareBuff, IMaxHandSizeModifier
{
    // Apply after pp rework's fixed minimum, regardless of the order the powers were acquired in.
    public int ModifyMaxHandSizeLate(Player player, int currentMaxHandSize) =>
        player == Owner.Player ? currentMaxHandSize + Amount : currentMaxHandSize;
}

public sealed class AiNoSukimaPower : RareBuff
{
    public override PowerStackType StackType => PowerStackType.Single;
    private static readonly SpireField<CardPlay, int> GainAtPlay = new(() => 0);
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Remaining", 12)];

    protected override string SmartDescriptionLocKey
    {
        get
        {
            if (IsMutable && Owner?.Player is { PlayerCombatState: not null } player && Owner.CombatState is not null)
                DynamicVars["Remaining"].BaseValue = RareCombatState.For(player).Remaining(player, "AiNoSukima", 12);
            return base.SmartDescriptionLocKey;
        }
    }

    public override Task BeforeCardPlayed(CardPlay play)
    {
        if (play.Player == Owner.Player && PippiBalance.IsManual(play))
            GainAtPlay[play] = 5;
        return Task.CompletedTask;
    }

    public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player != Owner.Player || GainAtPlay[play] == 0)
            return Task.CompletedTask;
        int gain = GainAtPlay[play] + (Owner.HasPower<BpmPower>() ? 0 : BpmPower.StartingBpm);
        GainAtPlay[play] = 0;
        if (!RareCombatState.For(play.Player).SpendTurn(play.Player, "AiNoSukima", 12, play))
            return Task.CompletedTask;
        return PowerCmd.Apply<BpmPower>(context, Owner, gain, Owner, play.Card);
    }
}

public sealed class HarumachiCloverPower : InstancedPippiPower
{
    private int _playedOn;
    private int _lastGrant = -1;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        _playedOn = Owner.Player!.PlayerCombatState!.TurnNumber;
        return Task.CompletedTask;
    }

    public override decimal ModifyHandDraw(Player player, decimal count) =>
        player == Owner.Player && player.PlayerCombatState!.TurnNumber != _playedOn ? count + 1 : count;

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState state)
    {
        if (player != Owner.Player || Owner.IsDead)
            return;
        int turn = player.PlayerCombatState!.TurnNumber;
        if (turn == _playedOn || turn == _lastGrant)
            return;
        _lastGrant = turn;
        await PlayerCmd.GainEnergy(2, player);
        await PowerCmd.Apply<StrengthPower>(context, Owner, 5, Owner, null);
        await PowerCmd.Apply<DexterityPower>(context, Owner, 5, Owner, null);
    }

    public override async Task AfterSideTurnEnd(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (!participants.Contains(Owner) || Owner.IsDead || _lastGrant != Owner.Player!.PlayerCombatState!.TurnNumber)
            return;
        if (Amount > 1)
            await PowerCmd.Decrement(this);
        else
        {
            var owner = Owner;
            await PowerCmd.Remove(this);
            await CreatureCmd.Kill(owner);
        }
    }
}
