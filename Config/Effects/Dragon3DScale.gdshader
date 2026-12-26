shader_type spatial;
render_mode cull_back, depth_draw_opaque;

// 方案 A「深井窥龙」专用玄渊五爪真龙着色器：
// 1. 暗古铜玄金龙身 + 片元级 3D 叠压厚鳞法线凹凸，保留只狼大白蛇式的湿冷深渊压迫质感；
// 2. 为锯齿背脊棘、分叉鹿角尖与张开五爪施加冷金脊刃提亮（crest_mask），让俯瞰血井中一眼即辨五爪真龙剪影、绝不误认成蛇；
// 3. 龙首眼眶精确内嵌破雾炽金捕食者竖瞳 + 陡峭深井纵深血雾 + 全身 5 套活体形态变形（拉直/拱背/沉腹/大S浪/盘绕）。
uniform vec4 base_color : source_color = vec4(0.68, 0.50, 0.21, 1.0);
uniform vec4 crevice_color : source_color = vec4(0.055, 0.022, 0.012, 1.0);
uniform vec4 crest_color : source_color = vec4(0.96, 0.78, 0.38, 1.0);
uniform vec4 rim_color : source_color = vec4(0.98, 0.84, 0.48, 1.0);
uniform vec4 eye_color : source_color = vec4(1.0, 0.78, 0.20, 1.0);
uniform vec4 abyss_fog_color : source_color = vec4(0.095, 0.010, 0.012, 1.0);
uniform float metallic_val : hint_range(0.0, 1.0) = 0.84;
uniform float roughness_val : hint_range(0.0, 1.0) = 0.25;
uniform float bump_strength = 0.64;
uniform float emission_strength = 0.09;
uniform float scale_density = 20.0;
uniform float fill_power : hint_range(0.0, 1.0) = 1.0;
uniform float fog_near_dist = 3.95;
uniform float fog_far_dist = 7.35;
uniform float eye_glow_boost : hint_range(0.0, 2.0) = 1.15;
uniform float shadow_layer_dim : hint_range(0.0, 1.0) = 1.0;
uniform vec3 eye_local_pos = vec3(1.295, 0.320, 0.115);

// 全身龙躯形态动作参数（与 C# 侧 EvaluateWellNdcOverlap 保持 100% 同步）
uniform float swim_phase = 0.0;
uniform float swim_bend = 0.0;
uniform float straighten_weight : hint_range(0.0, 1.0) = 0.0;
uniform float arch_y = 0.0;
uniform float wave_amp_y = 0.14;
uniform float wave_amp_z = 0.18;
uniform float wave_k = 5.4;
uniform float coil_twist = 0.0;

varying float v_cam_dist;
varying vec3 v_local_pos;
varying vec3 v_local_norm;
varying float v_rest_y;

// Hunyuan_GoldenDragon.glb 原生脊柱 Y 轴基准曲线（局部 X ∈ [-1.6, +1.6]）
float rest_spine_y(float x) {
    float xc = clamp(x, -1.58, 1.58);
    float x2 = xc * xc;
    float x3 = x2 * xc;
    float x4 = x2 * x2;
    float x5 = x4 * xc;
    return 0.05043 * x5 - 0.15567 * x4 - 0.03302 * x3 + 0.48212 * x2 + 0.09188 * xc - 0.48721;
}

// 计算指定局部 X 截面处的全身脊柱偏移 (dy, dz)
vec2 spine_offset_at(float x) {
    float spine_t = clamp((1.6 - x) / 3.2, 0.0, 1.0);
    float unbend_y = -rest_spine_y(x) * straighten_weight;
    float arch_profile = cos(clamp(x, -1.6, 1.6) * 0.9817);
    float bend_arch_y = arch_y * arch_profile;

    float env = mix(0.22, 1.0, spine_t);
    float arg = swim_phase - spine_t * wave_k;
    float dy = unbend_y + bend_arch_y + sin(arg) * wave_amp_y * env;
    float dz = cos(arg * 0.92) * wave_amp_z * env + swim_bend * spine_t * spine_t * 0.24;
    return vec2(dy, dz);
}

// 计算单平面厚重叠压巨鳞高度（带向后叠压的硬朗盾形甲缘）
float armor_scale_height(vec2 p) {
    vec2 g = p * scale_density;
    float row = floor(g.y);
    float fx = fract(g.x + mod(row, 2.0) * 0.5) - 0.5;
    float fy = fract(g.y) - 0.5;
    float d = length(vec2(fx * 1.18, (fy - 0.08) * 0.96));
    float body = smoothstep(0.56, 0.16, d);
    float bevel = exp(-pow((d - 0.40) / 0.085, 2.0)) * 0.45;
    float overlap_cut = smoothstep(-0.48, -0.18, fy);
    return clamp((body * 0.85 + bevel) * (0.35 + 0.65 * overlap_cut), 0.0, 1.0);
}

// 计算单平面龙鳞高度与法线梯度 (height, dh/du, dh/dv)
vec3 armor_scale_sample(vec2 p) {
    float eps = 0.0028;
    float h0 = armor_scale_height(p);
    float hx = armor_scale_height(p + vec2(eps, 0.0));
    float hy = armor_scale_height(p + vec2(0.0, eps));
    return vec3(h0, (hx - h0) / eps, (hy - h0) / eps);
}

void vertex() {
    v_local_pos = VERTEX;
    v_local_norm = normalize(NORMAL);

    float x = VERTEX.x;
    float rest_y = rest_spine_y(x);
    v_rest_y = rest_y;

    float twist_ang = coil_twist * (x * 0.42 + sin(swim_phase * 0.50) * 0.20);
    float ct = cos(twist_ang);
    float st = sin(twist_ang);

    float rel_y = VERTEX.y - rest_y;
    float rel_z = VERTEX.z;
    float rot_y = rel_y * ct - rel_z * st;
    float rot_z = rel_y * st + rel_z * ct;

    vec2 off0 = spine_offset_at(x);
    vec2 off1 = spine_offset_at(x + 0.025);
    vec2 slope = (off1 - off0) / 0.025;

    VERTEX.y = rest_y + rot_y + off0.x;
    VERTEX.z = rot_z + off0.y;

    vec3 n_rot = vec3(
        NORMAL.x,
        NORMAL.y * ct - NORMAL.z * st,
        NORMAL.y * st + NORMAL.z * ct
    );
    NORMAL = normalize(vec3(
        n_rot.x - n_rot.y * slope.x - n_rot.z * slope.y,
        n_rot.y,
        n_rot.z
    ));

    vec4 view_pos = MODELVIEW_MATRIX * vec4(VERTEX, 1.0);
    v_cam_dist = -view_pos.z;
}

void fragment() {
    // 1. 三平面厚重叠鳞高度 + 片元级视图空间 3D 法线凹凸扰动
    vec3 w = pow(abs(normalize(v_local_norm)), vec3(4.0));
    w /= max(w.x + w.y + w.z, 0.0001);

    vec3 s_xy = armor_scale_sample(v_local_pos.xy);
    vec3 s_zy = armor_scale_sample(v_local_pos.zy);
    vec3 s_xz = armor_scale_sample(v_local_pos.xz);

    float scale_h = s_xy.x * w.z + s_zy.x * w.x + s_xz.x * w.y;
    vec3 local_grad = vec3(
        s_xy.y * w.z + s_xz.y * w.y,
        s_xy.z * w.z + s_zy.z * w.x,
        s_zy.y * w.x + s_xz.z * w.y
    );

    float head_mask = smoothstep(0.95, 1.26, v_local_pos.x);
    float scale_mix = mix(scale_h, 0.45 + 0.55 * scale_h, head_mask * 0.42);

    vec3 world_bump = mat3(MODEL_MATRIX) * local_grad;
    vec3 view_bump = mat3(VIEW_MATRIX) * world_bump;
    float bump_att = bump_strength * (1.0 - head_mask * 0.35) * shadow_layer_dim;
    vec3 bumped_n = normalize(NORMAL - view_bump * (0.015 * bump_att));
    NORMAL = bumped_n;

    // 2. 龙背脊棘、分叉鹿角与外展五爪的冷金脊刃辨识提亮（确保俯视血井中一眼辨出真龙特征）
    float dorsal_height = v_local_pos.y - v_rest_y;
    float spine_crest = smoothstep(0.14, 0.38, dorsal_height) * smoothstep(0.05, 0.55, v_local_norm.y);
    float horn_crest = smoothstep(0.65, 1.25, v_local_pos.x) * smoothstep(0.30, 0.56, v_local_pos.y);
    float claw_crest = smoothstep(0.18, 0.36, abs(v_local_pos.z)) * smoothstep(0.10, -0.35, v_local_pos.y);
    float dragon_feature = clamp(max(max(spine_crest, horn_crest), claw_crest * 0.75), 0.0, 1.0);

    // 3. 玄渊暗古铜金龙躯 + 冷金脊刃边缘 + 湿润菲涅尔高光
    float cavity = pow(scale_mix, 1.28);
    vec3 dark_armor = mix(crevice_color.rgb, base_color.rgb, 0.16 + 0.84 * cavity);
    dark_armor = mix(dark_armor, crest_color.rgb, dragon_feature * 0.52);

    float ndv = clamp(dot(bumped_n, normalize(VIEW)), 0.0, 1.0);
    float wet_rim = pow(1.0 - ndv, 2.5);

    // 4. 深井纵深指数级墨红血雾（上浮至井口锐利冷峻，潜入井底迅速沉入暗红深渊）
    float fog_raw = clamp((v_cam_dist - fog_near_dist) / max(0.01, fog_far_dist - fog_near_dist), 0.0, 1.0);
    float fog_t = pow(fog_raw, 0.88);

    // 5. 龙首眼眶精确内嵌破雾炽金捕食者竖瞳
    vec3 eye_delta = vec3(
        (v_local_pos.x - eye_local_pos.x) / 0.044,
        (v_local_pos.y - eye_local_pos.y) / 0.026,
        (abs(v_local_pos.z) - eye_local_pos.z) / 0.042
    );
    float eye_r = length(eye_delta);
    float iris_mask = (1.0 - smoothstep(0.68, 1.05, eye_r)) * shadow_layer_dim;
    float slit = smoothstep(0.14, 0.34, abs(eye_delta.x));
    float eye_glow = iris_mask * (0.28 + 0.72 * slit) * eye_glow_boost * fill_power;

    vec3 fog_tinted = abyss_fog_color.rgb * (0.22 + 0.78 * fill_power);
    vec3 lit_albedo = dark_armor * mix(0.12, 1.0, fill_power) * shadow_layer_dim
        + rim_color.rgb * wet_rim * (0.28 + 0.18 * dragon_feature) * fill_power * shadow_layer_dim;

    ALBEDO = mix(lit_albedo, fog_tinted, fog_t * 0.92);
    ALBEDO = mix(ALBEDO, eye_color.rgb * 0.38, iris_mask * 0.85);
    METALLIC = metallic_val * (1.0 - fog_t * 0.80) * shadow_layer_dim;
    ROUGHNESS = mix(mix(0.52, roughness_val * 0.72, scale_mix), 0.90, fog_t);

    vec3 body_em = (dark_armor * emission_strength * (0.65 + 0.65 * dragon_feature) + rim_color.rgb * wet_rim * (0.28 + 0.22 * dragon_feature))
        * fill_power * shadow_layer_dim * (1.0 - fog_t * 0.92);
    vec3 eye_em = eye_color.rgb * eye_glow * 2.95 * (1.0 - fog_t * 0.20);
    EMISSION = body_em + eye_em;
}
