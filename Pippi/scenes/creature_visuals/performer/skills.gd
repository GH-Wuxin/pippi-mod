extends RefCounted

# Duration, first contact, point of attention, articulation, authored keys
# and the subsequent contacts of a multi-hit action. Times in 60 Hz ticks.
const MOVES = {
	"marathon": [86, 30, "hand", "loosen", [
		[7,"inhale","rest"], [15,"study","close","relax"], [23,"exhale","lap","chest"],
		[30,"nod","down","chest"], [39,"listen","close","chest"], [48,"relief","sketch","offer_up"],
		[56,"proud","sketch","invite"], [66,"sway","across","relax"], [78,"still","close"]]],
	"flashlight_mod": [74, 26, "front", "lamp", [
		[6,"listen","lock"], [14,"base","chest"], [18,"peek_up","shutter"],
		[22,"up","edge"], [26,"emphatic","beam"], [30,"emphatic","beam"],
		[36,"show","light"], [44,"scan","spot"], [51,"sway","sign"],
		[61,"draw","guard"]]],
	"defend_pippi": [66, 19, "front", "guard", [
		[8,"base","lock"], [19,"brace","brace"], [35,"base","lock"]]],
	"hand_speed": [72, 22, "keys", "tapping", [
		[4,"study","close"], [9,"beat_up","down","up"], [15,"beat","type","left"],
		[18,"beat_up","type","up"], [22,"keys","type","right"], [25,"beat","type","up"],
		[29,"console","type","left"], [32,"beat","type","pad"], [36,"keys","type","right"],
		[39,"beat","type","up"], [43,"console","type","left"], [47,"beat_up","type","up"],
		[51,"fast","type","right"], [58,"exhale","down","relax"], [65,"still","offer"]]],
	"warmup": [70, 25, "hand", "loosen", [
		[7,"inhale","rest"], [12,"nod","lap","closed"], [18,"heel","sketch","closed"],
		[25,"march","bar","spread"], [31,"pedal","bar","fist"], [38,"heel","bar","up"],
		[45,"shoe","sketch","left"], [53,"beat","across","relax"], [62,"still","close"]]],
	"speed_change": [72, 27, "step", "rate", [
		[8,"listen","draw"], [16,"heel","set"], [21,"shoe","tick"],
		[27,"pedal","press"], [31,"heel","low_dot"], [35,"pedal","tail"],
		[39,"shoe","set"], [43,"pedal","low_dot"], [48,"scan","edge"],
		[55,"base","guard"], [66,"still","close"]]],
	"replay": [73, 28, "tip", "rewind", [
		[7,"study","draw"], [10,"write","tip","take"], [13,"show","float","relax"],
		[18,"show","conduct","offer"], [23,"stretch","rise","tick"], [28,"turn","ring","pinch"],
		[35,"retire","ring","take"], [38,"turn","conduct","hold"], [44,"wait","float","offer"],
		[48,"receive","catch","balance"], [54,"give","raise","relax"], [62,"check","tip"],
		[68,"still","rest"]]],
	"miss": [82, 27, "miss", "miss", [
		[7,"listen","draw"], [12,"peek","mark"], [17,"stride","high"],
		[21,"lost","press"], [27,"trip","broken"], [31,"catch","skid"],
		[39,"catch","low","balance"], [47,"flush","low","take"], [56,"shy","ease","temple"],
		[62,"shy","ease","ear"], [70,"relief","close","relax"], [76,"still","rest"]]],
	"stack": [75, 36, "tip", "stack", [
		[6,"nod","rest_down"], [13,"low","low_hold"], [18,"duck","bottom"],
		[22,"low","set"], [27,"base","press"], [32,"base","guard"],
		[36,"show","roof"], [41,"arch","shutter"], [46,"brace","guard"],
		[51,"absorb","brace"], [59,"base","tuck"], [67,"still","close"]]],
	"box_select": [72, 37, "tip", "box", [
		[7,"study","draw"], [14,"write","bottom"], [20,"write","edge"],
		[26,"show","light"], [31,"show","high"], [37,"press","low_dot"],
		[43,"draw","bottom"], [48,"write","bottom"], [53,"check","level"],
		[61,"peek","return"], [67,"still","rest"]]],
	"pen_defense": [73, 25, "target", "parry", [
		[6,"listen","close"], [12,"back","tuck"], [17,"base","brace"],
		[22,"brace","wall"], [25,"absorb","roof"], [30,"brace","wall"],
		[38,"brace","guard"], [43,"push","edge"], [50,"pause","lock"],
		[57,"base","tuck"], [65,"inhale","rest"]]],
	"flow": [77, 29, "tip", "glide", [
		[8,"inhale","close"], [16,"turn","cradle"], [22,"left","low"],
		[29,"low_left","bottom"], [36,"right","trace"], [44,"high_right","lift"],
		[51,"show","raise"], [59,"sway","tip"], [68,"still","close"]]],
	"bonus_pp": [62, 26, "hand", "bonus", [
		[6,"study","close"], [12,"nod","low","deck"], [19,"write","flat","pick"],
		[26,"proud","sketch","one"], [30,"hope","bar","one"], [35,"coy","pocket","pinch"],
		[44,"shy","across","clasp"], [53,"listen","offer","take"]]],
	"low_ar": [84, 39, "target", "slow", [
		[9,"inhale","lock"], [17,"peek_up","shutter"], [25,"study","edge"],
		[33,"scan","guard"], [39,"aim","light"], [46,"base","wall"],
		[55,"brace","guard"], [64,"check","lock"], [73,"exhale","close"]]],
	"break_section": [91, 36, "chest", "rest", [
		[7,"listen","rest_down"], [16,"tired","lap"], [23,"soft","low_hold"],
		[30,"relax","flat","rest"], [36,"relax","low_back","hang"], [43,"exhale","low_back","relax"],
		[52,"inhale","across","hold"], [63,"soft","cradle","take"], [73,"base","chest"],
		[82,"still","close"]]],
	"delete_beatmap": [67, 26, "tip", "erase", [
		[8,"study","tip"], [14,"write","mark"], [19,"draw","trace"],
		[23,"right","slash"], [26,"low_left","swipe"], [32,"left","wind"],
		[37,"high_right","mark"], [42,"low_left","bottom"], [50,"base","return"],
		[59,"exhale","draw"]]],
	"bookmark": [62, 22, "target", "tag", [
		[8,"study","close"], [15,"show","raise"], [19,"wait","ring"],
		[22,"write","mark"], [26,"write","mark"], [34,"console","sign"],
		[42,"write","tip"], [48,"nod","lock"], [56,"still","rest"]]],
	"doubletap": [61, 21, "keys", "two", [
		[6,"check","low"], [11,"heel","across","two"], [17,"beat","pocket","up"],
		[21,"keys","bar","left"], [25,"beat_up","bar","up"], [29,"fast","bar","right"],
		[34,"beat_up","bar","two"], [40,"sway","across","two"], [48,"draw","tip","take"],
		[54,"listen","rest"]]],
	"ez_power": [76, 34, "hand", "choice", [
		[7,"study","low"], [14,"nod","across","deck"], [21,"coy","sketch","pick"],
		[29,"show","bar","side"], [34,"point","bar","pinch"], [39,"salute","bar","close"],
		[48,"proud","across","heart"], [56,"sway","rest_down","take"], [66,"inhale","close"]]],
	"song_select": [80, 36, "hand", "choose", [
		[7,"study","tip"], [15,"beat","across","up"], [21,"left","pin","tick"],
		[27,"pause","bar","pinch"], [32,"right","down","track"], [36,"peek","offer","press"],
		[43,"sway","across","take"], [49,"heel","across","two"], [58,"nod","offer","fold"],
		[68,"still","close"]]],
	"add_to_collection": [77, 34, "hand", "store", [
		[6,"study","draw"], [14,"write","lap","pick"], [20,"show","across","invite"],
		[28,"sway","sketch","carry"], [34,"hug","bar","clasp"], [41,"shy","across","heart"],
		[49,"nod","lap","closed"], [56,"coy","glide","rest"], [65,"study","offer","take"],
		[71,"ready","rest"]]],
	"salvage_combo": [77, 31, "front", "salvage", [
		[6,"listen","low"], [14,"stun","scoop"], [21,"crouch","low_hold"],
		[26,"sink","set"], [31,"brace","chest"], [36,"absorb","brace"],
		[43,"base","wall"], [49,"proud","lock"], [56,"arch","shutter"],
		[65,"still","close"]]],
	"skip_intro": [60, 21, "hand", "skip", [
		[6,"peek","low"], [11,"beat","across","deck"], [16,"low_left","sketch","pick"],
		[21,"dash","bar","track"], [26,"prance","bar","two"], [32,"point","across","show"],
		[39,"sway","across","hold"], [47,"draw","offer","relax"], [54,"still","rest"]]],
	"camp_overtime": [112, 50, "chest", "camp", [
		[8,"exhale","low"], [17,"low","lap"], [26,"kneel","glide","lap"],
		[37,"perch","flat","lift"], [46,"camp","lap","relax"], [50,"camp","lap","listen"],
		[61,"camp","lap","cheek"], [69,"sit_up","flat","lap"], [80,"deep","cradle"],
		[86,"crouch","set"], [96,"relief","lock"], [104,"still","close"]]],
	"hit_three_hundred": [69, 24, "tip", "perfect", [
		[6,"study","mark"], [13,"dip","bottom"], [18,"spring","mark"],
		[24,"prance","lift"], [29,"tiptoe","peak"], [35,"proud","raise"],
		[41,"curtsy","cradle"], [48,"hope","offer","two"], [57,"sway","offer","take"],
		[63,"ready","rest"]]],
	"cycle_hit": [74, 29, "target", "cycle", [
		[5,"study","draw"], [8,"base","tip","take"], [10,"draw","float","relax"],
		[16,"show","rise","offer"], [22,"up","conduct","point"], [29,"right","conduct","wide"],
		[35,"left","ring","sweep"], [38,"sway","rise","show"], [43,"wait","float","hold"],
		[49,"receive","catch","relax"], [57,"give","raise","take"], [65,"still","tip"]]],
	"save_me": [86, 31, "front", "rescue", [
		[8,"listen","tuck"], [15,"gasp","chin"], [22,"stun","roof"],
		[27,"duck","chest"], [31,"deep","guard"], [40,"kneeling","wall"],
		[48,"kneeling","brace"], [57,"kneel","guard"], [66,"base","tuck"],
		[77,"relief","close"]]],
	"double_time_mod": [69, 24, "step", "pedal", [
		[7,"beat_up","draw"], [11,"knock","level"], [15,"pedal","tail"],
		[19,"shoe","tick"], [24,"pedal","set"], [28,"heel","set"],
		[32,"pedal","tail"], [36,"march","high"], [40,"pedal","press"],
		[44,"heel","level"], [48,"pedal","mark"], [55,"show","tip"],
		[63,"still","rest"]]],
	"relax_mod": [89, 32, "hand", "relax", [
		[8,"listen","draw"], [16,"relax","low_hold"], [24,"turn","across","rest"],
		[32,"show","sketch","spread"], [41,"point","bar","side"], [50,"coy","sketch","invite"],
		[60,"relief","across","hang"], [70,"exhale","offer","take"], [80,"still","close"]]],
	"auto_mod": [80, 30, "tip", "auto", [
		[4,"nod","low"], [7,"show","tip","take"], [10,"draw","float","balance"],
		[15,"show","lead","offer"], [21,"inhale","offer","wave"],
		[27,"rise","low_hold","wave"], [30,"proud","low_hold","wave"],
		[35,"proud","low_hold","wave"], [40,"proud","low_hold","wave"],
		[47,"show","tip","wave"], [53,"wait","lead","hold"],
		[59,"receive","catch","take"], [65,"give","raise","relax"], [73,"draw","tip"]]],
	"furioso_melodia": [85, 31, "hand", "baton", [
		[7,"inhale","close"], [13,"back","across","take"], [19,"arch","pin","wave"],
		[24,"stretch","shoulder","high"], [31,"push","shoulder","side"], [37,"sway","pin","wave"],
		[43,"dash","fan","side"], [48,"left","pin","hold"], [54,"dash","carry_high","track"],
		[61,"show","sketch","offer"], [70,"curtsy","across","clasp"], [78,"still","tip"]]],
	"community_rhythm_game": [85, 34, "hand", "community", [
		[7,"study","offer"], [15,"listen","across","listen"], [22,"heel","low_back","take"],
		[28,"stretch","bar","offer_up"], [34,"point","bar","wide"], [41,"salute","pin","point"],
		[49,"sway","across","invite"], [57,"hope","across","heart"], [66,"curtsy","cradle"],
		[76,"still","rest"]]],
	"cinema_mod": [118, 49, "front", "watch", [
		[9,"listen","rest_down"], [17,"base","lap"], [26,"duck","low_hold"],
		[35,"perch","flat","relax"], [44,"movie","lap","lap"], [49,"movie","lap","lift"],
		[58,"movie","lap","carry"], [66,"movie","lap","cheek"], [75,"movie","lap","lap"],
		[83,"sit_up","lap","closed"], [93,"kneel","cradle"], [104,"soft","lock"],
		[111,"still","rest"]]],
	"no_fail_mod": [81, 32, "front", "save", [
		[7,"study","tuck"], [13,"gasp","guard"], [20,"loss","brace"],
		[26,"kneel","low"], [32,"deep","scoop"], [38,"kneeling","lock"],
		[44,"base","chest"], [50,"show","wall"], [57,"proud","chin"],
		[66,"salute","lock"], [75,"still","rest"]]],
	"score_v2_mod": [85, 34, "stage", "newturn", [
		[7,"study","draw"], [15,"base","set"], [23,"low_left","bottom"],
		[28,"base","press"], [34,"drive","straight"], [41,"peak","lift"],
		[46,"stretch","above"], [53,"cross_up","shutter"], [60,"back","tuck"],
		[69,"sway","tip"], [78,"inhale","rest"]]],
	"disco_prince": [92, 33, "hand", "disco", [
		[7,"sway","draw"], [15,"dance","across","two"], [21,"turn","sketch","fist"],
		[27,"swing","bar","point"], [33,"kick","pin","signal"], [40,"dance","shoulder","high"],
		[46,"point","sketch","down"], [53,"skip","bar","signal"], [59,"curtsy","across","side"],
		[66,"prance","across","wave"], [75,"salute","offer","two"], [84,"still","rest"]]],
	"my_love": [84, 34, "chest", "heart", [
		[7,"listen","rest_down"], [16,"shy","cradle"], [24,"coy","across","close"],
		[29,"hug","bar","chest"], [34,"hug","pocket","heart"], [43,"hope","bar","heart"],
		[51,"tiptoe","sketch","offer_up"], [60,"sway","across","invite"], [68,"curtsy","offer","fold"],
		[77,"still","close"]]],
	"sidetracked_day": [82, 31, "front", "detour", [
		[7,"listen","draw"], [16,"peek","tip"], [24,"turn","across","listen"],
		[31,"retire","sketch","wave"], [38,"dip_left","set"], [44,"brace","wall"],
		[52,"sway","lock"], [60,"hope","offer","one"], [72,"still","tip"]]],
	"tsukinami": [86, 33, "sky", "moonbow", [
		[8,"watch","close"], [14,"hope","low","take"], [22,"turn","across","one"],
		[28,"tiptoe","pocket","signal"], [33,"rise","carry_high","sky"], [42,"stretch","pin","high"],
		[49,"sway","pin","offer_up"], [57,"hug","across","chest"], [66,"curtsy","cradle"],
		[76,"inhale","rest"]]],
	"the_unforgiving": [98, 36, "target", "vow", [
		[9,"inhale","lock"], [17,"nod","chest"], [26,"base","brace"],
		[36,"guard_high","shutter"], [44,"brace","roof"], [53,"absorb","wall"],
		[63,"sink","guard"], [74,"tired","cradle"], [84,"exhale","tuck"],
		[91,"still","close"]]],
	"host_rotate": [81, 31, "target", "host", [
		[6,"nod","lock"], [10,"draw","tip","take"], [13,"show","float","offer"],
		[18,"prance","lead","point"], [22,"point","rise","offer_up"], [31,"salute","rise","wave"],
		[38,"sway","conduct","invite"], [43,"turn","ring","take"], [47,"wait","float","offer"],
		[52,"receive","catch","relax"], [58,"give","raise","relax"], [66,"curtsy","across","fold"],
		[74,"still","close"]]],
	"spectate": [78, 31, "target", "watch", [
		[7,"listen","rest_down"], [14,"sway","across","take"], [23,"peek","sketch","listen"],
		[31,"scan","bar","brow"], [39,"peek","bar","brow"], [48,"stretch","sketch","salute"],
		[58,"sway","across","wave"], [68,"still","tip"]]],
	"collab": [82, 32, "hand", "echo", [
		[8,"watch","tip"], [16,"show","across","offer"], [24,"sway","pin","pinch"],
		[32,"point","pin","two"], [41,"turn","across","take"], [50,"skip","sketch","spread"],
		[58,"salute","bar","wave"], [66,"hope","across","heart"], [75,"still","rest"]]],
	"nightcore_mod": [74, 28, "hand", "phones", [
		[6,"listen","low"], [12,"coy","lap","listen"], [21,"heel","sketch","ear"],
		[28,"march","bar","listen"], [34,"bounce","pin","ear"], [39,"skip","carry_high","wave"],
		[44,"dance","bar","signal"], [49,"prance","sketch","high"], [56,"sway","across","ear"],
		[65,"still","close"]]],
	"pen_lift": [58, 20, "tip", "raise", [
		[6,"study","tip"], [12,"load","low"], [16,"write","low_dot"],
		[20,"up","lift"], [26,"rise","climb"], [33,"watch","flag"],
		[41,"base","edge"], [50,"still","lock"]]],
	"grip_tape": [74, 30, "hand", "tape", [
		[7,"study","draw"], [14,"nod","chest"], [23,"study","chin"],
		[30,"write","wall"], [35,"nod","guard"], [40,"study","chest"],
		[48,"brace","wall"], [54,"base","guard"], [63,"inhale","tuck"]]],
	"count_in": [80, 39, "hand", "count", [
		[7,"listen","low"], [15,"heel","down","three"], [22,"pedal","sketch","two"],
		[31,"heel","pocket","one"], [39,"march","sketch","closed"], [45,"sway","across","take"],
		[51,"base","set"], [57,"brace","guard"], [68,"exhale","lock"]]],
	"tempo_brake": [70, 25, "step", "brake", [
		[6,"march","set"], [12,"beat","tail"], [16,"shoe","tick"],
		[21,"pedal","low_dot"], [25,"stop_short","wall"], [31,"brace","roof"],
		[38,"absorb","brace"], [45,"base","guard"], [53,"shoe","lock"],
		[62,"still","close"]]],
	"hit_window": [69, 29, "tip", "window", [
		[6,"study","close"], [14,"draw","level"], [21,"show","ring","pinch"],
		[29,"scan","conduct","two"], [36,"peek","lead","spread"], [43,"show","ring","pinch"],
		[51,"write","mark","take"], [60,"still","tip"]]],
	"guide_ring": [77, 32, "target", "ring", [
		[6,"inhale","draw"], [14,"salute","lift"], [21,"show","high"],
		[26,"right","sign"], [32,"low","bottom"], [38,"left","tuck"],
		[43,"base","shutter"], [49,"wait","edge"], [56,"brace","wall"],
		[66,"still","lock"]]],
	"new_combo": [70, 26, "hand", "restart", [
		[7,"study","low"], [12,"nod","flat","closed"], [16,"sway","ease","one"],
		[23,"prance","pin","high"], [26,"tiptoe","bar","signal"], [36,"proud","sketch","one"],
		[45,"bow","down","track"], [51,"relief","offer","fist"], [60,"still","rest"]]],
	"sight_read": [74, 32, "stage", "scan", [
		[7,"study","tip"], [15,"left","low"], [22,"scan","sign"],
		[27,"peek","trace"], [32,"aim","sign"], [39,"study","mark"],
		[47,"base","lock"], [55,"brace","wall"], [65,"still","tuck"]]],
	"practice_loop": [81, 32, "tip", "loop", [
		[6,"nod","tip"], [13,"beat_up","press"], [20,"show","lift"],
		[26,"left","guard"], [32,"beat_up","press"], [39,"show","lift"],
		[47,"left","guard"], [54,"beat_up","press"], [62,"beat_up","trace"],
		[72,"exhale","draw"]]],
	"offset_shift": [81, 37, "stage", "offset", [
		[7,"study","low"], [13,"left","across","tick"], [21,"dip_left","bar","pinch"],
		[29,"right","sketch","track"], [37,"left","bar","tick"], [43,"sway","sketch","pinch"],
		[51,"show","sketch","press"], [59,"nod","flat","fist"], [70,"still","tip"]]],
	"score_push": [73, 31, "sky", "rank", [
		[6,"watch","lock"], [15,"sink","low_hold"], [20,"crouch","scoop"],
		[25,"spring","half"], [31,"tiptoe","peak"], [38,"rise","climb"],
		[46,"hope","flag"], [55,"proud","tip"], [66,"exhale","close"]]],
	"map_editor": [93, 41, "tip", "edit", [
		[8,"study","tip"], [16,"write","trace"], [24,"console","sign"],
		[32,"study","mark"], [41,"write","bottom"], [48,"right","low_dot"],
		[56,"write","upper_dot"], [63,"nod","tip"], [71,"show","across","pinch"],
		[80,"proud","offer","fold"], [87,"still","close"]]],
	"new_beginnings": [79, 31, "sky", "dawn", [
		[8,"shy","rest_down"], [14,"hug","cradle"], [20,"inhale","across","close"],
		[27,"hope","pin","show"], [31,"rise","pocket","high"], [39,"stretch","bar","offer_up"],
		[48,"point","across","offer"], [59,"sway","cradle","take"], [70,"still","rest"]]],
	"kyu_kurarin": [91, 31, "step", "dizzy", [
		[8,"listen","close"], [14,"gasp","tuck"], [21,"loss","low_hold"],
		[26,"turn","lap","relax"], [31,"retire","sketch","temple"], [41,"stun","bar","eyes"],
		[50,"shrink","across","cheek"], [60,"tired","flat","rest"], [69,"relief","offer","take"],
		[81,"still","close"]]],
	"quaver": [60, 23, "hand", "quaver", [
		[7,"study","low"], [12,"heel","ease","closed"], [18,"shoe","bar","one"],
		[23,"pedal","pocket","tick"], [28,"heel","bar","one"], [33,"sway","sketch","pinch"],
		[41,"proud","down","one"], [49,"exhale","offer","take"]]],
	"padoru": [86, 34, "hand", "gift", [
		[7,"listen","draw"], [14,"curtsy","cradle"], [21,"dance","sketch","one"],
		[28,"skip","pin","two"], [34,"kick","bar","three"], [41,"dance","carry_high","high"],
		[47,"prance","pocket","wave"], [54,"sway","sketch","invite"], [62,"curtsy","across","clasp"],
		[74,"hope","close"]]],
	"tear_rain": [87, 36, "sky", "rain", [
		[9,"watch","rest"], [16,"peek_up","offer","offer"], [24,"tilt","across","wave"],
		[31,"show","across","high"], [36,"guard_high","roof"], [45,"brace","shutter"],
		[54,"sink","wall"], [63,"relief","lock"], [73,"exhale","cradle"]]],
	"tower_of_heaven": [89, 38, "tip", "tower", [
		[8,"nod","cradle"], [16,"kneel","low_hold"], [24,"low","set"],
		[32,"base","wall"], [38,"up","shutter"], [46,"rise","above"],
		[53,"hope","flag"], [60,"inhale","chin"], [69,"brace","guard"],
		[81,"still","close"]]],
	"ange_du_blanc_pur": [97, 44, "sky", "wings", [
		[8,"inhale","close"], [19,"hug","across","clasp"], [27,"curtsy","lap","chest"],
		[35,"hope","idle","invite"], [44,"rise","fan","offer_up"], [53,"stretch","back","wide"],
		[62,"prance","pocket","offer_up"], [71,"proud","offer","heart"], [81,"curtsy","cradle"],
		[91,"still","rest"]]],
	"no_title": [73, 34, "hand", "unknown", [
		[7,"listen","low"], [14,"coy","across","pinch"], [23,"sway","sketch","pick"],
		[29,"peek","bar","closed"], [34,"tilt","bar","spread"], [39,"proud","across","hold"],
		[48,"nod","lap","fold"], [58,"inhale","rest_down"], [66,"still","rest"]]],
	"mou_ii_kai": [86, 37, "hand", "ask", [
		[7,"listen","low"], [16,"heel","sketch","ear"], [25,"peek","pin","listen"],
		[31,"turn","carry_high","listen"], [37,"scan","bar","ear"], [46,"show","sketch","invite"],
		[56,"point","across","point"], [65,"proud","offer","fist"], [76,"still","close"]]],
	"heat_abnormal": [84, 33, "hand", "fever", [
		[6,"tired","draw"], [14,"shrink","across","temple"], [21,"study","sketch","cheek"],
		[26,"heel","pin","wave"], [33,"sway","bar","cheek"], [39,"dance","carry_high","wave"],
		[45,"gasp","pocket","cheek"], [51,"prance","pin","high"], [58,"rise","pin","signal"],
		[67,"relief","across","hang"], [77,"still","close"]]],
	"everything_will_freeze": [87, 32, "hand", "freeze", [
		[6,"gasp","draw"], [9,"base","tip","take"], [11,"draw","float","balance"],
		[18,"show","lead","spread"], [22,"show","conduct","offer"], [28,"point","conduct","wide"],
		[32,"point","conduct","wide"], [47,"point","conduct","wide"], [52,"exhale","float","offer"],
		[59,"receive","catch","relax"], [66,"give","raise","relax"], [75,"inhale","tip"]]],
	"true_dj_mag": [82, 34, "keys", "scratch", [
		[6,"study","low"], [15,"left","across","deck"], [22,"right","bar","right"],
		[28,"beat","sketch","left"], [34,"scan","pin","deck"], [41,"left","sketch","pick"],
		[46,"right","pocket","sweep"], [52,"heel","pin","ear"], [59,"beat_up","pin","listen"],
		[69,"exhale","offer","take"], [76,"still","rest"]]],
	"genryuu_kaiko": [85, 36, "hand", "retrieve", [
		[8,"listen","draw"], [17,"turn","across","relax"], [24,"dip_left","lap","pick"],
		[31,"kneel","low_hold","down"], [36,"deep","flat","pick"], [44,"kneeling","lap","closed"],
		[53,"low","offer","hold"], [62,"show","across","invite"], [73,"proud","close"]]],
	"rule_cut": [67, 27, "tip", "cut", [
		[6,"study","draw"], [14,"show","mark"], [19,"high_right","peak"],
		[23,"stride","press"], [27,"duck","deep"], [34,"base","skid"],
		[40,"left","coil"], [44,"emphatic","upper_dot"], [55,"wait","tip"],
		[62,"still","rest"]]],
	"capriccio_in_blue": [88, 37, "hand", "caprice", [
		[8,"watch","tip"], [15,"dance","across","one"], [21,"swing","pin","wave"],
		[28,"left","bar","tick"], [37,"stretch","bar","high"], [44,"prance","pin","two"],
		[50,"sway","bar","hold"], [58,"console","pocket","both"], [65,"salute","sketch","two"],
		[74,"curtsy","cradle"], [82,"still","close"]]]
}
