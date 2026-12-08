shader_type canvas_item;
render_mode unshaded;

uniform float motion_time : hint_range(0.0, 12.0) = 0.0;
// The resting fingertip is at (1522, 196) in the 1672 x 941 painting.
uniform vec2 note_center = vec2(0.91925, 0.1966);

const float ART_ASPECT = 16.0 / 9.0;
const float NOTE_RADIUS = 0.027;
const float RIPPLE_INTERVAL = 1.5;
const float RIPPLE_LIFETIME = 2.45;
const vec3 ROSE = vec3(0.84, 0.43, 0.47);
const vec3 PEACH = vec3(0.97, 0.72, 0.62);

varying vec4 canvas_tint;

void vertex() {
	canvas_tint = COLOR;
}

float oval_weight(vec2 uv, vec2 center, vec2 radius) {
	return 1.0 - smoothstep(0.23, 1.0, length((uv - center) / radius));
}

vec2 moving_paint_uv(vec2 uv, float time) {
	float breathing = sin(TAU * time / 6.0);
	float wind = TAU * time / 4.0;

	// Soft regions follow the painted silhouette. The head pivots near the collar.
	float head = oval_weight(uv, vec2(0.682, 0.274), vec2(0.173, 0.273));
	vec2 above_collar = uv - vec2(0.681, 0.467);
	vec2 head_tilt = vec2(-above_collar.y / ART_ASPECT, above_collar.x * ART_ASPECT);
	vec2 offset = head * (head_tilt * sin(wind - 0.8) * 0.047 + vec2(0.0, -0.005 * breathing));

	float hair_tips = oval_weight(uv, vec2(0.554, 0.290), vec2(0.113, 0.204));
	float forelock = oval_weight(uv, vec2(0.658, 0.056), vec2(0.096, 0.116));
	offset += hair_tips * vec2(0.009, 0.014) * sin(wind - 1.25);
	offset += forelock * vec2(0.008, -0.006) * sin(wind - 0.35);

	float chest = oval_weight(uv, vec2(0.692, 0.528), vec2(0.138, 0.212));
	float ribbon = oval_weight(uv, vec2(0.491, 0.527), vec2(0.16, 0.145));
	float skirt = oval_weight(uv, vec2(0.847, 0.825), vec2(0.14, 0.184));
	offset += chest * vec2(0.002, -0.007) * breathing;
	offset += ribbon * vec2(0.009, 0.025) * sin(wind - 1.7);
	offset += skirt * vec2(0.012, -0.009) * sin(wind - 2.1);

	// The raised hand rests in the painted contact pose while the body sways around it.
	return clamp(uv - offset, vec2(0.0), vec2(1.0));
}

float note_ripple(float distance_to_note, float age) {
	float progress = clamp(age / RIPPLE_LIFETIME, 0.0, 1.0);
	float radius = mix(NOTE_RADIUS, 0.132, progress * (1.3 - 0.3 * progress));
	float distance_to_wave = abs(distance_to_note - radius);
	float fade = smoothstep(0.0, 0.20, age) * (1.0 - smoothstep(0.32, 1.0, progress));
	float crest = 1.0 - smoothstep(0.0007, mix(0.0050, 0.0030, progress), distance_to_wave);
	float halo = 1.0 - smoothstep(0.0, 0.018, distance_to_wave);
	return (0.65 * crest + 0.35 * halo) * fade;
}

float brush_stroke(vec2 point, vec2 start, vec2 end, vec2 widths, float feather) {
	vec2 stroke = end - start;
	float along = clamp(dot(point - start, stroke) / dot(stroke, stroke), 0.0, 1.0);
	float edge = length(point - (start + along * stroke)) - mix(widths.x, widths.y, along);
	return 1.0 - smoothstep(-feather, feather, edge);
}

vec3 paint_note_number(vec3 paint, vec2 from_note, float grain) {
	vec2 point = from_note / NOTE_RADIUS;
	point.x += 0.012 * sin(point.y * 15.0) + 0.008 * (grain - 0.5);
	float feather = max(0.025, 0.5 * length(fwidth(point)));
	vec2 top = vec2(0.12, -0.51);
	float stem = brush_stroke(point, top, vec2(-0.045, 0.50), vec2(0.133, 0.085), feather);
	float flag = brush_stroke(point, vec2(-0.29, -0.20), top, vec2(0.053, 0.125), feather);
	float pigment = max(stem, flag) * (0.91 + 0.09 * grain);
	vec3 ink = mix(vec3(0.99, 0.78, 0.69), vec3(1.0, 0.92, 0.80), grain);
	return mix(paint, ink, pigment);
}

vec3 light_the_note(vec3 paint, vec2 uv, float time) {
	vec2 from_note = (uv - note_center) * vec2(ART_ASPECT, 1.0);
	float distance_to_note = length(from_note);
	float age = mod(time + 0.35, RIPPLE_INTERVAL);
	float pulse = 0.5 + 0.5 * cos(TAU * age / RIPPLE_INTERVAL);

	// Keep the grain fixed to the painting as the light travels across it.
	vec2 grain_cell = floor(vec2(from_note.x + 0.42 * from_note.y, from_note.y) * vec2(620.0, 1540.0));
	float grain = fract(52.9829189 * fract(dot(grain_cell, vec2(0.06711056, 0.00583715))));
	float pressure = (0.76 + 0.24 * sin(dot(from_note, vec2(-69.0, 41.0)) + 1.7)) * (0.82 + 0.18 * grain);
	float brush_edge = 0.0010 * sin(dot(from_note, vec2(155.0, -98.0)))
		+ 0.00036 * sin(dot(from_note, vec2(410.0, 281.0)));
	float painted_distance = distance_to_note + brush_edge;

	// As a new wave leaves the note, the previous wave is still fading farther out.
	float waves = (note_ripple(painted_distance, age) + note_ripple(painted_distance, age + RIPPLE_INTERVAL)) * pressure;
	float spill = exp(-142.0 * distance_to_note * distance_to_note);
	paint += ROSE * (spill * (0.075 + 0.029 * pulse) + waves * 0.10);
	paint = mix(paint, PEACH, waves * 0.37);

	vec2 from_fingertip = from_note + vec2(0.016, -0.012);
	float contact_glow = exp(-7800.0 * dot(from_fingertip, from_fingertip));
	paint = mix(paint, PEACH, contact_glow * 0.25);

	// Vary the weight and pigment of the stroke around the circle. Keep the
	// contact edge continuous even when the light on the hand is brightest.
	vec2 p = from_note / NOTE_RADIUS;
	float contact = 1.0 - smoothstep(0.30, 0.86, length(p - vec2(-0.8, 0.6)));
	float light = clamp(0.53 - 0.27 * p.x - 0.36 * p.y, 0.0, 1.0);
	float edge = distance_to_note + 0.60 * brush_edge - NOTE_RADIUS + 0.00021 * (grain - 0.5);
	float aa = max(0.00050, 0.63 * fwidth(distance_to_note));
	float width = 0.00082 + 0.00086 * pressure + 0.00040 * contact;
	float disc = 1.0 - smoothstep(-0.0025, 0.0010, edge);
	vec3 wash = mix(vec3(0.39, 0.21, 0.35), ROSE, 0.25 + 0.29 * light + 0.15 * pulse);
	paint = mix(paint, wash, disc * (0.42 + 0.23 * contact));
	float underpaint = 1.0 - smoothstep(width + 0.00035, width + 0.0026, abs(edge));
	paint = mix(paint, vec3(0.40, 0.17, 0.29), underpaint * (0.14 + 0.67 * contact));
	float rim = 1.0 - smoothstep(width - aa, width + aa, abs(edge));
	vec3 ink = mix(vec3(0.96, 0.62, 0.60), vec3(1.0, 0.90, 0.76),
			clamp(0.49 * light + 0.48 * pressure + 0.48 * contact, 0.0, 1.0));
	paint = mix(paint, ink, rim * mix(0.73 + 0.26 * pressure, 1.0, contact));
	return paint_note_number(paint, from_note, grain);
}

void fragment() {
	float time = mod(motion_time, 12.0);
	vec3 paint = texture(TEXTURE, moving_paint_uv(UV, time)).rgb;

	// The haze drifts across the low-left stones, clear of the face and note.
	float drift = sin(TAU * time / 12.0);
	float haze = oval_weight(UV, vec2(0.30 + 0.14 * drift, 0.79), vec2(0.45, 0.27));
	paint = mix(paint, vec3(0.31, 0.245, 0.37), haze * (0.13 + drift * 0.064));
	COLOR = vec4(light_the_note(paint, UV, time), 1.0) * canvas_tint;
}
