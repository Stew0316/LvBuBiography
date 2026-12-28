shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

// 吕布家室内做旧老木板地板着色器：褪色灰褐老木、不均匀尘土磨损路径、木节裂纹、深墨板缝与厚重墙角水墨暗晕。
uniform vec2 room_half_size = vec2(7.2, 5.0);
uniform float plank_width = 0.42;
uniform float plank_length = 3.1;
uniform vec3 wood_faded : source_color = vec3(0.41, 0.32, 0.23);
uniform vec3 wood_weathered : source_color = vec3(0.24, 0.18, 0.13);
uniform vec3 wood_dust : source_color = vec3(0.50, 0.43, 0.34);
uniform vec3 seam_ink : source_color = vec3(0.05, 0.035, 0.025);
uniform vec3 warm_pool_pos = vec3(0.45, 0.0, 0.35);
uniform float warm_pool_strength = 0.09;

varying vec3 world_pos;

float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float vnoise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + vec2(1.0, 0.0));
    float c = hash21(i + vec2(0.0, 1.0));
    float d = hash21(i + vec2(1.0, 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

float fbm(vec2 p) {
    float v = 0.0;
    float a = 0.52;
    for (int i = 0; i < 4; i++) {
        v += a * vnoise(p);
        p = p * 2.05 + vec2(11.3, 5.7);
        a *= 0.5;
    }
    return v;
}

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    // 沿 X 方向铺设的做旧汉代宽木板
    float row_f = (world_pos.z + 12.0) / plank_width;
    float row_id = floor(row_f);
    float row_v = fract(row_f);

    float row_shift = hash21(vec2(row_id, 3.7)) * plank_length;
    float col_f = (world_pos.x + 20.0 + row_shift) / plank_length;
    float col_id = floor(col_f);
    float col_u = fract(col_f);

    float plank_rand = hash21(vec2(row_id * 13.1, col_id * 7.3));
    float plank_age = hash21(vec2(col_id * 5.7, row_id * 19.3));

    // 老木拉丝年轮、局部深色木节与微裂划痕
    float grain_warp = fbm(vec2(world_pos.x * 1.15 + plank_rand * 9.0, world_pos.z * 6.5)) * 1.8;
    float grain_lines = 0.5 + 0.5 * sin(row_v * 20.0 + grain_warp * 5.5);
    float scratch = smoothstep(0.76, 0.94, vnoise(vec2(world_pos.x * 3.8, world_pos.z * 38.0)));
    float knot_n = vnoise(vec2(world_pos.x * 1.6 + plank_rand * 5.0, row_id * 3.1));
    float knot_dark = smoothstep(0.78, 0.93, knot_n) * (1.0 - abs(row_v - 0.5) * 2.0);

    // 大片不均匀水墨踩踏泛白尘土与暗褐污渍（做旧核心！）
    float dust_patch = smoothstep(0.45, 0.80, fbm(world_pos.xz * 0.42 + vec2(3.1, 1.7)));
    float grime_patch = smoothstep(0.50, 0.82, fbm(world_pos.xz * 0.65 + vec2(9.4, 4.2)));
    float paper_tooth = vnoise(world_pos.xz * 18.0);

    vec3 col = mix(wood_weathered, wood_faded, 0.35 + 0.44 * plank_rand + 0.20 * grain_lines);
    // 老木褪色发灰、踩踏尘土与污垢交替
    col = mix(col, wood_dust, dust_patch * 0.24 * plank_age);
    col *= (1.0 - grime_patch * 0.22);
    col *= (1.0 - knot_dark * 0.34);
    col *= (0.93 + 0.10 * paper_tooth);
    col += vec3(0.03, 0.025, 0.018) * scratch;

    // 稍显参差磨损的深墨色木板接缝与端缝
    float seam_wobble = (vnoise(vec2(world_pos.x * 5.0, row_id * 2.3)) - 0.5) * 0.014;
    float seam_z = smoothstep(0.0, 0.068, min(row_v, 1.0 - row_v) + seam_wobble);
    float seam_x = smoothstep(0.0, 0.018, min(col_u, 1.0 - col_u));
    float edge_wear = (1.0 - smoothstep(0.05, 0.16, min(row_v, 1.0 - row_v))) * 0.055;
    col = mix(seam_ink, col + edge_wear, min(seam_z, seam_x));

    // 更沉稳的四周墙脚做旧水墨暗晕
    float dx_wall = room_half_size.x - abs(world_pos.x);
    float dz_wall = room_half_size.y - abs(world_pos.z);
    float wall_ao = smoothstep(0.0, 1.45, dx_wall) * smoothstep(0.0, 1.45, dz_wall);
    col *= mix(0.46, 1.0, wall_ao);

    // 轻微去饱和古画色调 + 中央柔光
    float luma = dot(col, vec3(0.299, 0.587, 0.114));
    col = mix(col, vec3(luma), 0.18);
    float pool = exp(-dot(world_pos.xz - warm_pool_pos.xz, world_pos.xz - warm_pool_pos.xz) * 0.08);
    col *= (1.0 + pool * warm_pool_strength);

    ALBEDO = col;
    ROUGHNESS = mix(0.96, 0.85, paper_tooth * seam_z);
    SPECULAR = 0.06;
}
