extends RefCounted

# Duration, first contact, point of attention, articulation, authored keys
# and the subsequent contacts of a multi-hit action. Times in 60 Hz ticks.
const MOVES = {
	"strike_pippi": [58,18,"target","strike",[
		[5,"check","pull_in","guard_fist"],[11,"aim_low","cock","guard_fist"],
		[14,"coil","skim","tucked"],[18,"lean_hit","full_reach","tucked"],
		[21,"rebound","direct","tucked"],[29,"push","hang","guard_fist"],
		[39,"still","pull_in","balance"],[48,"ready","return"]]],
	"combo": [57, 18, "target", "pair", [
		[5,"check","draw"], [10,"load","set"], [15,"stride","half"],
		[18,"push","high"], [23,"wide","tick"], [31,"pause","return"],
		[43,"draw","draw"]],
		[["stride","low_dot"], ["push","trace"]]],
	"jump": [67,26,"target","bound",[
		[4,"check","pull_in","guard_fist"],[8,"dip","pull_in","guard_fist"],
		[12,"rise","upstroke","balance"],[17,"suspend","high_arc","outstretched"],
		[20,"suspend","crest","outstretched"],[23,"rise","mid_arc","tucked"],
		[26,"lean_hit","smash","tucked"],[30,"hammer","low_end","tucked"],
		[36,"swing_finish","low_lift","guard_fist"],[45,"pause","hang","guard_fist"],
		[53,"still","pull_in","balance"],[61,"still","return"]]],
	"repeat_slider": [62, 23, "target", "slider", [
		[5,"check","draw"], [9,"base","tip","relax"], [13,"draw","float","balance"],
		[18,"right","conduct","offer"], [23,"high_right","rise","show"], [29,"right","conduct","hold"],
		[38,"receive","catch","relax"], [43,"give","raise","relax"], [51,"draw","tip"]],
		[["low_left","level","sweep"]]],
	"high_ar": [49,14,"target","snap",[
		[5,"check","pull_in","guard_fist"],[9,"aim_low","cock","guard_fist"],
		[11,"aim_low","skim","tucked"],[14,"lean_hit","skip_tip","tucked"],
		[16,"lean_hit","direct","tucked"],[20,"rebound","hang","tucked"],
		[28,"check","pull_in","guard_fist"],[40,"still","return"]]],
	"stream": [52,17,"target","burst",[
		[5,"check","pull_in","guard_fist"],[10,"aim_low","cock","guard_fist"],
		[14,"aim_low","skim","tucked"],[17,"lean_hit","direct","tucked"],
		[22,"rebound","hang","tucked"],[32,"aim_low","pull_in","balance"],[44,"still","return"]],
		[["push","skip_tip","tucked"],["lean_hit","full_reach","tucked"],["rebound","direct","tucked"]]],
	"opener": [69, 21, "target", "open", [
		[6,"study","draw"], [11,"nod","flat","deck"], [15,"heel","across","take"],
		[18,"march","close","one"], [21,"skip","across","signal"], [26,"point","across","show"],
		[33,"stretch","mark","reach"], [44,"wait","level","take"], [52,"draw","tip"],
		[60,"still","close"]],
		[["point","lead","tick"]]],
	"full_screen_jump": [77, 28, "target", "traverse", [
		[6,"left","draw"], [11,"low_left","wind"], [15,"spring","set"],
		[18,"jump","lift"], [22,"summit","lift"], [28,"dive","staccato"],
		[32,"land","slash"], [38,"follow","fall"], [44,"stop","tail"],
		[51,"wide","lock"], [62,"draw","draw"]],
		[["summit","swerve"], ["land","slash"]]],
	"ending_spike": [84, 29, "target", "finish", [
		[6,"listen","tuck"], [15,"back","coil"], [19,"sink","wind"],
		[22,"load","set"], [25,"scan","half"], [29,"extend","reach"],
		[33,"extend","straight"], [39,"skim","low_line"], [46,"bent","fall"],
		[56,"low","low"], [65,"tired","draw"], [74,"exhale","close"]]],
	"farm_pp": [62, 19, "target", "tally", [
		[6,"draw","tip"], [10,"study","low","deck"], [15,"beat","across","pinch"],
		[19,"console","sketch","press"], [22,"console","sketch","tick"], [28,"beat","pocket","pinch"],
		[36,"proud","offer","one"], [44,"sway","offer","fold"], [52,"still","tip"]]],
	"finger_switch": [60, 20, "target", "swap", [
		[6,"check","low"], [10,"beat_up","down","up"], [15,"beat","sketch","pad"],
		[20,"study","pocket","left"], [25,"beat_up","type","up"], [31,"beat","type","pad"],
		[38,"heel","across","relax"], [46,"study","low","take"], [53,"still","close"]],
		[["fast","type","right"], ["beat","type","left"], ["keys","type","right"]]],
	"pen_pry": [68, 24, "target", "pry", [
		[7,"base","lock"], [12,"sink","low"], [18,"bent","scoop"],
		[21,"stride","low_dot"], [24,"peak","lift"], [28,"up","peak"],
		[34,"arch","raise"], [42,"pause","edge"], [50,"base","guard"],
		[59,"draw","close"]]],
	"combo_x2": [67, 21, "target", "echo", [
		[5,"listen","tip"], [10,"pull","wind"], [15,"coil","set"],
		[19,"stride","high"], [21,"drive","trace"], [26,"stride","half"],
		[32,"stop","tail"], [39,"pause","draw","two"], [47,"sway","offer","two"],
		[57,"still","rest"]],
		[["push","low_dot"], ["drive","straight"]]],
	"side_to_side": [70, 23, "target", "sides", [
		[7,"back","low"], [13,"low_left","coil"], [18,"left","set"],
		[23,"left","slash"], [30,"right","trace"], [37,"high_right","high"],
		[44,"pause","tick"], [52,"sway","close"], [63,"still","lock"]],
		[["high_right","high"], ["low_left","fall"]]],
	"aim_lock": [64, 26, "target", "sight", [
		[7,"inhale","close"], [12,"scan","mark"], [17,"aim","guard"],
		[21,"aim","wall"], [26,"aim","beam"], [32,"aim","beam"],
		[39,"stop_short","wall"], [49,"pause","edge"], [56,"beat_up","lock"]]],
	"overaim": [74, 20, "target", "throw", [
		[5,"check","close"], [10,"coil","wind","relax"], [15,"load","level","balance"],
		[20,"throw","throw","hang"], [24,"fling","follow","balance"], [31,"stride","lead","drop"],
		[36,"wait","float","hang"], [43,"receive","catch","relax"], [48,"give","raise","relax"],
		[54,"check","flag","take"], [61,"draw","tip"]]],
	"map_bounty": [73, 25, "target", "check", [
		[6,"study","tip"], [11,"write","trace"], [15,"base","press"],
		[18,"check","wind"], [21,"draw","level"], [25,"follow","low_line"],
		[29,"follow","low_dot"], [34,"stop","return"], [41,"draw","low","pinch"],
		[49,"proud","across","fist"], [57,"listen","offer","fold"], [64,"still","rest"]]],
	"fingerlock": [68, 25, "target", "lock", [
		[5,"beat_up","draw"], [10,"keys","ease","left"], [16,"fast","bar","right"],
		[20,"keys","bar","up"], [25,"sprint","pocket","fist"], [31,"stride","pocket","fist"],
		[37,"beat_up","pocket","two"], [46,"draw","down","spread"], [52,"check","offer","relax"],
		[60,"still","close"]]],
	"wait_for_approach": [75, 32, "target", "wait", [
		[7,"inhale","lock"], [13,"watch","edge"], [19,"still","tip"],
		[24,"study","mark"], [28,"scan","trace"], [32,"emphatic","swerve"],
		[38,"emphatic","swerve"], [42,"stride","tick"], [49,"wide","return"],
		[57,"draw","tip"], [67,"still","close"]]],
	"hard_rock_mod": [70,25,"target","heavy",[
		[5,"check","pull_in","guard_fist"],[10,"coil","upstroke","guard_fist"],
		[15,"suspend","high_arc","outstretched"],[19,"suspend","crest","outstretched"],
		[21,"inhale","high_arc","balance"],[23,"lean_hit","mid_arc","tucked"],
		[25,"hammer","smash","tucked"],[29,"hammer","low_end","tucked"],
		[35,"swing_finish","low_lift","guard_fist"],[46,"pause","hang","guard_fist"],
		[56,"still","pull_in","balance"],[63,"still","return"]]],
	"touch_device_mod": [60, 18, "target", "tablet", [
		[4,"study","close"], [8,"beat_up","down","up"], [14,"keys","type","tick"],
		[18,"keys","type","left"], [22,"beat","type","up"], [28,"study","pocket","pad"],
		[37,"nod","across","relax"], [45,"draw","offer","take"], [53,"still","close"]],
		[["keys","type","right"], ["fast","type","left"], ["beat","type","right"]]],
	"daidai_genome": [71, 22, "target", "germ", [
		[6,"listen","draw"], [12,"sink","scoop"], [17,"stride","level"],
		[22,"up","climb"], [27,"hope","flag"], [31,"stretch","tip"],
		[37,"point","across","show"], [44,"sway","offer","pinch"], [52,"proud","offer","heart"],
		[60,"still","rest"]]],
	"ooparts": [85, 30, "target", "relic", [
		[7,"study","tuck"], [12,"base","tip","take"], [17,"draw","float","offer"],
		[23,"up","rise","show"], [30,"rise","flare","high"], [38,"arch","rise","wave"],
		[46,"point","conduct","hold"], [52,"wait","float","offer"], [58,"receive","catch","relax"],
		[64,"give","raise","take"], [70,"draw","tip"], [77,"exhale","close"]],
		[["stretch","rise","wave"], ["up","flare","show"]]],
	"the_big_black": [77,24,"target","drum",[
		[6,"check","close"],[12,"aim_low","pull_in","guard_fist"],
		[17,"aim_low","skim","upbeat"],[21,"dj","hang","upbeat"],
		[24,"dj_alt","rhythm_a","downbeat"],[31,"swing_finish","low_lift","downbeat"],
		[40,"pause","hang","upbeat"],[53,"aim_low","pull_in","guard_fist"],
		[63,"inhale","return"],[72,"still","lock"]],
		[["dj","rhythm_b","upbeat"],["dj_alt","rhythm_c","downbeat"],["dj","rhythm_a","upbeat"]]],
	"yomi_yori": [83, 30, "target", "yomi", [
		[8,"inhale","lock"], [15,"pull","coil"], [20,"reverse","wind"],
		[23,"arch","lift"], [26,"emphatic","star"], [30,"dash","hoist"],
		[36,"slice","plunge"], [41,"stop_short","set"], [47,"arch","guard"],
		[57,"back","brace"], [66,"listen","close"], [76,"ready","rest"]],
		[["skim","deep"], ["peak","peak"], ["forward","slash"]]],
	"stream_attack": [65, 22, "target", "line", [
		[6,"check","draw"], [10,"base","wind"], [15,"low_left","press"],
		[18,"left","set"], [22,"right","upper_dot"], [28,"high_right","trace"],
		[34,"pause","level"], [41,"stop","set"], [48,"wide","return"],
		[56,"draw","tip"]],
		[["high_right","high"], ["left","low_dot"], ["right","trace"], ["low_left","tail"]]],
	"multiplayer": [72, 24, "target", "cue", [
		[7,"listen","low"], [12,"heel","across","wave"], [18,"point","offer","point"],
		[24,"stride","pin","point"], [30,"skip","carry_high","spread"], [38,"show","bar","hold"],
		[46,"salute","offer","two"], [54,"sway","tip","take"], [62,"still","close"]]],
	"snap_stop": [54, 17, "target", "brake", [
		[5,"back","draw"], [10,"load","level"], [13,"stride","half"],
		[17,"drive","sign"], [21,"stop_short","guard"], [24,"brace","wall"],
		[31,"base","lock"], [42,"exhale","draw"]]],
	"accelerando": [65, 22, "target", "accel", [
		[7,"study","return"], [12,"heel","set"], [16,"march","tail"],
		[19,"beat","low_dot"], [22,"prance","high"], [25,"skip","trace"],
		[30,"stride","tick"], [36,"draw","low_dot"], [43,"beat_up","mark"],
		[52,"sway","tip"]],
		[["high_right","trace"], ["stride","high"]]],
	"off_beat": [59, 24, "target", "delay", [
		[5,"beat_up","close"], [10,"beat","tail"], [13,"beat","low_dot"],
		[17,"back","tuck"], [20,"draw","coil"], [24,"push","sign"],
		[29,"follow","slash"], [33,"pause","swipe"], [41,"back","draw"],
		[51,"still","tip"]]],
	"follow_points": [66, 25, "target", "follow", [
		[6,"study","draw"], [10,"write","low_dot"], [15,"draw","mark"],
		[20,"press","tick"], [25,"stride","trace"], [30,"show","high"],
		[37,"point","lead","point"], [45,"sway","offer","take"], [56,"exhale","close"]],
		[["stride","high"], ["press","tick"]]],
	"double_note": [48, 14, "target", "double", [
		[4,"inhale","tip"], [9,"base","lock"], [14,"high_right","swerve"],
		[17,"right","tick"], [23,"pause","tail"], [30,"back","coil"],
		[39,"draw","close"]],
		[["right","low_dot"]]],
	"cross_screen": [65,24,"target","sweep",[
		[6,"check","across"],[13,"edge","wind_far"],[18,"edge","edge_on"],
		[21,"coil","swipe"],[24,"lean_hit","flat_sweep"],[28,"swing_finish","arc_end"],
		[35,"finish_turn","turn_in"],[42,"finish_turn","across"],
		[52,"check","return"],[60,"still","lock"]]],
	"kiai_time": [78, 26, "target", "kiai", [
		[6,"inhale","rest"], [13,"sink","brace"], [17,"crouch","scoop"],
		[21,"spring","half"], [26,"dash","star"], [31,"emphatic","climb"],
		[39,"stretch","raise"], [48,"dodge","wall"], [56,"base","brace"],
		[67,"salute","tip"]]],
	"slider_tick": [55, 20, "target", "drag", [
		[5,"check","lock"], [10,"study","tip"], [15,"press","bottom"],
		[20,"stride","low_dot"], [24,"stride","tick"], [30,"write","trace"],
		[36,"pause","mark"], [45,"draw","tip"]],
		[["write","mark"], ["beat","bottom"]]],
	"reupload": [65, 23, "target", "send", [
		[7,"tired","low"], [13,"crouch","scoop"], [18,"low","tail"],
		[23,"prance","light"], [28,"tiptoe","climb"], [33,"show","raise"],
		[42,"beat_up","tip"], [51,"draw","low"], [58,"inhale","rest"]],
		[["press","bottom"], ["stretch","lift"], ["base","low"], ["right","high"]]],
	"chord_snap": [56, 18, "target", "chord", [
		[5,"study","close"], [9,"beat","ease","two"], [13,"beat_up","idle","up"],
		[18,"console","bar","both"], [24,"beat","pocket","two"], [30,"beat_up","pin","up"],
		[38,"nod","down","fist"], [43,"exhale","offer","take"], [51,"still","close"]],
		[["keys","bar","both"], ["press","pin","press"]]],
	"slider_tail": [66, 25, "target", "hook", [
		[6,"study","tip"], [11,"high_right","lift"], [17,"right","mark"],
		[21,"press","tick"], [25,"bent","fall"], [30,"follow","tail"],
		[36,"stop","guard"], [43,"brace","wall"], [51,"base","lock"],
		[60,"still","close"]]],
	"circles": [74, 31, "target", "circle", [
		[8,"load","draw"], [31,"press","trace"], [53,"draw","mark"]]],
	"down": [61, 23, "target", "down", [
		[6,"listen","lock"], [11,"rise","raise"], [18,"peak","above"],
		[23,"bent","press"], [28,"crash","skid"], [33,"land","low"],
		[39,"low","draw"], [46,"wait","set"], [55,"exhale","rest"]],
		[["crash","fall"]]],
	"a_fool_moon_night": [74, 24, "target", "moon", [
		[6,"tilt","close"], [9,"draw","tip","take"], [12,"draw","float","balance"],
		[17,"stretch","rise","offer"], [24,"high_right","conduct","show"], [30,"left","ring","hold"],
		[34,"up","rise","wave"], [40,"wait","float","offer"], [46,"receive","catch","relax"],
		[52,"give","raise","relax"], [61,"check","lock"], [68,"still","close"]],
		[["left","level","offer"], ["low_left","lead","sweep"], ["stretch","rise","wave"]]],
	"cant_defeat_airman": [73, 25, "target", "gust", [
		[6,"study","tip"], [12,"dodge","guard"], [17,"pull","brace"],
		[21,"brace","wall"], [25,"wide","edge"], [32,"push","push"],
		[41,"absorb","brace"], [48,"pull","roof"], [55,"back","lock"],
		[63,"draw","return"]],
		[["forward","straight"]]],
	"lionheart": [74, 27, "target", "heart", [
		[7,"proud","lock"], [13,"base","guard"], [19,"absorb","brace"],
		[23,"coil","set"], [27,"push","staccato"], [32,"peak","trace"],
		[36,"stop","edge"], [43,"brace","guard"], [51,"show","offer","heart"],
		[60,"proud","tuck"], [68,"ready","rest"]]],
	"first_storm": [69, 25, "target", "storm", [
		[6,"check","close"], [11,"left","coil"], [16,"spring","wind"],
		[20,"jump","lift"], [25,"summit","high"], [31,"follow","slash"],
		[36,"bent","fall"], [43,"wide","tail"], [53,"base","tuck"],
		[62,"ready","rest"]],
		[["dive","slash"], ["land","fall"]]],
	"kyouran_hey_kids": [64, 21, "target", "rock", [
		[6,"back","wind"], [10,"beat","tail"], [14,"dance","swipe"],
		[18,"kick","set"], [21,"swing","decide"], [25,"stride","slash"],
		[32,"sway","coil"], [37,"dance","set"], [44,"point","tip"],
		[54,"exhale","draw"]],
		[["dance","high"], ["right","press"]]],
	"uta": [80, 30, "target", "sing", [
		[7,"inhale","lock"], [13,"proud","offer","heart"], [20,"watch","across","collar"],
		[25,"rise","offer","wave"], [30,"stretch","rise","high"], [37,"point","conduct","reach"],
		[45,"show","lead","offer"], [53,"sway","tip","take"], [61,"proud","close"],
		[70,"still","rest"]]],
	"ascension_to_heaven": [76, 25, "target", "climb", [
		[5,"base","low"], [8,"beat","half","relax"], [11,"write","float","relax"],
		[17,"show","conduct","offer"], [21,"stretch","rise","wave"], [25,"rise","flare","high"],
		[31,"watch","ring","wave"], [37,"inhale","rise","show"], [45,"wait","float","hold"],
		[52,"receive","catch","relax"], [59,"give","raise","take"], [68,"exhale","rest"]],
		[["up","rise","show"], ["stretch","ring","reach"]]],
	"bassdrop_freaks": [82, 30, "target", "bass", [
		[5,"listen","close"], [10,"load","coil"], [15,"spring","mark"],
		[20,"jump","above"], [23,"high","upper_dot"], [26,"dive","slash"],
		[30,"land","plunge"], [38,"deep","deep"], [42,"low","scoop"],
		[50,"base","swipe"], [60,"wide","low"], [71,"exhale","close"]]],
	"gumbarlzo": [63, 23, "target", "skip", [
		[7,"sway","draw"], [12,"march","low"], [17,"dance","level"],
		[20,"kick","half"], [23,"skip","trace"], [28,"skip","high"],
		[33,"point","lift"], [39,"salute","tip"], [47,"sway","low"],
		[55,"beat_up","rest"]]],
	"mmmmmmm": [61, 18, "target", "trill", [
		[4,"listen","low"], [10,"beat","pocket","up"], [14,"beat_up","pin","one"],
		[18,"scan","carry_high","right"], [24,"console","carry_high","left"], [29,"beat","pin","pad"],
		[36,"nod","pocket","fist"], [44,"beat_up","across","relax"], [52,"still","offer"]],
		[["fast","type","left"], ["beat","pin","right"], ["fast","type","right"], ["keys","type","left"], ["fast","pin","pad"]]],
	"image_material": [68, 22, "target", "corners", [
		[5,"watch","tip"], [10,"study","mark"], [16,"bent","bottom"],
		[22,"show","upper_dot"], [26,"right","high"], [33,"press","slash"],
		[40,"left","swipe"], [47,"pause","edge"], [56,"still","rest"]],
		[["slice","plunge"], ["low_left","bottom"], ["up","climb"]]],
	"through_the_fire_and_flames": [86, 28, "target", "flame", [
		[6,"back","tuck"], [12,"absorb","wind"], [17,"low_left","scoop"],
		[23,"drive","level"], [28,"fling","star"], [34,"cross_up","raise"],
		[39,"arch","guard"], [46,"crash","slash"], [53,"bent","fall"],
		[61,"sink","low"], [70,"tired","draw"], [79,"inhale","rest"]],
		[["right","press"], ["peak","peak"], ["forward","slash"], ["arch","wall"]]],
	"operation_zenithfall": [78, 25, "target", "zenith", [
		[7,"check","close"], [12,"low","coil"], [15,"up","lift"],
		[17,"up","peak"], [25,"crash","plunge"], [32,"deep","deep"],
		[37,"crouch","skid"], [44,"base","low"], [53,"arch","guard"],
		[62,"salute","tip"], [70,"ready","rest"]],
		[["land","press"], ["peak","upper_dot"], ["crash","press"]]]
}
