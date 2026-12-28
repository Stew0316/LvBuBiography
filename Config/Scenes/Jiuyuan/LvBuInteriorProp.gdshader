shader_type spatial;
render_mode blend_mix, depth_draw_opaque, cull_back, diffuse_burley, specular_schlick_ggx;

// 吕布家 18 套室内家具/门体做旧水墨材质着色器：1024px 手绘工艺图集 × 顶点色 AO + 顶部微落灰 + 底部接地墨影 + 边缘勾墨微暗。
uniform sampler2D albedo_tex : source_color, filter_linear_mipmap;
uniform float dust_strength = 0.11;
uniform float ink_rim_strength = 0.24;
uniform float desaturate_amount = 0.16;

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
    vec3 tex_col = texture(albedo_tex, UV).rgb;
    vec3 col = tex_col * COLOR.rgb;

    // 纸张水彩微颗粒与世界空间做旧斑驳
    float tooth = vnoise(world_pos.xz * 14.0 + world_pos.y * 9.0);
    float age_mottle = vnoise(world_pos.xz * 1.8 + vec2(world_pos.y * 1.4, 2.7));
    col *= (0.91 + 0.14 * age_mottle) * (0.95 + 0.09 * tooth);

    // 向上表面轻度岁月落尘泛灰（做旧质感关键！）
    float top_dust = smoothstep(0.55, 0.95, world_nrm.y) * dust_strength * (0.6 + 0.4 * age_mottle);
    col = mix(col, vec3(0.54, 0.48, 0.39), top_dust);

    // 接地脚部暗沉阴影
    float foot_ao = smoothstep(-0.02, 0.28, world_pos.y);
    col *= mix(0.68, 1.0, foot_ao);

    // 轻微去饱和古卷调色
    float luma = dot(col, vec3(0.299, 0.587, 0.114));
    col = mix(col, vec3(luma), desaturate_amount);

    // 柔和轮廓墨韵（掠射角微暗勾边，让家具更有手绘体积感）
    float ndv = clamp(abs(dot(normalize(NORMAL), normalize(VIEW))), 0.0, 1.0);
    float rim_ink = pow(1.0 - ndv, 2.6) * ink_rim_strength;
    col = mix(col, col * 0.35, rim_ink);

    ALBEDO = col;
    ROUGHNESS = 0.92;
    SPECULAR = 0.06;
}
