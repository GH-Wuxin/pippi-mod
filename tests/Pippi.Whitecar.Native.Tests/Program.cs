using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using HarmonyLib;

// Isolated CLR process, real installed game IL. Never creates an engine/window, starts Steam,
// opens player files or loads a mod into the game. Supply the compiled DLL and game data dir.
if (args.Length != 2) throw new ArgumentException("<sts2 data directory> <isolated Pippi.dll>");
var game = Path.GetFullPath(args[0]);
var modFile = Path.GetFullPath(args[1]);
AssemblyLoadContext.Default.Resolving += (c, n) => {
    foreach (string dir in new[] { Path.GetDirectoryName(modFile)!, AppContext.BaseDirectory, game })
        if (File.Exists(Path.Combine(dir,n.Name+".dll"))) return c.LoadFromAssemblyPath(Path.Combine(dir,n.Name+".dll"));
    return null;
};
var mod = AssemblyLoadContext.Default.LoadFromAssemblyPath(modFile);
var native = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(game,"sts2.dll"));
Type M(string n) => mod.GetType("Pippi.PippiCode.Difficulty."+n,true)!;
Type G(string n) => native.GetTypes().Single(t=>t.Name==n);
const BindingFlags all = BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
int checks = 0;
void Assert(bool condition,string label) { if (!condition) throw new Exception(label); ++checks; Console.WriteLine("PASS "+label); }
var harmony = new Harmony("pippi.whitecar.native.test");
void Patch(string type,int expect) => Assert(harmony.CreateClassProcessor(M(type)).Patch()?.Count == expect,type+" patch targets");
foreach (var (t,c) in new[]{
    ("FlashlightDisplay+EnemyTips",1),("FlashlightDisplay+Stats",1),("FlashlightDisplay+PowerPopups",3),
    ("HiddenBlockHud+RenderBlock",3)})
    Patch(t,c);
M("HiddenCombat").GetMethod("Install",all)!.Invoke(null,null);
Assert((bool)M("HiddenCombat").GetProperty("Available",all)!.GetValue(null)!,"v0.114 shield hooks are available as a unit");
M("PippiTempoCombat").GetMethod("Install",all)!.Invoke(null,[harmony]);
Assert((bool)M("PippiTempoCombat").GetField("installed",all)!.GetValue(null)!,"DT/NC real move adapters and execution hook installed");
void VerifyCall(MethodBase target,string name,int expected) => Assert(PatchProcessor.GetCurrentInstructions(target)
    .Count(op=>op.operand is MethodInfo m && m.Name==name)==expected, target.Name+" => "+name+" x"+expected);
var opening = M("HiddenCombat+EnemyOpeningProtection").GetMethod("FindTarget",all)!;
VerifyCall((MethodBase)opening.Invoke(null,null)!,"GrantAndStartTurn",1);
M("WhitecarRules").GetMethod("Install",all)!.Invoke(null,null);
Assert((bool)M("WhitecarRules").GetProperty("Available",all)!.GetValue(null)!,"v0.114 Whitecar native bindings are available");
foreach (var patch in M("WhitecarRules").GetNestedTypes(all).Where(t=>t.IsDefined(typeof(HarmonyPatch),false)))
    harmony.CreateClassProcessor(patch).Patch();
VerifyCall(G("GoldenPathActMap").GetConstructors().Single(),"Extend",0);
VerifyCall(G("Creature").GetProperty("HoverTips")!.GetMethod!,"ForTips",1);
VerifyCall(G("NCreature").GetMethod("UpdateIntent",all)!,"Preview",1);
VerifyCall(G("CreatureCmd").GetMethod("GetDamageResults",all)!,"DisplayedBlock",2);
var actions=M("FlashlightDisplay").GetMethod("UnknownActions",all)!;
foreach(bool two in new[]{false,true}) {
 var intents=((IEnumerable)actions.Invoke(null,[two])!).Cast<object>().ToArray();
 Assert(intents.Length==(two?2:1) && intents.All(i=>i.GetType()==G("UnknownIntent")),"pure action projection "+intents.Length);
}
var modeType=M("ChallengeMode");
var modes=M("PippiChallengeModes");
var lobby=M("HardRockLobby");
var rawTokens=Array.CreateInstance(G("ModifierModel"),4);
foreach(var (i,t) in new[]{"WhitecarSelection","HiddenSelection","NightcoreSelection","PerfectSelection"}.Select((t,i)=>(i,t)))
    rawTokens.SetValue(RuntimeHelpers.GetUninitializedObject(M(t)),i);
var flags=lobby.GetMethod("ReadModes",all)!.Invoke(null,[rawTokens])!;
Assert(Convert.ToInt32(flags)==(64|1|4|32),"host final snapshot decodes Whitecar independently of SD/DT variants");
Assert(Convert.ToInt32(lobby.GetMethod("Mask",all)!.Invoke(null,[Enum.ToObject(modeType,64)]))==64,"Whitecar toggle touches no other mod");
modes.GetMethod("Install",all)!.Invoke(null,[harmony]);
var saved=modes.GetField("saved",all)!.GetValue(null)!;
var runType=G("RunState");
var run=RuntimeHelpers.GetUninitializedObject(runType);
object val(int x)=>Enum.ToObject(modeType,x);
void Configure(object r,int selection)=>modes.GetMethod("Start",all)!.Invoke(null,[r,val(selection)]);
bool IsWhite(object r)=>(bool)modes.GetMethod("Whitecar",all)!.Invoke(null,[r])!;
var indexer=saved.GetType().GetProperty("Item",all)!;
void AssertMap(int players,bool wc) {
 var testRun=RuntimeHelpers.GetUninitializedObject(runType);
 var p=Array.CreateInstance(G("Player"),players);
 var playerField=runType.GetFields(all).SingleOrDefault(f=>f.Name.Contains("layers") && f.FieldType.IsAssignableFrom(p.GetType()));
 if(playerField!=null)playerField.SetValue(testRun,p);
 else {
    var f=runType.GetFields(all).Single(f=>f.Name=="_players" || f.Name=="<Players>k__BackingField");
    var list=(IList)Activator.CreateInstance(f.FieldType)!; foreach(var stub in p) list.Add(stub); f.SetValue(testRun,list);
 }
 var act=RuntimeHelpers.GetUninitializedObject(G("Overgrowth"));
 var acts=Array.CreateInstance(G("ActModel"),1);acts.SetValue(act,0);
 runType.GetProperty("Acts",all)!.SetValue(testRun,acts);
 var managerType=G("RunManager");var manager=managerType.GetProperty("Instance",all)!.GetValue(null);
 managerType.GetProperty("State",all)!.SetValue(manager,testRun);
 var count=G("ActModel").GetMethod("GetNumberOfRooms",all)!;
 var vanilla=(int)count.Invoke(act,[players>1])!;
 var golden=G("GoldenPathActMap");
 int Rows() => (int)golden.GetMethod("GetRowCount")!.Invoke(Activator.CreateInstance(golden,testRun),null)!;
 var baselineRows=Rows();
 var standard=G("StandardActMap");
 var counts=RuntimeHelpers.GetUninitializedObject(G("MapPointTypeCounts"));
 foreach(var (name,v) in new[]{("NumOfUnknowns",12),("NumOfRests",5),("NumOfShops",3),("NumOfElites",5)})
   counts.GetType().GetField("<"+name+">k__BackingField",all)!.SetValue(counts,v);
 var set=counts.GetType().GetProperty("PointTypesThatIgnoreRules",all)!;
 set.SetValue(counts,Activator.CreateInstance(set.PropertyType));
 object GenerateStandard(bool second) => Activator.CreateInstance(standard,
    Activator.CreateInstance(G("Rng"),(object)461030UL),act,players>1,false,second,counts,true)!;
 int NumberOfRows(object graph)=>(int)graph.GetType().GetMethod("GetRowCount")!.Invoke(graph,null)!;
 var vanillaGraph=GenerateStandard(false);
 if(wc) Configure(testRun,64);
 Assert(IsWhite(testRun)==wc,"saved selection (players="+players+" Whitecar="+wc+")");
 Assert((int)count.Invoke(act,[players>1])! == vanilla,"native standard/Spoils/encounter room count");
 Assert(Rows()==baselineRows,"real Golden Compass graph rows");
 var graph=GenerateStandard(true);
 Assert(NumberOfRows(graph)==NumberOfRows(vanillaGraph),"real standard map row count");
 var boss=standard.GetProperty("BossMapPoint")!.GetValue(graph)!;
 var second=standard.GetProperty("SecondBossMapPoint")!.GetValue(graph)!;
 int Row(object point) {var coord=point.GetType().GetField("coord")!.GetValue(point)!;return (int)coord.GetType().GetField("row")!.GetValue(coord)!;}
 Assert(Row(second)==Row(boss)+1,"native second boss remains beyond first");
}
Assert(!IsWhite(run),"legacy run defaults to ordinary");
Configure(run,64|1);
Assert(IsWhite(run),"saved-field Whitecar start");
var properties=Activator.CreateInstance(G("SavedProperties"))!;
var export=saved.GetType().GetMethod("Export",all);
var import=saved.GetType().GetMethod("Import",all);
if(export!=null && import!=null){
 export.Invoke(saved,[run,properties]);var restored=RuntimeHelpers.GetUninitializedObject(runType);
 import.Invoke(saved,[restored,properties]);
 Assert(IsWhite(restored)&&Convert.ToInt32(indexer.GetValue(saved,[restored]))==65,"BaseLib save export/import retains HD+Whitecar");
}
foreach(int players in new[]{1,2,3,4})foreach(bool wc in new[]{false,true}) AssertMap(players,wc);
// Follow a 100-HP enemy through a penetrating hit, then two independent hits. Calling
// the installed HD debit/promotion hooks separately verifies the actual-hit boundary.
var enemy=RuntimeHelpers.GetUninitializedObject(G("Creature"));var combat=RuntimeHelpers.GetUninitializedObject(G("CombatState"));
void F(object obj,string field,object v)=>AccessTools.Field(obj.GetType(),field).SetValue(obj,v);
F(combat,"<RunState>k__BackingField",run); F(combat,"<RoundNumber>k__BackingField",1);
F(enemy,"<CombatState>k__BackingField",combat); F(enemy,"_currentHp",100); F(enemy,"_maxHp",100);
F(enemy,"<Side>k__BackingField",Enum.Parse(G("CombatSide"),"Enemy"));
var hc=M("HiddenCombat");var layer=Activator.CreateInstance(hc.GetNestedType("Layer",all)!,true)!;
F(layer,"Size",8);F(layer,"Remaining",8);F(layer,"Round",1);F(layer,"Whitecar",true);
var table=hc.GetField("Layers",all)!.GetValue(null)!;table.GetType().GetMethod("Add")!.Invoke(table,[enemy,layer]);
int Remaining()=>(int)hc.GetMethod("VisibleLayer",all)!.Invoke(null,[enemy])!;
var slot=hc.GetField("CurrentHit",all)!.GetValue(null)!;
var damageResults=typeof(IEnumerable<>).MakeGenericType(G("DamageResult"));
var empty=Array.CreateInstance(G("DamageResult"),0);
var finished=typeof(Task).GetMethod("FromResult")!.MakeGenericMethod(damageResults).Invoke(null,[empty])!;
var promote=hc.GetNestedType("FinishShieldHit",all)!.GetMethod("PromoteAfterHit",all)!;
var debit=hc.GetMethod("AfterDamageBlock",all)!;
var percentages=new[]{8,4,2,0};
for(int i=0;i<percentages.Length-1;i++) {
 var original=percentages[i];var scope=Activator.CreateInstance(hc.GetNestedType("HitScope",all)!,true)!;
 slot.GetType().GetProperty("Value")!.SetValue(slot,scope);
 object[] hitArgs=[enemy,(decimal)(original+7),Enum.ToObject(G("ValueProp"),0),true,0m];
 debit.Invoke(null,hitArgs);
 Assert((decimal)hitArgs[4]==original && Remaining()==original,"preview absorbs but never spends layer "+i);
 hitArgs[3]=false;hitArgs[4]=0m;debit.Invoke(null,hitArgs);
 Assert(Remaining()==0 && (decimal)hitArgs[1]-(decimal)hitArgs[4]==7,"overflow reaches HP before next layer "+i);
 ((Task)promote.Invoke(null,[finished,scope])!).GetAwaiter().GetResult();
 Assert(Remaining()==percentages[i+1],"native completion promotes to "+percentages[i+1]);
}
slot.GetType().GetProperty("Value")!.SetValue(slot,null);
foreach(string monster in new[]{"Exoskeleton","SkulkingColony"}) {
 F(enemy,"<Monster>k__BackingField",RuntimeHelpers.GetUninitializedObject(G(monster)));
 Configure(run,1);Assert((bool)hc.GetMethod("IsExempt",all)!.Invoke(null,[enemy])!,monster+" ordinary HD is exempt");
 Configure(run,65);Assert(!(bool)hc.GetMethod("IsExempt",all)!.Invoke(null,[enemy])!,monster+" Whitecar HD is protected");
}
MixedPartyChecks.Run(mod, native, harmony, Assert);
UpdateChecks.Run(mod, native, harmony, Assert);
Console.WriteLine($"{checks} native checks; no game launched.");
