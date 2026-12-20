shader_type spatial;
render_mode specular_disabled;

uniform sampler2DArray tiles : source_color, filter_nearest_mipmap, repeat_disable;

const int GRASS = 0;
const int DIRT = 1;
const int STONE = 2;
const int SAND = 3;
const int PATH = 7;
const int OAK_LEAVES = 9;
const float TEXELS_PER_BLOCK = 16.0;
const vec3 SIDE_TINT = vec3(0.895, 0.9, 0.92);

varying flat vec3 face_tint;

void vertex() {
	face_tint = mix(SIDE_TINT, vec3(1.0), abs(NORMAL.y));
}

void fragment() {
	int layer = int(round(UV2.x));
	if (UV2.y > 0.5 && UV.y < 3.0 / TEXELS_PER_BLOCK) {
		layer = GRASS;
	}

	vec3 coordinates = vec3(UV, float(layer));
	vec4 texel = UV2.y < -0.5
		? textureLod(tiles, coordinates, log2(TEXELS_PER_BLOCK))
		: texture(tiles, coordinates);
	ALPHA = texel.a;
	ALPHA_SCISSOR_THRESHOLD = 0.5;

	vec3 color = texel.rgb;
	if (layer == GRASS) {
		color *= vec3(0.51, 0.79, 1.05);
	} else if (layer == DIRT) {
		color *= vec3(1.05, 0.96, 1.07);
	} else if (layer == STONE) {
		color *= vec3(0.58, 0.8, 1.15);
	} else if (layer == SAND) {
		color *= vec3(0.62, 0.66, 0.77);
	} else if (layer == PATH) {
		color *= vec3(0.7, 0.7, 1.04);
	} else if (layer == OAK_LEAVES) {
		color *= vec3(0.81, 0.93, 1.15);
	}

	ALBEDO = color * face_tint;
}
