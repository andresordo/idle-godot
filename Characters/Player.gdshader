shader_type spatial;
render_mode specular_disabled, ambient_light_disabled;
stencil_mode write, 1;

#include "CharacterBody.gdshaderinc"

uniform vec3 fill_color : source_color = vec3(0.69, 0.83, 1.0);
uniform float fill_energy = 0.74;

void fragment() {
	ALBEDO = body_albedo(UV);
	EMISSION = ALBEDO * fill_color * fill_energy;
}
