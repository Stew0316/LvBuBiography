shader_type spatial;
render_mode unshaded, blend_add, cull_back, depth_draw_never, shadows_disabled;
uniform float effect_time = 0.0;
uniform float intensity = 0.0;
uniform float shell_offset = 0.018;
varying vec3 skin_position;

void vertex() {
    skin_position = VERTEX;
    VERTEX += NORMAL * shell_offset;
}
void fragment() {
    float rim = pow(1.0 - clamp(dot(normalize(NORMAL),normalize(VIEW)),0.0,1.0),2.2);
    float flow = sin(skin_position.y*34.0-effect_time*8.0+sin(skin_position.x*19.0)*2.0);
    float heat = rim*(0.7+0.3*flow);
    vec3 fire = mix(vec3(1.0,0.72,0.015),vec3(1.0,0.96,0.18),smoothstep(0.15,0.8,heat));
    ALBEDO = fire;
    EMISSION = fire*0.85;
    ALPHA = heat*intensity*0.18;
}
