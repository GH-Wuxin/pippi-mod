shader_type canvas_item;
#include "res://Pippi/scenes/creature_visuals/pippi_paint.gdshaderinc"

uniform bool gesture_matte = false;
uniform bool articulated = false;
uniform mat3 to_pippi;
// The rig is drawn as one transparent canvas group. Apply the tint and
// opacity once to its silhouette so hidden elbows cannot show through.
uniform sampler2D silhouette : hint_screen_texture, repeat_disable, filter_nearest;
uniform float presence = 0.0;
uniform float pressure = 0.0;
uniform float contact = 0.0;
uniform float sudden_drain = 0.0;
uniform float hidden = 0.0;
uniform float hidden_contact = 0.0;
uniform float clock = 0.0;
uniform float body_scale = 1.0;
uniform vec2 grip = vec2(18.0, -120.0);
uniform vec2 chest = vec2(0.0, -171.0);
uniform vec2 waist = vec2(-4.0, -88.0);
uniform vec3 burning_heart = vec3(0.0);
uniform vec4 score_paint = vec4(0.0);
uniform vec3 score_reaction = vec3(0.0);
uniform vec2 galaxy = vec2(0.0);
uniform int easy_count = 0;
uniform vec2 orbit_beat = vec2(0.0);
uniform sampler2D fittings : source_color, filter_linear_mipmap, repeat_disable;
uniform vec4 band_region;
uniform vec4 stud_region;
uniform vec4 seal_region;
uniform vec4 wrist_frame;
uniform vec3 collar_frame;
uniform vec4 burst_stitches = vec4(0.0);
uniform vec4 key_threads = vec4(0.0);
uniform vec2 fabric_motion = vec2(0.0);

varying vec4 paint_tint;
varying vec2 paint_at;

void vertex() {
	paint_tint = COLOR;
	paint_at = VERTEX * body_scale;
	if (articulated) {
		paint_at = (to_pippi * vec3((MODEL_MATRIX * vec4(VERTEX, 0.0, 1.0)).xy, 1.0)).xy;
	}
}

float coverage(float a, float feather) {
	return gesture_matte ? smoothstep(0.81 - feather, 0.81 + feather, a) : a;
}

float paper_grain(vec2 grain) {
	return fract(sin(dot(grain, vec2(47.73, 83.41))) * 7845.821);
}

float along_thread(vec2 point, vec2 from, vec2 to) {
	vec2 line = to - from;
	float t = clamp(dot(point - from, line) / dot(line, line), 0.0, 1.0);
	return length(point - (from + t * line));
}

vec2 cloth_seam(vec2 point, vec2 from, vec2 to, float bend) {
	vec2 route = to - from;
	float along = clamp(dot(point - from, route) / max(1.0, dot(route, route)), 0.0, 1.0);
	vec2 normal = vec2(-route.y, route.x) / max(1.0, length(route));
	vec2 center = mix(from, to, along) + normal * sin(along * 3.14159) * bend;
	return vec2(along, length(point - center));
}

float flowing_ember(float along, float phase) {
	float pulse = fract(along - phase);
	return smoothstep(0.22, 0.86, pulse) * (1.0 - smoothstep(0.91, 1.0, pulse));
}

vec3 sudden_death_light(vec3 base, vec2 at, float rim) {
	vec2 shoulder = chest + vec2(-16.0, -16.0);
	vec2 hem = waist + vec2(14.0, 36.0);
	vec2 sleeve = cloth_seam(at, shoulder, grip + vec2(5.0, 2.0), 11.0);
	vec2 fold = cloth_seam(at, chest + vec2(10.0, -16.0), hem, -15.0);
	float transit = clock * (0.87 + 0.18 * pressure) + contact * 0.16;
	float upper = flowing_ember(sleeve.x, transit);
	float lower = flowing_ember(fold.x, transit * 0.84 + 0.43);
	float cuff = exp(-dot(at - grip, at - grip) / 255.0);
	float sleeve_fade = smoothstep(0.0, 0.10, sleeve.x) * (1.0 - smoothstep(0.92, 1.0, sleeve.x));
	float fold_fade = smoothstep(0.0, 0.11, fold.x) * (1.0 - smoothstep(0.89, 1.0, fold.x));
	float trim = smoothstep(chest.y - 39.0, chest.y - 14.0, at.y);
	float edge_flow = flowing_ember(at.y * 0.012 + at.x * 0.005, transit + 0.25);
	float core = (1.0 - smoothstep(1.7, 4.5, sleeve.y)) * sleeve_fade * (0.22 + 0.81 * upper)
		+ (1.0 - smoothstep(1.6, 4.2, fold.y)) * fold_fade * (0.19 + 0.85 * lower);
	float corona = exp(-sleeve.y * sleeve.y / 88.0) * sleeve_fade * (0.10 + 0.85 * upper)
		+ exp(-fold.y * fold.y / 65.0) * fold_fade * (0.085 + 0.79 * lower);
	float glint = rim * trim * (0.13 + 0.82 * edge_flow) * (1.0 - smoothstep(14.0, 58.0, abs(at.x - waist.x)));
	float front = mix(chest.y - 42.0, 14.0, smoothstep(0.0, 0.92, sudden_drain));
	float across = at.y - front + sin(at.x * 0.091 + clock * 3.0) * 6.0;
	float kept = sudden_drain > 0.0 ? smoothstep(-4.0, 15.0, across) : 1.0;
	float parting = exp(-across * across / 115.0) * smoothstep(0.0, 0.09, sudden_drain)
		* (1.0 - smoothstep(0.76, 0.98, sudden_drain));
	float intensity = presence * (0.80 + pressure * 0.20);
	float heat = (corona * (0.68 + contact * 0.16) + cuff * (0.15 * upper + contact * 0.59)) * kept
		+ (rim * 0.61 + corona * 0.71) * parting;
	float highlight = (core * 0.85 + glint * 0.88 + cuff * contact * 0.45) * kept
		+ (rim * 0.53 + core * 0.47) * parting;
	float fabric_light = smoothstep(0.26, 0.80, dot(base, vec3(0.30, 0.59, 0.11)));
	vec3 bright = mix(vec3(1.0, 0.79, 0.53), vec3(1.0, 0.29, 0.30), fabric_light * 0.88);
	vec3 glowing = mix(base, vec3(0.78, 0.045, 0.19), clamp(heat * intensity, 0.0, 0.88));
	return mix(glowing, bright, clamp(highlight * intensity, 0.0, 0.96));
}

vec4 detail(vec4 bounds, vec2 point) {
	vec2 uv = clamp(point, vec2(0.0), vec2(1.0));
	return texture(fittings, bounds.xy + uv * bounds.zw);
}

vec3 burst_cuff(vec3 base, vec2 at) {
	vec2 offset = at - wrist_frame.xy;
	vec2 axis = wrist_frame.zw;
	vec2 p = vec2(dot(offset, axis), dot(offset, vec2(-axis.y, axis.x)));
	float count = burst_stitches.z;
	if (count < 1.0 || abs(p.x) > 21.0 || abs(p.y) > 24.0)
		return base;
	float charged = burst_stitches.y / count;
	float pulse = burst_stitches.w;
	float bounce = 1.0 - smoothstep(0.0, 0.21, abs(fabric_motion.x - 0.55));
	float heat = exp(-dot(p, p) / 172.0) * (0.14 * charged + 0.44 * pulse + bounce * 0.20);
	vec3 skin = mix(base, vec3(1.0, 0.61, 0.24), heat);
	vec4 band = detail(band_region, p / vec2(18.8, 14.8) + 0.5);
	vec3 leather = band.rgb;
	float slots = min(count, 12.0);
	float rows = ceil(slots / 4.0);
	float columns = ceil(slots / rows);
	float row = clamp(floor(p.y / 3.35 + rows * 0.5), 0.0, rows - 1.0);
	float column = clamp(floor(p.x / 3.5 + columns * 0.5), 0.0, columns - 1.0);
	float index = row * columns + column;
	vec2 stud = vec2((column - (columns - 1.0) * 0.5) * 3.5, (row - (rows - 1.0) * 0.5) * 3.35);
	if (index < slots) {
		vec4 gem = detail(stud_region, (p - stud) / 3.72 + 0.5);
		float threshold = index / slots;
		float live = clamp(charged * slots - index, 0.0, 1.0)
			* smoothstep(threshold - 0.06, threshold + 0.09, fabric_motion.x);
		float spent = pulse * (1.0 - step(1.0, abs(index - floor(charged * slots))));
		float glow = min(1.0, live + spent * 0.69);
		float shine = pow(max(0.0, cos(5.1 * clock - index * 0.7)), 7.0);
		vec3 fire = gem.rgb * 1.14 + vec3(0.13, 0.16, 0.07) + vec3(0.25 * shine);
		leather = mix(leather, mix(gem.rgb * 0.12 + 0.08, fire, glow), gem.a);
		leather += vec3(0.52, 0.20, 0.025) * glow * exp(-dot(p - stud, p - stud) * 0.31);
	}
	return mix(base, mix(skin, leather, band.a), burst_stitches.x);
}

vec3 key_embroidery(vec3 base, vec3 paint, vec2 at, float value) {
	float cloth = smoothstep(0.025, 0.065, paint.b - paint.r) * (1.0 - smoothstep(0.48, 0.74, value));
	if (cloth < 0.003)
		return base;
	vec2 torso = chest - waist;
	vec2 up = torso / max(length(torso), 1.0);
	vec2 across = vec2(-up.y, up.x);
	vec2 belt = at - waist;
	vec2 pleats = vec2(dot(belt, across), -dot(belt, up));
	vec3 color = base;
	for (int i = 0; i < 3; i++) {
		float index = float(i);
		float spread = index - 1.0;
		vec2 start = vec2(spread * 12.0 - 4.0, -17.0);
		vec2 end = vec2(spread * 24.0 - 1.5, 48.0 - 3.0 * abs(spread));
		vec2 fold = cloth_seam(pleats, start, end, -1.8 - spread * 1.8);
		float edge = smoothstep(0.02, 0.14, fold.x) * (1.0 - smoothstep(0.92, 1.0, fold.x));
		float seam = 1.0 - smoothstep(0.8, 3.25, fold.y);
		float spill = 1.0 - smoothstep(1.5, 11.0, fold.y);
		float heat = (1.0 - step(0.51, abs(index + 1.0 - key_threads.z))) * key_threads.w;
		float lead = 1.0 - smoothstep(0.02, 0.26, abs(fold.x - mix(0.93, 0.19, heat)));
		float active = step(index + 0.5, key_threads.y);
		if (key_threads.z > 2.5 && i < 2)
			active = max(active, key_threads.w * 0.83);
		float ripple = 0.66 + 0.34 * cos(fold.x * 13.0 - clock * 7.0 + index * 1.53);
		float thread = seam * (0.03 + active * ripple * 0.50 + heat * (0.32 + lead * 0.62));
		float light = spill * (active * 0.12 + heat * (0.10 + lead * 0.44));
		vec3 ink = i == 1 ? vec3(1.0, 0.56, 0.79) : vec3(0.47, 0.86, 1.0);
		color = mix(color, ink, clamp(key_threads.x * cloth * edge * (thread + light), 0.0, 0.90));
		color = mix(color, vec3(1.0, 0.94, 1.0), cloth * edge * seam * heat * lead * 0.47);
	}
	return color;
}

vec3 perfect_seal(vec3 base, vec2 at) {
	vec2 p = at - collar_frame.xy - vec2(0.0, 1.8);
	if (collar_frame.z < 0.5 || abs(p.x) > 23.0 || abs(p.y) > 19.0)
		return base;
	vec2 uv = p / vec2(29.0, 16.0) + 0.5;
	vec4 pin = detail(seal_region, uv);
	float shade = detail(seal_region, uv - vec2(0.01, 0.095)).a;
	float glint = 1.0 - smoothstep(0.0, 0.115, abs(uv.x + 0.21 * uv.y - mod(clock * 0.92, 2.7) + 0.2));
	float bounce = exp(-dot(p, p) / 128.0) * (0.15 + 0.08 * sin(4.0 * clock));
	vec3 cloth = mix(base, vec3(1.0, 0.71, 0.27), bounce) * (1.0 - 0.30 * shade);
	vec3 gold = mix(pin.rgb, vec3(1.0, 0.98, 0.77), glint * 0.82);
	float intact = score_paint.z * (1.0 - smoothstep(0.0, 0.09, fabric_motion.y));
	return mix(base, mix(cloth, gold, pin.a), intact);
}

void fragment() {
	vec4 paint;
	float inner;
	if (articulated) {
		paint = textureLod(silhouette, SCREEN_UV, 0.0);
		if (paint.a < 0.001) discard;
		paint.rgb /= paint.a;
		vec2 px = SCREEN_PIXEL_SIZE * (1.8 + 1.2 * contact);
		inner = min(
			min(textureLod(silhouette, SCREEN_UV + vec2(px.x, 0.0), 0.0).a, textureLod(silhouette, SCREEN_UV - vec2(px.x, 0.0), 0.0).a),
			min(textureLod(silhouette, SCREEN_UV + vec2(0.0, px.y), 0.0).a, textureLod(silhouette, SCREEN_UV - vec2(0.0, px.y), 0.0).a));
	} else {
		// Keep the same mip level and detail response on painted poses.
		vec4 base = texture(TEXTURE, UV, gesture_matte ? -0.12 : -0.39);
		vec2 radius = max(TEXTURE_PIXEL_SIZE, fwidth(UV)) * 0.88;
		vec4 near_x = texture(TEXTURE, UV + vec2(radius.x, 0.0)) + texture(TEXTURE, UV - vec2(radius.x, 0.0));
		vec4 near_y = texture(TEXTURE, UV + vec2(0.0, radius.y)) + texture(TEXTURE, UV - vec2(0.0, radius.y));
		vec4 average = (near_x + near_y) * 0.25;
		paint = read_paint(base, average);
		if (!gesture_matte && cel_tone.w > 0.0) {
			paint.a = mix(paint.a, smoothstep(0.10, 0.90, paint.a), 0.55);
		}
		vec2 px = max(fwidth(UV), TEXTURE_PIXEL_SIZE) * (2.4 + 1.4 * contact);
		inner = min(
			min(texture(TEXTURE, UV + vec2(px.x, 0.0)).a, texture(TEXTURE, UV - vec2(px.x, 0.0)).a),
			min(texture(TEXTURE, UV + vec2(0.0, px.y)).a, texture(TEXTURE, UV - vec2(0.0, px.y)).a));
	}
	float feather = clamp(fwidth(paint.a) * 0.30, 0.074, 0.16);
	float solid = coverage(paint.a, feather);
	float rim = max(0.0, solid - coverage(inner, feather));
	float value = dot(paint.rgb, vec3(0.30, 0.59, 0.11));
	float shadow = 1.0 - smoothstep(0.22, 0.64, value);
	vec3 color = paint.rgb;
	if (presence > 0.003) {
		color = sudden_death_light(color, paint_at, rim);
	}
	if (burning_heart.x > 0.003) {
		vec2 at = paint_at - chest + vec2(13.0, 4.0);
		float ember = exp(-dot(at, at) / (106.0 + 100.0 * burning_heart.y));
		vec2 flame = vec2(at.x + sin(at.y * 0.22 + clock * 5.1) * 4.0, at.y * 0.52);
		float lift = exp(-dot(flame, flame) / 80.0) * smoothstep(-34.0, -9.0, at.y)
			* (1.0 - smoothstep(-2.0, 5.0, at.y));
		float rumble = 0.69 + 0.31 * sin(at.y * 0.35 + clock * (3.1 + 4.4 * burning_heart.y));
		float hot = burning_heart.x * (0.32 + 0.36 * burning_heart.y + 0.32 * burning_heart.z);
		color = mix(color, vec3(0.90, 0.16, 0.095), clamp(hot * (0.81 * ember + lift * rumble), 0.0, 0.88));
		color = mix(color, vec3(1.0, 0.79, 0.41), hot * ember * (0.47 + 0.37 * rumble));
	}
	if (score_paint.x > 0.003) {
		vec2 fold = paint_at - waist - vec2(19.0, 21.0);
		float caustic = sin(fold.y * 0.23 + sin(fold.x * 0.083 + clock * 1.3) * 1.55 - clock * 2.8);
		float reflection = pow(max(0.0, caustic), 7.0) * (0.35 + 0.28 * score_reaction.x);
		float settled = score_paint.x * exp(-dot(fold, fold) / 915.0);
		color = mix(color, vec3(0.24, 0.56, 0.83), settled * (0.23 + 0.22 * shadow));
		color = mix(color, vec3(0.76, 0.94, 1.0), clamp(settled * (reflection + rim * 0.32), 0.0, 0.79));
	}
	if (score_paint.y > 0.003 || score_reaction.y > 0.003) {
		float lift = 1.0 - smoothstep(1.0, 40.0, abs(paint_at.y - mix(-205.0, -36.0, score_reaction.y)));
		vec2 tab = paint_at - chest + vec2(22.0, 0.0);
		float tabs = 0.0;
		for (int i = 0; i < 3; i++) {
			if (i < easy_count) {
				vec2 q = tab - vec2(2.0, 8.0) * float(i);
				float weave = 1.0 - smoothstep(1.3, 3.3, abs(q.y + 0.27 * q.x));
				tabs += weave * (1.0 - smoothstep(5.0, 10.0, abs(q.x)));
			}
		}
		float glint = 0.82 + 0.18 * cos(tab.x * 0.31 - clock * 4.3);
		color = mix(color, vec3(0.30, 0.73, 0.40), clamp(tabs * score_paint.y * 0.83, 0.0, 0.89));
		float restore = score_reaction.y * lift * (0.24 + 0.40 * rim);
		color = mix(color, vec3(0.77, 0.98, 0.63), clamp(tabs * score_paint.y * 0.46 * glint + restore, 0.0, 0.83));
	}
	if (score_paint.z > 0.003) {
		color = perfect_seal(color, paint_at);
	}
	if (score_paint.w > 0.003) {
		vec2 sew = paint_at - chest;
		float offset = abs(sew.x - sew.y * (0.57 + score_reaction.z * 0.05) + 5.0);
		float binding = (1.0 - smoothstep(4.5, 6.0, offset)) * (1.0 - smoothstep(24.0, 46.0, abs(sew.y)));
		float hem = 0.57 + 0.43 * sin(sew.y * 0.39 + clock * (1.0 + score_reaction.z * 2.7));
		vec3 crest = mix(vec3(0.71, 0.40, 0.24), vec3(1.0, 0.85, 0.54), hem + score_reaction.z * 0.12);
		color = mix(color, crest, score_paint.w * binding * (0.71 + score_reaction.z * 0.25));
	}
	if (galaxy.x > 0.003) {
		vec2 figure = paint_at - waist;
		float shrink = 0.40 + 0.60 * galaxy.x;
		vec2 a = vec2(-13.0, 13.0 + 3.2 * sin(clock * 2.7)) * shrink;
		vec2 b = vec2(20.0 + sin(clock * 2.4) * 4.7 + orbit_beat.y * 8.0, 22.0) * shrink;
		vec2 c = vec2(-1.0 + sin(clock * 3.1) * 4.3, 44.0 + orbit_beat.y * 5.0) * shrink;
		float chart = 1.0 - smoothstep(1.0, 2.8, min(along_thread(figure, a, b), along_thread(figure, b, c)));
		float skirt = smoothstep(8.0, 27.0, figure.y) * (1.0 - smoothstep(34.0, 52.0, figure.y));
		float links = 0.65 + 0.35 * sin(figure.x * 0.22 + clock * 3.1);
		float stars = exp(-dot(figure - a, figure - a) / (15.0 + orbit_beat.x * 18.0))
			+ exp(-dot(figure - b, figure - b) / (16.0 + orbit_beat.y * 21.0))
			+ exp(-dot(figure - c, figure - c) / 17.0);
		float halo = clamp(chart * (0.24 + 0.35 * links) + stars * 0.85 + rim * skirt * 0.31, 0.0, 0.97);
		vec3 sky = mix(vec3(0.62, 0.69, 1.0), vec3(1.0, 0.79, 0.46), orbit_beat.x * 0.76);
		color = mix(color, sky, halo * galaxy.x);
	}
	if (burst_stitches.x > 0.003) {
		color = burst_cuff(color, paint_at);
	}
	if (key_threads.x > 0.003) {
		color = key_embroidery(color, paint.rgb, paint_at, value);
	}
	if (hidden > 0.003) {
		vec2 paper = paint_at / vec2(7.0, 5.2);
		paper.x += paper.y * 0.21;
		vec2 grain = floor(paper);
		float fleck = paper_grain(grain);
		float front = paint_at.x + (paint_at.y + 123.0) * 0.14;
		float cut = smoothstep(-26.0, 65.0, front + 23.0 * hidden_contact - (1.0 - hidden) * 104.0);
		float missing = smoothstep(fleck - 0.08, fleck + 0.08, cut * 0.95);
		float away = hidden * (0.13 + 0.34 * cut + 0.49 * missing);
		vec3 cool_wash = mix(vec3(0.22, 0.23, 0.35), vec3(0.94, 0.86, 0.96), smoothstep(0.09, 0.94, value));
		color = mix(color, cool_wash, hidden * (0.26 + 0.59 * cut));
		float seam = hidden * (0.24 + hidden_contact * 0.56) * rim * (0.55 + 0.45 * cut);
		color = mix(color, vec3(0.83, 0.75, 0.96), seam);
		solid *= 1.0 - away;
	}
	COLOR = articulated ? vec4(color, solid) : vec4(color * paint_tint.rgb, solid * paint_tint.a);
}
