shader_type canvas_item;
render_mode unshaded, blend_add;

uniform vec4 tint : source_color = vec4(0.60, 0.21, 0.96, 1.0);
uniform float strength = 0.0;
uniform float clock = 0.0;
uniform float rush = 0.0;
uniform bool nightcore = false;

void fragment() {
	vec2 pos = UV;
	float x = (pos.x - 0.5) * 2.0;
	float height = clamp((0.91 - pos.y) / 0.82, 0.0, 1.0);
	float bloom = max(0.0, 1.0 - length(vec2(x * 1.07, (pos.y - 0.57) * 2.12)));
	bloom = bloom * bloom * (nightcore ? 0.78 : 0.48);
	float floor_light = exp(-11.0 * x * x - 380.0 * pow(pos.y - 0.875, 2.0)) * 0.70;
	float mist = 0.0;
	if (nightcore) {
		for (int i = 0; i < 4; i++) {
			float strand = float(i);
			float side = mod(strand, 2.0) == 0.0 ? -1.0 : 1.0;
			float center = side * (0.30 + 0.39 * height + 0.08 * sin(height * 6.4 + clock * 2.1 + strand * 1.8));
			float band = exp(-pow((x - center) / (0.085 + 0.10 * height), 2.0) * 1.10);
			float roll = 0.66 + 0.23 * sin(height * 10.3 - clock * 3.4 + strand);
			mist += band * roll * smoothstep(0.01, 0.18, height) * (1.0 - smoothstep(0.55, 1.0, height)) * 0.39;
		}
	}
	float shape = (bloom + floor_light + mist) * strength * (1.0 + 0.28 * rush);
	COLOR = vec4(tint.rgb, clamp(shape, 0.0, 0.88));
}
