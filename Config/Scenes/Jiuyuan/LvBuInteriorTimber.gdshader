shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

// 吕布家室内做旧木构梁柱/护墙板/古石基通用着色器：彻底消除纯色块塑料感，呈现风化木纹、竖板拼接缝、磨白棱边与水渍暗底。
uniform vec3 base_color : source_color = vec3(0.29, 0.21, 0.15);
uniform vec3 worn_color : source_color = vec3(0.45, 0.36, 0.27);
uniform vec3 grime_color : source_color = vec3(0.16, 0.12, 0.09);
uniform float is_stone = 0.0;
uniform float plank_grooves = 0.0;

varying vec3 world_pos;
varying vec3 world_nrm;

float hash21(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 34.5);
    return fract(p.x * p.y);
}

float vnoise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(
        mix(hash21(i), hash21(i + vec2(1.0, 0.0)), f.x),
        mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), f.x),
        f.y
    );
}

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    world_nrm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

void fragment() {
    vec2 uv_p = abs(world_nrm.y) > 0.65
        ? world_pos.xz
        : (abs(world_nrm.x) > 0.5 ? world_pos.zy : world_pos.xy);

    float mottle = vnoise(uv_p * 1.4 + vec2(1.9, 3.2));
    float fine = vnoise(uv_p * 12.0);
    float grain;
    if (is_stone > 0.5) {
        // 风化石础颗粒与苔尘斑点
        float chip = vnoise(uv_p * 5.2);
        grain = 0.55 * mottle + 0.30 * chip + 0.15 * fine;
    } else {
        // 老木纵向木纹与岁月风化泛灰
        float streak = 0.5 + 0.5 * sin(uv_p.x * 16.0 + vnoise(uv_p * 2.6) * 5.0);
        float streak_v = 0.5 + 0.5 * sin(uv_p.y * 16.0 + vnoise(uv_p * 2.6) * 5.0);
        float dir_grain = abs(world_nrm.y) > 0.65 ? streak : mix(streak_v, streak, 0.45);
        grain = 0.50 * dir_grain + 0.32 * mottle + 0.18 * fine;
    }

    vec3 col = mix(base_color, worn_color, smoothstep(0.32, 0.85, grain) * 0.65);

    // 二楼南廊护墙板竖向拼板墨缝
    if (plank_grooves > 0.5) {
        float px = fract((uv_p.x + 10.0) * 4.5);
        float groove = smoothstep(0.0, 0.09, min(px, 1.0 - px));
        col = mix(grime_color, col, groove);
    }

    // 底部接地污垢暗晕 + 顶面轻微落灰磨损
    float base_ao = smoothstep(0.0, 0.38, max(0.0, world_pos.y));
    col = mix(grime_color, col, 0.55 + 0.45 * base_ao);
    if (world_nrm.y > 0.65) {
        col = mix(col, worn_color, 0.18 * mottle);
    }

    // 宣纸微颗粒 + 古画低饱和质感
    col *= (0.93 + 0.12 * fine);
    float luma = dot(col, vec3(0.299, 0.587, 0.114));
    col = mix(col, vec3(luma), 0.15);

    ALBEDO = col;
    ROUGHNESS = is_stone > 0.5 ? 0.96 : 0.91;
    SPECULAR = 0.06;
}
