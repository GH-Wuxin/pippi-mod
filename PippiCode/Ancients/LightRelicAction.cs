using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Runs;

namespace Pippi.PippiCode.Ancients;

public interface ILightActiveRelic
{
    bool CanActivate { get; }
    Task Activate(PlayerChoiceContext context);
}

// A click is only a request. Run the effect on the normal synchronized game
// queue, with the same player-choice lifecycle as a potion, including replays.
[HarmonyPatch(typeof(NRelicInventory), "OnRelicClicked")]
internal static class LightRelicClick
{
    private static bool Prefix(RelicModel model)
    {
        if (model is not ILightActiveRelic || !model.IsMutable ||
            model.Owner is not { } owner || !LocalContext.IsMe(owner) ||
            RunManager.Instance.ActionQueueSynchronizer?.CombatState != ActionSynchronizerCombatState.PlayPhase ||
            CombatManager.Instance.IsPlayerReadyToEndTurn(owner) ||
            !LightRelicAction.Ready(owner, model)) return true;
        for (int i = 0; i < owner.Relics.Count; i++)
        {
            if (owner.Relics[i] != model) continue;
            RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(
                new LightRelicAction(owner, (uint)i, (uint)owner.PlayerCombatState!.TurnNumber));
            return false;
        }
        return true;
    }
}

public sealed class LightRelicAction(Player player, uint slot, uint turn) : GameAction
{
    public override ulong OwnerId => player.NetId;
    public override GameActionType ActionType => GameActionType.CombatPlayPhaseOnly;

    internal static bool Ready(Player player, RelicModel relic) =>
        !CombatManager.Instance.IsOverOrEnding && player.PlayerCombatState?.Phase == PlayerTurnPhase.Play &&
        player.Creature.IsAlive && LightHandLimit.Enabled(player) &&
        relic.Owner == player && !relic.IsMelted && relic is ILightActiveRelic { CanActivate: true };

    protected override async Task ExecuteAction()
    {
        if (player.PlayerCombatState?.TurnNumber != turn || slot >= player.Relics.Count) return;
        var relic = player.Relics[(int)slot];
        if (!Ready(player, relic)) return;
        var context = new GameActionPlayerChoiceContext(this);
        context.PushModel(relic);
        try { await ((ILightActiveRelic)relic).Activate(context); }
        finally { context.PopModel(relic); }
    }

    public override INetAction ToNetAction() => new NetLightRelicAction { Slot = slot, Turn = turn };
}

// ActionTypes.Initialize discovers INetAction implementations in loaded mods.
// The sender is resolved by the game, never trusted from the packet payload.
public struct NetLightRelicAction : INetAction
{
    internal uint Slot;
    internal uint Turn;

    public GameAction ToGameAction(Player player) => new LightRelicAction(player, Slot, Turn);

    public void Serialize(PacketWriter writer)
    {
        writer.WriteUInt(Slot);
        writer.WriteUInt(Turn);
    }

    public void Deserialize(PacketReader reader)
    {
        Slot = reader.ReadUInt();
        Turn = reader.ReadUInt();
    }
}
