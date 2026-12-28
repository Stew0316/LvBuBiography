shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

// 吕布家室内做旧斑驳脱皮泥墙着色器：褪色古灰皮、不规则剥落露底土斑块、潮气水渍线、细枝裂纹与水墨墙脚暗晕。
uniform vec3 plaster_pale : source_color = vec3(0.73, 0.68, 0.58);
uniform vec3 plaster_ochre : source_color = vec3(0.53, 0.45, 0.34);
uniform vec3 raw_mud_under : source_color = vec3(0.39, 0.31, 0.23);
uniform vec3 crack_ink : source_color = vec3(0.16, 0.12, 0.09);
uniform float wall_height_ref = 3.2;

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

float fbm(vec2 p) {
    float v = 0.0;
    float a = 0.52;
    for (int i = 0; i < 4; i++) {
        v += a * vnoise(p);
        p = p * 2.07 + vec2(13.1, 7.7);
        a *= 0.5;
    }
    return v;
}

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
    world_nrm = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

void fragment() {
    vec2 uv_wall = abs(world_nrm.x) > 0.5
        ? vec2(world_pos.z, world_pos.y)
        : vec2(world_pos.x, world_pos.y);

    float h = max(0.0, world_pos.y);
    float big_wash = fbm(uv_wall * 0.45 + vec2(2.3, 1.1));
    float stain_wash = fbm(uv_wall * 0.92 + vec2(6.7, 3.4));
    float fine_grit = fbm(uv_wall * 4.2 + vec2(7.1, 4.9));
    float paper_tooth = vnoise(uv_wall * 20.0);

    // 概念图标志性“局部灰皮剥落露底土”斑块 + 斑块边缘墨线晕染！
    float peel_field = fbm(uv_wall * 0.72 + vec2(14.2, 5.1)) + (1.0 - smoothstep(0.0, 1.35, h)) * 0.14;
    float peel_mask = smoothstep(0.60, 0.67, peel_field);
    float peel_rim = smoothstep(0.56, 0.61, peel_field) * (1.0 - smoothstep(0.62, 0.68, peel_field));

    // 墙脚潮气水渍线（高度不规则起伏）
    float tide_h = 0.42 + 0.55 * big_wash;
    float damp_mask = (1.0 - smoothstep(tide_h * 0.35, tide_h, h)) * 0.68;

    // 细枝状干裂泥纹
    float crack_a = 1.0 - smoothstep(0.005, 0.022, abs(fbm(uv_wall * 1.55) - 0.50));
    float crack_b = 1.0 - smoothstep(0.004, 0.016, abs(fbm(uv_wall * 3.1 + vec2(4.0, 8.0)) - 0.50));
    float cracks = max(crack_a * 0.85, crack_b * 0.45) * smoothstep(0.35, 0.65, stain_wash);

    vec3 col = mix(plaster_pale, plaster_ochre, smoothstep(0.34, 0.74, big_wash) * 0.68);
    col = mix(col, raw_mud_under, peel_mask * 0.76);
    col = mix(col, raw_mud_under * 0.86, damp_mask * 0.58);
    col = mix(col, crack_ink, peel_rim * 0.42);
    col = mix(col, crack_ink, cracks * 0.34);
    col *= (0.90 + 0.14 * fine_grit) * (0.95 + 0.09 * paper_tooth);

    // 墙脚与梁下水墨接触阴影
    float floor_ao = smoothstep(0.0, 0.62, h);
    float top_ao = 1.0 - 0.26 * smoothstep(wall_height_ref - 0.55, wall_height_ref, h);
    col *= mix(0.58, 1.0, floor_ao) * top_ao;

    // 宣纸做旧去饱和微调
    float luma = dot(col, vec3(0.299, 0.587, 0.114));
    col = mix(col, vec3(luma), 0.16);

    ALBEDO = col;
    ROUGHNESS = 0.97;
    SPECULAR = 0.03;
}
