using MegaCrit.Sts2.Core.Entities.Gold;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Character;

namespace Pippi.PippiCode.Progression.Events;

public abstract class RoomEvent(string key, int act) : CustomEventModel
{
    protected string Key { get; } = key;
    protected Player Player => Owner ?? throw new InvalidOperationException("The event has no player.");
    protected bool Light => LightMode.For(Owner);
    protected string Mode => Light ? "LIGHT" : "NORMAL";
    protected virtual bool HasRankedIntro => false;
    protected string IntroKey => HasRankedIntro && Light ? "INTRO.RANKED" : "INTRO";
    public override LocString InitialDescription => Text(IntroKey);
    public override string CustomInitialPortraitPath => $"{MainFile.ResPath}/images/events/pippi_{Key.ToLowerInvariant()}.png";

    public override ActModel[] Acts => act switch
    {
        1 => [ModelDb.Act<Overgrowth>(), ModelDb.Act<Underdocks>()],
        2 => [ModelDb.Act<Hive>()],
        3 => [ModelDb.Act<Glory>()],
        _ => []
    };

    public override bool IsAllowed(IRunState runState) =>
        !Settings.EncounterSettings.Blocks(runState, Settings.ExcludedEncounter.Events) &&
        runState.CurrentActIndex < 3 && (act == 0 || runState.CurrentActIndex + 1 == act);

    protected LocString Text(string key, params (string Name, object Value)[] variables)
    {
        var text = new LocString("events", $"PIPPI_ROOM_{Key}.{key}");
        foreach (var (name, value) in variables)
        {
            if (value is LocString localized)
                text.Add(name, localized);
            else
                text.AddObj(name, value);
        }
        return text;
    }
    protected virtual LocString Rules => Text($"RULES.{Mode}");
    protected string Ending(string key) => $"END.{key}";
    protected void Finish(string key) => SetEventFinished(Text(Ending(key)));
    protected void FinishMode() => Finish(Mode);
    protected void Show(string key, IEnumerable<EventOption> options) =>
        SetEventState(key == "INTRO" ? InitialDescription : Text(Ending(key)), options);

    protected EventOption Choice(string button, Func<Task>? choose, LocString? description = null,
        IEnumerable<IHoverTip>? tips = null, string? choiceId = null)
    {
        if (description == null)
        {
            var modeText = Text($"OPTION.{button}.{Mode}");
            var sharedText = Text($"OPTION.{button}");
            description = modeText.Exists() ? modeText : sharedText;
            if (!description.Exists())
                description = RoomEventProgress.Text("COMMON", "EMPTY");
        }
        return new(this, choose, Text($"BUTTON.{button}"), description,
            $"PIPPI_ROOM_{Key}.BUTTON.{button}{choiceId}", tips ?? []);
    }

    protected IEnumerable<IHoverTip> WithRules(IEnumerable<IHoverTip>? tips = null) =>
        (tips ?? []).Append(new HoverTip(Title, Rules, null));

    protected EventOption Leave() => new(this, () =>
    {
        SetEventFinished(InitialDescription);
        return Task.CompletedTask;
    }, RoomEventProgress.Text("COMMON", "LEAVE"), RoomEventProgress.Text("COMMON", "EMPTY"),
        $"PIPPI_ROOM_{Key}.LEAVE", []);

    // Local to this event, so shared votes cannot change another user's shop settings.
    private int _payment;
    private protected PpMerchant.Checkout PriceFor(Player payer, int gold) =>
        PpMerchant.Quote(payer, gold, _payment != 2 && payer.Character is Character.Pippi, _payment == 1);
    protected EventOption CyclePayment(Action redraw) =>
        Choice("CYCLE", () =>
        {
            _payment = (_payment + 1) % 3;
            redraw();
            return Task.CompletedTask;
        }, RoomEventProgress.Text("COMMON", $"PAYMENT_{_payment}"));

    private protected static async Task<bool> PayPrice(Player payer, PpMerchant.Checkout cost)
    {
        if (!PpMerchant.CanPay(payer, cost) || cost.Pp > 0 && !PpWallet.TrySpend(payer, cost.Pp)) return false;
        if (cost.Gold > 0) await PlayerCmd.LoseGold(cost.Gold, payer, GoldLossType.Spent);
        return true;
    }

    protected async Task LoseHp(int amount) =>
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Player.Creature, amount,
            ValueProp.Unpowered | ValueProp.Unblockable, null, null);

    protected static CardSelectorPrefs Select(LocString prompt, int min, int max) =>
        new(prompt, min, max) { Cancelable = min == 0, RequireManualConfirmation = true };

    protected async Task<CardModel[]> PickCards(IReadOnlyList<CardModel> cards, int min, int max,
        LocString? prompt = null)
    {
        max = Math.Min(max, cards.Count);
        if (max == 0 || max < min)
            return [];
        return (await CardSelectCmd.FromSimpleGrid(new BlockingPlayerChoiceContext(), cards, Player,
            Select(prompt ?? Text("PROMPT"), min, max))).ToArray();
    }

    protected List<CardModel> RollCards(params (CardRarity Rarity, int Count)[] counts)
    {
        var pool = Player.Character.CardPool.AllCards.Where(c => c.IsAllowedInRun(Player.RunState))
            .OrderBy(c => c.Id.Entry, StringComparer.Ordinal).ToArray();
        var choices = new List<CardModel>();
        foreach (var (rarity, count) in counts)
        {
            var candidates = pool.Where(c => c.Rarity == rarity).ToList();
            for (int i = 0; i < count && candidates.Count > 0; ++i)
            {
                int index = Rng.NextInt(candidates.Count);
                choices.Add(Player.RunState.CreateCard(candidates[index], Player));
                candidates.RemoveAt(index);
            }
        }
        for (int i = choices.Count - 1; i > 0; --i)
        {
            int index = Rng.NextInt(i + 1);
            (choices[i], choices[index]) = (choices[index], choices[i]);
        }
        return choices;
    }

    protected void RemoveUnused(IEnumerable<CardModel> generated)
    {
        foreach (var card in generated.Where(card => card.Pile == null && !card.HasBeenRemovedFromState))
            Player.RunState.RemoveCard(card);
    }
}
