shader_type spatial;
render_mode specular_disabled;

uniform sampler2D body_texture : source_color, filter_linear_mipmap, repeat_disable;
uniform vec3 base_color : source_color = vec3(0.8784314);

vec2 pixel_art_uv(vec2 uv) {
	vec2 size = vec2(textureSize(body_texture, 0));
	vec2 texel = uv * size;
	vec2 edge = floor(texel + 0.5);
	vec2 footprint = clamp(fwidth(texel), vec2(0.0001), vec2(1.0));
	vec2 blend = smoothstep(vec2(-0.5), vec2(0.5), (texel - edge) / footprint);
	return (edge + blend - 0.5) / size;
}

void fragment() {
	vec4 texel = textureGrad(body_texture, pixel_art_uv(UV), dFdx(UV), dFdy(UV));
	ALBEDO = texel.rgb * base_color;
}

void light() {
	float facing = dot(NORMAL, LIGHT);
	float diffuse = 0.32 * smoothstep(-0.1, 0.4, facing);
	float highlight = 0.4 * smoothstep(0.55, 0.85, facing);
	DIFFUSE_LIGHT += LIGHT_COLOR * ATTENUATION * (diffuse + highlight) / PI;
}
