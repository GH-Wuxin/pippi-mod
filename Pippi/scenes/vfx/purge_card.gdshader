shader_type canvas_item;
render_mode unshaded;
uniform sampler2D glyphs : filter_nearest, repeat_disable;
uniform float age;
const vec2 PAPER = vec2(284.,376.);
const vec2 TILE = vec2(6.,8.);
const vec3 MIDNIGHT = vec3(.019,.024,.10);
const vec3 INK = vec3(.086,.099,.246);
const vec3 SAPPHIRE = vec3(.125,.256,.72);
const vec3 ICE = vec3(.81,.941,1.);
const vec3 FOIL = vec3(1.,.811,.49);

float hash2(vec2 p){
	vec3 a=fract(vec3(p.xyx)*vec3(.1031,.1030,.0973));
	a+=dot(a,a.yzx+33.33);
	return fract((a.x+a.y)*a.z);
}
void vertex(){
	VERTEX.x*=1.15;
}
void fragment(){
	vec2 uv = (UV - .5)*vec2(1.15,1.)+.5;
	float band=floor(uv.y*52.);
	float h=hash2(vec2(band,38.));
	float enter=smoothstep(.315,.351,age)*(1.-smoothstep(.351,.38,age));
	float reset=smoothstep(.365,.406,age);
	float access=smoothstep(.024,.043,age)*(1.-smoothstep(.043,.080,age));
	float key=hash2(vec2(band,floor(age*48.)));
	uv.x+=((key-.5)*step(.62,h)*access*9.0+(h-.5)*reset*18.)/PAPER.x;
	vec4 src=texture(TEXTURE,uv);
	if (src.a<.008||uv.x>1.||uv.x<.0) discard;
	if (reset>0. && (reset>(.11+.80*h))) discard;
	vec2 xy=uv*PAPER;
	vec2 grid=floor(xy/TILE);
	vec2 c=(grid+.5)*TILE/PAPER;
	vec3 rgb=src.rgb;
	float y=dot(rgb,vec3(.299,.587,.114));
	float slip=access*.0055+enter*.004;
	rgb.r=texture(TEXTURE,uv+vec2(slip,0.)).r;
	rgb.b=texture(TEXTURE,uv-vec2(slip,0.)).b;
	float tone=smoothstep(.01,.121,age);
	float warm=smoothstep(.09,.45,rgb.r-rgb.b);
	vec3 metal=mix(mix(MIDNIGHT,SAPPHIRE,clamp(y*1.5,.0,.98)),ICE,pow(y,2.));
	metal=mix(metal,FOIL*y,warm*.86);
	vec3 base=mix(rgb,metal,tone*.63);
	base*=1.-tone*step(.75,fract(xy.y/4.))*.083;
	float line=mix(-.10,1.10,smoothstep(.102,.305,age));
	float travel=line-uv.y;
	float scan=smoothstep(-.013,.018,travel+(hash2(vec2(grid.y,61.))-.5)*.041);
	vec3 original=texture(TEXTURE,c).rgb;
	float lum=dot(original,vec3(.23,.62,.15));
	float blue=clamp(original.b-original.r,0.,1.);
	float gold=smoothstep(.08,.45,original.r-original.b)*smoothstep(.41,.7,original.r);
	float sh=clamp(lum+.13*blue,0.,1.);
	float noise=hash2(grid+vec2(7.3,floor(age*19.)*.013));
	float value=clamp(sh*1.10+.17*(noise-.5),.001,.999);
	float symbol=floor(value*12.);
	vec2 sub=mod(floor(xy),TILE);
	float mark=texture(glyphs,(vec2(symbol*6.,.0)+sub+.5)/vec2(72.,8.)).r;
	vec3 letters=mix(vec3(.31,.53,.95),ICE,smoothstep(.20,.86,sh));
	letters=mix(letters,mix(FOIL,vec3(1.,.96,.85),sh*.50),gold);
	vec3 field=mix(MIDNIGHT,INK,clamp(y*2.,.0,1.))+.21*SAPPHIRE*blue;
	field+=mix(vec3(.22,.40,.91),FOIL,gold)*y*.21;
	vec3 ascii=mix(field,letters,mark*(.48+.52*value));
	ascii+=.25*blue*vec3(.1,.43,.91)+.045*FOIL*gold;
	float reflection=1.-smoothstep(.0,.082,abs(uv.x+uv.y*.38 - mix(-.1,1.5,smoothstep(.17,.384,age))));
	ascii+=reflection*mix(ICE,FOIL,.3)*(.11+.43*mark);
	ascii+=enter*(mark*.30+.045)*mix(ICE,FOIL,gold);
	vec3 col=mix(base,ascii,scan);
	col+=vec3(.25,.47,1.)*(1.-smoothstep(.0,.146,abs(travel)))*.34;
	col+=FOIL*(1.-smoothstep(.0,.038,abs(travel)))*.46;
	col+=vec3(1.,.97,.88)*(1.-smoothstep(.001,.0048,abs(travel)));
	col+=reset*ICE*(.37+.25*mark);
	COLOR=vec4(col,src.a);
}
