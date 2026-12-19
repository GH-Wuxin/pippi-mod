shader_type canvas_item;
#include "res://Pippi/scenes/creature_visuals/pippi_paint.gdshaderinc"

uniform bool gesture_matte = false;
varying vec4 cel_tint;

void vertex() {
	cel_tint = COLOR;
}

void fragment() {
	// Keep the same mip level and detail response when a skill or power changes materials.
	vec4 base = texture(TEXTURE, UV, gesture_matte ? -0.12 : -0.39);
	vec2 radius = max(TEXTURE_PIXEL_SIZE, fwidth(UV)) * 0.88;
	vec4 near_x = texture(TEXTURE, UV + vec2(radius.x, 0.0)) + texture(TEXTURE, UV - vec2(radius.x, 0.0));
	vec4 near_y = texture(TEXTURE, UV + vec2(0.0, radius.y)) + texture(TEXTURE, UV - vec2(0.0, radius.y));
	vec4 average = (near_x + near_y) * 0.25;
	vec4 paint = read_paint(base, average);
	if (!gesture_matte && cel_tone.w > 0.0) {
		paint.a = mix(paint.a, smoothstep(0.10, 0.90, paint.a), 0.55);
	}
	float feather = clamp(fwidth(paint.a) * 0.30, 0.074, 0.16);
	float silhouette = gesture_matte ? smoothstep(0.81 - feather, 0.81 + feather, paint.a) : paint.a;
	COLOR = vec4(paint.rgb * cel_tint.rgb, silhouette * cel_tint.a);
}
