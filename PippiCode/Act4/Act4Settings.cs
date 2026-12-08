using BaseLib.Utils;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using Pippi.PippiCode.Progression;
using Pippi.PippiCode.Progression.Events;

namespace Pippi.PippiCode.Act4;

public sealed class Act4Settings() : RoomEvent("SETTINGS", 4)
{
    private enum Page { Mapping, Copy, Volume, Dim, Chart, Done }

    private static readonly SavedSpireField<Player, int> SavedPage = new(() => 0, "PippiAct4SettingsPage");
    private static readonly SavedSpireField<Player, int> OpeningStat = new(() => 0, "PippiAct4SettingsStat");
    private static readonly SemaphoreSlim CheckpointSave = new(1, 1);

    internal static void Initialize()
    {
        _ = SavedPage.Name;
        _ = OpeningStat.Name;
        PurifiedGifts.Initialize();
    }

    private Page CurrentPage => (Page)SavedPage[Player];
    public override ActModel[] Acts => [];
    public override bool IsAllowed(IRunState runState) => runState.Act is PippiFourthAct;
    public override string CustomInitialPortraitPath => PippiFourthAct.Images + "settings_room.png";

    protected override void SetInitialEventState(bool isPreFinished) => DrawPage();

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() => CurrentPage switch
    {
        Page.Mapping => [Choice("MAP_LARGE", LargeMapping), Choice("MAP_SMALL", SmallMapping)],
        Page.Copy => [Choice("COPY_YES", CopyDeck), Choice("COPY_NO", () => Advance(Page.Volume, "map_small"))],
        Page.Volume => [Choice("LOUD", () => Volume(true)), Choice("QUIET", () => Volume(false))],
        Page.Dim => [Choice("DIM_100", DimCards), Choice("DIM_0", DimRelics)],
        Page.Chart => [ChartOption("JUMPS", false), ChartOption("STREAMS", true)],
        _ => []
    };

    private EventOption ChartOption(string name, bool force)
    {
        int pp = PpWallet.Balance(Player);
        return Choice(name, () => Chart(force), Text("OPTION." + name,
            ("Cost", pp), ("Gain", pp / (Light ? 100 : 80))));
    }

    private void DrawPage()
    {
        if (CurrentPage == Page.Done)
        {
            SetEventFinished(Text("PAGE.DONE"));
            return;
        }

        SetEventState(Text("PAGE." + CurrentPage.ToString().ToUpperInvariant()), GenerateInitialOptions());
    }

    private async Task Advance(Page next, string cue)
    {
        SavedPage[Player] = (int)next;
        PpyPresentation.SettingsFeedback(Player, cue);
        DrawPage();
        var manager = RunManager.Instance;
        if (manager.DebugOnlyGetState() != Player.RunState ||
            Player.RunState.CurrentRoom is not EventRoom { CanonicalEvent: Act4Settings } room)
            return;

        // Players may finish separate pages together. Save one snapshot at a time
        // and let the map transition take over once the party leaves Settings.
        await CheckpointSave.WaitAsync();
        try
        {
            if (!manager.IsChangingRooms && manager.DebugOnlyGetState()?.CurrentRoom == room)
                await SaveManager.Instance.SaveRun(room);
        }
        finally
        {
            CheckpointSave.Release();
        }
    }

    private async Task LargeMapping()
    {
        await PlayerCmd.GainGold(Light ? 400 : 1000, Player);
        if (Player.GetRelic<TheCourier>() == null)
            await RelicCmd.Obtain(ModelDb.Relic<TheCourier>().ToMutable(), Player);
        await Advance(Page.Volume, "map_large");
    }

    private async Task SmallMapping()
    {
        int count = Math.Min(Light ? 2 : 4, Player.Deck.Cards.Count(card => card.IsRemovable));
        if (count > 0)
        {
            var cards = (await CardSelectCmd.FromDeckForRemoval(Player,
                Select(CardSelectorPrefs.RemoveSelectionPrompt, count, count))).ToArray();
            if (cards.Length != count)
                return;
            await CardPileCmd.RemoveFromDeck(cards);
        }
        await Advance(Page.Copy, "map_small");
    }

    private async Task CopyDeck()
    {
        var copies = Player.Deck.Cards.ToArray().Select(Player.RunState.CloneCard).ToArray();
        if (copies.Length > 0)
            await DeckPreview.Add(copies);
        await Advance(Page.Volume, "save");
    }

    private Rng PageRng(string name) => new(Player.RunState.Rng.Seed ^ Player.NetId, "PippiAct4Settings." + name);

    private async Task Volume(bool loud)
    {
        var choices = PurifiedGifts.Candidates(loud)
            .Where(relic => relic.IsStackable || Player.Relics.All(owned => owned.Id != relic.Id)).ToArray();
        if (choices.Length != 0)
        {
            var relic = choices[PageRng(loud ? "loud" : "quiet").NextInt(choices.Length)].ToMutable();
            PurifiedGifts.Mark(Player, relic);
            await RelicCmd.Obtain(relic, Player);
        }
        await Advance(Page.Dim, loud ? "loud" : "quiet");
    }

    private async Task DimCards()
    {
        var pool = ModelDb.AllCharacters.SelectMany(character => character.CardPool.AllCards)
            .Where(card => card.Rarity == CardRarity.Rare && card.IsAllowedInRun(Player.RunState)).DistinctBy(card => card.Id)
            .OrderBy(card => card.Id.Category, StringComparer.Ordinal)
            .ThenBy(card => card.Id.Entry, StringComparer.Ordinal).ToList();
        var rng = PageRng("dim_cards");
        List<CardModel> offers = [];
        int limit = Light ? 15 : 30;
        while (offers.Count < limit && pool.Count > 0)
        {
            int index = rng.NextInt(pool.Count);
            offers.Add(Player.RunState.CreateCard(pool[index], Player));
            pool.RemoveAt(index);
        }
        var chosen = await PickCards(offers, 0, Light ? 2 : 5, Text(Light ? "PROMPT.LIGHT" : "PROMPT"));
        if (chosen.Length > 0)
            await DeckPreview.Add(chosen);
        RemoveUnused(offers);
        await Advance(Page.Chart, "dark");
    }

    private async Task DimRelics()
    {
        var relics = RoomRelics.Roll(Player, PageRng("dim_relics"), RelicRarity.Rare, Light ? 2 : 4);
        foreach (var relic in relics)
            await RelicCmd.Obtain(relic.ToMutable(), Player);
        await Advance(Page.Chart, "bright");
    }

    private async Task Chart(bool strength)
    {
        int pp = PpWallet.Balance(Player);
        if (!PpWallet.TrySpend(Player, pp))
            return;
        int gain = pp / (Light ? 100 : 80);
        OpeningStat[Player] = strength ? gain : -gain;
        await Advance(Page.Done, strength ? "streams" : "jumps");
    }

    internal static async Task ApplyOpeningStats(ICombatState state)
    {
        var context = new ThrowingPlayerChoiceContext();
        foreach (var player in state.Players)
        {
            var creature = player.Creature;
            int stat = OpeningStat[player];
            if (stat > 0)
                await PowerCmd.Apply<StrengthPower>(context, creature, stat, creature, null);
            else if (stat < 0)
                await PowerCmd.Apply<DexterityPower>(context, creature, -stat, creature, null);
        }
    }
}
