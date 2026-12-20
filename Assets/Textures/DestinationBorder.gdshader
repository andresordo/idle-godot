shader_type spatial;
render_mode unshaded, depth_draw_never;

uniform vec3 border_color : source_color = vec3(1.0, 0.875, 0.515);
uniform vec4 side_color : source_color = vec4(0.82, 0.76, 0.62, 0.2);

const float TOP_WIDTH = 1.0 / 16.0;
const float SIDE_WIDTH = 1.0 / 32.0;
const float GRASS_DEPTH_BIAS = 0.7;
const float SIDE_DEPTH_BIAS = 0.001;

varying flat float top_face;

void vertex() {
	top_face = NORMAL.y;
	vec4 view = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
	float bias = top_face > 0.5 ? GRASS_DEPTH_BIAS : SIDE_DEPTH_BIAS;
	view.xyz -= normalize(view.xyz) * bias;
	POSITION = PROJECTION_MATRIX * view;
}

void fragment() {
	bool is_top = top_face > 0.5;
	vec2 edge = min(UV, UV2 - UV);
	if (!is_top) {
		edge.y = UV2.y - UV.y;
	}
	vec2 width = vec2(is_top ? TOP_WIDTH : SIDE_WIDTH);
	vec2 feather = 0.5 * fwidth(UV);
	vec2 coverage = 1.0 - smoothstep(width - feather, width + feather, edge);
	vec4 color = is_top ? vec4(border_color, 1.0) : side_color;
	ALBEDO = color.rgb;
	ALPHA = max(coverage.x, coverage.y) * color.a;
}
