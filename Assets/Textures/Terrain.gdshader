shader_type spatial;
render_mode specular_disabled;

uniform sampler2DArray tiles : source_color, filter_nearest_mipmap, repeat_disable;

const int GRASS = 0;
const int DIRT = 1;
const int STONE = 2;
const int SAND = 3;
const float TEXELS_PER_BLOCK = 16.0;

varying float side_depth;

void vertex() {
	side_depth = (1.0 - abs(NORMAL.y)) * UV.y;
}

void fragment() {
	int layer = int(round(UV2.x));
	if (UV2.y > 0.5 && UV.y < 3.0 / TEXELS_PER_BLOCK) {
		layer = GRASS;
	}

	vec4 texel = texture(tiles, vec3(UV, float(layer)));
	ALPHA = texel.a;
	ALPHA_SCISSOR_THRESHOLD = 0.5;

	vec3 color = texel.rgb;
	if (layer == GRASS) {
		color *= vec3(0.64, 0.84, 1.01);
	} else if (layer == DIRT) {
		color *= vec3(1.05, 0.96, 1.07);
	} else if (layer == STONE) {
		color *= vec3(0.76, 0.85, 1.02);
	} else if (layer == SAND) {
		color *= vec3(0.78, 0.76, 0.81);
	}

	ALBEDO = color * mix(vec3(1.0), vec3(0.79, 0.8, 0.84), side_depth);
}
