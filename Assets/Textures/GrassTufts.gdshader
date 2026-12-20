shader_type spatial;
render_mode cull_disabled, specular_disabled;

uniform sampler2D blades : source_color, filter_nearest, repeat_disable;
uniform vec3 straw_color : source_color = vec3(0.61, 0.59, 0.27);

void vertex() {
	NORMAL = vec3(0.0, 1.0, 0.0);
}

void fragment() {
	vec4 blade = texture(blades, UV);
	ALPHA = blade.a;
	ALPHA_SCISSOR_THRESHOLD = 0.5;
	ALBEDO = mix(blade.rgb, straw_color, UV2.x);
}
