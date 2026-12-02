shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, depth_draw_never, shadows_disabled;

// Three feathered ribbon layers keep a hot red core inside a saturated red discharge.
// COLOR.r selects halo / body / core; COLOR.a carries the short discharge envelope.
uniform vec3 halo_color : source_color = vec3(0.62,0.006,0.025);
uniform vec3 body_color : source_color = vec3(0.96,0.012,0.035);
uniform vec3 core_color : source_color = vec3(1.0,0.36,0.28);
uniform vec3 layer_emission = vec3(0.65,1.25,2.0);
uniform float edge_power = 0.85;

void fragment() {
    float to_body = clamp(COLOR.r*2.0,0.0,1.0);
    float to_core = clamp(COLOR.r*2.0-1.0,0.0,1.0);
    vec3 color = mix(mix(halo_color,body_color,to_body),core_color,to_core);
    float emission = mix(mix(layer_emission.x,layer_emission.y,to_body),layer_emission.z,to_core);
    float feather = pow(max(1.0-abs(UV.x*2.0-1.0),0.0),edge_power);
    ALBEDO = color;
    EMISSION = color*emission;
    ALPHA = COLOR.a*feather;
}
