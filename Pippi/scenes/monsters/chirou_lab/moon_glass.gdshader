shader_type canvas_item;
render_mode unshaded;

// All coordinates are those of the original painting. No screen read, composited
// viewport, lights, particles, dynamic noise textures, or global TIME clock.
uniform vec4 sky;      // wheel angle, light azimuth, resonator opening, curtain
uniform vec4 swing;    // left / right shafts, breathing luminance, reserved
uniform vec4 echo;     // age, impulse, tourmaline mix, golden mix

float soft(float x) {
	float a = max(0.0, 1.0 - x * x);
	return a * a;
}
float pool(vec2 p, vec2 radii) {
	vec2 d = p / radii;
	float a = max(0.0, 1.0 - dot(d, d));
	return a * a;
}
// A moving caustic has broad penumbrae and a brighter, irregular central rib.
float shaft(float x, float width) {
	float v = x / width;
	return .38 * soft(v) + .27 * soft((v + .41) * 3.7)
		+ .24 * soft((v - .04) * 2.55) + .15 * soft((v - .52) * 6.1);
}
varying vec4 scene_tint;
void vertex() {
	scene_tint = COLOR;
}
void fragment() {
	// Mirror a narrow rim outside the normal viewport during camera shake.
	vec2 uv = (UV - vec2(.5)) * 1.12 + vec2(.5);
	vec2 card = 1.0 - abs(1.0 - abs(uv));
	vec2 p = card * vec2(1120.0, 624.0);
	vec3 paper = texture(TEXTURE, card).rgb;
	vec3 gold = vec3(1., .68, .31);
	vec3 moon = vec3(.31, .65, 1.);
	vec3 cyan = vec3(.15, .91, 1.);
	vec3 ruby = vec3(1., .225, .43);
	vec3 strike = mix(mix(ruby, cyan, echo.z), gold, echo.w);
	float alive = 1. - sky.w;
	float open = sky.z;
	float beat = echo.y;
	float breathe = swing.z;
	float aim = sky.y;
	vec3 light = vec3(0.);
	float gloss = .74 + .41 * paper.r + .44 * paper.g;
	if (p.y < 390.) {
		// Two opalescent sectors migrate behind the fixed brass leading.
		if (p.y < 226. && p.x > 337. && p.x < 855.) {
			vec2 d = (p - vec2(596., 26.)) / vec2(248., 198.);
			float r = length(d);
			// The original moon is still the source. Eight iris leaves close
			// inward only here, including on defeat. The HUD is not sampled.
			vec2 lens = p - vec2(617.,33.);
			float l = length(lens);
			if (l < 27.) {
				float petal = cos(atan(lens.y,lens.x)*8.+sky.x*1.75);
				float aperture = 19.9+2.3*breathe+6.4*open+beat*2.-sky.w*26.;
				float edge = 1. - smoothstep(22.,27.,l);
				float ink = smoothstep(-1.3, 1.3, l-aperture+petal*1.15);
				paper=mix(paper, vec3(.037,.068,.166)+.025*petal, ink*edge*(.65+.35*sky.w));
				light+=gold*soft((l-aperture+petal*1.15)*1.25)*.25*edge;
			}
			float glass = smoothstep(.006, .135, paper.b-paper.r) * (1.-smoothstep(.91,1.,r));
			float u = dot(d, vec2(cos(sky.x),sin(sky.x))) / max(.12, r);
			float belt = soft((r-.66-.13*aim)*5.);
			light += (moon*.065 + mix(moon,cyan,.45) * (.13+.21*open)*soft(u*2.65)
				+ strike*(.27*beat+.106*open) * belt) * glass;
			light += moon * pool(p-vec2(618.,32.), vec2(114.,109.)) * (.06+.09*breathe+.07*open);
		}
		// Light finds the painted facets, not rectangular masks over the stone.
		float side = min(p.x,1120.-p.x);
		float window = 1.-smoothstep(84.,121.,side);
		float red = smoothstep(.025,.19,paper.r-paper.g);
		float blue = smoothstep(.045,.28,paper.g-paper.r);
		float glimmer = soft((p.y - (218. + 116. * (p.x < 560. ? swing.x : -swing.y)))/82.);
		light += (red*ruby + blue*cyan) * window * (.084+.24*glimmer+.095*open+.21*beat);
		float gems = pool(p-vec2(210.,349.),vec2(42.,69.)) + pool(p-vec2(349.,304.),vec2(38.,52.))
			+ pool(p-vec2(505.,351.),vec2(40.,66.)) + pool(p-vec2(735.,338.),vec2(63.,73.))
			+ pool(p-vec2(831.,262.),vec2(45.,62.)) + pool(p-vec2(975.,345.),vec2(46.,62.));
		float glass_pick = smoothstep(.018, .135, abs(paper.r-paper.g));
		light += mix(cyan,ruby,step(paper.g,paper.r)) * gems * (.14+glass_pick)
			* (.099+.14*breathe+.23*open+.29*beat);
		// Tungsten from the left, cobalt from the right. The slower shafts
		// diverge with distance and cast the floor pools below on the same axes.
		float y = p.y;
		float fall = smoothstep(28.,111.,y) * (1.-smoothstep(320.,390.,y));
		float left = 39.+y*(.82+.17*swing.x);
		float right = 1091.-y*(.69+.15*swing.y);
		float a = shaft(p.x-left,47.+.195*y);
		float b = shaft(p.x-right,32.+.22*y);
		light += ((gold + vec3(.0,.09,.13)) * a * (.127+.095*breathe+.063*open)
			+ moon * b * (.13+.082*(1.-breathe)+.084*open)) * fall;
		// Central lunar lens. The light cone passes behind the moving gimbal.
		float h = max(0.,y-163.);
		float beam = shaft(p.x-596.-h*aim*.46,23.+.33*h);
		light += (moon*(.105+.101*breathe) + strike*(.125*open+.12*beat)) * beam
			* smoothstep(177.,213.,y) * (1.-smoothstep(369.,390.,y));
		light += moon * pool(p-vec2(597.,185.),vec2(141.,125.)) * (.056+.095*open+.105*beat);
		light += gold * pool(p-vec2(399.,342.),vec2(109.,106.)) * (.045+.22*open);
	} else if (p.y < 559.) {
		// Diffuse, foreshortened reflections. The beat only travels through
		// the upper half of the inlaid bronze dial, away from the hand.
		vec2 d = p-vec2(566.,483.);
		vec2 e = d/vec2(1.,.208);
		float radius = length(e);
		float left = swing.x*75.;
		float right = swing.y*65.;
		float a = pool(p-vec2(338.+left,421.),vec2(160.,32.));
		float b = pool(p-vec2(791.-right,414.),vec2(176.,28.));
		float lamp = pool(p-vec2(588.+aim*92.,438.),vec2(153.,44.));
		light += a*gold*(.085+.058*breathe+.056*open)+b*moon*(.074+.08*(1.-breathe)+.062*open)
			+ lamp*(moon*(.073+.065*breathe) + strike*(.136*open+.061*beat));
		float ring = soft((radius-121.)*.31)+soft((radius-205.)*.20)+soft((radius-285.)*.20);
		float ripple = soft((radius-82.-echo.x*483.)/52.)*(1.-smoothstep(.36,.85,echo.x));
		float angle = dot(e, vec2(cos(sky.x+1.2),sin(sky.x+1.2)))/max(radius,10.);
		float brass = smoothstep(-.02,.054,paper.r-paper.g);
		light += (strike*ripple*(.082+.29*ring+.11*brass)
			+ gold*soft(angle*1.76)*(.062*ring+.084*brass))*(1.-smoothstep(-8.,26.,d.y));
		light += gold*pool(p-vec2(398.,396.),vec2(97.,18.))*(.042+.19*open);
		light *= smoothstep(390.,396.,p.y)*(1.-smoothstep(481.,530.,p.y));
	}
	// A local curtain, not a flash/dimmer in front of the actors or the HUD.
	paper *= 1.-vec3(.35,.32,.20)*sky.w*(1.-smoothstep(359.,484.,p.y));
	COLOR = vec4(paper+light*gloss*alive, 1.) * scene_tint;
}