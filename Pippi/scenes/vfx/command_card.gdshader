shader_type canvas_item;
render_mode unshaded;

uniform sampler2D glyphs : filter_nearest, repeat_disable;
uniform float age;
const vec2 PAPER = vec2(284.0,376.0);
const vec2 TILE = vec2(6.0,8.0);
const vec3 SIGNAL = vec3(1.0,0.15,0.32);
const vec3 INK = vec3(0.072,0.024,0.078);

float hash1(vec2 p){
	vec3 a = fract(vec3(p.xyx)*vec3(.1031,.1030,.0973));
	a += dot(a,a.yzx + 33.33);
	return fract((a.x+a.y)*a.z);
}

void vertex(){
	VERTEX.x *= 1.2;
}

void fragment(){
	vec2 coord = (UV - vec2(0.5)) * vec2(1.2,1.) + vec2(.5);
	float step_id = floor(age*45.0);
	float line = floor(coord.y*52.0);
	float glitch = smoothstep(.017,.046,age)*(1.0-smoothstep(.059,.085,age));
	float ack = smoothstep(.255,.279,age)*(1.0-smoothstep(.287,.309,age));
	float hit = smoothstep(.303,.321,age);
	float active = max(glitch,max(ack,hit));
	float offset = hash1(vec2(line,step_id));
	float rand = hash1(vec2(line+80.,step_id));
	float edge = hash1(vec2(line,47.));
	float dx = ((offset-.5)*step(.74,rand)*active*(11.+hit*32.0) + hit*(edge-.5)*12.);
	coord.x -= dx / PAPER.x;
	vec2 pixel = coord*PAPER;
	vec2 grid = floor(pixel/TILE);
	vec2 cell_center = (grid+.5)*TILE/PAPER;
	vec4 ink = texture(TEXTURE,coord);
	float slip = (0.0001+glitch*0.006+ack*.011+hit*.015);
	vec4 high = texture(TEXTURE,coord+vec2(slip,0.0));
	vec4 low = texture(TEXTURE,coord-vec2(slip,0.0));
	ink.rgb = vec3(high.r, ink.g, low.b);
	ink.a = max(ink.a,max(high.a,low.a)*active*.64);
	if(ink.a<.008 || coord.x<0. || coord.x>1.) discard;
	float row = hash1(vec2(grid.y,191.0));
	float scan_y = mix(-.13,1.12,smoothstep(.104,.238,age));
	float dist = scan_y-coord.y;
	float code = smoothstep(-.016,.019,dist+(row-.5)*.05);
	float selected = smoothstep(.045,.157,age);
	float lum = dot(ink.rgb,vec3(.299,.587,.114));
	vec3 original = mix(ink.rgb,mix(INK,SIGNAL,lum),selected*.26);
	original *= 1.-.11*selected*step(.75,fract(pixel.y*.25));
	vec4 approx = texture(TEXTURE,cell_center);
	float intensity = clamp(dot(approx.rgb,vec3(.299,.587,.114)),0.0,1.0);
	float noise = hash1(grid+vec2(7.3,floor(age*23.)*.023));
	float level = clamp(intensity*1.04+.20*(noise-.5),.01,.999);
	float id = floor(level*12.);
	vec2 within = mod(floor(pixel),TILE);
	float char_bit = texture(glyphs,(vec2(id*6.,0.)+within+.5)/vec2(72.,8.)).r;
	vec3 ascii_bg = mix(INK,vec3(.58,.048,.16),lum*.73);
	vec3 lit = mix(vec3(.89,.16,.30),vec3(1.0,.91,.85),smoothstep(.11,.92,level));
	vec3 ascii = mix(ascii_bg,lit,char_bit*(.63+.36*level));
	ascii += mix(SIGNAL,vec3(1.,.83,.80),lum*lum)*lum*.25;
	ascii = mix(ascii,vec3(1.,.33,.40),.12*ack);
	vec3 result = mix(original,ascii,code);
	result += vec3(1.,.64,.59)*(1.-smoothstep(.0,.005,abs(dist)))*.88;
	result += SIGNAL*(1.-smoothstep(.0,.068,abs(dist)))*.33;
	if(hit>0.0){
		if(edge<.57*hit) discard;
		result = mix(result,vec3(1.,.64,.62),hit*.46);
	}
	COLOR = vec4(result,ink.a);
}
