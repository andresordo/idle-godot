shader_type spatial;
render_mode unshaded, depth_draw_never, fog_disabled;
stencil_mode read, write, compare_not_equal, 1;

uniform vec2 pixel_offset;
uniform vec4 outline_color : source_color = vec4(0.14, 0.18, 0.25, 0.97);

void vertex() {
	vec4 clip = PROJECTION_MATRIX * (MODELVIEW_MATRIX * vec4(VERTEX, 1.0));
	clip.xy += pixel_offset * 2.0 * clip.w / VIEWPORT_SIZE;
	POSITION = clip;
}

void fragment() {
	ALBEDO = outline_color.rgb;
	ALPHA = outline_color.a;
}
