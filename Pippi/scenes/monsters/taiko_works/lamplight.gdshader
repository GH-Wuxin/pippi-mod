shader_type canvas_item;
render_mode unshaded;
uniform vec2 field = vec2(1672.0, 941.0);
uniform vec2 margin = vec2(150.0, 96.0);
uniform float clock_s;
// Left and right contacts, balloon pressure, loss of power.
uniform vec4 lamps;
// Seconds since contact, amplitude.
uniform vec2 wave;
const vec2 HALF_ART = vec2(836.0,470.5);

float falloff(vec2 p) {
	float m = max(0.0,1.0-dot(p,p));
	return m*m;
}

void fragment() {
	// Scale the side bays and the outer floor on wide and tall viewports.
	// Keep the chain anchors, drum, bearings and railing in their native frame.
	vec2 q = (UV-.5)*(field+2.*margin);
	float ceiling = mix(330.,86.,smoothstep(260.,655.,abs(q.x)));
	vec2 fixed_area = vec2(310.,q.y<0. ? ceiling : 195.);
	vec2 edge = max(abs(q)-fixed_area, vec2(0.));
	vec2 p = HALF_ART + q + sign(q)*edge*((HALF_ART-fixed_area)/(.5*field-fixed_area)-1.);
	vec2 uv = p/(2.*HALF_ART);
	vec2 over = max(vec2(0.),abs(q)-.5*field);
	float trim = 1.-.90*smoothstep(0.,79.,max(over.x,over.y));
	vec2 sample_uv = 1.-abs(mod(uv,2.)-1.);
	vec3 paint = texture(TEXTURE,sample_uv).rgb;
	float floor_band = smoothstep(535.,556.,p.y);
	float t = clock_s;
	float off = lamps.w;
	float pressure = lamps.z;
	vec3 blue = vec3(.065,.53,.77);
	vec3 red = vec3(.94,.275,.075);
	vec3 flash = blue*lamps.x+red*lamps.y;
	// Let the cool light breathe in the broken arch and on the wet stones.
	float cool = smoothstep(.055,.31,paint.g-paint.r);
	float mist = .5+.29*sin(p.x*.014-p.y*.021+t*.5)+.21*cos(.026*p.y-t*.38);
	float arch = falloff((p-vec2(332.,337.))/vec2(330.,409.));
	float dusk = smoothstep(619.,926.,p.y);
	float vignette = smoothstep(.64,1.19,length((uv-.5)*vec2(1.74,1.29)));
	paint *= 1.-.18*vignette-.27*dusk-.088*floor_band;
	paint *= 1.-.10*arch-.13*off;
	paint += cool*(mist-.44)*vec3(.06,.115,.142);
	// A rotating beacon grazes the copper pipes. The stone stays in shadow.
	float brass = smoothstep(.065,.31,paint.r-paint.b);
	float local = falloff((p-vec2(843.,320.))/vec2(372.,264.));
	float drift = max(0.,sin(p.x*.018-t*.73)+cos(p.y*.021+t*.41)-1.28);
	paint += brass*local*(drift*.104+.068*pressure)*vec3(1.,.66,.17)*(1.-off);
	float radius = length(p-vec2(844.,284.));
	float skin = 1.-smoothstep(86.,94.,radius);
	paint *= 1.-(.08+.45*off)*skin-.22*off*local;
	paint += (flash*.21+vec3(.114,.047,.009)*pressure)*skin*(1.-off);
	paint += (flash*.29)*local*(brass+.12)*(1.-off);
	// Concentric light travels across the inlaid floor at the current hit.
	vec2 floor_delta = (p-vec2(842.,554.))*vec2(1.,3.6);
	float d = length(floor_delta);
	float ripple = 1.-smoothstep(0.,47.,abs(d-(34.+wave.x*1120.)));
	float reflection = falloff((p-vec2(843.,565.))/vec2(383.,185.));
	vec3 afterglow = mix(vec3(.16,.23,.32),vec3(.8,.47,.16),wave.y);
	paint += floor_band*(flash*.16*reflection + afterglow*.18*ripple*wave.y*exp(-wave.x*3.7));
	paint += vec3(.03,.078,.1)*falloff((p-vec2(1359.,222.))/vec2(268.,260.))*cool;
	COLOR = vec4(max(vec3(0.),paint)*trim,1.);
}
