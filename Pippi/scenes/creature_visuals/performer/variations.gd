extends RefCounted

# Light only. Different timing or gestures where the effect has a different
# sequence of actions. Live hit counts are always supplied by the game.
const MOVES = {
	# Gather the pages low, hoist the pen, drive it through the downbeat.
	# The dragon's sustained breath is one continuous gesture.
	"through_the_fire_and_flames": [156, 66, "target", "flame", [
		[8,"inhale","close"], [17,"back","wind"], [26,"sink","scoop"],
		[34,"low","half"], [42,"stretch","lift"], [51,"arch","above"],
		[56,"arch","peak"], [60,"peak","high"], [66,"drive","straight"],
		[71,"follow","push"], [77,"stop","level"], [86,"coil","set"],
		[96,"wide","high"], [104,"peak","lift"], [111,"forward","push"],
		[116,"crash","slash"], [123,"bent","fall"], [132,"sink","low"],
		[142,"exhale","draw"], [150,"still","close"]]],
	"combo_x2": [71, 27, "hand", "echo", [
		[6,"listen","rest"], [13,"study","close","take"], [20,"nod","sketch","pick"],
		[27,"show","bar","wide"], [35,"proud","bar","wide"], [43,"sway","sketch","two"],
		[53,"listen","across","relax"], [63,"still","close"]]],
	"aim_lock": [76, 32, "hand", "seal", [
		[7,"study","close"], [14,"aim","mark"], [23,"base","guard"],
		[32,"brace","wall"], [39,"proud","sketch","one"], [48,"listen","across","fold"],
		[58,"soft","carry","clasp"], [69,"still","close"]]],
	"kiai_time": [92, 39, "stage", "clear", [
		[7,"check","draw"], [16,"inhale","low"], [24,"coil","sketch","closed"],
		[32,"brace","guard"], [39,"proud","fan","wide"], [47,"stretch","lead","wave"],
		[58,"sway","sketch","spread"], [69,"relief","down","hold"], [84,"still","close"]]],
	"genryuu_kaiko": [82, 35, "target", "silence", [
		[7,"study","draw"], [14,"aim","mark"], [24,"coil","set"],
		[30,"base","level"], [35,"scan","straight"], [42,"scan","push"],
		[51,"pause","edge"], [65,"inhale","lock"], [74,"still","close"]]],
	"sidetracked_day": [82, 34, "hand", "detour", [
		[8,"study","draw"], [16,"listen","across","take"], [26,"left","down","pick"],
		[34,"right","offer","track"], [42,"show","carry_high","two"],
		[54,"sway","sketch","relax"], [71,"still","close"]]],
	"skip_intro": [74, 29, "hand", "retrieve", [
		[7,"check","draw"], [15,"study","low","pick"], [23,"aim","mark","take"],
		[29,"proud","bar","one"], [39,"show","offer","hold"],
		[50,"listen","across","fold"], [65,"still","close"]]],
	"pen_defense": [75, 25, "target", "return", [
		[6,"check","draw"], [12,"base","brace"], [20,"absorb","roof"],
		[25,"brace","wall"], [30,"absorb","guard"], [36,"coil","set"],
		[42,"stride","spot"], [46,"push","high"], [53,"stop","tail"],
		[61,"draw","lock"], [68,"still","close"]]],
	"cycle_hit": [74, 29, "target", "cross", [
		[5,"study","draw"], [8,"base","tip","take"], [10,"draw","float","relax"],
		[16,"peek","rise","point"], [22,"up","conduct","two"], [29,"right","conduct","track"],
		[35,"left","ring","point"], [38,"sway","rise","two"], [43,"wait","float","hold"],
		[49,"receive","catch","relax"], [57,"give","raise","take"], [65,"still","tip"]]],
	"relax_mod": [94, 32, "stage", "control", [
		[8,"inhale","low"], [16,"relax","carry","hang"], [24,"coy","down","show"],
		[32,"proud","fan","spread"], [39,"point","pin","one"], [45,"heel","bar","tick"],
		[52,"march","pin","point"], [61,"skip","bar","track"], [69,"sway","sketch","invite"],
		[80,"exhale","across","relax"], [89,"still","close"]]],
	"my_love": [84, 34, "chest", "songheart", [
		[8,"listen","close"], [16,"coy","across","clasp"], [24,"shy","sketch","chest"],
		[34,"tiptoe","shoulder","heart"], [41,"sway","pocket","invite"], [48,"hug","sketch","chest"],
		[56,"skip","pin","wave"], [64,"proud","sketch","heart"], [73,"inhale","lock"]]],
	"ready": [82, 31, "stage", "call", [
		[7,"listen","low"], [14,"heel","across","closed"], [21,"march","sketch","one"],
		[26,"pedal","pin","fist"], [31,"proud","bar","salute"], [37,"hope","bar","salute"],
		[46,"nod","pin","one"], [53,"left","down","pick"], [61,"sway","carry","invite"],
		[70,"proud","offer","fold"], [76,"ready","rest"]]],
	"burst": [78, 28, "hand", "build", [
		[7,"study","draw"], [14,"base","ease","fist"], [21,"coil","sketch","closed"],
		[28,"beat","pocket","one"], [35,"show","carry_high","two"], [42,"prance","pin","spread"],
		[48,"stretch","fan","high"], [56,"sway","pocket","signal"], [66,"relief","down","hold"],
		[73,"still","offer"]]],
	"slash_alt": [84, 33, "keys", "draw", [
		[7,"study","low"], [14,"beat_up","down","up"], [20,"beat","sketch","left"],
		[26,"show","idle","pick"], [33,"fast","pin","right"], [39,"coy","pocket","take"],
		[46,"keys","sketch","left"], [52,"console","bar","right"], [59,"left","down","pick"],
		[66,"hug","offer","fold"], [76,"still","rest"]]],
	"ai_no_sukima": [84, 36, "stage", "switch", [
		[8,"coy","close"], [17,"hug","cradle"], [23,"hug","across","heart"],
		[30,"turn","ease","chest"], [36,"right","conduct","point"], [42,"stretch","lead","wave"],
		[49,"left","across","take"], [57,"prance","ring","track"], [67,"sway","offer","invite"],
		[75,"inhale","close"]]],
	"autopilot_mod": [80, 32, "target", "echo", [
		[8,"study","close"], [15,"left","wind"], [22,"aim","mark"],
		[27,"base","level"], [32,"stride","spot"], [39,"coil","tail"],
		[46,"stride","spot"], [54,"wait","high"], [61,"pause","edge"],
		[72,"inhale","lock"]]],
	"composure": [101, 49, "chest", "collect", [
		[9,"inhale","close"], [19,"nod","chest"], [28,"shrink","lap","closed"],
		[39,"kneel","flat","drop"], [49,"kneeling","lap","hold"], [59,"kneeling","flat","take"],
		[67,"kneel","glide","clasp"], [76,"soft","carry","heart"], [86,"hope","down","invite"],
		[95,"still","close"]]],
	"easy_mod": [73, 31, "hand", "single", [
		[7,"listen","draw"], [15,"tilt","across","cheek"], [22,"coy","sketch","ear"],
		[31,"prance","carry_high","one"], [38,"sway","bar","one"], [45,"salute","sketch","wave"],
		[55,"relief","down","hang"], [64,"still","close"]]],
	"number_one": [86, 35, "stage", "encore", [
		[7,"proud","close"], [15,"curtsy","across","fist"], [23,"march","bar","one"],
		[30,"prance","pin","signal"], [35,"skip","carry_high","high"], [42,"sway","pin","one"],
		[49,"left","down","point"], [57,"right","lead","track"], [65,"show","sketch","wide"],
		[76,"proud","down","heart"], [82,"still","close"]]],
	"see_you_next_time": [99, 40, "chest", "farewell", [
		[9,"listen","draw"], [17,"show","down","wave"], [25,"dance","pin","wave"],
		[32,"coy","sketch","heart"], [40,"shrink","carry","chest"], [47,"kneel","lap","chest"],
		[57,"kneeling","lap","clasp"], [66,"low","across","close"], [74,"inhale","down","heart"],
		[83,"hope","sketch","one"], [92,"proud","offer","fold"]]],
	"grip_tape": [78, 30, "hand", "tapeheart", [
		[7,"study","draw"], [14,"nod","chest"], [23,"study","lock"],
		[30,"study","chin"], [35,"nod","guard"], [42,"hug","carry","clasp"],
		[51,"shy","down","heart"], [59,"brace","guard"], [68,"inhale","tuck"]]],
	"hit_window": [72, 29, "hand", "hold", [
		[6,"study","close"], [13,"draw","level"], [21,"point","ring","pinch"],
		[29,"show","half","wave"], [37,"peek","lead","two"], [46,"left","offer","pick"],
		[53,"hug","carry","clasp"], [62,"proud","offer","fold"]]],
	"offset_shift": [86, 37, "stage", "pay", [
		[7,"listen","draw"], [14,"heel","low","deck"], [20,"pedal","down","press"],
		[29,"dip_left","sketch","pinch"], [37,"stretch","pocket","track"], [44,"left","pin","tick"],
		[52,"sway","sketch","pinch"], [60,"right","pocket","press"], [70,"nod","down","closed"],
		[79,"still","close"]]],
	"map_editor": [97, 41, "tip", "reclaim", [
		[8,"study","tip"], [16,"brace","wall"], [24,"brace","guard"],
		[33,"nod","flat","hang"], [41,"kneel","low_hold","pick"], [48,"soft","lap","lift"],
		[56,"sway","raise","take"], [64,"draw","level"], [71,"write","trace"],
		[79,"proud","offer","fold"], [90,"still","close"]]],
	"padoru": [81, 34, "hand", "parcel", [
		[8,"listen","draw"], [15,"curtsy","cradle"], [23,"dance","down","closed"],
		[29,"skip","pin","hold"], [34,"prance","pocket","invite"], [41,"show","pin","offer"],
		[49,"dance","bar","wave"], [57,"sway","sketch","hold"], [66,"curtsy","across","clasp"],
		[75,"proud","close"]]],
	"tear_rain": [89, 36, "hand", "wipe", [
		[9,"watch","rest"], [16,"peek_up","offer","offer"], [24,"guard_high","roof"],
		[30,"brace","shutter"], [36,"sink","wall"], [46,"nod","flat","pick"],
		[55,"left","carry","fold"], [62,"right","down","drop"], [72,"exhale","offer","relax"],
		[81,"still","close"]]],
	"down": [65, 23, "target", "sink", [
		[6,"heel","lock"], [11,"up","raise"], [16,"peak","lift"],
		[23,"land","slash"], [31,"deep","skid"], [37,"low","scoop"],
		[44,"base","low"], [53,"relief","close"]],
		[["duck","deep"]]],
	"lionheart": [76, 27, "target", "rally", [
		[6,"listen","tuck"], [13,"load","wind"], [20,"stride","level"],
		[27,"forward","spot"], [32,"drive","sign"], [40,"base","wall"],
		[46,"absorb","roof"], [53,"brace","chest"], [62,"relief","lock"],
		[70,"proud","close"]]],
	"no_title": [71, 34, "hand", "reveal", [
		[7,"listen","low"], [15,"scan","carry","pick"], [23,"coy","down","fold"],
		[29,"tilt","sketch","closed"], [34,"show","pin","show"], [40,"point","bar","one"],
		[50,"sway","down","invite"], [59,"nod","lap","fold"], [65,"still","close"]]],
	"true_dj_mag": [79, 34, "keys", "vinyl", [
		[7,"study","low"], [16,"heel","down","ear"], [23,"peek_up","bar","listen"],
		[29,"left","sketch","hold"], [34,"console","pocket","pick"], [42,"right","pin","sweep"],
		[49,"sway","carry_high","ear"], [58,"proud","pin","listen"], [68,"exhale","down","take"],
		[74,"still","close"]]],
	"capriccio_in_blue": [85, 37, "stage", "syncopate", [
		[8,"watch","tip"], [15,"dance","down","one"], [23,"swing","pin","wave"],
		[30,"right","sketch","hold"], [37,"march","shutter"], [45,"load","set"],
		[53,"stride","sign"], [59,"show","trace"], [68,"proud","offer","two"],
		[77,"curtsy","close"]]],
	"yuuaku_no_inori": [96, 43, "chest", "recall", [
		[9,"listen","close"], [16,"shy","cradle"], [25,"hug","across","heart"],
		[34,"kneel","glide","clasp"], [43,"kneeling","lap","pick"], [54,"kneeling","flat","lift"],
		[63,"soft","carry","take"], [72,"hope","ease","heart"], [82,"show","offer","invite"],
		[90,"still","close"]]]
}
