shader_type canvas_item;
render_mode unshaded;
// Sweep a world-registered contour over the actual moving skeleton. The same
// fragment is clipped on every overlapping part, including sclera and lashes.
uniform vec2 body_origin;
uniform vec2 inverse_unit;
uniform float veil = 0.0;
varying vec2 world_at;
void vertex() {
	world_at=(MODEL_MATRIX*vec4(VERTEX,0.0,1.0)).xy;
}
void fragment() {
	vec2 pos = (world_at-body_origin)*inverse_unit;
	vec2 cell=floor(pos/4.5);
	float grain=fract(sin(dot(cell,vec2(5.39,61.71)))*3271.11);
	float lip=(veil*2.0-1.0)*113.0;
	float dist=pos.x+0.19*(pos.y+120.0)+8.0*sin(pos.y*0.12)-lip+(grain-.5)*26.0;
	if(dist<0.0) { discard; }
	if(dist<9.0) { COLOR.rgb=mix(COLOR.rgb,vec3(1.0,0.86,0.54),1.0-dist/9.0); }
}
