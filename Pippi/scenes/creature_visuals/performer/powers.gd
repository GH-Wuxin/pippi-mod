extends RefCounted

# Duration, first contact, point of attention, articulation, authored keys
# and the subsequent contacts of a multi-hit action. Times in 60 Hz ticks.
const MOVES = {
	"long_stream_practice": [83, 26, "tip", "tapping", [
		[6,"listen","draw"], [13,"study","set","relax"], [20,"write","press","point"],
		[26,"beat","low_dot","left"], [31,"beat_up","set","up"], [36,"beat","press","right"],
		[42,"write","tick","up"], [47,"scan","mark","left"], [53,"show","lead","point"],
		[61,"listen","guard","relax"], [72,"still","close"]]],
	"mutual": [86, 37, "target", "link", [
		[9,"listen","offer"], [16,"hug","across","heart"], [25,"show","sketch","invite"],
		[31,"point","bar","point"], [37,"stretch","bar","offer_up"], [47,"sway","sketch","invite"],
		[57,"proud","across","chest"], [68,"curtsy","offer","fold"], [78,"still","close"]]],
	"tag_co_op": [84, 33, "stage", "tag", [
		[7,"study","draw"], [16,"left","across","point"], [24,"right","bar","track"],
		[33,"prance","pin","signal"], [41,"turn","sketch","wave"], [50,"point","bar","invite"],
		[57,"skip","bar","point"], [64,"salute","sketch","wave"], [74,"sway","cradle"]]],
	"ready": [75, 31, "stage", "ready", [
		[7,"listen","low"], [14,"heel","across","closed"], [21,"march","sketch","one"],
		[26,"pedal","pin","fist"], [31,"proud","bar","salute"], [37,"hope","bar","salute"],
		[45,"nod","pin","one"], [52,"sway","across","wave"], [62,"exhale","offer","take"],
		[70,"ready","rest"]]],
	"burning_heart": [90, 38, "chest", "fire", [
		[8,"listen","close"], [16,"hug","cradle"], [25,"shrink","across","heart"],
		[33,"base","sketch","clasp"], [38,"hope","pin","chest"], [46,"rise","carry_high","high"],
		[55,"stretch","pin","offer_up"], [64,"proud","across","chest"], [74,"bow","cradle"],
		[84,"still","rest"]]],
	"burst": [71, 28, "hand", "burst", [
		[6,"inhale","tuck"], [13,"low","low"], [18,"base","sketch","fist"],
		[22,"coil","bar","closed"], [28,"skip","carry_high","wide"], [33,"stride","bar","wide"],
		[39,"sway","pin","fist"], [46,"point","pin","spread"], [54,"proud","across","one"],
		[63,"still","close"]]],
	"bp_fifty": [78, 32, "hand", "value", [
		[8,"study","rest_down"], [17,"write","across","deck"], [22,"left","carry","pick"],
		[29,"sway","sketch","pinch"], [32,"salute","pocket","spread"], [42,"proud","bar","spread"],
		[50,"heel","pin","fist"], [59,"coy","ease","heart"], [68,"still","close"]]],
	"slash_alt": [82, 33, "keys", "alternate", [
		[7,"study","low"], [14,"beat_up","across","up"], [20,"left","sketch","left"],
		[25,"beat_up","pocket","up"], [33,"stride","fan","right"], [39,"heel","pin","up"],
		[46,"left","sketch","left"], [52,"stride","fan","right"], [59,"sway","pin","two"],
		[69,"exhale","across","relax"], [76,"still","rest"]]],
	"rest_slider": [92, 40, "tip", "cushion", [
		[8,"inhale","close"], [16,"sway","tip"], [22,"high_right","lift"],
		[30,"study","trace"], [40,"dip_left","scoop"], [48,"low","low_dot"],
		[56,"brace","wall"], [65,"relax","chest"], [73,"relief","cradle"],
		[83,"still","close"]]],
	"key_sequence": [76, 34, "keys", "zxz", [
		[6,"study","draw"], [14,"beat_up","across","up"], [21,"beat","sketch","left"],
		[26,"heel","sketch","up"], [34,"right","pocket","right"], [40,"heel","pocket","up"],
		[47,"console","sketch","left"], [53,"beat_up","type","one"], [61,"sway","across","closed"],
		[69,"still","rest"]]],
	"backhand_flick": [72, 24, "tip", "backhand", [
		[5,"load","low"], [8,"base","tip","relax"], [10,"write","float","balance"],
		[15,"fling","lead","sweep"], [17,"fling","conduct","spread"], [24,"emphatic","rise","show"],
		[29,"turn","ring","hold"], [35,"back","conduct","take"], [40,"wait","float","relax"],
		[45,"receive","catch","relax"], [52,"give","raise","take"], [59,"base","tuck"],
		[67,"still","rest"]]],
	"supporter": [82, 36, "hand", "support", [
		[8,"listen","low"], [16,"shy","across","close"], [24,"proud","sketch","heart"],
		[29,"heel","pocket","closed"], [36,"prance","pin","wave"], [43,"tiptoe","carry_high","high"],
		[50,"dance","pin","wave"], [58,"sway","across","show"], [68,"curtsy","offer","fold"],
		[76,"still","rest"]]],
	"combo_break": [81, 29, "hand", "clasp", [
		[8,"study","close"], [16,"base","chest"], [24,"stun","guard"],
		[29,"pull","brace"], [33,"dodge","across","fist"], [39,"back","sketch","two"],
		[44,"sway","sketch","pinch"], [51,"proud","across","closed"], [59,"base","lock"],
		[68,"brace","wall"], [75,"still","close"]]],
	"ai_no_sukima": [88, 36, "chest", "pulse", [
		[8,"coy","draw"], [16,"shy","cradle"], [22,"hug","across","heart"],
		[29,"sway","pin","heart"], [36,"hope","pocket","invite"], [44,"turn","across","heart"],
		[53,"point","sketch","offer_up"], [63,"shy","across","cheek"], [75,"inhale","close"]]],
	"autopilot_mod": [80, 32, "target", "focus", [
		[9,"study","tip"], [17,"scan","level"], [24,"aim","mark"],
		[32,"emphatic","light"], [39,"show","beam"], [46,"scan","spot"],
		[55,"pause","edge"], [65,"proud","lock"], [73,"still","close"]]],
	"composure": [106, 49, "chest", "calm", [
		[11,"inhale","close"], [23,"nod","chest"], [33,"low","lap"],
		[42,"deep","low_hold"], [49,"kneeling","cradle"], [60,"kneeling","cradle"],
		[70,"kneel","lap"], [81,"soft","tuck"], [92,"inhale","close"],
		[99,"still","rest"]]],
	"easy_mod": [75, 31, "hand", "easy", [
		[7,"listen","low"], [16,"relax","across","hang"], [23,"coy","sketch","cheek"],
		[31,"dance","bar","two"], [39,"curtsy","pocket","two"], [47,"heel","sketch","wave"],
		[57,"sway","across","relax"], [66,"still","close"]]],
	"half_time_mod": [105, 50, "tip", "glass", [
		[8,"study","draw"], [22,"tilt","mark"], [35,"proud","raise"],
		[43,"rise","above"], [50,"watch","flag"], [62,"study","tip"],
		[75,"tired","lap"], [86,"relax","return"], [98,"still","rest"]]],
	"hidden_mod": [87, 37, "front", "vanish", [
		[7,"listen","draw"], [15,"turn","across","hush"], [21,"coy","pocket","hush"],
		[30,"retire","bar","eyes"], [37,"stun","sketch","eyes"], [46,"dip_left","pin","hush"],
		[56,"shy","across","cheek"], [66,"relief","low_hold"], [78,"still","close"]]],
	"mod_form": [94, 41, "hand", "mods", [
		[7,"study","close"], [12,"sway","tip","take"], [17,"show","float","offer"],
		[22,"up","conduct","show"], [28,"rise","rise","wave"], [34,"dance","ring","high"],
		[41,"tiptoe","rise","signal"], [49,"prance","ring","show"], [58,"point","conduct","offer"],
		[63,"wait","float","hold"], [69,"receive","catch","relax"], [77,"give","raise","take"],
		[85,"proud","lock"]]],
	"number_one": [82, 35, "sky", "winner", [
		[7,"proud","close"], [15,"curtsy","across","fist"], [23,"march","bar","one"],
		[30,"skip","pin","signal"], [35,"tiptoe","carry_high","signal"], [46,"prance","pin","signal"],
		[52,"point","sketch","one"], [62,"proud","offer","heart"], [73,"inhale","close"]]],
	"perfect_mod": [87, 39, "tip", "clean", [
		[8,"inhale","tip"], [16,"show","lift"], [23,"right","high"],
		[30,"press","low_dot"], [35,"left","bottom"], [39,"base","guard"],
		[46,"up","raise"], [53,"proud","flag"], [61,"curtsy","chest"],
		[71,"hope","close"], [80,"still","rest"]]],
	"pp_rework": [84, 36, "hand", "shuffle", [
		[7,"study","low"], [14,"left","across","deck"], [21,"right","flat","pick"],
		[27,"left","sketch","sweep"], [32,"sway","pin","hold"], [36,"swing","back","balance"],
		[43,"left","pocket","tick"], [49,"sway","sketch","pinch"], [56,"point","pin","two"],
		[64,"nod","lap","closed"], [75,"still","tip"]]],
	"see_you_next_time": [97, 40, "hand", "goodbye", [
		[9,"listen","draw"], [17,"sway","across","invite"], [25,"prance","pin","wave"],
		[32,"tiptoe","sketch","high"], [40,"dance","pin","wave"], [48,"point","bar","high"],
		[55,"salute","pin","wave"], [64,"coy","across","close"], [73,"bow","cradle"],
		[84,"proud","lock"], [91,"still","rest"]]],
	"spun_out_mod": [98, 41, "tip", "spinner", [
		[5,"check","draw"], [9,"draw","tip","balance"], [12,"show","float","relax"],
		[18,"stretch","lead","hold"], [22,"up","rise","show"], [30,"prance","conduct","wave"],
		[41,"rise","ring","high"], [49,"point","rise","show"], [56,"stretch","conduct","offer"],
		[61,"show","lead","hold"], [66,"wait","float","take"], [72,"receive","catch","relax"],
		[80,"give","raise","relax"], [89,"draw","tip"]]],
	"sudden_death_mod": [81, 31, "front", "risk", [
		[7,"inhale","lock"], [15,"gasp","chin"], [22,"dodge","brace"],
		[27,"sink","guard"], [31,"stun","wall"], [38,"brace","roof"],
		[47,"base","guard"], [56,"proud","chest"], [67,"inhale","close"],
		[75,"still","rest"]]],
	"freedom_dive": [92, 34, "sky", "leap", [
		[8,"watch","close"], [17,"dip","coil"], [23,"spring","set"],
		[28,"jump","lift"], [34,"summit","climb"], [41,"dive","high"],
		[48,"land","slash"], [56,"slice","low"], [64,"up","raise"],
		[73,"tiptoe","flag"], [84,"still","tip"]]],
	"blue_zenith": [96, 42, "sky", "zenith", [
		[9,"watch","draw"], [19,"low_left","low"], [27,"base","edge"],
		[34,"emphatic","lift"], [42,"tiptoe","climb"], [51,"rise","above"],
		[58,"up","raise"], [67,"sway","tip"], [78,"bow","cradle"],
		[89,"still","close"]]],
	"galaxy_collapse": [106, 47, "sky", "orbit", [
		[7,"watch","lock"], [11,"show","tip","take"], [14,"show","float","offer"],
		[20,"stretch","conduct","show"], [26,"up","rise","wave"], [34,"left","ring","offer"],
		[42,"right","rise","reach"], [47,"tiptoe","flare","high"], [56,"arch","ring","wave"],
		[65,"base","conduct","hold"], [71,"wait","float","relax"], [78,"receive","catch","balance"],
		[84,"give","raise","relax"], [91,"sink","tuck"], [99,"still","close"]]],
	"harumachi_clover": [94, 42, "hand", "clover", [
		[9,"nod","low"], [18,"kneel","flat","down"], [26,"kneeling","lap","pick"],
		[33,"show","across","pinch"], [42,"coy","carry","pinch"], [51,"prance","pin","show"],
		[60,"coy","bar","heart"], [70,"curtsy","across","clasp"], [81,"proud","close"],
		[89,"still","rest"]]],
	"vibro": [64, 26, "keys", "vibro", [
		[9,"beat","type","pad"], [26,"fast","type","left"], [45,"beat_up","pin","up"]]],
	"hit_sound": [70, 26, "hand", "sound", [
		[6,"listen","low"], [14,"peek","across","ear"], [21,"heel","sketch","listen"],
		[26,"pedal","bar","fist"], [31,"heel","bar","up"], [36,"pedal","bar","closed"],
		[43,"sway","pin","listen"], [51,"point","sketch","tick"], [61,"still","tip"]]],
	"muscle_memory": [82, 32, "keys", "memory", [
		[8,"listen","draw"], [17,"beat_up","across","up"], [23,"keys","sketch","left"],
		[27,"beat_up","down","up"], [32,"keys","low_back","right"], [41,"nod","carry","pad"],
		[47,"beat","sketch","left"], [54,"keys","pocket","right"], [60,"listen","across","fist"],
		[71,"exhale","close"]]],
	"sound_chimera": [95, 39, "hand", "figure", [
		[7,"coy","draw"], [10,"draw","tip","relax"], [12,"show","float","balance"],
		[19,"up","rise","show"], [23,"point","rise","wave"], [30,"left","lead","sweep"],
		[39,"high_right","conduct","point"], [48,"low_left","ring","hold"], [55,"show","lead","offer"],
		[61,"wait","float","hang"], [66,"receive","catch","balance"], [73,"give","raise","take"],
		[82,"draw","tip"], [89,"still","close"]]],
	"yuuaku_no_inori": [96, 43, "chest", "prayer", [
		[9,"listen","close"], [16,"shy","cradle"], [26,"hug","across","heart"],
		[34,"kneel","glide","clasp"], [43,"kneeling","flat","chest"], [55,"kneeling","lap","clasp"],
		[66,"soft","across","heart"], [76,"hope","across","invite"], [84,"proud","close"],
		[91,"still","rest"]]]
}
