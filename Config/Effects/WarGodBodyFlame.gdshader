shader_type spatial;
render_mode unshaded, blend_mix, cull_back, depth_draw_never, shadows_disabled;
uniform float effect_time = 0.0;
uniform float intensity = 0.0;
uniform float shell_offset = 0.018;
uniform vec3 shadow_color : source_color = vec3(0.018,0.008,0.014);
varying vec3 skin_position;

void vertex() {
    skin_position = VERTEX;
    VERTEX += NORMAL * shell_offset;
}
void fragment() {
    float rim = pow(1.0 - clamp(dot(normalize(NORMAL),normalize(VIEW)),0.0,1.0),2.2);
    float flow = sin(skin_position.y*34.0-effect_time*8.0+sin(skin_position.x*19.0)*2.0);
    float smoke = rim*(0.7+0.3*flow);
    ALBEDO = shadow_color;
    EMISSION = vec3(0.0);
    ALPHA = smoke*0.32*intensity;
}
