shader_type canvas_item;
render_mode unshaded;
uniform vec4 accent : source_color = vec4(1.0, .43, .65, 1.0);
uniform float floor_v = .89;
uniform float center_u = .43;
uniform float power = .0;

float haze(vec2 p, vec2 origin, vec2 extent) {
	vec2 d = (p-origin) / extent;
	return exp(-dot(d,d));
}

void fragment() {
	vec2 p = UV;
	float h = p.y - floor_v;
	// A midnight cyclorama. Keep the centre light enough for the dark pen,
	// with reflected light below the floor line and no moving noise.
	vec3 paper = mix(vec3(.132,.134,.226),vec3(.192,.196,.316),1.-p.y);
	paper += vec3(.165,.151,.187)*haze(p,vec2(center_u+.033,.429),vec2(.4,.63));
	paper += vec3(.148,.034,.098)*haze(p,vec2(.12,.79),vec2(.42,.91));
	paper += vec3(.023,.124,.19)*haze(p,vec2(.92,.2),vec2(.43,.78));
	paper += accent.rgb*(.046+.043*power)*haze(p,vec2(center_u-.02,.45),vec2(.28,.38));
	float base = smoothstep(-.055,.095,h);
	paper += vec3(.23,.19,.27)*haze(p,vec2(center_u,.873),vec2(.51,.064))*(.86+.14*power);
	paper += vec3(.075,.097,.105)*exp(-pow(abs((h+.048)/.14),2.0));
	paper *= 1.0-base*.37;
	float corner = dot((p-vec2(.5,.50))*vec2(1.,.8),(p-vec2(.5,.5))*vec2(1.,.8));
	paper *= 1.0-.47*corner;
	COLOR=vec4(paper,1.);
}
