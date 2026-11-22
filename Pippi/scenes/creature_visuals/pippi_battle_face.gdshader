shader_type canvas_item;
render_mode unshaded;

uniform sampler2D expression_art : source_color, filter_linear, repeat_disable;
uniform vec4 expression_window;
varying vec4 canvas_tint;

void vertex() {
	canvas_tint = COLOR;
}

void fragment() {
	vec4 pose = texture(TEXTURE, UV);
	vec2 pixel = UV / TEXTURE_PIXEL_SIZE;
	vec2 inner_min = expression_window.xy + vec2(12.0);
	vec2 inner_max = expression_window.zw - vec2(12.0);
	vec2 mask = smoothstep(expression_window.xy, inner_min, pixel)
		* (1.0 - smoothstep(inner_max, expression_window.zw, pixel));
	vec3 expression = texture(expression_art, UV).rgb;
	COLOR = vec4(mix(pose.rgb, expression, mask.x * mask.y), pose.a) * canvas_tint;
}
