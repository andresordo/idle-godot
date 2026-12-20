shader_type spatial;
render_mode specular_disabled;

uniform vec4 water_color : source_color = vec4(0.22, 0.62, 0.79, 0.18);
uniform vec4 shore_color : source_color = vec4(0.36, 0.73, 0.84, 0.32);
uniform vec4 foam_color : source_color = vec4(0.72, 0.91, 0.96, 0.51);

const float TEXEL = 1.0 / 16.0;
const float MAX_WIDTH = 1.25 * TEXEL;
const float SEGMENT_LENGTH = 2.0 * TEXEL;

varying vec2 water_position;

void vertex() {
	water_position = VERTEX.xz;
}

void fragment() {
	vec4 distances = vec4(UV, 1.0 - UV) + (1.0 - COLOR);
	vec2 edge = min(distances.xy, distances.zw);
	float inset = min(edge.x, edge.y);
	vec2 corner = min(UV, 1.0 - UV);
	if (UV2.x > 0.5) {
		inset = min(inset, max(corner.x, corner.y));
	}

	vec2 pixel = fwidth(UV);
	float feather = 0.5 * max(pixel.x, pixel.y);
	vec4 color = water_color;
	if (inset < MAX_WIDTH + feather) {
		vec2 segment = round(water_position / SEGMENT_LENGTH) * SEGMENT_LENGTH;
		float swell = sin(dot(segment, vec2(2.1, 1.7)) - TIME * TAU / 4.0);
		float ripple = sin(dot(segment, vec2(-4.3, 5.1)) - TIME * TAU / 6.4);
		float wave = 0.5 + 0.3 * swell + 0.2 * ripple;
		float crest = smoothstep(0.6, 0.97, wave);
		float width = mix(0.85 * TEXEL, MAX_WIDTH, crest);
		float border = 1.0 - smoothstep(width - feather, width + feather, inset);
		vec4 rim = mix(shore_color, foam_color, crest);
		color = mix(water_color, rim, border * smoothstep(0.05, 0.5, wave));
	}
	ALBEDO = color.rgb;
	ALPHA = color.a;
}
