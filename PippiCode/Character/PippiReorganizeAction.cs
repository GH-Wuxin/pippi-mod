using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

namespace Pippi.PippiCode.Character;

/// <summary>Native action synchronization discovers mod INetAction implementations.</summary>
public sealed class NetPippiReorganizeAction : INetAction
{
    public int TurnNumber { get; set; }
    public void Serialize(PacketWriter writer) => writer.WriteInt(TurnNumber);
    public void Deserialize(PacketReader reader) => TurnNumber = reader.ReadInt();
    public GameAction ToGameAction(Player player) => new PippiReorganizeAction(player, TurnNumber);
}

public sealed class PippiReorganizeAction(Player player, int turnNumber) : GameAction
{
    public override ulong OwnerId => player.NetId;
    public override GameActionType ActionType => GameActionType.CombatPlayPhaseOnly;
    public override INetAction ToNetAction() => new NetPippiReorganizeAction { TurnNumber = turnNumber };

    protected override async Task ExecuteAction()
    {
        try
        {
            if (player.PlayerCombatState?.TurnNumber != turnNumber || !PippiReorganize.CanUse(player))
                return;
            await PippiReorganize.Execute(new GameActionPlayerChoiceContext(this), player);
        }
        finally
        {
            PippiReorganize.NotifyChanged(player);
        }
    }

    protected override void CancelAction() => PippiReorganize.NotifyChanged(player);
}

internal static class PippiReorganize
{
    internal static event Action<Player>? Changed;

    internal static LocString Text(string key) => new("gameplay_ui", "PIPPI_REORGANIZE." + key);
    internal static void NotifyChanged(Player player) => Changed?.Invoke(player);

    internal static bool CanUse(Player player) =>
        player.Character is PippiCharacter &&
        player.PlayerCombatState is { Phase: PlayerTurnPhase.Play } state &&
        state.Hand.Cards.Count > 0 && !player.Creature.IsDead &&
        CombatManager.Instance.IsInProgress && !CombatManager.Instance.IsOverOrEnding &&
        !CombatManager.Instance.PlayerActionsDisabled &&
        !CombatManager.Instance.IsPlayerReadyToEndTurn(player) &&
        PippiBalance.For(player) is { ReorganizeUsed: false, ReorganizePending: false };

    internal static async Task Execute(PlayerChoiceContext context, Player player)
    {
        if (PippiBalance.For(player) is not { } data || !CanUse(player))
            return;
        data.ReorganizePending = true;
        NotifyChanged(player);
        context.PushModel(player.Character);
        try
        {
            var selected = (await CardSelectCmd.FromHand(context, player,
                new CardSelectorPrefs(Text("select"), 0, Math.Min(3, player.PlayerCombatState!.Hand.Cards.Count))
                {
                    Cancelable = true,
                    RequireManualConfirmation = true,
                    PretendCardsCanBePlayed = true
                }, null, player.Character)).Distinct().Take(3).ToList();
            selected.RemoveAll(c => c.Owner != player || c.Pile?.Type != PileType.Hand);
            if (selected.Count == 0 || CombatManager.Instance.IsOverOrEnding)
                return;

            var statuses = selected.Where(c => c.Type == CardType.Status).ToList();
            var exhaust = new HashSet<CardModel>();
            if (statuses.Count > 0)
            {
                foreach (var card in await CardSelectCmd.FromSimpleGrid(context, statuses, player,
                    new CardSelectorPrefs(Text("exhaust_select"), 0, Math.Min(2, statuses.Count))
                    {
                        Cancelable = true,
                        RequireManualConfirmation = true,
                        PretendCardsCanBePlayed = true
                    }))
                    if (statuses.Contains(card) && exhaust.Count < 2)
                        exhaust.Add(card);
            }

            if (CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead)
                return;
            // Reserve the use before moving anything: exhaust/draw hooks can themselves
            // cause further game actions, but cannot open a second use of this ability.
            data.ReorganizeUsed = true;
            int replaced = 0;
            foreach (var card in selected)
            {
                if (card.Pile?.Type != PileType.Hand)
                    continue;
                if (exhaust.Contains(card) &&
                    (await CardCmd.Exhaust(context, card))?.success == true)
                {
                    replaced++;
                }
                else if (card.Pile?.Type == PileType.Hand)
                {
                    await CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Bottom);
                    if (card.Pile?.Type == PileType.Draw)
                        replaced++;
                }
            }

            if (replaced > 0)
                // This is a real native draw: No Draw, hand size, draw-triggered
                // afflictions and the existing limited BPM draw budget still apply.
                await CardPileCmd.Draw(context, replaced, player);
        }
        finally
        {
            context.PopModel(player.Character);
            data.ReorganizePending = false;
            NotifyChanged(player);
        }
    }
}
