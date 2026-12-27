using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Encounters;
using MegaCrit.Sts2.Core.Models.Orbs;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Unlocks;
using Pippi.PippiCode.Act4;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using Pippi.PippiCode.Relics;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

public static partial class ReplayCheck
{
    private static async Task VerifyPlayerVisuals()
    {
        var player = Player.CreateForNewRun<PippiCharacter>(UnlockState.all, 1);
        _ = RunState.CreateForTest(players: [player]);
        var plasma = ModelDb.Orb<PlasmaOrb>().ToMutable();
        plasma.Owner = player;
        string text = plasma.HoverTips.OfType<HoverTip>().Single(t => t.Id == plasma.Id.ToString()).Description;
        string icon = ModelDb.CardPool<PippiCardPool>().TextEnergyIconPath;
        Check("Plasma uses the Pippi icon once for passive and twice for evoke",
            text.Split($"[img]{icon}[/img]").Length - 1, 3);
        Check("Plasma has no missing vanilla Pippi sprite", text.Contains("Pippi_energy_icon.png") ? 1 : 0, 0);
        Check("Inline Pippi energy texture loads", ResourceLoader.Load<Texture2D>(icon) != null ? 1 : 0, 1);

        var defends = player.Deck.Cards.OfType<DefendPippi>().Take(2).ToArray();
        var tree = (SceneTree)Engine.GetMainLoop();
        var holder = new Control();
        tree.Root.AddChild(holder);
        var oldView = NCard.Create(defends[0])!;
        holder.AddChild(oldView);
        oldView.UpdateVisuals(PileType.Deck, CardPreviewMode.Normal);

        NCard? reused = null;
        oldView.QueueFreeSafely();
        Callable.From(() =>
        {
            reused = NCard.Create(defends[1])!;
            holder.AddChild(reused);
            reused.UpdateVisuals(PileType.Deck, CardPreviewMode.Normal);
        }).CallDeferred();
        oldView.QueueFreeSafely();
        for (int frame = 0; frame < 3; frame++)
            await tree.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        Check("The second Defend occupies the reused card view",
            reused is not null && reused == oldView && reused.Model == defends[1] ? 1 : 0, 1);
        Check("A deferred return leaves the reused Defend portrait visible",
            reused?.GetParent() == holder && reused.GetNodeOrNull<TextureRect>("%Portrait") is { Texture: not null } ? 1 : 0, 1);
        reused?.QueueFreeSafely();
        holder.QueueFreeSafely();
    }

    private static void VerifyPortableAssets(bool skin)
    {
        Check("Forced Ancient configuration has localized hover text",
            new LocString("settings_ui", "PIPPI-PIPPI_ANCIENTS_ONLY.hover.desc").Exists() ? 1 : 0, 1);
        var paths = new HashSet<string>(StringComparer.Ordinal);
        string? manifest = System.Environment.GetEnvironmentVariable("PIPPI_ASSET_LIST");
        if (manifest != null) paths.UnionWith(File.ReadAllLines(manifest));
        foreach (var model in ModelDb.All.OfType<PippiCard>())
        {
            foreach (var path in new[]{model.PortraitPath, model.BetaPortraitPath, model.CustomPortraitPath})
            {
                if (path.EndsWith("/card.png")) throw new InvalidOperationException("Placeholder portrait for " + model.Id);
                paths.Add(path);
            }
        }
        foreach (var power in ModelDb.All.OfType<PippiPower>())
        {
            paths.Add(power.CustomPackedIconPath);
            paths.Add(power.CustomBigIconPath);
        }
        foreach (var relic in ModelDb.All.OfType<PippiRelic>()) paths.Add(relic.PackedIconPath);
        // Exercise the large and outline assets even on runs where Bancho never
        // offers a particular gift. The combat sheets and escape poses are loaded
        // dynamically, so a clean install must also resolve them by their paths.
        foreach (var gift in ModelDb.All.OfType<BanchoGift>())
        {
            paths.Add((string)AccessTools.Property(gift.GetType(), "BigIconPath").GetValue(gift)!);
            paths.Add((string)AccessTools.Property(gift.GetType(), "PackedIconOutlinePath").GetValue(gift)!);
        }
        var boss = ModelDb.Encounter<PpyEncounter>();
        paths.UnionWith(boss.ExtraAssetPaths);
        paths.Add(boss.CustomRunHistoryIconPath);
        paths.Add(boss.CustomRunHistoryIconOutlinePath);
        var ch=ModelDb.Character<PippiCharacter>();
        paths.UnionWith([ch.CustomArmPointingTexturePath,ch.CustomArmRockTexturePath,ch.CustomArmPaperTexturePath,ch.CustomArmScissorsTexturePath,
            ch.CustomIconTexturePath,ch.CustomCharacterSelectIconPath,ch.CustomCharacterSelectLockedIconPath,ch.CustomMapMarkerPath,
            ch.CustomVisualPath,ch.CustomMerchantAnimPath,ch.CustomRestSiteAnimPath,ch.CustomEnergyCounterPath]);
        string art="res://Pippi/images/ui/challenge/";
        foreach (var name in new[]{"doubletime","nightcore","hidden","suddendeath","perfect","flashlight"})
            paths.Add(art+"selection-mod-"+name+".png");
        paths.Add(art+"whitecar.png");
        foreach(var path in paths)
        {
            if (string.IsNullOrEmpty(path) || path.Contains('\\') || !ResourceLoader.Exists(path))
                throw new InvalidOperationException("Unresolved portable asset " + path);
            var asset = ResourceLoader.Load(path);
            if (asset is Texture2D texture && texture.GetWidth()>0 && texture.GetHeight()>0) continue;
            if (asset is PackedScene scene && scene.CanInstantiate()) continue;
            throw new InvalidOperationException("Could not decode " + path);
        }
        Check("Clean-install media paths decoded (" + paths.Count + ")", paths.Count >= 396 ? 1:0, 1);
        var panel = typeof(PippiCharacter).Assembly.GetType("Pippi.PippiCode.Difficulty.DreadModPanel")!;
        var icons = (IReadOnlyDictionary<string,Texture2D>)AccessTools.Method(panel, "ReadStableIcons").Invoke(null,null)!;
        Check("Six challenge icons for both lobby and HUD", icons.Values.Count(t=>t!=null && t.GetWidth()>0), 6);
        var dt = ModelDb.Power<DoubleTimeChallengePower>().Icon;
        Check("DT status uses chosen icon", dt == icons["DT"] ? 1 : 0, 1);
        Check("Player HD status uses chosen icon", ModelDb.Power<HiddenChallengePower>().Icon == icons["HD"] ? 1 : 0, 1);
        Check("Enemy HD status uses chosen icon", ModelDb.Power<HiddenEnemyChallengePower>().BigIcon == icons["HD"] ? 1 : 0, 1);
        Check("DT bundled or private skin", dt.ResourcePath == (skin ? "" : art+"selection-mod-doubletime.png") ? 1 : 0, 1);
        Check("NC status uses the shipped icon", ModelDb.Power<NightcoreChallengePower>().BigIcon.ResourcePath == art+"selection-mod-nightcore.png" ? 1:0, 1);
        Check("Whitecar lobby asset", ((Texture2D)AccessTools.Method(panel,"LoadWhitecarIcon").Invoke(null,null)!).ResourcePath==art+"whitecar.png"?1:0,1);
    }

    private sealed partial class CombatCheck
    {
        internal void VerifyLightCatalog(bool textOnly=false)
        {
            var forms=new List<object>();
            foreach(var source in ModelDb.All.OfType<PippiCard>().OrderBy(c=>c.Id.Entry))
            {
                var card=player.RunState.CreateCard(source,player);
                for(int i=0;i<2;i++)
                {
                    if(i==1) CardCmd.Upgrade(card);
                    string desc=card.GetDescriptionForPile(PileType.Deck,Enemy);
                    if (card is AutoMod)
                        Check("Light Auto reads its permanent deck limit", card.DynamicVars.Cards.IntValue, i == 0 ? 3 : 4);
                    if(string.IsNullOrWhiteSpace(desc) || desc.Contains('{') || desc.Contains(".lightDescription"))
                        throw new InvalidOperationException(card.Id+" unresolved: "+desc);
                    forms.Add(new { id=card.GetType().Name, level=i,cost=card.EnergyCost.GetWithModifiers(CostModifiers.Local),
                        desc,vars=card.DynamicVars.ToDictionary(x=>x.Key,x=>x.Value.BaseValue),keywords=card.Keywords.Select(k=>k.ToString()).ToArray()});
                }
            }
            Check("All 160 Ranked cards in base and upgraded forms",forms.Count,320);
            var pool = player.Character.CardPool;
            Check("Solo Pippi pool", pool.GetUnlockedCards(UnlockState.all, CardMultiplayerConstraint.SingleplayerOnly).Count(), 153);
            Check("Party Pippi pool", pool.GetUnlockedCards(UnlockState.all, CardMultiplayerConstraint.MultiplayerOnly).Count(), 160);
            Check("Warmup now exhausts",ModelDb.Card<Warmup>().Keywords.Contains(CardKeyword.Exhaust) ? 1 : 0,1);
            Check("Delete is distinct from Exhaust",ModelDb.Card<NoFailMod>().Keywords.Contains(CardKeyword.Exhaust) ? 1 : 0,0);
            File.WriteAllText(Report+".catalog.json",System.Text.Json.JsonSerializer.Serialize(forms));
            if(textOnly)return;
            var lm=typeof(PippiCharacter).Assembly.GetType("Pippi.PippiCode.Settings.PippiAudioSettings")!.GetProperty("LightMode")!;
            lm.SetValue(null,false);
            var save=RunManager.Instance.ToSave(null);
            var restored=RunState.FromSerializable(save);
            Check("Saved Light marker survives opposite local setting",restored.Modifiers.OfType<PippiLightRules>().Count(),1);
            var restoredCombo=restored.Players[0].Deck.Cards.OfType<Combo>().First();
            Check("Restored Light starter cost",restoredCombo.EnergyCost.GetWithModifiers(CostModifiers.Local),0);
            Check("Restored Light starter Combo",restoredCombo.DynamicVars["Combo"].IntValue,50);
            save.Modifiers.RemoveAll(m=>m.Id==ModelDb.Modifier<PippiLightRules>().Id);
            lm.SetValue(null,true);
            var old=RunState.FromSerializable(save);
            var classic=old.Players[0].Deck.Cards.OfType<Combo>().First();
            // The Normal starter has four hits and Innate. Only Light has a Combo variable.
            Check("Classic save uses original damage",classic.DynamicVars.Damage.IntValue,3);
            Check("Classic save keeps Innate",classic.Keywords.Contains(CardKeyword.Innate)?1:0,1);
            Check("Classic save has no Light Combo bonus",classic.DynamicVars.Any(v=>v.Key=="Combo")?1:0,0);
            Check("Classic save keeps four hits",classic.GetDescriptionForPile(PileType.Deck,null).Contains("4次")?1:0,1);
            Check("Classic starter cost from old save",classic.EnergyCost.GetWithModifiers(CostModifiers.Local),1);
        }

        internal async Task VerifyLight()
        {
            await WaitFor(()=>State.Phase==PlayerTurnPhase.Play,"Initial Light turn");
            Check("Light starter BPM",Bpm,140);
            Check("Light starter Combo",ComboAmount,20);
            Check("Light opening Block",Owner.Block,4);
            Check("Light opening Energy",State.Energy,3);
            async Task Set(int amount) => await PowerCmd.ModifyAmount(_context,Owner.GetPower<BpmPower>()!,amount-Bpm,Owner,null);
            async Task Manual(CardModel card)
            {
                if(!card.TryManualPlay(card.TargetType==TargetType.AnyEnemy?Enemy:null))throw new InvalidOperationException("Cannot play "+card.Id);
                await WaitFor(()=>Plays(card)>0 && card.Pile?.Type is not(PileType.Hand or PileType.Play),"Light manual "+card.Id);
            }
            await EmptyHand();int start=State.Energy;
            await Set(199);Check("199 grants no Energy",State.Energy,start);
            await Set(200);Check("First 200 grants one Energy",State.Energy,start+1);
            await Set(150);await Set(350);Check("Recrossing does not grant again",State.Energy,start+1);
            await Set(800);Check("Light cap",Bpm,600);
            Check("Light Dexterity milestones",Owner.GetPowerAmount<DexterityPower>(),4);
            Check("Light Strength milestones",Owner.GetPowerAmount<StrengthPower>(),4);
            await Set(300);
            var next=await Add<HalfTimeMod>();
            await Manual(await Add<DefendPippi>());
            Check("High BPM trigger keeps BPM until discount used",Bpm,300);
            Check("High BPM quotes two less",next.EnergyCost.GetWithModifiers(CostModifiers.All),0);
            start=State.Energy;await Manual(next);
            Check("High BPM coupon paid zero",State.Energy,start);
            Check("High BPM consumption",Bpm,270);
            var probe=await Add<HalfTimeMod>();await Manual(await Add<DefendPippi>());
            Check("One BPM discount per turn",probe.EnergyCost.GetWithModifiers(CostModifiers.All),2);
            int turn=State.TurnNumber;PlayerCmd.EndTurn(player,canBackOut:false);
            await WaitFor(()=>State.TurnNumber>turn && State.Phase==PlayerTurnPhase.Play,"Next Light turn");
            await Set(202);await EmptyHand();await Manual(await Add<DefendPippi>());await Manual(await Add<Opener>());
            Check("Zero cost card consumes low BPM coupon",Bpm,187);
            await EmptyHand();var fuel=await Add<StrikePippi>();choices.Preferred=fuel;
            start=State.Energy;int before=Bpm;await Play<Miss>();
            Check("miss consumes the chosen card",fuel.Pile?.Type==PileType.Exhaust?1:0,1);
            Check("miss gives real Energy",State.Energy-start,1);
            Check("miss gives BPM",Bpm-before,15);
            var fight=AccessTools.Method(typeof(PippiCharacter).Assembly.GetType("Pippi.PippiCode.Character.PippiFight")!,"For").Invoke(null,[Owner]);
            AccessTools.Property(fight!.GetType(),"Combo").SetValue(fight,250);
            await PlayerCmd.GainEnergy(6,player);start=State.Energy;
            await Manual(await Add<Combo>());
            Check("First Light attack at 250 Combo",State.Energy-start,1);
            await Play<KeySequence>();await Manual(await Add<StrikePippi>());await Manual(await Add<DefendPippi>());
            start=State.Energy;await Manual(await Add<Combo>());Check("Z X Z earns one Energy",State.Energy-start,1);
            await Play<GalaxyCollapse>();
            var cap=Owner.GetPower<GalaxyCollapsePower>()!;
            Check("Light Galaxy hand size",cap.ModifyMaxHandSizeLate(player,10),12);
            turn=State.TurnNumber;PlayerCmd.EndTurn(player,canBackOut:false);
            await WaitFor(()=>State.TurnNumber>turn && State.Phase==PlayerTurnPhase.Play,"Light Galaxy refill");
            Check("Light Galaxy refills four Energy",State.Energy,4);
            int max=(int)MegaCrit.Sts2.Core.Hooks.Hook.ModifyMaxEnergy(Combat,player,player.MaxEnergy);
            int block=Owner.Block;
            await (Task)AccessTools.Method(typeof(ComboPower),"GainCombo").Invoke(Owner.GetPower<ComboPower>(),[_context,1000,null])!;
            Check("Light FC max Energy",(int)MegaCrit.Sts2.Core.Hooks.Hook.ModifyMaxEnergy(Combat,player,player.MaxEnergy)-max,1);
            Check("Light FC Block",Owner.Block-block,12);
            var firstRoom = (CombatRoom)player.RunState.CurrentRoom!;
            foreach(var enemy in Combat.HittableEnemies.ToArray())
            {
                await CreatureCmd.LoseBlock(_context,enemy,enemy.Block,null);
                await CreatureCmd.SetCurrentHp(enemy,1);
            }
            int ppBefore=LightPpBalance(player);
            var finisher = await Add<FullScreenJump>();
            if (!finisher.TryManualPlay(null)) throw new InvalidOperationException("Could not play the winning attack");
            await WaitFor(()=>LightPpBalance(player)>ppBefore,"First victory and pp reward");
            await RunManager.Instance.EnterRoomDebug(RoomType.Monster,MapPointType.Monster,ModelDb.Encounter<BowlbugsWeak>().ToMutable(),false);
            await WaitFor(()=>CombatManager.Instance.IsInProgress && State.Phase==PlayerTurnPhase.Play,"Second Light fight");
            start=State.Energy;
            await Set(310);Check("Crossing past 200 in a new combat grants one Energy",State.Energy,start+1);
        }
    }
}
