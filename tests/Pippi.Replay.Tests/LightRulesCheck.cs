using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Multiplayer.Game.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Messages.Lobby;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Unlocks;
using Pippi.PippiCode.Cards;
using Pippi.PippiCode.Character;
using Pippi.PippiCode.Powers;
using System.Reflection;
using PippiCharacter = Pippi.PippiCode.Character.Pippi;

public class LightLobbyProxy : DispatchProxy
{
    internal Func<MethodInfo,object?[]?,object?>? OnCall;
    protected override object? Invoke(MethodInfo? method, object?[]? args) =>
        OnCall?.Invoke(method!,args) ?? (method!.ReturnType.IsValueType && method.ReturnType!=typeof(void)
            ? Activator.CreateInstance(method.ReturnType) : null);
}

public static partial class ReplayCheck
{
    private sealed class PacketCaptured : Exception { }
    private static void VerifyHostMode()
    {
        // Check the installed hooks on the actual game methods in this one process.
        // This suite never establishes an external connection.
        var assembly=typeof(PippiCharacter).Assembly;
        var active=HarmonyLib.Harmony.GetAllPatchedMethods().SelectMany(m=>{
            var info=HarmonyLib.Harmony.GetPatchInfo(m)!;
            return info.Prefixes.Concat(info.Postfixes).Concat(info.Finalizers)
                .Where(p=>p.PatchMethod.DeclaringType?.Assembly==assembly)
                .Select(p=>p.PatchMethod.DeclaringType!.FullName+" -> "+m.Name);
        }).ToArray();
        foreach(string hook in new[]{
            "PartyTurnChoices+TrackChoice -> GenerateHookAction",
            "PartyTurnChoices+WaitAtTurnEnd -> AreAnyPlayerDrivenActionsBeingExecuted",
            "RemoteCardPlay+DiscardStalePreview -> UpdateCardBeforeExecution",
            "RemoteCardPlay+RefreshPreview -> UpdateCardVisuals",
            "RemoteCardPlay+Observe -> ExecuteAction",
            "CompleteCardGrid -> AllocateCardHolders"})
            Check("Loaded multiplayer fix "+hook,active.Any(n=>n.EndsWith(hook,StringComparison.Ordinal))?1:0,1);
        Check("Shared slot ordering loaded",AccessTools.Method(assembly.GetType("Pippi.PippiCode.Character.PippiFight"),"SlotOrder")!=null?1:0,1);
        var pref=typeof(PippiCharacter).Assembly.GetType("Pippi.PippiCode.Settings.PippiAudioSettings")!.GetProperty("LightMode")!;
        var ancientPref = pref.DeclaringType!.GetProperty("PippiAncientsOnly")!;
        var bossPref=pref.DeclaringType!.GetProperty("PippiBossesOnly")!;
        var bossMarker=ModelDb.Modifier<Pippi.PippiCode.Monsters.PippiBossRules>();
        var ancientMarker = ModelDb.Modifier<Pippi.PippiCode.Ancients.PippiAncientRules>();
        var ancientConfigLabel = "PIPPI-" + MegaCrit.Sts2.Core.Helpers.StringHelper.Slugify(ancientPref.Name) + ".title";
        Check("Ancient switch has a localized title",
            MegaCrit.Sts2.Core.Localization.LocString.GetIfExists("settings_ui", ancientConfigLabel) is not null ? 1 : 0, 1);
        var pippi=ModelDb.Character<PippiCharacter>();
        var ironclad=ModelDb.Character<Ironclad>();
        (bool hostChoice, bool onlyAncients, GameMode mode, CharacterModel first, CharacterModel second, bool possible)[] lobbies =
        [
            (true, false, GameMode.Dread,pippi,pippi,true), (false, true, GameMode.Dread,pippi,pippi,true),
            (true, false, GameMode.Standard,ModelDb.Character<RandomCharacter>(),ironclad,true),
            (true, true, GameMode.Standard,ironclad,ironclad,false)
        ];
        foreach(bool onlyBosses in new[]{false,true})
        foreach(var (hostChoice,onlyAncients,mode,first,second,possible) in lobbies)
        {
            var service=DispatchProxy.Create<INetHostGameService,LightLobbyProxy>();
            var listener=DispatchProxy.Create<IStartRunLobbyListener,LightLobbyProxy>();
            var net=(LightLobbyProxy)(object)service;
            NetGameType role=NetGameType.Host;
            LobbyBeginRunMessage? sent=null;
            net.OnCall=(m,args)=>{
                if(m.Name=="get_Type")return role;
                if(m.Name=="get_NetId")return role==NetGameType.Host?1UL:2UL;
                if(m.Name=="SendMessage" && args?.FirstOrDefault() is LobbyBeginRunMessage msg){sent=msg;throw new PacketCaptured();}
                return null;
            };
            var host=new StartRunLobby(mode,false,service,listener,4);
            foreach(var (id,character) in new[]{(1UL,first),(2UL,second)})
                host.Players.Add(new StartRunLobbyPlayer {id=id,character=character,unlockState=UnlockState.all.ToSerializable()});
            pref.SetValue(null,hostChoice);
            ancientPref.SetValue(null, onlyAncients);
            bossPref.SetValue(null,onlyBosses);
            try {AccessTools.Method(typeof(StartRunLobby),"BeginRunForAllPlayers").Invoke(host,["PIPPILIGHTNET",new List<ModifierModel>()]);}
            catch(TargetInvocationException e) when(e.InnerException is PacketCaptured){}
            var wire=sent ?? throw new InvalidOperationException("Host did not send a begin-run packet");
            Check("Host advertises Ranked for "+first.Id.Entry,wire.modifiers.Count(m=>m.Id==ModelDb.Modifier<PippiLightRules>().Id),hostChoice && possible ? 1 : 0);
            Check("Host advertises its ancient setting", wire.modifiers.Count(m => m.Id == ancientMarker.Id), onlyAncients ? 1 : 0);
            Check("Host sends boss choice",wire.modifiers.Count(m=>m.Id==bossMarker.Id),onlyBosses?1:0);
            var writer=new PacketWriter();wire.Serialize(writer);
            var reader=new PacketReader();reader.Reset(writer.Buffer);
            var incoming=new LobbyBeginRunMessage();incoming.Deserialize(reader);
            role=NetGameType.Client;pref.SetValue(null,!hostChoice);
            ancientPref.SetValue(null, !onlyAncients);
            bossPref.SetValue(null,!onlyBosses);
            var clientService=DispatchProxy.Create<INetClientGameService,LightLobbyProxy>();
            ((LightLobbyProxy)(object)clientService).OnCall=net.OnCall;
            var client=new StartRunLobby(mode,false,clientService,listener,4);
            RunState? peer=null;
            ((LightLobbyProxy)(object)listener).OnCall=(m,args)=>{
                if(m.Name=="BeginRun" && args!=null){
                    var players=client.GeneratePlayers((string)args[0]!);
                    var acts=((IEnumerable<ActModel>)args[1]!).Select(a=>a.IsMutable?a:a.ToMutable()).ToArray();
                    // The native Dread screen starts with an empty modifier list.
                    peer=RunState.CreateForNewRun(players,acts,[],mode,false,0,(string)args[0]!);
                }
                return null;
            };
            AccessTools.Method(typeof(StartRunLobby),"HandleLobbyBeginRunMessage").Invoke(client,[incoming,1UL]);
            var pippis=peer!.Players.Where(p=>p.Character is PippiCharacter).ToArray();
            Check("Peer applies host choice to final party",peer.Modifiers.OfType<PippiLightRules>().Count(),hostChoice && pippis.Length>0?1:0);
            Check("Peer keeps the host's ancient setting", peer.Modifiers.Count(m => m.Id == ancientMarker.Id), onlyAncients ? 1 : 0);
            Check("Client honors host boss choice",peer.Modifiers.Count(m=>m.Id==bossMarker.Id),onlyBosses?1:0);
            foreach(var p in pippis)
            {
                var combo=p.Deck.Cards.OfType<Combo>().First();
                if(hostChoice) Check("Synchronized Ranked starter "+p.NetId,combo.DynamicVars["Combo"].IntValue,50);
                else Check("Synchronized Loved starter "+p.NetId,combo.DynamicVars.Damage.IntValue,3);
            }
        }
        pref.SetValue(null,true);
        ancientPref.SetValue(null, false);
        bossPref.SetValue(null,false);
    }

    private sealed partial class CombatCheck
    {
        internal async Task VerifyLightRules()
        {
            var assembly=typeof(PippiCharacter).Assembly;
            var wallet=assembly.GetType("Pippi.PippiCode.Progression.PpWallet")!;
            var shop=assembly.GetType("Pippi.PippiCode.Progression.PpMerchant")!;
            AccessTools.Method(wallet,"Refund").Invoke(null,[player,150]);
            var quote=AccessTools.Method(shop,"Quote").Invoke(null,[player,10])!;
            Check("Shop spends 30 pp on ten gold",(int)AccessTools.Property(quote.GetType(),"Pp").GetValue(quote)!,30);
            Check("Remote purchase validates identical Light rate",(bool)AccessTools.Method(shop,"MatchesPrice").Invoke(null,[player,quote,10])!?1:0,1);
            Check("Light 50 pp event rounds to 40",(int)AccessTools.Method(wallet,"EventPrice").Invoke(null,[player,50])!,40);
            var grade=AccessTools.Method(assembly.GetType("Pippi.PippiCode.Progression.PpResult"),"FromVictory");
            foreach(var (type,value) in new[]{(RoomType.Monster,42),(RoomType.Elite,100),(RoomType.Boss,240)}){
                var g=grade.Invoke(null,[type,4,0,true])!;
                Check(type+" Light SS pp",(int)AccessTools.Property(g.GetType(),"Points").GetValue(g)!,value);
            }
            foreach(var e in Combat.HittableEnemies.ToArray())await CreatureCmd.GainMaxHp(e,1000);
            await EmptyHand();
            int combo=ComboAmount;
            int enemies=Combat.HittableEnemies.Count();
            await Play<TheBigBlack>();
            Check("The Big Black grants three Combo for seven hits per target",ComboAmount-combo,enemies*7*3);
            int ppBefore=CardPp();
            await Play<BpFifty>();
            for(int i=0;i<10;i++)await CardCmd.Exhaust(_context,await Add<StrikePippi>());
            Check("Base bp50 caps at 18",CardPp()-ppBefore,18);
            await Play<BpFifty>(upgrade:true);
            await CardCmd.Exhaust(_context,await Add<StrikePippi>());
            const int bpFiftyTotal = 18 + 3;
            const int composureBase = 50;
            Check("Fresh bp50 adds independently after older copy is spent",CardPp()-ppBefore,bpFiftyTotal);
            await Play<Supporter>();
            int beforeComposure = CardPp();
            await Play<Composure>();
            Check("Composure grants its reviewed base pp",CardPp()-beforeComposure,composureBase);
            var room=(CombatRoom)player.RunState.CurrentRoom!;
            await EmptyHand();
            await PlayerCmd.GainEnergy(8,player);
            foreach(var e in Combat.HittableEnemies.ToArray()){await CreatureCmd.LoseBlock(_context,e,e.Block,null);await CreatureCmd.SetCurrentHp(e,1);}
            int ppBeforeWin=LightPpBalance(player);
            var finish=await Add<FullScreenJump>();
            if(!finish.TryManualPlay(null))throw new InvalidOperationException("Cannot finish");
            await WaitFor(()=>LightPpBalance(player)>ppBeforeWin,"Light pp auto-credit");
            Check("Supporter boosts the base grade only",LightPpBalance(player)-ppBeforeWin,(int)(42*1.15m)+bpFiftyTotal+composureBase);
        }
    }
}
