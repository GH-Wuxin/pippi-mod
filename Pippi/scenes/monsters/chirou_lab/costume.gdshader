shader_type canvas_item;

// The hood, face and cape share one binding in the artist's pixel coordinates.
// Rigid offsets are evaluated in the actor's own space before Godot projects it.
uniform vec4 torso; // pelvis xy, spine angle, head angle
uniform vec4 pivots; // rest hip xy, animated neck xy
uniform vec4 cloth; // leading edge, middle, tip, elapsed seconds
uniform float art_scale = 0.426;

vec2 rotate_point(vec2 point, float angle) {
	float s = sin(angle);
	float c = cos(angle);
	return vec2(point.x*c - point.y*s, point.x*s + point.y*c);
}

void vertex() {
	vec2 raw = VERTEX;
	vec2 v = raw / art_scale + vec2(363.0,884.0);
	vec2 body = torso.xy + rotate_point(raw - pivots.xy,torso.z);
	vec2 head = pivots.zw + rotate_point((v - vec2(350.0,349.0)) * art_scale,torso.w);
	vec2 p = mix(head,body,smoothstep(314.0,373.0,v.y));
	float framing = smoothstep(218.0,327.0,v.y) * (1.0-smoothstep(327.0,363.0,v.y));
	framing *= max(smoothstep(448.0,504.0,v.x),1.0-smoothstep(239.0,282.0,v.x));
	p += vec2(.20,-.065)*cloth.x*framing;
	if (v.y > 426.0) {
		float tail = smoothstep(438.0,725.0,v.x)*(1.0-smoothstep(548.0,616.0,v.y));
		tail += (1.0-smoothstep(147.0,279.0,v.x))*smoothstep(442.0,625.0,v.y);
		float skew = smoothstep(439.0,666.0,v.y);
		float fold = sin(v.x*.018+cloth.w*3.6+cloth.x*.035);
		float coat = smoothstep(438.0,719.0,v.x)*(1.0-smoothstep(554.0,620.0,v.y));
		coat += (1.0-smoothstep(185.0,279.0,v.x))*smoothstep(450.0,640.0,v.y);
		coat = clamp(coat,0.0,1.0);
		float fabric = mix(cloth.y,cloth.z,coat);
		float hem = smoothstep(525.0,661.0,v.y)*(1.0-coat);
		p += vec2(1.8,1.7)*fold*skew + vec2(.58*skew+tail,-tail*.4)*fabric;
		p += vec2(-.30*cloth.z,.16*cloth.y)*hem;
		p.x -= .12*(torso.x-pivots.x)*skew;
	}
	VERTEX = p;
}
