shader_type canvas_item;

uniform float warmth : hint_range(0.0, 0.5, 0.01) = 0.12;
uniform float haze : hint_range(0.0, 0.5, 0.01) = 0.08;
uniform float sunlight_intensity : hint_range(0.0, 0.5, 0.01) = 0.31;
uniform float sunlight_angle : hint_range(0.0, 90.0, 1.0) = 45.0;
uniform float sunlight_speed : hint_range(0.0, 0.2, 0.01) = 0.03;
uniform float bloom_intensity : hint_range(0.0, 1.0, 0.01) = 0.12;
uniform float speck_density : hint_range(0.0, 1.0, 0.01) = 0.45;
uniform float scanline_intensity : hint_range(0.0, 0.25, 0.01) = 0.04;
uniform float vignette_intensity : hint_range(0.0, 1.0, 0.01) = 0.08;

float luminance(vec3 color) {
	return dot(color, vec3(0.2126, 0.7152, 0.0722));
}

vec3 grade(vec3 color, float height) {
	float light = luminance(color);
	vec3 tint = mix(vec3(0.06, 0.04, 0.18), vec3(1.6, -0.08, -0.35), light);
	color += warmth * tint * (1.0 - color.r);
	float mist = 1.0 - smoothstep(0.45, 0.95, height);
	return mix(color, vec3(1.0, 0.89, 0.72), haze * mist);
}

float sun_band(float distance_to_center, float half_width) {
	float edge = abs(distance_to_center) - half_width;
	float core = 1.0 - smoothstep(-0.002, 0.002, edge);
	float glow = 1.0 - smoothstep(-0.05, 0.05, edge);
	return mix(core, glow, 0.4);
}

float sunlight(vec2 position) {
	float angle = radians(sunlight_angle);
	float offset = dot(position, vec2(cos(angle), sin(angle)));
	float phase = TIME * TAU * sunlight_speed;
	float drift = 0.012 * sin(phase);
	float main_ray = sun_band(offset - 0.16 - drift, 0.10);
	float side_ray = sun_band(offset + 0.23 + drift, 0.052);
	float thin_ray = sun_band(offset + 0.012 - drift, 0.012);
	float far_ray = sun_band(offset - 0.38 + drift, 0.065);
	return main_ray + 0.55 * side_ray + 0.35 * thin_ray + 0.7 * far_ray;
}

vec3 highlights(vec3 color) {
	return color * smoothstep(0.72, 0.98, luminance(color));
}

float light_specks(vec2 pixel) {
	float cell_size = 56.0;
	vec2 cell = floor(pixel / cell_size) + 1.0;
	vec3 seed = fract(cell.xyx * vec3(0.1031, 0.1030, 0.0973));
	seed += dot(seed, seed.yxz + 33.33);
	vec3 random = fract((seed.xxy + seed.yzz) * seed.zyx);
	if (random.z >= speck_density) {
		return 0.0;
	}

	float phase = TAU * (TIME * 0.08 + random.z);
	vec2 drift = vec2(4.0 * sin(phase), 6.0 * cos(phase));
	vec2 center = 8.0 + random.xy * (cell_size - 16.0) + drift;
	vec2 delta = abs(mod(pixel, cell_size) - floor(center));
	float radius = delta.x + delta.y;
	float pulse = 0.5 + 0.5 * sin(phase * 2.0 + random.x * TAU);
	float core = 1.0 - step(1.0, radius);
	float sparkle = (1.0 - step(2.0, radius)) * smoothstep(0.9, 1.0, pulse);
	return pulse * max(core, 0.55 * sparkle);
}

void fragment() {
	vec2 pixel = floor(UV / TEXTURE_PIXEL_SIZE);
	vec2 uv = (pixel + 0.5) * TEXTURE_PIXEL_SIZE;
	vec3 color = grade(COLOR.rgb, uv.y);
	vec2 position = (uv - 0.5) * TEXTURE_PIXEL_SIZE.x / TEXTURE_PIXEL_SIZE;
	float rays = sunlight(position) * sunlight_intensity;
	float light = luminance(color);
	vec3 sunlight_color = vec3(1.0, 0.76, 0.16);
	color += rays * sunlight_color * (0.3 + 1.6 * light) * (1.0 - color);

	if (bloom_intensity > 0.0) {
		vec2 horizontal = vec2(TEXTURE_PIXEL_SIZE.x, 0.0);
		vec2 vertical = vec2(0.0, TEXTURE_PIXEL_SIZE.y);
		vec3 glow = highlights(texture(TEXTURE, uv + horizontal).rgb);
		glow += highlights(texture(TEXTURE, uv - horizontal).rgb);
		glow += highlights(texture(TEXTURE, uv + vertical).rgb);
		glow += highlights(texture(TEXTURE, uv - vertical).rgb);
		color += glow * 0.25 * bloom_intensity * sunlight_color * (1.0 - color);
	}
	color = mix(color, vec3(1.0, 0.97, 0.74), light_specks(pixel));
	color *= 1.0 - scanline_intensity * mod(pixel.y, 2.0);
	vec2 edge = uv * 2.0 - 1.0;
	color *= 1.0 - vignette_intensity * smoothstep(0.25, 2.0, dot(edge, edge));
	COLOR.rgb = color;
}
