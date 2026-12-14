shader_type canvas_item;
render_mode world_vertex_coords;

uniform float surface_y = 288.0;
uniform float tile_height : hint_range(1.0, 256.0, 1.0) = 24.0;
uniform float dimming_per_row : hint_range(0.0, 1.0) = 0.25;
uniform float minimum_brightness : hint_range(0.0, 1.0) = 0.35;

varying float depth_in_tiles;

void vertex() {
	depth_in_tiles = (VERTEX.y - surface_y) / tile_height;
}

void fragment() {
	float row = max(floor(depth_in_tiles), 0.0);
	COLOR.rgb *= max(1.0 - row * dimming_per_row, minimum_brightness);
}
