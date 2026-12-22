shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform vec4 rock_base_color : source_color = vec4(0.36, 0.38, 0.35, 1.0);
uniform vec4 rock_top_color : source_color = vec4(0.45, 0.52, 0.38, 1.0);
uniform float rock_top_amount : hint_range(0.0, 1.0) = 0.25;

varying vec3 v_world_pos;
varying vec3 v_world_normal;

void vertex() {
    v_world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    v_world_normal = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

float hash12(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

float smooth_noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    return mix(
        mix(hash12(i), hash12(i + vec2(1.0, 0.0)), u.x),
        mix(hash12(i + vec2(0.0, 1.0)), hash12(i + vec2(1.0, 1.0)), u.x),
        u.y);
}

void fragment() {
    float strata = smooth_noise(vec2(v_world_pos.x * 0.8 + v_world_pos.z * 0.6, v_world_pos.y * 3.4));
    float grain = (smooth_noise(v_world_pos.xz * 4.2 + vec2(v_world_pos.y * 2.1, 0.0)) - 0.5) * 0.14;
    vec3 rock_col = rock_base_color.rgb * (0.86 + strata * 0.26) + grain;

    float up = clamp(v_world_normal.y, 0.0, 1.0);
    float top_mask = smoothstep(0.50, 0.84, up + (strata - 0.5) * 0.22) * rock_top_amount;
    ALBEDO = clamp(mix(rock_col, rock_top_color.rgb, top_mask), 0.0, 1.0);
    ROUGHNESS = mix(0.92, 0.72, top_mask);
    SPECULAR = 0.20;
}
