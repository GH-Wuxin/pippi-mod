using BaseLib.Abstracts;
using BaseLib.Utils;
using System.Reflection;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Difficulty;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Progression.Events;

namespace Pippi.PippiCode.Act4;

public sealed class BanchoBot : CustomAncientModel
{
    public override string CustomScenePath => MainFile.ResPath + "/scenes/act4/bancho.tscn";
    public override string CustomMapIconPath => PippiFourthAct.Images + "bancho_map.png";
    public override string CustomMapIconOutlinePath => PippiFourthAct.Images + "bancho_map_outline.png";
    public override string CustomRunHistoryIconPath => CustomMapIconPath;
    public override string CustomRunHistoryIconOutlinePath => CustomMapIconOutlinePath;
    public override bool IsValidForAct(ActModel act) => act is PippiFourthAct;

    protected override AncientDialogueSet DefineDialogues() => new()
    {
        FirstVisitEverDialogue = new AncientDialogue(MainFile.ResPath + "/audio/act4/select.wav"),
        AgnosticDialogues = [new AncientDialogue(MainFile.ResPath + "/audio/act4/select.wav") { IsRepeating = true }],
        CharacterDialogues = []
    };

    private static BanchoGift[][] Gifts() =>
    [
        [ModelDb.Relic<BanchoStats>(), ModelDb.Relic<BanchoHr>(), ModelDb.Relic<BanchoKick>()],
        [ModelDb.Relic<BanchoRoll>(), ModelDb.Relic<BanchoStart>(), ModelDb.Relic<BanchoDt>()],
        [ModelDb.Relic<BanchoAbort>(), ModelDb.Relic<BanchoMap>(), ModelDb.Relic<BanchoFreemod>()]
    ];

    protected override OptionPools MakeOptionPools
    {
        get
        {
            var pools = Gifts();
            return new OptionPools(MakePool(pools[0]), MakePool(pools[1]), MakePool(pools[2]));
        }
    }

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var owner = Owner ?? throw new InvalidOperationException("BanchoBot requires a player.");
        var gifts = Gifts();
        if (LightHandLimit.Enabled(owner))
            gifts = [RankedGifts.ThreeWithGuest<BanchoGift>(gifts.SelectMany(x => x).Where(r => r.CanOffer(owner)),
                ModelDb.Relic<BanchoBan>(), Rng, true).ToArray()];
        var pools = gifts.Select(pool => pool.Where(gift => gift.CanOffer(owner)).Select(gift =>
        {
            var relic = gift.ToMutable();
            return RelicOption(relic, async () =>
            {
                PpyPresentation.Play("save");
                await RelicCmd.Obtain(relic, owner);
                Done();
            });
        }).ToList()).ToArray();
        if (pools.Length == 1) return pools[0];
        return GetOptionsFromThreePools(pools[0], pools[1], pools[2]);
    }

    public override void ConfigureBackgroundScene(Control scene)
    {
        var command = scene.GetNodeOrNull<Label>("Terminal/Command");
        var reply = scene.GetNodeOrNull<Label>("Terminal/Reply");
        if (command == null || reply == null)
            return;
        (command.Text, reply.Text) = AncientChats.Terminal(this);
        command.VisibleRatio = 0;
        reply.VisibleRatio = 0;
        scene.Ready += () =>
        {
            var tween = scene.CreateTween();
            tween.TweenProperty(command, "visible_ratio", 1.0f, 0.46);
            tween.TweenCallback(Callable.From(() => PpyPresentation.Play("select")));
            tween.TweenProperty(reply, "visible_ratio", 1.0f, 0.57).SetDelay(0.16);
        };
    }

    [HarmonyPatch(typeof(NAncientEventLayout), nameof(NAncientEventLayout.SetDialogue))]
    private static class TerminalDialogue
    {
        private static void Prefix(AncientEventModel ____ancientEvent, ref IReadOnlyList<AncientDialogueLine> lines)
        {
            if (____ancientEvent is BanchoBot)
                lines = [];
        }
    }
}

public abstract class BanchoGift : TwinRelic
{
    protected abstract string FileName { get; }
    public override string PackedIconPath => PippiFourthAct.Images + FileName + ".png";
    protected override string PackedIconOutlinePath => PippiFourthAct.Images + FileName + "_outline.png";
    protected override string BigIconPath => PippiFourthAct.Images + "big/" + FileName + ".png";
    internal virtual bool CanOffer(Player player) => true;
    protected bool BossFight => Owner?.Creature.CombatState?.Encounter is PpyEncounter;
    internal bool Reworked => IsMutable && LightHandLimit.Enabled(Owner);
    internal LocString Describe()
    {
        var owner = IsMutable ? Owner : null;
        bool light = LightMode.For(owner);
        string suffix = this switch
        {
            BanchoBan ban when Reworked && ban.Banned > 0 => ".ban" + ban.EffectiveBan,
            BanchoFreemod when Reworked && BanchoCombat.Chosen(owner!) == BanchoMod.Hr => ".lightHrGift",
            BanchoFreemod when Reworked && BanchoCombat.Chosen(owner!) != BanchoMod.None =>
                "." + BanchoCombat.Chosen(owner!).ToString().ToLowerInvariant() + "Description",
            _ when Reworked || owner == null && light => ".lightGift",
            BanchoHr when HardRockLobby.Active(owner?.RunState) => ".challengeDescription",
            BanchoDt when PippiChallengeModes.DoubleTime(owner?.RunState) => light ? ".lightDtDescription" : ".dtDescription",
            BanchoFreemod when owner != null && BanchoCombat.Chosen(owner) != BanchoMod.None =>
                "." + BanchoCombat.Chosen(owner).ToString().ToLowerInvariant() + "Description",
            _ => light ? ".lightDescription" : ".description"
        };
        return new LocString("relics", Id.Entry + suffix);
    }
}

public sealed partial class BanchoStats : BanchoGift
{
    protected override string FileName => "gift_stats";
    public override bool HasUponPickupEffect => !Reworked;

    public override async Task AfterObtained()
    {
        if (Reworked) return;
        var cards = Owner.Deck.Cards.OfType<AscendersBane>().Take(Light ? 1 : int.MaxValue).ToArray();
        if (cards.Length != 0)
            await CardPileCmd.RemoveFromDeck(cards);
    }
}

public sealed partial class BanchoHr : BanchoGift
{
    private bool _latePaid;
    protected override string FileName => "gift_hr";
    private bool Challenge => HardRockLobby.Active(Owner?.RunState);

    public override async Task BeforeCombatStart()
    {
        _latePaid = false;
        if (!Reworked && BossFight && !Challenge)
            await Strengthen(Owner.Creature.CombatState!.Enemies, Light ? 3 : 5);
    }

    public override async Task BeforeSideTurnStart(PlayerChoiceContext context, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (Reworked || side != CombatSide.Player || combatState.RoundNumber != 6 || _latePaid || !BossFight || !Challenge)
            return;
        _latePaid = true;
        await Strengthen(combatState.Enemies, 6, context);
    }

    private async Task Strengthen(IEnumerable<Creature> enemies, int gain, PlayerChoiceContext? context = null)
    {
        foreach (var enemy in enemies.Where(enemy => enemy.IsAlive))
            await PowerCmd.Apply<StrengthPower>(context ?? new ThrowingPlayerChoiceContext(), enemy, gain, enemy, null);
    }

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        !Reworked && BossFight && dealer == Owner.Creature && target?.IsEnemy != false && props.IsPoweredAttack() && cardSource?.Type == CardType.Attack
            ? Challenge || !Light ? 2m : 1.3m : 1m;
}

public sealed partial class BanchoKick : BanchoGift
{
    protected override string FileName => "gift_kick";
}

public sealed partial class BanchoStart : BanchoGift
{
    private int _remaining;
    protected override string FileName => "gift_start";
    public override Task BeforeCombatStart()
    {
        _remaining = 0;
        _started = false;
        return Task.CompletedTask;
    }

    public override Task BeforeHandDraw(Player player, PlayerChoiceContext context, ICombatState combatState)
    {
        if (player != Owner) return Task.CompletedTask;
        if (Reworked) return OpeningHand(context);
        if (!BossFight) return Task.CompletedTask;
        _remaining = Turn <= (Light ? 1 : 2) ? (Light ? 4 : 12) : 0;
        return _remaining == 0 ? Task.CompletedTask : PlayerCmd.GainEnergy(_remaining, player);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay play)
    {
        if (play.Player != Owner || _remaining == 0 || !BossFight || !PippiBalance.FirstResolution(play))
            return;
        _remaining--;
        await CardPileCmd.Draw(context, 1, Owner);
    }
}

public sealed partial class BanchoDt : BanchoGift
{
    protected override string FileName => "gift_dt";
    public override decimal ModifyMaxEnergy(Player player, decimal amount) =>
        !Reworked && player == Owner && BossFight ? amount + (Light ? 1 : 2) : amount;

    public override bool ShouldTakeExtraTurn(Player player) =>
        !Reworked && player == Owner && BossFight && Turn > 0 && Turn % 2 == 0 && PippiChallengeModes.DoubleTime(Owner.RunState);

    // A personal DT skin replaces only the dial. Keep the same watch, winding
    // crown and silhouette in the relic bar, ancient offer and compendium.
    [HarmonyPatch]
    private static class SkinArtwork
    {
        private static readonly ConditionalWeakTable<Texture2D, Texture2D> Watches = new();

        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.PropertyGetter(typeof(RelicModel), nameof(Icon));
            yield return AccessTools.PropertyGetter(typeof(RelicModel), nameof(BigIcon));
        }

        private static void Postfix(RelicModel __instance, ref Texture2D __result)
        {
            if (__instance is BanchoDt && __result != null && DreadModPanel.SkinIcon("DT") is { } dial)
                __result = Watches.GetValue(__result, watch => Mount(watch, dial));
        }

        private static Texture2D Mount(Texture2D watch, Texture2D dial)
        {
            using var face = dial.GetImage();
            if (face == null || face.IsEmpty()) return watch;

            // The bundled dial is already fitted to both sprite sizes. Do not
            // resample it a second time when the same skin is installed locally.
            using var original = GD.Load<Texture2D>(DreadModPanel.StableIconPath("DT"))?.GetImage();
            if (original != null && original.GetSize() == face.GetSize())
            {
                original.Convert(Image.Format.Rgba8);
                face.Convert(Image.Format.Rgba8);
                if (original.GetData().AsSpan().SequenceEqual(face.GetData())) return watch;
            }

            using var frame = watch.GetImage();
            if (frame == null || frame.IsEmpty()) return watch;
            var window = frame.GetWidth() switch
            {
                94 => new Rect2I(26, 36, 42, 40),
                256 => new Rect2I(67, 96, 123, 117),
                _ => default
            };
            var bounds = face.GetUsedRect();
            if (!window.HasArea() || !bounds.HasArea()) return watch;
            using var image = face.GetRegion(bounds);
            frame.Convert(Image.Format.Rgba8);
            image.Convert(Image.Format.Rgba8);
            image.Resize(window.Size.X, window.Size.Y, Image.Interpolation.Lanczos);
            frame.FillRect(window, frame.GetPixelv(window.Position + new Vector2I(2, 2)));
            frame.BlendRect(image, new Rect2I(Vector2I.Zero, window.Size), window.Position);
            return ImageTexture.CreateFromImage(frame);
        }
    }
}

public sealed partial class BanchoRoll : BanchoGift
{
    protected override string FileName => "gift_roll";

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner || !BossFight || !player.Creature.IsAlive)
            return;
        if (Reworked) return;
        var hand = PileType.Hand.GetPile(player);
        if (hand.Cards.Count == 0)
            return;
        var rares = player.Character.CardPool.AllCards
            .Where(card => card.Rarity == CardRarity.Rare && card.IsAllowedInRun(player.RunState))
            .OrderBy(card => card.Id.Entry, StringComparer.Ordinal).ToArray();
        if (rares.Length == 0)
            return;
        var chosen = (await CardSelectCmd.FromHand(context, player, Choose(0, Light ? 1 : hand.Cards.Count),
            null, this)).ToArray();
        int exhausted = 0;
        foreach (var card in chosen.Where(c => c.Pile == hand))
        {
            if ((await CardCmd.Exhaust(context, card))?.success == true)
                exhausted++;
        }
        var combat = player.Creature.CombatState!;
        var rng = player.RunState.Rng.CombatCardGeneration;
        for (int i = 0; i < exhausted; i++)
        {
            var card = combat.CreateCard(rares[rng.NextInt(rares.Length)], player);
            if (!Light && card.IsUpgradable)
                CardCmd.Upgrade(card);
            await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
        }
    }
}

public sealed partial class BanchoAbort : BanchoGift
{
    protected override string FileName => "gift_abort";
    public override bool HasUponPickupEffect => !Reworked;
    internal override bool CanOffer(Player player) => !PippiChallengeModes.Perfect(player.RunState);
    public override Task AfterObtained() => Reworked ? Task.CompletedTask : CreatureCmd.GainMaxHp(Owner.Creature, Light ? 50 : 150);
}

public sealed partial class BanchoMap : BanchoGift
{
    protected override string FileName => "gift_map";

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext context, Player player)
    {
        if (player != Owner || !BossFight || !player.Creature.IsAlive)
            return;
        if (Reworked) return;
        var pool = ModelDb.CardPool<PippiCardPool>().AllCards.OfType<BeatmapCard>();
        var candidates = CardFactory.GetDistinctForCombat(player, pool, Light ? 3 : 5,
            player.RunState.Rng.CombatCardGeneration).ToList();
        if (candidates.Count == 0)
            return;
        foreach (var card in candidates)
        {
            if (card.IsUpgradable)
                CardCmd.Upgrade(card);
            card.AddKeyword(CardKeyword.Ethereal);
            card.AddKeyword(CardKeyword.Exhaust);
            if (!Light)
                EventCardMarks.MakeFreeThisTurn(card, player);
        }

        var chosen = (await CardSelectCmd.FromSimpleGrid(context, candidates, player, Choose(1, 1))).SingleOrDefault();
        if (chosen != null)
            await CardPileCmd.AddGeneratedCardToCombat(chosen, PileType.Hand, player);
    }
}

public sealed partial class BanchoFreemod : BanchoGift
{
    protected override string FileName => "gift_freemod";
    public override bool HasUponPickupEffect => true;
    internal override bool CanOffer(Player player) => BanchoCombat.Cancellable(player.RunState).Count != 0;

    public override Task AfterObtained()
    {
        var active = BanchoCombat.Cancellable(Owner.RunState);
        if (Reworked) return ChooseChallenge(active);
        if (active.Count > 0)
        {
            var rng = new Rng(Owner.RunState.Rng.Seed ^ Owner.NetId, "PippiBanchoFreemod");
            BanchoCombat.SetCancel(Owner, active[rng.NextInt(active.Count)]);
        }
        return Task.CompletedTask;
    }
}

internal enum BanchoMod
{
    None, Hr, Hd, Dt
}

internal static class BanchoCombat
{
    private static readonly SavedSpireField<Player, int> Cancel = new(() => 0, "PippiAct4Freemod");
    internal static void Initialize() => _ = Cancel.Name;

    internal static bool HasKick(ICombatState? combat) =>
        combat?.Encounter is PpyEncounter && combat.Players.Any(p => p.Relics.Any(r => r is BanchoKick { Reworked: false }));

    internal static IReadOnlyList<BanchoMod> Cancellable(IRunState run)
    {
        List<BanchoMod> active = [];
        if (HardRockLobby.Active(run)) active.Add(BanchoMod.Hr);
        if (PippiChallengeModes.Hidden(run)) active.Add(BanchoMod.Hd);
        if (PippiChallengeModes.DoubleTime(run)) active.Add(BanchoMod.Dt);
        return active;
    }

    internal static void SetCancel(Player player, BanchoMod mod) => Cancel[player] = (int)mod;
    internal static BanchoMod Chosen(Player player) => (BanchoMod)Cancel[player];

    internal static bool SuppressesHealth(ICombatState combat) =>
        combat.Encounter is PpyEncounter && combat.Players.Any(p =>
            LightHandLimit.Enabled(p) && Chosen(p) == BanchoMod.Hr);

    internal static bool Suppresses(ICombatState? combat, BanchoMod mod) =>
        combat?.Encounter is PpyEncounter && combat.Players.Any(p => Cancel[p] == (int)mod);
}
