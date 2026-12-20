shader_type spatial;
render_mode specular_disabled;

#include "CharacterBody.gdshaderinc"

void fragment() {
	ALBEDO = body_albedo(UV);
}
