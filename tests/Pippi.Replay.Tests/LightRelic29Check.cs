using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.CardRewardAlternatives;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.Core.ValueProps;
using Pippi.PippiCode.Ancients;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Relics;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    private sealed class PittingSelector(Player owner, bool alwaysSkip = false) : ICardSelector
    {
        internal readonly List<(int turn, int count, int min, int max)> Requests = [];
        internal CardModel? Deleted, Replacement;
        public Task<IEnumerable<CardModel>> GetSelectedCards(IEnumerable<CardModel> cards, int min, int max)
        {
            var list = cards.ToArray();
            int turn = owner.PlayerCombatState!.TurnNumber;
            Requests.Add((turn,list.Length,min,max));
            if (min == 1) return Task.FromResult<IEnumerable<CardModel>>([list[0]]);
            if (alwaysSkip || turn != 2)
                return Task.FromResult<IEnumerable<CardModel>>([]);
            Deleted = list.First(card => card.DeckVersion != null);
            Replacement = owner.PlayerCombatState.DrawPile.Cards[0];
            return Task.FromResult<IEnumerable<CardModel>>([Deleted]);
        }
        public CardRewardSelection GetSelectedCardReward(IReadOnlyList<CardCreationResult> cards, IReadOnlyList<CardRewardAlternative> alternatives) => throw new InvalidOperationException("Unexpected reward choice");
    }

    private static void PrepareRelic29Pair()
    {
        var create = AccessTools.GetDeclaredMethods(typeof(RunState)).Where(m=>m.Name=="CreateForNewRun" && m.IsStatic);
        foreach (var method in create)
            new Harmony("qa.relic29.dual").Patch(method,
                prefix:new HarmonyMethod(typeof(ReplayCheck),nameof(SecondRelic29Seat)));
    }

    public static void SecondRelic29Seat(System.Reflection.MethodBase __originalMethod, object[] __args)
    {
        foreach (var parameter in __originalMethod.GetParameters())
        {
            if (__args[parameter.Position] is not IEnumerable<Player> players || players.Count()!=1) continue;
            Player[] actual = [players.Single(),Player.CreateForNewRun<PippiCharacter>(UnlockState.all,2)];
            __args[parameter.Position] = parameter.ParameterType.IsInstanceOfType(actual) ? actual : actual.ToList();
            ReportLine("OFFLINE second independently selected Pippi seat");
            return;
        }
    }

    private static async Task VerifyPitting29(Player player, string suite)
    {
        bool pair = suite.EndsWith("-pair"), empty = suite.EndsWith("-empty");
        var manager = RunManager.Instance;
        var cm = CombatManager.Instance;
        var own = await RelicCmd.Obtain<Pitting>(player);
        Check("20 does not expose the synchronized manual-click interface", (object)own is ILightActiveRelic ? 1 : 0,0);
        if (suite.EndsWith("-render"))
        {
            // No CardSelectorStack override: trigger the actual native modal,
            // then route a pointer click to its confirmation/skip control.
            await CardPileCmd.RemoveFromDeck(player.Deck.Cards.Skip(1).ToArray());
            var entry = manager.EnterRoomDebug(RoomType.Monster, MapPointType.Monster,
                ModelDb.Encounter<BowlbugsWeak>().ToMutable(),false);
            await WaitFor(() => NPlayerHand.Instance is { CurrentMode: NPlayerHand.Mode.SimpleSelect },
                "20 real one-card native modal");
            var hand = NPlayerHand.Instance!;
            var tree = hand.GetTree();
            for (int i=0;i<8;i++) await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            var prompt = hand.GetNode<MegaRichTextLabel>("%SelectionHeader");
            Check("20 actual native visible prompt was not auto-confirmed for one card",
                prompt.IsVisibleInTree() && prompt.Text.Contains("无论是否删除，抽1张牌")
                && player.PlayerCombatState!.Hand.Cards.Count == 1 ? 1 : 0,1);
            if (System.Environment.GetEnvironmentVariable("PIPPI_MUSIC_HUD_SCREEN") == "1")
            {
                var png = tree.Root.GetTexture().GetImage();
                Check("20 screenshot native prompt", (int)png.SavePng(Path.Combine(Path.GetDirectoryName(Report!)!,"20-pitting-native-one-card-skip.png")), (int)Error.Ok);
            }
            var button = hand.GetNode<Control>("%SelectModeConfirmButton");
            var point = button.GetGlobalRect().GetCenter();
            hand.GetViewport().PushInput(new InputEventMouseMotion { Position=point, GlobalPosition=point },true);
            await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            var picked = hand.GetViewport().GuiGetHoveredControl();
            Check("20 real confirm/skip hit-test reaches native button",
                picked == button || picked != null && button.IsAncestorOf(picked) ? 1:0,1);
            foreach (bool pressed in new[]{true,false})
            {
                hand.GetViewport().PushInput(new InputEventMouseButton { Position=point, GlobalPosition=point,
                    Pressed=pressed, ButtonIndex=MouseButton.Left },true);
                await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
            }
            await WaitFor(() => hand.CurrentMode == NPlayerHand.Mode.Play && player.PlayerCombatState?.Phase == PlayerTurnPhase.Play,
                "20 selected zero cards via real UI");
            await entry;
            Check("20 pointer skips the optional singleton; there is no other card to draw",
                player.PlayerCombatState!.Hand.Cards.Count==1 && player.PlayerCombatState.DrawPile.IsEmpty ? 1:0,1);
            return;
        }

        var selector = new PittingSelector(player);
        using var local = manager.CardSelectorStack.UseSelector(player, selector);
        var second = player.RunState.Players.FirstOrDefault(p => p != player);
        var remoteSelector = second == null ? null : new PittingSelector(second,true);
        using var remote = second != null ? manager.CardSelectorStack.UseSelector(second, remoteSelector!) : null;
        if (second != null) await RelicCmd.Obtain<Pitting>(second);
        if (empty) await CardPileCmd.RemoveFromDeck(player.Deck.Cards.ToArray());

        async Task Enter()
        {
            await manager.EnterRoomDebug(RoomType.Monster, MapPointType.Monster,
                ModelDb.Encounter<BowlbugsWeak>().ToMutable(),false);
            await WaitFor(() => player.PlayerCombatState is { Phase: PlayerTurnPhase.Play, TurnNumber: 1 },
                "20 opening draw and selection really settled");
        }
        await Enter();
        var state = player.PlayerCombatState!;
        if (empty)
        {
            Check("20 zero actual opening cards produce no choice", selector.Requests.Count == 0 && state.Hand.IsEmpty ? 1 : 0,1);
            return;
        }
        Check("20 first turn auto-asks after real draw", selector.Requests.Count,1);
        Check("20 opening uses native 0–1 selector and skip still draws one",
            selector.Requests[0] is (1, > 0, 0, 1) && selector.Requests[0].count + 1 == state.Hand.Cards.Count ? 1 : 0,1);
        if (pair)
        {
            await WaitFor(() => second!.PlayerCombatState?.Phase == PlayerTurnPhase.Play,
                "20 offline second owner's opening choice");
            Check("20 offline dual Pippi seats both saw exactly their own prompt",
                selector.Requests.Count == 1 && remoteSelector?.Requests.Count == 1
                && remoteSelector.Requests[0] is (1, > 0, 0, 1) ? 1 : 0,1);
            // The synchronized hook won't create a local prompt for a different owner.
            await own.AfterPlayerTurnStart(new BlockingPlayerChoiceContext(), second!);
            Check("20 remote player's hook does not prompt this local relic",selector.Requests.Count,1);
            return;
        }

        var context = new BlockingPlayerChoiceContext();
        await own.AfterPlayerTurnStart(context,player);
        Check("20 can't ask again after skipping the same turn",selector.Requests.Count,1);
        async Task Advance(int turn)
        {
            await CreatureCmd.GainBlock(player.Creature,200,ValueProp.Unpowered,null);
            PlayerCmd.EndTurn(player,canBackOut:false);
            await WaitFor(() => state.TurnNumber >= turn && state.Phase == PlayerTurnPhase.Play,
                "20 advance into turn "+turn);
        }
        int deletions=0;
        void WatchDelete(Godot.Node node){if(node.Name=="PippiSongDelete")deletions++;}
        var scene=(Godot.SceneTree)Godot.Engine.GetMainLoop();
        scene.NodeAdded+=WatchDelete;
        try { await Advance(2); } finally { scene.NodeAdded-=WatchDelete; }
        Check("Pitting animates the selected hand removal once",deletions,1);
        Check("20 second turn makes a new 0–1 selection",selector.Requests.Count,2);
        Check("20 delete from combat without Exhaust; still in permanent deck",
            selector.Deleted is { Pile: null, DeckVersion: not null } removed
            && player.Deck.Cards.Contains(removed.DeckVersion) && !state.ExhaustPile.Cards.Contains(removed) ? 1 : 0,1);
        Check("20 replacement is the actual prior draw-pile top",selector.Replacement?.Pile == state.Hand ? 1 : 0,1);
        await own.AfterPlayerTurnStart(context,player);
        Check("20 can't ask again after a completed deletion",selector.Requests.Count,2);

        var only = state.Hand.Cards[0];
        await CardPileCmd.RemoveFromCombat(state.AllCards.Where(c => c != only).ToArray(),skipVisuals:true);
        await Advance(3);
        Check("20 one-card turn really asks and lets the owner skip",
            selector.Requests.Count == 3 && selector.Requests[2] == (3,1,0,1) && state.Hand.Cards.Single() == only ? 1 : 0,1);
        await Advance(4);
        Check("20 turn 4 still asks, and no use limit disables the relic",
            selector.Requests.Count == 4 && selector.Requests[3] == (4,1,0,1) &&
            own.Status == RelicStatus.Normal ? 1 : 0,1);
        await CreatureCmd.Kill(player.Creature.CombatState!.HittableEnemies.ToArray(),force:true);
        await cm.CheckWinCondition();
        await RelicCmd.Obtain<CatcherPlatter>(player);
        await Enter();
        var opening = selector.Requests.Skip(4).ToArray();
        Check("20 next actual combat resets active status and asks again",
            own.Status == RelicStatus.Normal && opening.Count(item => item is (1, >0, 0,1)) == 1 ? 1 : 0,1);
        Check("20 both opening relics complete their own separate selection", opening.Length == 2
            && opening.Count(item => item is (1, >0, 1,1)) == 1 ? 1:0,1);
    }

    private sealed partial class CombatCheck
    {
        internal async Task VerifyRelic29(string suite)
        {
            bool render = System.Environment.GetEnvironmentVariable("PIPPI_MUSIC_HUD_SCREEN") == "1";
            void Yes(string label,bool ok) => Check(label,ok?1:0,1);
            await WaitFor(() => State.Phase == PlayerTurnPhase.Play, "Light 29 relic play phase");
            await EmptyHand();
            var draw = State.DrawPile;
            async Task EmptyDraw()
            {
                await CardPileCmd.RemoveFromCombat(draw.Cards.ToArray(),skipVisuals:true);
            }
            async Task Next()
            {
                int turn = State.TurnNumber;
                await CreatureCmd.GainBlock(Owner,200,ValueProp.Unpowered,null);
                PlayerCmd.EndTurn(player,canBackOut:false);
                await WaitFor(() => State.TurnNumber > turn && State.Phase == PlayerTurnPhase.Play,"Next relic turn");
                await EmptyHand();
                await EmptyDraw();
            }
            foreach (var e in Combat.HittableEnemies)
            {
                await CreatureCmd.GainMaxHp(e,5000);
                await CreatureCmd.Heal(e,5000);
            }
            if (!suite.EndsWith("-chord")) await EmptyDraw();
            if (suite.EndsWith("-chord"))
            {
                var copies = player.Deck.Cards.GroupBy(c=>c.Id).First(g=>g.Count()>=3).Take(3).ToArray();
                CardCmd.Enchant<ChordLink>(copies[0], 1);
                CardCmd.Enchant<ChordLink>(copies[1], 2);
                // Normal acquisition binds real deck cards. Install the already bound
                // fixture relic without re-opening its setup grid.
                var chord = ModelDb.Relic<Chord>().ToMutable();
                player.AddRelicInternal(chord);
                var origin = CardModel.FromSerializable(copies[1].ToSerializable());
                Check("19 same-name other copies and serialized exact slot",
                    (copies[2].Enchantment?.Amount ?? 0) + (origin.Enchantment is ChordLink link ? link.Amount : 0),2);
                CardCmd.Upgrade(copies[0], CardPreviewStyle.None);
                Check("19 upgraded deck card remains the same bound slot",copies[0].Enchantment is ChordLink first ? first.Amount : 0,1);
                var extra = AccessTools.PropertyGetter(typeof(Chord),"ExtraHoverTips").Invoke(chord,null) as System.Collections.IEnumerable;
                Check("19 relic hover exposes the two exact cards",extra!.Cast<object>().Count(),2);
                var tree = (SceneTree)Engine.GetMainLoop();
                var overlay = new CanvasLayer { Layer = 200 };
                tree.Root.AddChild(overlay);
                bool Badge(NCard node, int n) => node.Model?.Enchantment is ChordLink link && link.Amount == n
                    && node.GetNodeOrNull<Panel>("PippiChordPair") is not { Visible:true };
                NCard View(CardModel model, PileType type, int x)
                {
                    var n = NCard.Create(model)!;
                    overlay.AddChild(n);
                    n.Position = new Vector2(x,140);
                    n.Scale = Vector2.One * .72f;
                    n.UpdateVisuals(type,CardPreviewMode.Normal);
                    return n;
                }
                try
                {
                    var left = View(copies[0],PileType.Deck,220);
                    var right = View(copies[1],PileType.Deck,490);
                    var unpaired = View(copies[2],PileType.Deck,760);
                    Yes("19 standard deck/selection card node labels exact upgraded pair, not same-name duplicate",
                        Badge(left,1) && Badge(right,2) && unpaired.GetNodeOrNull<Panel>("PippiChordPair") is not { Visible:true });
                    var physical = State.AllCards.First(c=>c.DeckVersion==copies[0]);
                    // This fixture sets the deck enchantments after the battle's
                    // native deck cloning has already happened (tested elsewhere).
                    CardCmd.Enchant<ChordLink>(physical, 1);
                    await CardPileCmd.Add(physical,PileType.Hand);
                    var battleView = View(physical,PileType.Hand,1030);
                    Yes("19 battle card badge follows exact deck identity", Badge(battleView,1));
                    var generated = Combat.CloneCard(copies[0]);
                    await CardPileCmd.AddGeneratedCardToCombat(generated, PileType.Discard, player);
                    Yes("19 newly generated copy has no native Chord pairing", generated.Enchantment is not ChordLink);
                    if (render)
                    {
                        for (int i=0;i<6;i++) await tree.ToSignal(tree,SceneTree.SignalName.ProcessFrame);
                        var image = tree.Root.GetTexture().GetImage();
                        Check("19 renders native cards", (int)image.SavePng(Path.Combine(Path.GetDirectoryName(Report!)!,"19-native-card-badges.png")), (int)Error.Ok);
                    }
                }
                finally { overlay.QueueFree(); }
                return;
            }

            if (suite.EndsWith("-draw"))
            {
                var osu = await RelicCmd.Obtain<OsuStable>(player);
                var banana = await RelicCmd.Obtain<BananaShower>(player);
                var leading = await Add<DefendPippi>(PileType.Draw);
                var first = await Add<CycleHit>(PileType.Draw);
                var following = await Add<DefendPippi>(PileType.Draw);
                await Play<Circles>();
                Yes("21 22 directed chart draw precedes one unrecursive ordinary banana bonus",
                    State.Hand.Cards.Count == 2 && State.Hand.Cards[0]==first && State.Hand.Cards[1]==leading && following.Pile==draw);
                int before = State.Hand.Cards.Count;
                await CardPileCmd.Add(following, PileType.Hand);
                Check("22 merely adding to hand does not trigger banana",State.Hand.Cards.Count,before+1);
                await Next();
                await PowerCmd.Apply<NoDrawPower>(_context,Owner,1,Owner,null);
                var blocked = await Add<TowerOfHeaven>(PileType.Draw);
                var fallback = await Add<DefendPippi>(PileType.Draw);
                await Play<Circles>();
                Yes("21 22 prevented target draw does not spend chance or draw a bonus",blocked.Pile==draw && fallback.Pile==draw && State.Hand.IsEmpty);
                await PowerCmd.Remove<NoDrawPower>(Owner);
                await Play<Circles>();
                Yes("21 no-draw release lets a later chart try and succeed",blocked.Pile==State.Hand && fallback.Pile==State.Hand);
                await RelicCmd.Remove(osu);
                await RelicCmd.Remove(banana);
                var peppy=await RelicCmd.Obtain<Peppy>(player);
                await Next();
                var cap = CardPile.MaxCardsInHand;
                for(int i=0;i<cap-1;i++) await Add<DefendPippi>();
                await Add<DefendPippi>(PileType.Draw);
                var pending = await Add<CycleHit>(PileType.Draw);
                await Play<NewBeginnings>();
                Yes("21 Peppy full after opening chart leaves selected target undrawn",pending.Pile==draw && State.Hand.Cards.Count==cap);
                await EmptyHand();
                await Play<Circles>();
                Yes("21 Peppy can target later when there is room",pending.Pile==State.Hand);
                var denied = await Add<TowerOfHeaven>(PileType.Draw);
                await Play<Circles>();
                Yes("21 Peppy stops after one actual targeted draw",denied.Pile==draw);
                return;
            }

            await RelicCmd.Obtain<EmptyPlatter>(player);
            for(int i=0;i<5;i++) await Add<DefendPippi>(PileType.Draw);
            var energy=State.Energy;
            await Play<NewBeginnings>();
            Yes("23 opening draw refills the hand before checking Empty Platter",State.Hand.Cards.Count==1 && State.Energy==energy);
            var sole=State.Hand.Cards.Single();
            Yes("23 sole card is played via native manual action",sole.TryManualPlay(null));
            await WaitFor(() => State.Hand.Cards.Count==3 && State.Energy==energy && !CombatManager.Instance.IsExecutingCardOrPotionEffect(player),
                "23 refill after actual empty hand");
            Check("23 final defense costs one and Empty Platter refunds one",State.Energy,energy);
            Check("23 actual transition fills three",State.Hand.Cards.Count,3);
            for(int i=0;i<5;i++) await Add<DefendPippi>(PileType.Draw);
            await CardPileCmd.Draw(_context,4,player);
            Check("23 hand size cap is still five",State.Hand.Cards.Count,5);
        }
    }
}
