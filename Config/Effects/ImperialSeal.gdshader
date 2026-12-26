shader_type spatial;
render_mode cull_back, depth_draw_opaque;

// 方案 3「翠玉玉玺正方体」通透翡翠青玉 PBR 着色器：
// 1. 纯正帝王翠玉/青玉石质（深邃菠菜青绿阴影 + 温润翡翠中调 + 双层光学视差棉絮水头 + 棱边翠绿透光 SSS + 玻璃玉面清漆反光）；
// 2. 表面克制精雕「浅浮雕龙纹」（非厚重金壳，而是直接在翠玉表面雕出的温润玉雕龙纹与极细阴刻回纹边，仅在最细脊线泛一丝淡青金润光）；
// 3. 随剩余回复口数按比例暗淡冷却至空瓶墨黑冷玉。
uniform sampler2D dragon_relief_tex : filter_linear_mipmap, repeat_disable;
uniform vec4 jade_deep : source_color = vec4(0.042, 0.20, 0.13, 1.0);
uniform vec4 jade_rich : source_color = vec4(0.20, 0.58, 0.38, 1.0);
uniform vec4 jade_water : source_color = vec4(0.56, 0.88, 0.68, 1.0);
uniform vec4 carve_groove : source_color = vec4(0.020, 0.085, 0.055, 1.0);
uniform vec4 relief_frost : source_color = vec4(0.74, 0.94, 0.80, 1.0);
uniform vec4 subtle_gold : source_color = vec4(0.86, 0.76, 0.44, 1.0);
uniform vec4 cooled_stone : source_color = vec4(0.055, 0.072, 0.064, 1.0);

uniform float fill_power : hint_range(0.0, 1.0) = 1.0;
uniform float seal_time = 0.0;
uniform float sip_pulse : hint_range(0.0, 1.0) = 0.0;
uniform float bump_strength = 0.82;

varying vec3 v_local_pos;
varying vec3 v_local_norm;

float hash31(vec3 p) {
    p = fract(p * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return fract((p.x + p.y) * p.z);
}

float noise3(vec3 p) {
    vec3 i = floor(p);
    vec3 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    float n000 = hash31(i + vec3(0.0, 0.0, 0.0));
    float n100 = hash31(i + vec3(1.0, 0.0, 0.0));
    float n010 = hash31(i + vec3(0.0, 1.0, 0.0));
    float n110 = hash31(i + vec3(1.0, 1.0, 0.0));
    float n001 = hash31(i + vec3(0.0, 0.0, 1.0));
    float n101 = hash31(i + vec3(1.0, 0.0, 1.0));
    float n011 = hash31(i + vec3(0.0, 1.0, 1.0));
    float n111 = hash31(i + vec3(1.0, 1.0, 1.0));
    float nx00 = mix(n000, n100, f.x);
    float nx10 = mix(n010, n110, f.x);
    float nx01 = mix(n001, n101, f.x);
    float nx11 = mix(n011, n111, f.x);
    float nxy0 = mix(nx00, nx10, f.y);
    float nxy1 = mix(nx01, nx11, f.y);
    return mix(nxy0, nxy1, f.z);
}

// 丝滑天然翡翠棉絮与玉脉云纹（无噪点、通透温润）
float jade_fbm(vec3 p) {
    float v = 0.0;
    float a = 0.56;
    for (int i = 0; i < 3; i++) {
        v += a * noise3(p);
        p = p * 1.92 + vec3(13.7, 21.3, 8.9);
        a *= 0.44;
    }
    return v;
}

// 采样单面克制精雕的玉石五爪龙纹（浮雕高度 0..1）
float sample_dragon_carving(vec2 face_uv) {
    vec2 duv = vec2((face_uv.x - 0.12) / 0.76, (0.76 - face_uv.y) / 0.52);
    if (duv.x < 0.0 || duv.x > 1.0 || duv.y < 0.0 || duv.y > 1.0) {
        return 0.0;
    }
    vec4 s = texture(dragon_relief_tex, duv);
    float lum = dot(s.rgb, vec3(0.30, 0.58, 0.12));
    return smoothstep(0.22, 0.74, s.a) * (0.45 + 0.55 * clamp(lum * 1.2, 0.0, 1.0));
}

// 采样单面极细汉代玉雕阴刻边框线（保持翠玉主体纯净通透，只做一道细腻刻槽）
float sample_incised_border(vec2 face_uv) {
    vec2 q = abs(face_uv - 0.5);
    float d = max(q.x, q.y);
    float outer_line = exp(-pow((d - 0.415) / 0.011, 2.0));
    float inner_line = exp(-pow((d - 0.365) / 0.008, 2.0));
    return clamp(max(outer_line * 0.85, inner_line * 0.55), 0.0, 1.0);
}

// 综合单面玉雕微浮雕高度（正值为龙纹浅浮雕，负值为阴刻细边框槽）
float evaluate_jade_carving(vec2 face_uv, out float dragon_h, out float border_groove) {
    dragon_h = sample_dragon_carving(face_uv);
    border_groove = sample_incised_border(face_uv);
    return dragon_h * 0.85 - border_groove * 0.45;
}

void vertex() {
    v_local_pos = VERTEX;
    v_local_norm = normalize(NORMAL);
}

void fragment() {
    vec3 p = v_local_pos;
    vec3 n_loc = normalize(v_local_norm);
    vec3 an = abs(n_loc);

    // 1. 六面正交平面坐标与切向基（确保翻滚任意一面龙纹均端正无拉伸）
    vec2 face_uv;
    vec3 t_u;
    vec3 t_v;
    float planar_mask;
    if (an.x >= an.y && an.x >= an.z) {
        float sx = sign(n_loc.x);
        face_uv = vec2(-sx * p.z, p.y) + 0.5;
        t_u = vec3(0.0, 0.0, -sx);
        t_v = vec3(0.0, 1.0, 0.0);
        planar_mask = smoothstep(0.74, 0.95, an.x);
    } else if (an.y >= an.x && an.y >= an.z) {
        float sy = sign(n_loc.y);
        face_uv = vec2(p.x, -sy * p.z) + 0.5;
        t_u = vec3(1.0, 0.0, 0.0);
        t_v = vec3(0.0, 0.0, -sy);
        planar_mask = smoothstep(0.74, 0.95, an.y);
    } else {
        float sz = sign(n_loc.z);
        face_uv = vec2(sz * p.x, p.y) + 0.5;
        t_u = vec3(sz, 0.0, 0.0);
        t_v = vec3(0.0, 1.0, 0.0);
        planar_mask = smoothstep(0.74, 0.95, an.z);
    }

    // 2. 计算浅浮雕玉龙与阴刻细框的真实切向 3D 法线凹凸
    float eps = 0.0065;
    float dragon_h, border_groove;
    float d_u, b_u;
    float h0 = evaluate_jade_carving(face_uv, dragon_h, border_groove);
    float hx = evaluate_jade_carving(face_uv + vec2(eps, 0.0), d_u, b_u);
    float hy = evaluate_jade_carving(face_uv + vec2(0.0, eps), d_u, b_u);

    dragon_h *= planar_mask;
    border_groove *= planar_mask;

    vec3 local_grad = (t_u * ((hx - h0) / eps) + t_v * ((hy - h0) / eps)) * planar_mask;
    vec3 world_bump = mat3(MODEL_MATRIX) * local_grad;
    vec3 view_bump = mat3(VIEW_MATRIX) * world_bump;
    vec3 bumped_n = normalize(NORMAL - view_bump * (0.042 * bump_strength));
    NORMAL = bumped_n;

    // 3. 通透天然帝王翠玉双层光学视差（表层翡翠光泽 + 玉内悬浮云棉水头 + 棱边翠绿透光）
    vec3 world_view = transpose(mat3(VIEW_MATRIX)) * VIEW;
    vec3 local_view = normalize(transpose(mat3(MODEL_MATRIX)) * world_view);
    vec3 inner_p = p - local_view * 0.20;

    float outer_vein = jade_fbm(p * 3.0 + vec3(0.0, seal_time * 0.02, 0.0));
    float inner_cotton = jade_fbm(inner_p * 4.2 + vec3(0.5, -0.3, 0.2));
    float water_glow = smoothstep(0.32, 0.80, inner_cotton);
    float satin = noise3(p * 24.0);

    // 棱角倒角处更薄、水头透光更亮（真实帝王绿翡翠/碧玉深沉通透感，告别粉白薄荷绿）
    float edge_thin = smoothstep(0.36, 0.64, length(p));
    vec3 jade_col = mix(jade_deep.rgb, jade_rich.rgb, 0.20 + 0.80 * outer_vein);
    jade_col = mix(jade_col, jade_water.rgb, water_glow * 0.26 + edge_thin * 0.22);

    // 4. 玉雕龙纹与极细阴刻边（以“浅翠磨砂玉雕 + 深碧玉刻缝”呈现，典雅含蓄）
    float dragon_outline = smoothstep(0.05, 0.24, dragon_h) * (1.0 - smoothstep(0.30, 0.58, dragon_h));
    float dragon_ridge = smoothstep(0.28, 0.72, dragon_h);
    jade_col = mix(jade_col, carve_groove.rgb, clamp(border_groove * 0.78 + dragon_outline * 0.68, 0.0, 0.90));
    vec3 carved_dragon_col = mix(relief_frost.rgb, subtle_gold.rgb, 0.16);
    jade_col = mix(jade_col, carved_dragon_col, dragon_ridge * 0.66);

    // 5. 随剩余饮用口数比例暗淡冷却至空瓶墨绿玄石
    float cool_t = 1.0 - pow(fill_power, 0.75);
    vec3 dead_col = mix(cooled_stone.rgb * (0.70 + 0.30 * outer_vein), cooled_stone.rgb * 1.35, dragon_ridge * 0.35);
    vec3 final_albedo = mix(jade_col, dead_col, cool_t * 0.90);

    // 6. 玉石温润玻璃光泽（低金属度、极润清漆层、雕刻面略带磨砂玉感）
    float ndv = clamp(dot(bumped_n, normalize(VIEW)), 0.0, 1.0);
    float fresnel = pow(1.0 - ndv, 2.4);

    ALBEDO = final_albedo;
    METALLIC = mix(0.03, 0.16, dragon_ridge);
    ROUGHNESS = mix(
        mix(0.08 + satin * 0.04, 0.38, cool_t),
        0.26,
        clamp(max(dragon_ridge, border_groove), 0.0, 1.0)
    );
    CLEARCOAT = mix(0.95 * (0.35 + 0.65 * fill_power), 0.35, dragon_ridge);
    CLEARCOAT_ROUGHNESS = 0.05;

    // 7. 克制沉静的翡翠水头透光（保留深邃碧玉背光暗面立体感）+ 饮用瞬闪（空瓶完全熄灭）
    float pulse = 0.92 + 0.08 * sin(seal_time * 2.0) + sip_pulse * 0.55;
    vec3 jade_sss = mix(jade_rich.rgb, jade_water.rgb, water_glow * 0.55 + edge_thin * 0.45) * (0.09 + 0.13 * edge_thin);
    vec3 dragon_hi = carved_dragon_col * dragon_ridge * 0.10;
    vec3 rim_sss = jade_water.rgb * fresnel * 0.24;

    float em_scale = fill_power <= 0.005 ? 0.0 : pow(fill_power, 1.15);
    EMISSION = (jade_sss + dragon_hi + rim_sss) * pulse * em_scale;
}
