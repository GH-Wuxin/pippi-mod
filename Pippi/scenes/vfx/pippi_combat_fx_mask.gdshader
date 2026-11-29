shader_type canvas_item;
render_mode unshaded;

varying vec4 paint_color;

void vertex() {
	paint_color = COLOR;
}

void fragment() {
	float mask = texture(TEXTURE, UV).r;
	COLOR = vec4(paint_color.rgb, paint_color.a * mask);
}
