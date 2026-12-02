shader_type canvas_item;

varying vec4 cel_tint;

void vertex() {
	cel_tint = COLOR;
}

void fragment() {
	vec4 paint = texture(TEXTURE, UV);
	float feather = clamp(fwidth(paint.a) * 0.30, 0.074, 0.16);
	float silhouette = smoothstep(0.81 - feather, 0.81 + feather, paint.a);
	COLOR = vec4(paint.rgb * cel_tint.rgb, silhouette * cel_tint.a);
}
