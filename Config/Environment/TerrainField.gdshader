shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform vec4 flat_color : source_color = vec4(0.40, 0.39, 0.34, 1.0);
uniform vec4 slope_color : source_color = vec4(0.32, 0.34, 0.31, 1.0);
uniform vec4 valley_color : source_color = vec4(0.26, 0.29, 0.27, 1.0);
uniform float snow_amount : hint_range(0.0, 1.0) = 0.0;

varying vec3 v_world_pos;
varying vec3 v_world_normal;

void vertex() {
    vec4 wp = MODEL_MATRIX * vec4(VERTEX, 1.0);
    v_world_pos = wp.xyz;
    v_world_normal = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float value_noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, u.x), mix(c, d, u.x), u.y);
}

void fragment() {
    float n1 = value_noise(v_world_pos.xz * 0.45);
    float n2 = value_noise(v_world_pos.xz * 1.65);
    float grain = (n1 * 0.65 + n2 * 0.35 - 0.5) * 0.09;

    float up_dot = clamp(v_world_normal.y, 0.0, 1.0);
    float slope_mask = smoothstep(0.95, 0.80, up_dot);
    float valley_mask = smoothstep(-0.15, -1.25, v_world_pos.y);

    vec3 base_col = mix(flat_color.rgb, valley_color.rgb, valley_mask);
    base_col = mix(base_col, slope_color.rgb, slope_mask);
    base_col = mix(base_col, vec3(0.88, 0.92, 0.97), snow_amount * (1.0 - slope_mask * 0.60));

    ALBEDO = clamp(base_col + grain, 0.0, 1.0);
    ROUGHNESS = mix(0.88, 0.62, snow_amount);
}
