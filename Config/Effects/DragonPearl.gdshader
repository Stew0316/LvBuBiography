shader_type spatial;
render_mode cull_back, depth_draw_opaque;

// 方案 1「双龙戏珠 · 炽纹血龙珠」珠宝级精雕凝血红玉 PBR 着色器：
// 1. 温润剔透的凝血红玉（低频丝绸玛瑙内云 + 双层光学视差透光 + 浓郁暗红背光体积感 + 11 点钟玉石镜面清漆高光，彻底摒弃噪点熔岩感）；
// 2. 清晰利落的汉代暗金「云雷回纹带 + 珠点镶边 + 六瓣极冠柿蒂纹」微雕镶嵌，采用球面切向真法线凹凸，在 74px UI 下依旧纤毫毕现；
// 3. 稀疏雅致的金缮流金微脉（仅 2~3 道纤细玉脉内涌暖金微光，随饮用口数按比例冷却熄灭为暗冷古玉）。
uniform vec4 jade_deep : source_color = vec4(0.11, 0.008, 0.012, 1.0);
uniform vec4 jade_rich : source_color = vec4(0.56, 0.042, 0.032, 1.0);
uniform vec4 core_glow : source_color = vec4(0.96, 0.28, 0.07, 1.0);
uniform vec4 filigree_gold : source_color = vec4(0.92, 0.75, 0.36, 1.0);
uniform vec4 filigree_shadow : source_color = vec4(0.22, 0.12, 0.038, 1.0);
uniform vec4 vein_molten : source_color = vec4(1.0, 0.80, 0.34, 1.0);
uniform vec4 cooled_stone : source_color = vec4(0.082, 0.076, 0.080, 1.0);

uniform float fill_power : hint_range(0.0, 1.0) = 1.0;
uniform float pearl_time = 0.0;
uniform float sip_pulse : hint_range(0.0, 1.0) = 0.0;
uniform float bump_strength = 0.78;

varying vec3 v_local_pos;
varying vec3 v_local_norm;

// 3D 连续平滑伪随机哈希
vec3 hash33(vec3 p) {
    p = vec3(
        dot(p, vec3(127.1, 311.7, 74.7)),
        dot(p, vec3(269.5, 183.3, 246.1)),
        dot(p, vec3(113.5, 271.9, 124.6))
    );
    return fract(sin(p) * 43758.5453123);
}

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

// 丝滑低频 3D 玉髓内云（3 层温和叠加，保持玉石清透润泽而非粗糙岩块）
float silky_fbm(vec3 p) {
    float v = 0.0;
    float a = 0.56;
    for (int i = 0; i < 3; i++) {
        v += a * noise3(p);
        p = p * 1.92 + vec3(13.1, 27.7, 9.3);
        a *= 0.44;
    }
    return v;
}

// 稀疏低频 3D Voronoi 边缘距离（仅在整颗宝珠表面勾勒 2~3 道雅致金缮玉脉）
float sparse_voronoi_edge(vec3 p) {
    vec3 n = floor(p);
    vec3 f = fract(p);
    float f1 = 8.0;
    float f2 = 8.0;
    for (int k = -1; k <= 1; k++) {
        for (int j = -1; j <= 1; j++) {
            for (int i = -1; i <= 1; i++) {
                vec3 g = vec3(float(i), float(j), float(k));
                vec3 o = hash33(n + g) * 0.78 + 0.11;
                vec3 r = g + o - f;
                float d = dot(r, r);
                if (d < f1) {
                    f2 = f1;
                    f1 = d;
                } else if (d < f2) {
                    f2 = d;
                }
            }
        }
    }
    return sqrt(f2) - sqrt(f1);
}

// 清晰精致的汉代暗金浮雕带（专为 74px UI 优化疏密：双弦金边 + 20 颗金珠点 + 10 组云雷回纹 + 极冠六瓣莲饰）
float han_filigree_height(vec3 dir) {
    float lat = asin(clamp(dir.y, -1.0, 1.0));
    float lon = atan(dir.z, dir.x);
    float abs_lat = abs(lat);

    // 1. 赤道外缘双道挺拔鎏金弦线
    float rail_outer = exp(-pow((abs_lat - 0.305) / 0.022, 2.0));
    float rail_inner = exp(-pow((abs_lat - 0.215) / 0.018, 2.0));

    // 2. 双弦之间 20 颗颗粒分明的汉代金工珠点纹
    float bead_u = fract((lon + 3.14159265) / 6.2831853 * 20.0) - 0.5;
    float bead_v = (abs_lat - 0.260) / 0.032;
    float beads = smoothstep(0.45, 0.18, length(vec2(bead_u * 1.35, bead_v))) * 0.90;

    // 3. 赤道中带 10 组干净舒朗的汉代云雷回纹（每组清晰可读，绝不糊成一片）
    float band_mask = smoothstep(0.205, 0.170, abs_lat);
    float cell_u = fract((lon + 3.14159265) / 6.2831853 * 10.0);
    float cell_v = (lat / 0.170) * 0.5 + 0.5;
    float fu = abs(cell_u - 0.5);
    float fv = abs(cell_v - 0.5);
    float box_outer = smoothstep(0.082, 0.032, abs(max(fu * 1.12, fv) - 0.36));
    float box_mid = smoothstep(0.078, 0.030, abs(max(fu * 1.12, fv) - 0.17));
    float cut_a = step(0.16, cell_u) * step(cell_v, 0.84);
    float key_spiral = clamp(max(box_outer * cut_a, box_mid), 0.0, 1.0) * band_mask;

    // 4. 南北极冠六瓣汉代柿蒂莲饰与中心金顶珠
    float polar_r = 1.5707963 - abs_lat;
    float petal_wave = 0.5 + 0.5 * cos(lon * 6.0);
    float petal_ring = exp(-pow((polar_r - (0.36 + 0.12 * petal_wave)) / 0.038, 2.0));
    float crown_dot = smoothstep(0.16, 0.08, polar_r);
    float polar_ornament = clamp(max(petal_ring * 0.92, crown_dot * 0.88), 0.0, 1.0);

    return clamp(max(max(max(rail_outer, rail_inner * 0.88), beads), max(key_spiral * 0.96, polar_ornament)), 0.0, 1.0);
}

// 综合表面微雕高度（丝滑玉面 + 清晰暗金浮雕 + 稀疏极细金缮裂脉）
void evaluate_surface(vec3 dir, out float filigree, out float vein_edge, out float satin_grain, out float height) {
    filigree = han_filigree_height(dir);
    vec3 warp = vec3(
        silky_fbm(dir * 1.8 + vec3(2.3, 1.1, 4.7)),
        silky_fbm(dir * 1.8 + vec3(7.4, 5.2, 1.9)),
        silky_fbm(dir * 1.8 + vec3(3.8, 9.1, 6.2))
    ) - 0.5;
    vein_edge = sparse_voronoi_edge(dir * 1.75 + warp * 0.42);
    float vein_groove = 1.0 - smoothstep(0.008, 0.048, vein_edge);
    satin_grain = noise3(dir * 14.0);
    height = filigree * 0.90 - vein_groove * (1.0 - filigree * 0.8) * 0.45 + (satin_grain - 0.5) * 0.025;
}

void vertex() {
    v_local_pos = VERTEX;
    v_local_norm = normalize(NORMAL);
}

void fragment() {
    vec3 dir = normalize(v_local_pos);

    // 1. 球面切向真法线微雕凹凸（保持红玉面如镜丝滑，仅在金丝浮雕与微脉边缘产生利落雕刻光影）
    vec3 up_ref = abs(dir.y) > 0.96 ? vec3(1.0, 0.0, 0.0) : vec3(0.0, 1.0, 0.0);
    vec3 t_lon = normalize(cross(up_ref, dir));
    vec3 t_lat = normalize(cross(dir, t_lon));

    float eps = 0.005;
    float filigree, vein_edge, satin_grain, h0;
    float f_u, v_u, s_u, hx, hy;
    evaluate_surface(dir, filigree, vein_edge, satin_grain, h0);
    evaluate_surface(normalize(dir + t_lon * eps), f_u, v_u, s_u, hx);
    evaluate_surface(normalize(dir + t_lat * eps), f_u, v_u, s_u, hy);

    vec3 local_grad = t_lon * ((hx - h0) / eps) + t_lat * ((hy - h0) / eps);
    vec3 world_bump = mat3(MODEL_MATRIX) * local_grad;
    vec3 view_bump = mat3(VIEW_MATRIX) * world_bump;
    vec3 bumped_n = normalize(NORMAL - view_bump * (0.042 * bump_strength));
    NORMAL = bumped_n;

    // 2. 凝血红玉丝绸玛瑙基底 + 珠内双层视差流动血气（纯净清透，突出宝珠立体明暗）
    vec3 world_view = transpose(mat3(VIEW_MATRIX)) * VIEW;
    vec3 local_view = normalize(transpose(mat3(MODEL_MATRIX)) * world_view);
    vec3 inner_p = dir - local_view * 0.28;

    float agate_swirl = silky_fbm(dir * 2.3 + vec3(0.0, pearl_time * 0.04, 0.0));
    float inner_cloud = silky_fbm(inner_p * 2.8 + vec3(pearl_time * 0.09, -pearl_time * 0.06, pearl_time * 0.05));
    float inner_wisps = smoothstep(0.36, 0.78, inner_cloud);

    // 仅极少数晶莹金星隐约沉浮于深玉核心，绝不泛滥成噪点
    float rare_spark = pow(noise3(inner_p * 16.0 + vec3(0.0, pearl_time * 0.14, 0.0)), 11.0);

    vec3 jade_col = mix(jade_deep.rgb, jade_rich.rgb, 0.22 + 0.78 * agate_swirl);
    jade_col = mix(jade_col, jade_col * 1.32 + core_glow.rgb * 0.18, inner_wisps * (0.25 + 0.75 * fill_power));

    // 3. 稀疏雅致的金缮玉脉（仅在主脉心泛出纤细暖金，两侧微暗凹槽衬托精致感）
    float vein_core = (1.0 - smoothstep(0.005, 0.024, vein_edge)) * (1.0 - filigree * 0.90);
    float vein_shadow = (1.0 - smoothstep(0.020, 0.055, vein_edge)) * (1.0 - filigree * 0.90);
    float pulse = 0.86 + 0.14 * sin(pearl_time * 2.1 + inner_cloud * 4.0) + sip_pulse * 0.55;
    jade_col = mix(jade_col, jade_deep.rgb * 0.28, vein_shadow * 0.55);

    // 4. 汉代古金云雷镶嵌层（外沿略带深色嵌槽包浆，立体感极强）
    float filigree_mask = smoothstep(0.22, 0.58, filigree);
    float inlay_groove = smoothstep(0.06, 0.22, filigree) * (1.0 - filigree_mask);
    jade_col = mix(jade_col, jade_deep.rgb * 0.20, inlay_groove * 0.72);

    vec3 gold_col = mix(filigree_shadow.rgb, filigree_gold.rgb, 0.42 + 0.58 * filigree) * (0.88 + 0.12 * satin_grain);
    vec3 active_albedo = mix(jade_col, gold_col, filigree_mask);

    // 5. 按剩余饮用口数比例冷却为暗冷玄玉石
    float cool_t = 1.0 - pow(fill_power, 0.75);
    vec3 dead_col = mix(cooled_stone.rgb * (0.72 + 0.28 * agate_swirl), cooled_stone.rgb * 1.40, filigree_mask * 0.55);
    dead_col = mix(dead_col, vec3(0.014), vein_shadow * 0.70);
    vec3 final_albedo = mix(active_albedo, dead_col, cool_t * 0.92);

    // 6. 玉石镜面湿润光泽 + 古金高金属度分离 + 11 点钟宝石体积立体感
    float ndv = clamp(dot(bumped_n, normalize(VIEW)), 0.0, 1.0);
    float fresnel = pow(1.0 - ndv, 2.8);
    // 透光内核心集中于球体中腹透光带，保留右下方深邃暗红背光月牙，凸显沉实立体玉珠体积
    float gem_core_mask = pow(ndv, 1.35);

    ALBEDO = final_albedo;
    METALLIC = mix(0.04, 0.94 * mix(0.35, 1.0, fill_power), filigree_mask);
    ROUGHNESS = mix(
        mix(0.09 + satin_grain * 0.04, 0.40, cool_t),
        0.20 + (1.0 - satin_grain) * 0.12,
        filigree_mask
    );
    CLEARCOAT = mix(0.92 * (0.35 + 0.65 * fill_power), 0.18, filigree_mask);
    CLEARCOAT_ROUGHNESS = 0.06;

    // 7. 克制高级的玉心微透光 + 稀疏金脉微芒（不冲淡暗面立体阴影）
    vec3 subsurface_em = core_glow.rgb * inner_wisps * gem_core_mask * 0.24 * (1.0 - filigree_mask * 0.75) * pulse;
    vec3 vein_em = vein_molten.rgb * vein_core * 0.95 * pulse;
    vec3 rim_em = mix(core_glow.rgb * 0.75, filigree_gold.rgb, filigree_mask) * fresnel * 0.26;
    vec3 spark_em = vein_molten.rgb * rare_spark * 1.35;

    float em_scale = fill_power <= 0.005 ? 0.0 : pow(fill_power, 1.15);
    EMISSION = (subsurface_em + vein_em + rim_em + spark_em) * em_scale;
}
