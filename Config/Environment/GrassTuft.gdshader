shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx, cull_disabled;

uniform vec4 base_color : source_color = vec4(0.26, 0.44, 0.20, 1.0);
uniform vec4 tip_color : source_color = vec4(0.56, 0.72, 0.34, 1.0);
uniform float wind_strength = 0.085;
uniform float wind_speed = 2.1;

varying float v_tip;

void vertex() {
    vec4 wp = MODEL_MATRIX * vec4(VERTEX, 1.0);
    float tip = clamp(COLOR.r, 0.0, 1.0);
    v_tip = tip;
    float sway_weight = tip * tip;
    float phase = wp.x * 0.45 + wp.z * 0.37;
    float gust = sin(TIME * wind_speed + phase) * 0.70 + sin(TIME * (wind_speed * 1.63) + phase * 1.9) * 0.30;
    VERTEX.x += gust * wind_strength * sway_weight;
    VERTEX.z += cos(TIME * (wind_speed * 0.85) + phase * 1.3) * (wind_strength * 0.55) * sway_weight;
}

void fragment() {
    vec3 col = mix(base_color.rgb, tip_color.rgb, smoothstep(0.08, 0.95, v_tip));
    ALBEDO = col;
    ROUGHNESS = mix(0.92, 0.74, v_tip);
    SPECULAR = 0.14;
}
