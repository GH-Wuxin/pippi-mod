using System.Runtime.CompilerServices;
using System.Text.Json;
using BaseLib.Utils;
using Pippi.PippiCode.Character;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;

namespace Pippi.PippiCode.Progression.Events;

internal static class EventCardMarks
{
    private static readonly SavedSpireField<CardModel, int> Auto = new(() => 0, "PippiEventAuto");
    private static readonly SavedSpireField<CardModel, int> Score = new(() => 0, "PippiEventHighScore");
    private static readonly SavedSpireField<CardModel, int> ScoreSurcharge = new(() => 0, "PippiEventHighScoreCost");
    private static readonly SpireField<CardModel, int> FreeTurn = new(() => -1);

    internal static void Initialize()
    {
        Auto.CopyOnClone();
        Score.CopyOnClone();
        ScoreSurcharge.CopyOnClone();
    }

    internal static int AutoOrder(CardModel card) => Math.Abs(Auto[card]);
    internal static bool AutoCostsEnergy(CardModel card) => Auto[card] < 0;
    internal static void MarkAuto(CardModel card, int order, bool light) => Auto[card] = light ? -order : order;
    internal static void ClearAuto(CardModel card) => Auto[card] = 0;
    internal static int AdditionalPlays(CardModel card) => Score[card];
    internal static int Surcharge(CardModel card) => ScoreSurcharge[card];
    internal static bool FreeXThisTurn(CardModel card)
    {
        int markedTurn = FreeTurn[card];
        return markedTurn >= 0 && card.Owner.PlayerCombatState is { } state && markedTurn == state.TurnNumber;
    }

    internal static void KeepCopy(CardModel card, bool light)
    {
        ++Score[card];
        if (!light && !card.EnergyCost.CostsX)
            TwinDeckMarks.ReduceEnergyCost(card, 1);
    }

    internal static void MarkScore(CardModel card, int copies, bool light)
    {
        Score[card] += light ? copies : 2 * copies;
        if (light)
        {
            ++ScoreSurcharge[card];
            card.AddKeyword(CardKeyword.Exhaust);
            if (!card.EnergyCost.CostsX)
                card.EnergyCost.SetCustomBaseCost(card.EnergyCost.GetWithModifiers(CostModifiers.None) + 1);
        }
        else if (!card.EnergyCost.CostsX)
        {
            TwinDeckMarks.ReduceEnergyCost(card, 1);
        }
    }

    internal static void MakeFreeThisTurn(CardModel card, Player owner)
    {
        if (card.EnergyCost.CostsX)
            FreeTurn[card] = owner.PlayerCombatState?.TurnNumber ?? -1;
        else
            card.EnergyCost.SetThisTurn(0);
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.FromSerializable))]
    private static class RestoreScore
    {
        [HarmonyPriority(Priority.Low)]
        private static void Postfix(CardModel __result)
        {
            int surcharge = Surcharge(__result);
            if (surcharge <= 0)
                return;
            __result.AddKeyword(CardKeyword.Exhaust);
            if (!__result.EnergyCost.CostsX)
                __result.EnergyCost.SetCustomBaseCost(__result.EnergyCost.GetWithModifiers(CostModifiers.None) + surcharge);
        }
    }

    [HarmonyPatch(typeof(CardEnergyCost), nameof(CardEnergyCost.GetAmountToSpend))]
    private static class FreeX
    {
        private static void Postfix(CardModel ____card, ref int __result)
        {
            if (FreeXThisTurn(____card))
                __result = 0;
        }
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.ResolveEnergyXValue))]
    private static class ScoreX
    {
        private static void Postfix(CardModel __instance, ref int __result)
        {
            if (!FreeXThisTurn(__instance))
                __result = Math.Max(0, __result - Surcharge(__instance));
        }
    }

    [HarmonyPatch(typeof(CardModel), nameof(CardModel.SpendResources))]
    private static class CaptureFreeX
    {
        private static void Prefix(CardModel __instance, out int? __state) =>
            __state = FreeXThisTurn(__instance) ? __instance.Owner.PlayerCombatState?.Energy : null;

        private static void Postfix(CardModel __instance, int? __state, ref Task<(int, int)> __result)
        {
            if (__state is { } energy)
                __result = Capture(__instance, energy, __result);
        }

        private static async Task<(int, int)> Capture(CardModel card, int energy, Task<(int, int)> spend)
        {
            var result = await spend;
            card.EnergyCost.CapturedXValue = energy;
            return result;
        }
    }
}

internal sealed class RoomEventSave
{
    public PersonalBest? Best { get; set; }
    public string BanId { get; set; } = "";
    public int PracticeSection { get; set; }
    public int RetryBattles { get; set; }
    public bool RetryPermanent { get; set; }
    public int Tempo { get; set; }
    public int TempoBattles { get; set; }
    public int TempoAct { get; set; } = -1;
    public int TrialBattles { get; set; }
    public bool TrialLight { get; set; }
    public bool TimedWager { get; set; }
    public int SubmitBattles { get; set; }
    public bool SubmitLight { get; set; }
    public int FullPracticeAct { get; set; } = -1;
    public int FullPracticeWins { get; set; }
    public bool FullPracticeLight { get; set; }
    public int BossBuffAct { get; set; } = -1;
    public int BossBuff { get; set; }
    public string LastBattle { get; set; } = "";
    public bool LastTrialOnlyGold { get; set; }
    public bool LastCutTimedOut { get; set; }
    public string? BattleEventResult { get; set; }
    public List<SerializableRelic> BattleChoices { get; set; } = [];
    public List<SerializableCard> StoredCards { get; set; } = [];
    public int StorageAct { get; set; } = -1;
    public int StorageBattles { get; set; }
    public RelicLoan? Loan { get; set; }
    public List<FavoriteFight> Favorites { get; set; } = [];
    public List<SerializableRelic> PassedGifts { get; set; } = [];
    public List<RevealedRoom> RevealedRooms { get; set; } = [];
    public int PreviewJumps { get; set; }
    public int PreviewAct { get; set; } = -1;
    public int PreviewLastRow { get; set; } = -1;
    public bool PreviewRelicPending { get; set; }
    public int SkipToRow { get; set; } = -1;
    public int SkipToColumn { get; set; } = -1;
}

internal static class RoomEventProgress
{
    private static readonly SavedSpireField<Player, string> Save = new(() => "", "PippiRoomEvents");
    private sealed class CachedSave
    {
        internal string? Serialized;
        internal RoomEventSave? Data;
    }
    private static readonly ConditionalWeakTable<Player, CachedSave> DataByPlayer = new();
    private static readonly ConditionalWeakTable<RunState, RoomRunHooks> RunHooks = new();
    private static readonly ConditionalWeakTable<CombatState, RoomCombatHooks> CombatHooks = new();

    internal static void Initialize()
    {
        _ = Save.Name;
        EventCardMarks.Initialize();
        PersonalBest.Initialize();
        ModHelper.SubscribeForRunStateHooks("PippiRoomEvents", run =>
            [RunHooks.GetValue(run, RoomRunHooks.Bind)]);
        ModHelper.SubscribeForCombatStateHooks("PippiRoomEvents", combat => [ForCombat(combat)]);
    }

    internal static RoomCombatHooks ForCombat(CombatState combat) =>
        CombatHooks.GetValue(combat, RoomCombatHooks.Bind);

    internal static RoomEventSave Get(Player player)
    {
        var cache = DataByPlayer.GetOrCreateValue(player);
        string saved = Save[player] ?? "";
        if (cache.Data == null || !string.Equals(cache.Serialized, saved, StringComparison.Ordinal))
        {
            cache.Serialized = saved;
            cache.Data = string.IsNullOrEmpty(saved) ? new RoomEventSave() :
                JsonSerializer.Deserialize<RoomEventSave>(saved) ?? new RoomEventSave();
        }
        return cache.Data;
    }

    internal static void Store(Player player)
    {
        string value = JsonSerializer.Serialize(Get(player));
        Save[player] = value;
        DataByPlayer.GetOrCreateValue(player).Serialized = value;
    }

    internal static string Stamp(IRunState run, CombatRoom room) =>
        $"{run.CurrentActIndex}/{run.CurrentMapCoord}/{room.Encounter.Id.Entry}";

    internal static LocString Text(string room, string key) => new("events", $"PIPPI_ROOM_{room}.{key}");
}

internal sealed class BattleEventState(Player player)
{
    private readonly RoomEventSave _save = RoomEventProgress.Get(player);
    internal readonly HashSet<CardModel> Played = new(ReferenceEqualityComparer.Instance);
    internal int StartHp { get; } = player.Creature.CurrentHp;
    internal bool LostHp { get; set; }
    internal bool Retry => _save.RetryPermanent || _save.RetryBattles > 0;
    internal bool RetryLight => !_save.RetryPermanent;
    internal int Tempo => _save.TempoBattles > 0 || _save.TempoAct == player.RunState.CurrentActIndex
        ? _save.Tempo : 0;
    internal int BossOpeningBonus => player.RunState.CurrentRoom?.RoomType == RoomType.Boss &&
        _save.FullPracticeAct == player.RunState.CurrentActIndex && !_save.FullPracticeLight
            ? Math.Min(5, _save.FullPracticeWins) : 0;
    internal bool Submit { get; set; }
    internal bool Trial { get; set; }
    internal bool TrialLight => _save.TrialLight;
}

internal sealed class RoomCombatHooks : AbstractModel
{
    public RoomCombatHooks() { }
    public override bool ShouldReceiveCombatHooks => true;
    private CombatState combat = null!;
    private Dictionary<Player, BattleEventState> _players = [];
    private HashSet<CardModel> _autoEnergy = [];
    private int _enemyEnds;
    private int _cutLimit;
    private int _rate;
    private bool _started;
    private HashSet<Creature> _adjusted = new(ReferenceEqualityComparer.Instance);
    internal bool CutTimedOut { get; private set; }
    internal static RoomCombatHooks Bind(CombatState state)
    {
        var canonical = ModelDb.GetById<RoomCombatHooks>(ModelDb.GetId<RoomCombatHooks>());
        var hook = (RoomCombatHooks)canonical.MutableClone();
        hook.combat = state;
        hook._players = [];
        hook._autoEnergy = [];
        hook._adjusted = new(ReferenceEqualityComparer.Instance);
        return hook;
    }
    internal BattleEventState State(Player player) =>
        _players.TryGetValue(player, out var state) ? state : _players[player] = new(player);

    public override async Task BeforeCombatStart()
    {
        if (combat.RunState.CurrentRoom is not CombatRoom room)
            return;
        if (room.Encounter is SectionEncounter)
        {
            await PracticeSections.Prepare(combat);
            return;
        }
        foreach (var player in combat.Players)
        {
            bool eligible = room.RoomType is RoomType.Monster or RoomType.Elite;
            var save = RoomEventProgress.Get(player);
            State(player).Trial = eligible && save.TrialBattles > 0;
            State(player).Submit = eligible && save.SubmitBattles > 0;
        }
        var ctx = new ThrowingPlayerChoiceContext();
        if (RoomEventBattle.Get<CutVersion>(combat.RunState) is { Short: true, IsLight: true } shortCut)
            _cutLimit = shortCut.TurnLimit;
        if (room.RoomType != RoomType.Boss)
            _rate = combat.Players.Select(p => State(p).Tempo).FirstOrDefault(x => Math.Abs(x) == 3);
        _started = true;
        if (_rate != 0 || _cutLimit > 0)
            foreach (var enemy in combat.Enemies.Where(c => c.IsAlive).ToArray())
                await AdjustEnemy(enemy);
        if (RoomEventBattle.Get<CutVersion>(combat.RunState) is { Short: true, IsLight: false })
            foreach (var enemy in combat.Enemies.Where(e => !e.IsDead))
                await CreatureCmd.SetCurrentHp(enemy, (enemy.CurrentHp + 1) / 2);
        // Enemies are shared. Apply the difficulty once, even when several
        // players submit the same fight. Each player's reward is independent.
        int strength = combat.Players.Where(p => State(p).Submit)
            .Select(p => RoomEventProgress.Get(p).SubmitLight ? 2 : 3).DefaultIfEmpty().Max();
        if (strength > 0)
            foreach (var enemy in combat.Enemies.Where(e => !e.IsDead).ToArray())
                await PowerCmd.Apply<StrengthPower>(ctx, enemy, strength, null, null);
        if (combat.Players.Any(p => State(p).Tempo == 2))
            foreach (var enemy in combat.Enemies.Where(e => !e.IsDead))
                await PowerCmd.Apply<StrengthPower>(ctx, enemy, 2, null, null);
        if (room.RoomType == RoomType.Boss)
        {
            foreach (var player in combat.Players)
            {
                var save = RoomEventProgress.Get(player);
                if (save.BossBuffAct != combat.RunState.CurrentActIndex || save.BossBuff <= 0)
                    continue;
                await PowerCmd.Apply<StrengthPower>(ctx, player.Creature, save.BossBuff, player.Creature, null);
                await PowerCmd.Apply<DexterityPower>(ctx, player.Creature, save.BossBuff, player.Creature, null);
            }
        }
    }

    public override Task AfterCreatureAddedToCombat(Creature creature) =>
        _started && creature.Side == CombatSide.Enemy && (_cutLimit > 0 || _rate != 0)
            ? AdjustEnemy(creature) : Task.CompletedTask;

    private async Task AdjustEnemy(Creature enemy)
    {
        if (!enemy.IsAlive) return;
        var ctx = new ThrowingPlayerChoiceContext();
        if (_rate != 0 && _adjusted.Add(enemy))
        {
            bool fast = _rate > 0;
            int hp = fast ? (enemy.CurrentHp + 1) / 2 : enemy.CurrentHp * 2;
            await CreatureCmd.SetMaxHp(enemy, fast ? (enemy.MaxHp + 1) / 2 : enemy.MaxHp * 2);
            await CreatureCmd.SetCurrentHp(enemy, hp);
            await PowerCmd.Apply<StrengthPower>(ctx, enemy, fast ? 2 : -5, null, null);
            if (fast) await PowerCmd.Apply<RitualPower>(ctx, enemy, 1, null, null);
            else await PowerCmd.Apply<WeakPower>(ctx, enemy, 99, null, null);
        }
        int remaining = _cutLimit - _enemyEnds;
        if (remaining <= 0) return;
        if (enemy.GetPower<CutTimerPower>() == null)
            await PowerCmd.Apply<CutTimerPower>(ctx, enemy, remaining, null, null);
        enemy.GetPower<CutTimerPower>()?.SetRemaining(remaining);
    }

    public override async Task AfterEnergyReset(Player player)
    {
        int turn = player.PlayerCombatState?.TurnNumber ?? 0;
        var tempo = State(player).Tempo;
        int energy = tempo switch { 1 => 1, 2 => 2, -1 when turn == 1 => -1, -2 when turn == 1 => 2, _ => 0 };
        if (turn == 1) energy += State(player).BossOpeningBonus;
        if (turn == 1 && player.Deck.Cards.Any(EventCardMarks.AutoCostsEnergy))
            energy -= AutoPlayRoom.LightOpeningEnergyCost;
        if (energy > 0)
            await PlayerCmd.GainEnergy(energy, player);
        else if (energy < 0)
            await PlayerCmd.LoseEnergy(-energy, player);
    }

    public override decimal ModifyHandDraw(Player player, decimal count) =>
        count + (State(player).Tempo == 2 ? 2 : 0) +
        (player.PlayerCombatState?.TurnNumber == 1 ? State(player).BossOpeningBonus : 0);

    public override async Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState state)
    {
        var effects = State(player);
        if (effects.Tempo == -2)
            await CreatureCmd.GainBlock(player.Creature, 10, ValueProp.Unpowered, null, fast: true);
        if (player.PlayerCombatState?.TurnNumber != 1)
            return;
        if (effects.Trial)
        {
            await CreatureCmd.GainBlock(player.Creature, effects.TrialLight ? 20 : 30, ValueProp.Unpowered, null, fast: true);
            await PowerCmd.Apply<BufferPower>(context, player.Creature, effects.TrialLight ? 1 : 2, player.Creature, null);
        }
        var queued = player.PlayerCombatState.AllPiles
            .Where(pile => pile.Type != PileType.Exhaust)
            .SelectMany(pile => pile.Cards)
            .Where(card => card.DeckVersion is { } deck && (EventCardMarks.AutoOrder(deck) > 0 || deck.Enchantment is AutoStart))
            .DistinctBy(card => card.DeckVersion, ReferenceEqualityComparer.Instance)
            .OrderBy(card => EventCardMarks.AutoOrder(card.DeckVersion!)).ToArray();
        foreach (var card in queued)
        {
            if (card.Pile == null || card.Pile.Type is PileType.Exhaust || !CombatManager.Instance.IsInProgress)
                continue;
            if (card.DeckVersion!.Enchantment is not AutoStart && !EventCardMarks.AutoCostsEnergy(card.DeckVersion!))
                _autoEnergy.Add(card);
            try
            {
                await CardCmd.AutoPlay(context, card, null);
            }
            finally
            {
                _autoEnergy.Remove(card);
            }
        }
    }

    public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (LightMode.For(cardPlay.Player) && cardPlay.Card.DeckVersion is { } original)
            State(cardPlay.Player).Played.Add(original);
        return _autoEnergy.Remove(cardPlay.Card) ? PlayerCmd.GainEnergy(1, cardPlay.Card.Owner) : Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStartEarly(PlayerChoiceContext context, Player player)
    {
        if (player.PlayerCombatState?.TurnNumber != 1 ||
            CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead)
            return;
        var effects = State(player);
        // Prior saves can have the original reward without an inventory relic.
        if (effects.Retry && player.GetRelic<global::Pippi.PippiCode.Relics.RetryRelic>() == null)
            await RedrawLegacyRetry(context, player, effects.RetryLight);
        await RecycleCards.BorrowForCombat(combat, player, context);
    }

    private async Task RedrawLegacyRetry(PlayerChoiceContext context, Player player, bool light)
    {
        var opening = PileType.Hand.GetPile(player).Cards.ToArray();
        if (opening.Length == 0)
            return;
        var prompt = RoomEventProgress.Text("RETRY", light ? "REDRAW_PROMPT.LIGHT" : "REDRAW_PROMPT.NORMAL");
        var prefs = new CardSelectorPrefs(prompt, 0, light ? 1 : opening.Length)
            { RequireManualConfirmation = true };
        var picked = (await CardSelectCmd.FromHand(context, player, prefs, null, this)).ToArray();
        if (picked.Length == 0 || CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead)
            return;
        var redraw = light ? opening : picked;
        await CardPileCmd.Add(redraw, PileType.Draw, CardPilePosition.Bottom);
        var draw = PileType.Draw.GetPile(player);
        await CardPileCmd.Add(draw.Cards.Take(redraw.Length).ToArray(), PileType.Hand);
        if (light || draw.Cards.Count == 0)
            return;
        var tutor = new CardSelectorPrefs(RoomEventProgress.Text("RETRY", "BUTTON.EXTRA"), 1)
            { RequireManualConfirmation = true };
        var card = (await CardSelectCmd.FromSimpleGrid(context, draw.Cards.ToArray(), player, tutor)).FirstOrDefault();
        if (card != null)
        {
            EventCardMarks.MakeFreeThisTurn(card, player);
            await CardPileCmd.Add(card, PileType.Hand);
        }
    }

    public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState state)
    {
        if (_cutLimit > 0 && side == CombatSide.Player)
            foreach (var enemy in combat.Enemies.Where(c => c.IsAlive && c.GetPower<CutTimerPower>() == null).ToArray())
                await AdjustEnemy(enemy);
        if (side != CombatSide.Enemy || !combat.Players.Any(p => State(p).Tempo == 1))
            return;
        var context = new ThrowingPlayerChoiceContext();
        foreach (var enemy in combat.Enemies.Where(e => !e.IsDead))
            await PowerCmd.Apply<StrengthPower>(context, enemy, 2, null, null);
    }

    public override async Task AfterSideTurnEndLate(PlayerChoiceContext context, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Enemy && combat.Encounter is SectionEncounter)
        {
            await PracticeSections.End(combat);
            return;
        }
        if (side != CombatSide.Enemy || RoomEventBattle.Get<CutVersion>(combat.RunState) is not { Short: true } cut) return;
        ++_enemyEnds;
        if (_enemyEnds < cut.TurnLimit)
        {
            if (cut.IsLight)
                foreach (var enemy in combat.Enemies.Where(c => c.IsAlive).ToArray()) await AdjustEnemy(enemy);
            return;
        }
        if (_enemyEnds > cut.TurnLimit || !combat.Players.Any(p => p.Creature.IsAlive)) return;
        var living = combat.Enemies.Where(e => !e.IsDead).ToArray();
        if (living.Length == 0)
            return;
        CutTimedOut = true;
        if (!cut.IsLight)
            return;
        foreach (var enemy in living)
            await CreatureCmd.Escape(enemy);
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        if (delta < 0 && creature.Player is { } player && CombatManager.Instance.IsInProgress)
            State(player).LostHp = true;
        return Task.CompletedTask;
    }

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount) =>
        playCount + EventCardMarks.AdditionalPlays(card);

    public override bool ShouldPlay(CardModel card, AutoPlayType type) =>
        type != AutoPlayType.None || !card.EnergyCost.CostsX || EventCardMarks.Surcharge(card) == 0 ||
        EventCardMarks.FreeXThisTurn(card) || card.Owner.PlayerCombatState?.Energy >= EventCardMarks.Surcharge(card);

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (target?.Player is not { } player || dealer?.Side != CombatSide.Enemy ||
            !props.HasFlag(ValueProp.Move))
            return 1m;
        return State(player).Tempo switch { -1 => 0.75m, -2 => 0.5m, _ => 1m };
    }
}

internal sealed class RoomRunHooks : AbstractModel
{
    public RoomRunHooks() { }
    public override bool ShouldReceiveCombatHooks => true;
    private RunState run = null!;
    internal static RoomRunHooks Bind(RunState state)
    {
        var canonical = ModelDb.GetById<RoomRunHooks>(ModelDb.GetId<RoomRunHooks>());
        var hook = (RoomRunHooks)canonical.MutableClone();
        hook.run = state;
        return hook;
    }

    public override Task BeforeRoomEntered(AbstractRoom room)
    {
        foreach (var player in run.Players)
            RecycleCards.BeforeRoom(player);
        return RoomEventMap.BeforeRoomEntered(run, room);
    }

    public override async Task AfterRoomEntered(AbstractRoom room)
    {
        await RoomEventMap.AfterRoomEntered(run, room);
    }

    public override bool ShouldAllowFreeTravel() => RoomEventMap.CanJump(run);

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        var runtime = RoomEventProgress.ForCombat(room.CombatState);
        foreach (var player in run.Players)
        {
            var save = RoomEventProgress.Get(player);
            var effects = runtime.State(player);
            save.LastBattle = RoomEventProgress.Stamp(run, room);
            save.LastTrialOnlyGold = effects.Trial && effects.TrialLight;
            save.LastCutTimedOut = runtime.CutTimedOut;
            save.BattleEventResult = null;
            if (room.Encounter is SectionEncounter)
            {
                save.BattleEventResult = "PRACTICE_DONE";
                RoomEventProgress.Store(player);
                continue;
            }
            if (room.RoomType == RoomType.Boss && player.GetRelic<PracticeClip>() is { } clip)
                await RelicCmd.Remove(clip);
            if (save.RetryBattles > 0) --save.RetryBattles;
            if (save.TempoBattles > 0 && (Math.Abs(save.Tempo) != 3 || room.RoomType != RoomType.Boss))
            {
                --save.TempoBattles;
                if (Math.Abs(save.Tempo) == 3)
                {
                    RoomCounter? counter = save.Tempo > 0 ? player.GetRelic<FastPractice>() : player.GetRelic<SlowPractice>();
                    if (counter != null)
                    {
                        if (save.TempoBattles == 0) await RelicCmd.Remove(counter);
                        else counter.Refresh();
                    }
                }
            }
            if (effects.Trial)
            {
                --save.TrialBattles;
                if (!effects.TrialLight && player.Creature.CurrentHp < effects.StartHp)
                    await CreatureCmd.SetCurrentHp(player.Creature, Math.Min(effects.StartHp, player.Creature.MaxHp));
            }
            if (effects.Submit)
            {
                --save.SubmitBattles;
                if (!runtime.CutTimedOut || !save.SubmitLight) room.AddExtraReward(player, save.SubmitLight
                    ? new RelicReward(player)
                    : new RelicReward(MegaCrit.Sts2.Core.Entities.Relics.RelicRarity.Rare, player));
            }
            if (save.FullPracticeAct == run.CurrentActIndex && room.RoomType is RoomType.Monster or RoomType.Elite)
            {
                if (save.FullPracticeLight)
                    await CreatureCmd.Heal(player.Creature, 5);
                else
                    save.FullPracticeWins = Math.Min(5, save.FullPracticeWins + 1);
            }
            RecycleCards.AfterBattle(player, room);
            if (player.GetRelic<StorageBox>() is { } box)
            {
                if (save.StorageBattles <= 0) await RelicCmd.Remove(box);
                else box.Refresh();
            }
            await Qualified.AfterBattle(player, !runtime.CutTimedOut && room.CombatState.RoundNumber <= 5 && !effects.LostHp);
            await RoomEventBattle.AfterBattle(player, room, runtime);
            RoomEventProgress.Store(player);
        }
    }

    public override bool TryModifyRewardsLate(Player player, List<Reward> rewards, AbstractRoom? room)
    {
        if (room is not CombatRoom combatRoom)
            return false;
        var save = RoomEventProgress.Get(player);
        if (save.LastBattle != RoomEventProgress.Stamp(run, combatRoom))
            return false;
        bool changed = RoomEventBattle.ModifyRewards(player, combatRoom, rewards, save);
        if (rewards.Any(reward => reward is CardReward))
            FavoriteHistory.Track(player, combatRoom);
        return changed;
    }
}
