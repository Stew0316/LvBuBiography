shader_type canvas_item;

// 方案 3「赤焰龙髓漩涡星核」（1:1 还原概念图方案 3 + 玄晶球体多层光影）：
// 1. 直接采样以旋眼为正中心的 1:1 概念图手绘赤焰暗金龙髓漩涡（Orb_VortexScheme3.png），叠加球面透镜折射与极微流体呼吸，
//    并由 vortex_angle 驱动每秒数度持续稳健顺旋（360° 无偏心晃动）；
// 2. 1:1 复刻概念图 3D 透明双峰波浪熔金弯月液面（前波峰 + 后透视曲面 + 暗红微光烟雾空腔）；
// 3. 1:1 复刻概念图玄晶球体光影：10~11 点钟弧面双格窗景高光、内沿厚玻璃暗红焦散折射环与内框深度暗角；
// 4. 随剩余口数（fill_level）按比例下降液面、柔和收敛并渐次黯淡，喝干时彻底归于死寂黑曜玻璃腔。
uniform sampler2D vortex_tex : filter_linear, repeat_disable;
uniform float fill_level : hint_range(0.0, 1.0) = 1.0;
uniform float wave_time = 0.0;
uniform float motion_strength : hint_range(0.0, 1.0) = 0.0;
uniform float drink_age = 10.0;
uniform float vortex_angle = 0.0;

uniform vec4 empty_top : source_color = vec4(0.032, 0.011, 0.014, 1.0);
uniform vec4 empty_glow : source_color = vec4(0.185, 0.032, 0.024, 1.0);
uniform vec4 abyss_dark : source_color = vec4(0.048, 0.008, 0.010, 1.0);
uniform vec4 ruby_caustic : source_color = vec4(0.68, 0.14, 0.06, 1.0);
uniform vec4 amber_surface : source_color = vec4(0.86, 0.46, 0.16, 1.0);
uniform vec4 meniscus_gold : source_color = vec4(1.0, 0.87, 0.56, 1.0);
uniform vec4 glass_window : source_color = vec4(1.0, 0.96, 0.90, 1.0);

const int SPARK_COUNT = 8;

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

// 计算概念图同款柔缓 S 形波浪液面（随奔跑倾斜、饮用激荡并实时反映剩余口数）
float surface_at(float x, float phase_off) {
    float fill = clamp(fill_level, 0.0, 1.0);
    // 满瓶时液面位于顶部约 23% 处，与概念图 1:1 契合，完整呈现上方暗烟晶穹、10~11 点窗景反光与 3D 熔金波面
    float base_y = mix(0.955, 0.235, fill);
    float idle_amp = mix(0.020, 0.036, motion_strength);
    float w1 = sin((x - 0.18) * 6.4 + wave_time * 2.1 + phase_off) * idle_amp;
    float w2 = sin(x * 11.8 - wave_time * 1.55 + phase_off * 1.4) * (idle_amp * 0.34);
    float tilt = (x - 0.5) * sin(wave_time * 1.9 + phase_off * 0.4) * 0.12 * motion_strength;
    float rebound = 0.026 * sin(drink_age * 13.5) * exp(-drink_age * 3.4);
    return base_y + w1 + w2 + tilt + rebound;
}

void fragment() {
    vec2 p = (UV - vec2(0.5)) * 2.0;
    float dist = length(p);
    float circle_alpha = 1.0 - smoothstep(0.965, 0.998, dist);
    if (circle_alpha <= 0.001) {
        discard;
    }

    float fill = clamp(fill_level, 0.0, 1.0);
    float has_liq = step(0.002, fill);
    float power = pow(fill, 0.82);

    // 前后双层液面曲线：在球面弧度作用下形成概念图同款 3D 透明椭圆水带
    float x_arch = (1.0 - clamp(p.x * p.x, 0.0, 1.0));
    float surf_front = surface_at(UV.x, 0.0);
    float surf_back = surface_at(UV.x, 2.35) - (0.022 + 0.020 * x_arch) * (0.35 + 0.65 * fill);

    float in_front = smoothstep(surf_front - 0.009, surf_front + 0.009, UV.y) * has_liq;
    float in_back = smoothstep(surf_back - 0.011, surf_back + 0.011, UV.y) * has_liq;
    float ribbon = clamp(in_back - in_front, 0.0, 1.0);

    // 1. 顶部暗红烟雾玄晶空腔（上方暗墨红，靠近液面透出微弱赤红蒸汽暖光，空瓶归于死寂黑曜）
    float dome_grad = clamp(1.0 - length(p - vec2(0.05, 0.10)) * 0.68, 0.0, 1.0);
    float vapor_n = vnoise(p * 4.2 + vec2(wave_time * 0.18, -wave_time * 0.24));
    float above_liq_glow = exp(-max(0.0, surf_front - UV.y) * 5.2) * (0.45 + 0.55 * vapor_n) * power;
    vec3 col = mix(empty_top.rgb, empty_glow.rgb, clamp(dome_grad * 0.42 * power + above_liq_glow * 0.65, 0.0, 1.0));

    // 2. 1:1 概念图手绘赤焰龙髓漩涡（以旋眼为轴 360° 零晃动持续顺旋 + 球面微凸透镜折射 + 极轻微流体呼吸）
    if (in_back > 0.001) {
        // 满水位时旋眼略居球心偏下（与概念图构图 1:1 一致），低水位时自然随液潭下沉
        float settle_y = fill > 0.55 ? 0.10 : mix(0.28, 0.10, clamp(fill / 0.55, 0.0, 1.0));
        vec2 q = p - vec2(0.02, settle_y);

        // 球面厚玻璃透镜微折射
        float r_q = length(q);
        vec2 q_lens = q * (0.94 + 0.075 * r_q * r_q);

        // 施加每秒数度的持续顺时针旋转（沿旋臂自然旋入方向转动，丝滑无偏心）
        float ca = cos(vortex_angle);
        float sa = sin(vortex_angle);
        vec2 qr = vec2(q_lens.x * ca + q_lens.y * sa, -q_lens.x * sa + q_lens.y * ca);

        // 随余量减少柔和收敛（匹配以旋眼为中心的 0.84 采样尺度）
        float v_scale = mix(1.24, 1.04, fill);
        vec2 qs = qr * v_scale;

        // 极克制的液态微颤（±0.0045 UV），赋予活水微动感同时 100% 保留手绘赤金丝缕笔触
        float shimmer_t = wave_time * 0.42;
        float sx = (vnoise(qs * 4.6 + vec2(shimmer_t, -shimmer_t * 0.6)) - 0.5) * 0.009;
        float sy = (vnoise(qs * 4.6 + vec2(-shimmer_t * 0.7, shimmer_t) + 7.1) - 0.5) * 0.009;
        vec2 tex_uv = clamp(qs * 0.5 + vec2(0.5) + vec2(sx, sy), vec2(0.02), vec2(0.98));

        vec3 art_col = texture(vortex_tex, tex_uv).rgb;

        // 适度对比度与温润脉动呼吸，并按剩余口数等比黯淡至死寂深渊
        float breath = 0.95 + 0.05 * sin(wave_time * 1.85);
        vec3 liq_col = mix(abyss_dark.rgb, art_col * (1.06 * breath), clamp(0.10 + 0.90 * power, 0.0, 1.0));
        // 液面下方靠近顶沿微提暗红暖透感
        float near_surf = exp(-max(0.0, UV.y - surf_front) * 6.5) * power;
        liq_col += vec3(0.08, 0.022, 0.006) * near_surf;

        // 3D 后层液面透视半透明水带（概念图顶部的琥珀半透液体折面）
        if (ribbon > 0.001) {
            float rib_n = vnoise(vec2(UV.x * 14.0 + wave_time * 0.8, UV.y * 10.0));
            vec3 surf_tint = mix(liq_col * 0.72, amber_surface.rgb, (0.34 + 0.24 * rib_n) * (0.28 + 0.72 * power));
            col = mix(col, surf_tint, ribbon * 0.90);
        }

        col = mix(col, liq_col, in_front);

        // 极细腻流金微星点（随漩涡同向持续慢旋，衬托星核纵深）
        for (int i = 0; i < SPARK_COUNT; i++) {
            float seed = float(i);
            float ang = seed * 2.39996 + vortex_angle;
            float sr = 0.16 + fract(seed * 0.413) * 0.56;
            vec2 sp = vec2(cos(ang), sin(ang)) * sr + vec2(0.02, settle_y);
            float sd = length(p - sp);
            float tw = 0.45 + 0.55 * sin(wave_time * (2.0 + mod(seed, 3.0) * 0.6) + seed * 4.1);
            float dot_hi = exp(-pow(sd / 0.013, 2.0)) * tw * power * in_front;
            col += meniscus_gold.rgb * dot_hi * 0.55;
        }
    }

    // 3. 1:1 概念图立体双峰熔金液面高光边（前浪尖流金锋线 + 后沿柔和金辉）
    if (has_liq > 0.5) {
        float d_front = abs(UV.y - surf_front);
        float d_back = abs(UV.y - surf_back);
        float glint = 0.76 + 0.24 * sin(UV.x * 15.0 + wave_time * 1.7);
        float front_glow = exp(-pow(d_front / 0.024, 2.0)) * 0.40;
        float front_line = exp(-pow(d_front / 0.0068, 2.0)) * 0.94;
        float back_line = exp(-pow(d_back / 0.0085, 2.0)) * 0.52 * x_arch;
        float edge_fade = 1.0 - smoothstep(0.84, 0.97, dist);
        float men_amt = (front_glow + front_line + back_line) * glint * edge_fade * (0.25 + 0.75 * power);
        col = mix(col, meniscus_gold.rgb, clamp(men_amt, 0.0, 0.92));
    }

    // 4. 1:1 概念图玄晶球体光影系统（厚玻璃内沿焦散红金光晕 + 球腔景深暗角 + 10~11 点弧面双窗高光）
    // 4a. 厚玻璃内沿焦散折射光环（概念图球体下半圈与左右内壁的宝石暗红反光边）
    float rim_ring = exp(-pow((dist - 0.905) / 0.042, 2.0));
    float rim_bias = 0.50 + 0.50 * smoothstep(-0.55, 0.75, p.y * 0.85 + p.x * 0.25);
    col += ruby_caustic.rgb * rim_ring * rim_bias * (0.14 + 0.42 * power);

    // 4b. 内嵌青铜边框深度投影与边缘压暗（令水晶球稳稳深嵌于锻铁双龙环内）
    float cavity_vig = smoothstep(0.60, 0.985, dist);
    col *= (1.0 - cavity_vig * 0.50);
    float bezel_ao = smoothstep(0.925, 0.995, dist);
    col *= (1.0 - bezel_ao * 0.62);

    // 4c. 概念图标志性 10~11 点钟弧面双窗水晶高光（顺球面弧度弯曲 + 中间细斜棱分格）
    float ang_p = atan(p.y, p.x); // 左上象限约为 -3.0 .. -1.6 弧度
    // 主弧面窗景反光（约 9:20 ~ 11:30 弧段，径向 0.58 ~ 0.89 贴合玻璃球弯度）
    float win_arc = smoothstep(-2.98, -2.68, ang_p) * (1.0 - smoothstep(-1.92, -1.62, ang_p));
    float win_rad = smoothstep(0.56, 0.66, dist) * (1.0 - smoothstep(0.84, 0.91, dist));
    // 概念图左上弧面高光中的斜向分格暗带（形成极具真实感的双格玄晶窗景反射）
    float diag_coord = (p.x * 0.68 - p.y * 0.73) - 0.02;
    float mullion_gap = 1.0 - exp(-pow((diag_coord - 0.02) / 0.055, 2.0)) * 0.78;
    float win_pane = win_arc * win_rad * mullion_gap;

    // 外缘极细玄晶高光发丝弧（10~11 点钟最外沿锋利玻璃反光）
    float rim_spec_arc = smoothstep(-2.78, -2.42, ang_p) * (1.0 - smoothstep(-1.82, -1.52, ang_p));
    float rim_spec_rad = exp(-pow((dist - 0.922) / 0.018, 2.0));
    float rim_spec = rim_spec_arc * rim_spec_rad;

    // 4~5 点钟极微弱的暖金底沿回光（平衡 11 点主光源，增强透明玻璃球体积感）
    float bounce_arc = smoothstep(0.35, 0.85, ang_p) * (1.0 - smoothstep(1.35, 1.85, ang_p));
    float bounce_rad = exp(-pow((dist - 0.89) / 0.032, 2.0));
    col += amber_surface.rgb * bounce_arc * bounce_rad * (0.08 + 0.24 * power);

    float glass_hi = clamp(win_pane * 0.50 + rim_spec * 0.42, 0.0, 0.62);
    col = mix(col, glass_window.rgb, glass_hi);

    // 饮用瞬间轻柔流金回光
    float sip_flash = exp(-drink_age * 4.5) * 0.24;
    col += meniscus_gold.rgb * sip_flash;

    COLOR = vec4(col, circle_alpha);
}
