using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Pooling;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.Unlocks;
using Pippi.PippiCode.Cards;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    // On the observing client a teammate's newly generated card stays in
    // their hand. Suppress only that local presentation in the one-seat test.
    private static Player? giftOwner;
    private static bool ShowLocalPile(Player? player) => player != giftOwner && LocalContext.IsMe(player);
    private static IEnumerable<CodeInstruction> ObserveGift(IEnumerable<CodeInstruction> code)
    {
        var original=AccessTools.Method(typeof(LocalContext),nameof(LocalContext.IsMe),[typeof(Player)]);
        foreach(var op in code)
        {
            if(op.Calls(original))op.operand=AccessTools.Method(typeof(ReplayCheck),nameof(ShowLocalPile));
            yield return op;
        }
    }
    // Run the native teammate display alongside the real choice action in a
    // single client. Only its construction bypasses the multiplayer check.
    private static async Task VerifyChoiceCardView(NGame game, bool light, string suite)
    {
        var tree = (SceneTree)Engine.GetMainLoop();
        string? frames = System.Environment.GetEnvironmentVariable("PIPPI_ACT4_FRAME_DIR");
        bool fast = !suite.Contains("slow");
        Engine.TimeScale = 1;
        async Task Pause(double seconds) => await tree.ToSignal(tree.CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
        async Task Shot(string name)
        {
            if (string.IsNullOrEmpty(frames)) return;
            Directory.CreateDirectory(frames);
            await tree.ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var image = tree.Root.GetTexture().GetImage();
            image.SavePng(Path.Combine(frames, name+".png"));
        }
        void Yes(string label,bool value) => Check(label,value ? 1 : 0,1);
        SaveManager.Instance.Progress.MarkFtueAsComplete("power_card_ftue");
        SaveManager.Instance.PrefsSave.FastMode = FastModeType.Normal;
        typeof(PippiCharacter).Assembly.GetType("Pippi.PippiCode.Settings.PippiAudioSettings")!
            .GetProperty("FastSolo")!.SetValue(null,fast);
        var player = Player.CreateForNewRun<PippiCharacter>(UnlockState.all,1);
        await game.StartNewSingleplayerRun(player,false,
            [ModelDb.Act<Overgrowth>(),ModelDb.Act<Hive>(),ModelDb.Act<Glory>()],[],
            "CHOICEART",GameMode.Standard,false,10,null);
        await RunManager.Instance.EnterRoomDebug(RoomType.Monster,MapPointType.Monster,
            ModelDb.Encounter<BowlbugsWeak>().ToMutable(),false);
        await WaitFor(()=>player.PlayerCombatState?.Phase==PlayerTurnPhase.Play,"player turn");
        var room=NCombatRoom.Instance!;
        var hand=room.Ui.Hand;
        var combat=player.Creature.CombatState!;
        var stack=NOverlayStack.Instance!;
        var changing=AccessTools.GetDeclaredMethods(typeof(CardPileCmd)).Single(m=>
            m.Name=="GetTweenForCardsChangingPiles" && m.GetParameters().Length==2);
        new Harmony("pippi.test.choice.observer").Patch(changing,
            transpiler:new HarmonyMethod(typeof(ReplayCheck),nameof(ObserveGift)));
        var handler=GD.Load<PackedScene>("res://scenes/combat/multiplayer_player_intent.tscn")
            .Instantiate<NMultiplayerPlayerIntentHandler>();
        AccessTools.Field(typeof(NMultiplayerPlayerIntentHandler),"_player").SetValue(handler,player);
        room.Ui.AddChild(handler);
        handler.Position=new Vector2(420,260);
        var choiceField=AccessTools.Field(handler.GetType(),"_cardInPlayAwaitingPlayerChoice");
        var poolMap=(System.Collections.IDictionary)AccessTools.Field(typeof(NodePool),"_pools").GetValue(null)!;
        var pool=(NodePool<NCard>)poolMap[typeof(NCard)]!;
        var held=new List<NCard>();
        // Make the next borrower deterministic without changing pool order,
        // card properties, animation timing or any of the game's callbacks.
        void NextBorrow(NCard oldView)
        {
            while(pool.DebugFreeObjects.Contains(oldView)&&pool.DebugFreeObjects.Last()!=oldView)
                held.Add(NCard.Create(player.Deck.Cards.First())!);
        }
        void ReleaseHeld()
        {
            foreach(var view in held)view.QueueFreeSafely();
            held.Clear();
        }
        string Describe(NCard c)=>$"id={c.GetInstanceId()} parent={c.GetParent()?.Name} pos={c.Position} global={c.GlobalPosition} scale={c.Scale} alpha={c.Modulate.A} visible={c.Visible} tween={c.PlayPileTween?.IsValid()}";
        void Inspect(string place,NCardHolder holder)
        {
            var c=holder.CardNode!;
            ReportLine(place+" "+Describe(c)+" holder="+holder.GlobalPosition);
            Yes(place+" attached",holder.IsAncestorOf(c));
            Yes(place+" visible",c.IsVisibleInTree()&&c.Body.IsVisibleInTree()&&c.Modulate.A>.95f&&c.Body.Modulate.A>.95f);
            Yes(place+" in slot",c.Position.Length()<3 && c.Scale.DistanceTo(Vector2.One)<.02);
            Yes(place+" has art",c.GetNode<TextureRect>("%Portrait").Texture!=null);
        }

        var remoteGifts=new HashSet<CardModel>();
        bool both=suite.Contains("both");
        int cycles=both?2:suite.Contains("repeat")?4:1;
        for(int cycle=0;cycle<cycles;cycle++)
        {
            // The unupgraded Light Power costs three. Each pass must be playable independently.
            await PlayerCmd.GainEnergy(light?3:1,player);
            var card=combat.CreateCard<CommunityRhythmGame>(player);
            await CardPileCmd.AddGeneratedCardToCombat(card,PileType.Hand,player);
            await Pause(.32);
            if(!card.CanPlay(out var reason,out var blocker))
                throw new InvalidOperationException($"Unplayable test card at iteration {cycle+1}. {reason}, {blocker?.Id}, energy={player.PlayerCombatState!.Energy}");
            ReportLine($"PLAY {cycle+1} energy={player.PlayerCombatState!.Energy} mode={card.Type}");
            var old=hand.GetCard(card)!;
            var action=new PlayCardAction(card,null);
            bool flying=false;
            action.BeforePausedForPlayerChoice+=_=>{
                flying=room.CombatVfxContainer.GetChildren().OfType<NCardFlyPowerVfx>().Any(f=>f.CardNode==old);
                ReportLine("PAUSE flying="+flying+" "+Describe(old));
            };
            action.BeforeReadyToResumeAfterPlayerChoice+=_=>ReportLine("RESUME "+Describe(old));
            RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(action);
            await WaitFor(()=>stack.Peek() is NSimpleCardSelectScreen,"community selection");
            var choice=(NSimpleCardSelectScreen)stack.Peek()!;
            var options=(List<CardModel>)AccessTools.Field(choice.GetType(),"_cards").GetValue(choice)!;
            await Pause(1.25);
            var pending=(NCard?)choiceField.GetValue(handler);
            ReportLine($"CHOICE tracked={pending?.GetInstanceId()} icon={handler.CardIntent.Visible} "+Describe(old));
            Yes("native pause overlaps flight when fast",!light||!fast||flying);
            Yes("choice has a valid view",pending==null
                ? handler.CardIntent.Visible && handler.CardIntent.Card==card
                : pending.GetParent()!=null&&pending.Model==card&&!pool.DebugFreeObjects.Contains(pending));
            if(!light)Yes("ordinary skill still uses play card",pending==old);
            await Shot($"choice-{cycle}");
            CardModel? draw=null;
            if(suite.Contains("hand")||(both&&cycle==1))
            {
                // The observing player can draw while their teammate is
                // still deciding. The same view can now belong to this hand.
                NextBorrow(old);
                draw=combat.CreateCard<DefendPippi>(player);
                await CardPileCmd.AddGeneratedCardToCombat(draw,PileType.Hand,player);
                await Pause(.45);
                Yes("draw borrowed retired view",hand.GetCard(draw)==old);
                Inspect("before teammate resumes",hand.GetCardHolder(draw)!);
                ReleaseHeld();
            }
            giftOwner=suite.Contains("local")?null:player;
            AccessTools.Method(choice.GetType(),"OnCardClicked").Invoke(choice,[options[0]]);
            await WaitFor(()=>action.State.ToString()=="Finished","resume card play");
            if(giftOwner!=null)remoteGifts.Add(options[0]);
            giftOwner=null;
            await Pause(.72);
            ReportLine("AFTER pooled="+pool.DebugFreeObjects.Contains(old)+" "+Describe(old));
            Yes("choice completed",player.PlayerCombatState!.Hand.Cards.Contains(options[0]));
            Yes("no play animation on pooled card",!pool.DebugFreeObjects.Contains(old)||old.PlayPileTween?.IsValid()!=true);
            foreach(var model in player.PlayerCombatState.Hand.Cards)
            {
                if(remoteGifts.Contains(model))continue;
                var heldCard=hand.GetCardHolder(model);
                Yes("hand slot "+model.Id,heldCard!=null);
                if(heldCard!=null)Inspect("hand "+model.Id,heldCard);
            }
            NextBorrow(old);
            if(draw!=null)
            {
                await Pause(.95);
                Inspect("draw",hand.GetCardHolder(draw)!);
                await Shot($"hand-{cycle}");
            }
            var rewards=new CardCreationResult[]{
                new(combat.CreateCard<StrikePippi>(player)),new(combat.CreateCard<DefendPippi>(player)),
                new(combat.CreateCard<RepeatSlider>(player))};
            for(int open=0;open<2;open++)
            {
                var screen=NCardRewardSelectionScreen.ShowScreen(rewards,[])!;
                await Pause(1.05);
                if(open==0&&draw==null&&light&&!suite.Contains("local"))Yes("reward borrowed retired view",screen.GetCardHolder(rewards[0].Card).CardNode==old);
                foreach(var r in rewards)Inspect("reward "+open+" "+r.Card.Id,screen.GetCardHolder(r.Card));
                await Shot($"reward-{cycle}-{open}");
                stack.Remove(screen);
                await Pause(.35);
            }
            ReleaseHeld();
            if(!both&&cycle+1<cycles)
            {
                var extra=player.PlayerCombatState.Hand.Cards.Skip(4).ToArray();
                if(extra.Length>0)await CardPileCmd.Add(extra,PileType.Discard);
                await Pause(.65);
            }
        }
    }
}
