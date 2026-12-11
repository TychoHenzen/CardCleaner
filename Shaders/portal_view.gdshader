shader_type spatial;
// The surface of an open doorway. It shows the picture its DoorwayView rendered from where the viewer will stand on
// the far side, read at this pixel's own screen position, so the far side lines up with the viewer's eye from any
// angle. The picture is linear HDR with no tonemapping, so it is written as it is and the screen tonemaps it once.
// No fog here: the picture already holds the far side's fog.
render_mode unshaded, cull_back, fog_disabled;

uniform sampler2D view_texture : hint_default_black, filter_linear, repeat_disable;

void fragment() {
	ALBEDO = texture(view_texture, SCREEN_UV).rgb;
}
