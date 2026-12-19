shader_type spatial;
render_mode unshaded, cull_disabled, blend_mix, depth_draw_never;

// 参照 effect/src/fx/ice/blizzard-vortex.js 与 nature/tornado.js 的体积旋风漏斗着色器
uniform vec4 color_deep : source_color = vec4(0.14, 0.30, 0.62, 1.0);
uniform vec4 color_mid : source_color = vec4(0.32, 0.68, 0.94, 1.0);
uniform vec4 color_bright : source_color = vec4(0.86, 0.97, 1.0, 1.0);
uniform float spin_speed = 4.6;
uniform float sway_amp = 0.28;
uniform float opacity = 1.0;
uniform float age = 0.0;

float hash21(vec2 p) {
    p = fract(p * vec2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float vnoise_tile(vec2 p, float period_x) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float x0 = mod(i.x, period_x);
    float x1 = mod(i.x + 1.0, period_x);
    float a = hash21(vec2(x0, i.y));
    float b = hash21(vec2(x1, i.y));
    float c = hash21(vec2(x0, i.y + 1.0));
    float d = hash21(vec2(x1, i.y + 1.0));
    return mix(mix(a, b, f.x), mix(c, d, f.x), f.y);
}

void vertex() {
    float u = UV.y;
    float ph = age * 4.4;
    // 蛇形弯曲轴线（下窄上宽随风摆动，贴合真实龙卷风漏斗形态）
    float sx = (sin(ph - 3.0 * u) * 0.78 + sin(ph * 1.9 + 1.2 - 5.2 * u) * 0.24) * sway_amp * u;
    float sz = (cos(ph * 0.85 - 2.6 * u) * 0.72 + cos(ph * 1.7 - 4.4 * u) * 0.22) * sway_amp * u;
    // 顶部风口微微脉动起伏
    float flare = 1.0 + 0.08 * sin(ph * 2.2 - u * 8.0) * u;
    VERTEX.x = VERTEX.x * flare + sx;
    VERTEX.z = VERTEX.z * flare + sz;
}

void fragment() {
    float u = UV.y;
    float angle = UV.x;
    // 下方转速更快，上方风口略缓（blizzard-vortex 物理角速度渐变）
    float local_spin = age * spin_speed * (1.42 - 0.52 * u);
    vec2 uv_swirl1 = vec2(angle * 4.0 - local_spin + u * 4.4, u * 5.2 - age * 2.1);
    vec2 uv_swirl2 = vec2(angle * 7.0 - local_spin * 1.4 + u * 7.6, u * 8.5 - age * 3.1);

    float n1 = vnoise_tile(uv_swirl1, 4.0);
    float n2 = vnoise_tile(uv_swirl2, 7.0);
    float bands_main = sin((angle * 6.2831853 * 3.0) - local_spin * 4.6 + u * 18.0 + n1 * 2.6) * 0.5 + 0.5;
    float bands_fine = sin((angle * 6.2831853 * 5.0) - local_spin * 6.2 + u * 27.0 + n2 * 2.2) * 0.5 + 0.5;
    float streaks = pow(clamp(bands_main * 0.58 + bands_fine * 0.34 + n2 * 0.38, 0.0, 1.0), 1.85);

    // 菲涅耳边缘增厚感（边缘看穿空气层更厚，中心透出深冷蓝喉管）
    float ndv = abs(dot(normalize(NORMAL), normalize(VIEW)));
    float rim = pow(clamp(1.0 - ndv, 0.0, 1.0), 1.55);

    // 底部尖端与顶部云口自然羽化消隐，绝无生硬切边或平底光圈
    float foot_fade = smoothstep(0.0, 0.09, u);
    float top_fade = smoothstep(1.0, 0.72, u);
    float crown_mist = smoothstep(0.55, 0.84, u) * smoothstep(1.0, 0.80, u) * (0.35 + 0.65 * n1);
    float shell = (0.12 + 0.48 * rim + 0.40 * streaks + 0.24 * crown_mist) * foot_fade * top_fade;

    vec3 col = mix(color_deep.rgb, color_mid.rgb, clamp(n1 * 0.60 + rim * 0.55 + crown_mist * 0.35, 0.0, 1.0));
    col = mix(col, color_bright.rgb, clamp(pow(streaks, 1.65) * 0.88 + rim * 0.38, 0.0, 1.0));

    ALBEDO = col;
    ALPHA = clamp(shell * opacity, 0.0, 0.88);
}
