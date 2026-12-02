shader_type canvas_item;
render_mode unshaded;

varying vec4 paint_tint;

void vertex() {
	paint_tint = COLOR;
}

void fragment() {
	vec4 ink = texture(TEXTURE, UV);
	float coverage = smoothstep(0.24, 0.75, ink.a);
	COLOR = vec4(ink.rgb * paint_tint.rgb, coverage * paint_tint.a);
}
