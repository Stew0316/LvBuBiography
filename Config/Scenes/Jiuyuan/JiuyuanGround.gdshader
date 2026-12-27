shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

// 九原村落地面着色器：按布局贴图融合乡间黄土路、院内夯土、青石汀步与并州边塞灰绿草地。
uniform sampler2D layout_map : filter_linear, repeat_disable;
uniform vec2 map_origin = vec2(-42.0, -42.0);
uniform vec2 map_size = vec2(84.0, 84.0);

uniform vec4 grass_base : source_color = vec4(0.38, 0.43, 0.25, 1.0);
uniform vec4 grass_dry : source_color = vec4(0.58, 0.52, 0.32, 1.0);
uniform vec4 grass_deep : source_color = vec4(0.24, 0.30, 0.17, 1.0);
uniform vec4 road_core : source_color = vec4(0.71, 0.59, 0.40, 1.0);
uniform vec4 road_edge : source_color = vec4(0.55, 0.45, 0.29, 1.0);
uniform vec4 yard_earth : source_color = vec4(0.73, 0.63, 0.45, 1.0);
uniform vec4 stone_color : source_color = vec4(0.50, 0.51, 0.47, 1.0);
uniform vec4 bank_mud : source_color = vec4(0.34, 0.32, 0.23, 1.0);
uniform vec4 slope_rock : source_color = vec4(0.42, 0.40, 0.34, 1.0);

varying vec3 v_world_pos;
varying vec3 v_world_normal;

void vertex() {
    vec4 wp = MODEL_MATRIX * vec4(VERTEX, 1.0);
    v_world_pos = wp.xyz;
    v_world_normal = normalize((MODEL_MATRIX * vec4(NORMAL, 0.0)).xyz);
}

float hash12(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

vec2 hash_grad(vec2 i) {
    float ang = hash12(i) * 6.28318530718;
    return vec2(cos(ang), sin(ang));
}

float perlin_noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
    float d00 = dot(hash_grad(i + vec2(0.0, 0.0)), f - vec2(0.0, 0.0));
    float d10 = dot(hash_grad(i + vec2(1.0, 0.0)), f - vec2(1.0, 0.0));
    float d01 = dot(hash_grad(i + vec2(0.0, 1.0)), f - vec2(0.0, 1.0));
    float d11 = dot(hash_grad(i + vec2(1.0, 1.0)), f - vec2(1.0, 1.0));
    return mix(mix(d00, d10, u.x), mix(d01, d11, u.x), u.y) * 0.5 + 0.5;
}

vec2 rotate_octave(vec2 p) {
    return vec2(0.80 * p.x + 0.60 * p.y, -0.60 * p.x + 0.80 * p.y);
}

float fbm3(vec2 p) {
    float v = 0.5714 * perlin_noise(p);
    p = rotate_octave(p) * 2.04 + vec2(13.7, 29.4);
    v += 0.2857 * perlin_noise(p);
    p = rotate_octave(p) * 2.03 + vec2(7.1, 19.3);
    v += 0.1429 * perlin_noise(p);
    return v;
}

void fragment() {
    vec2 xz = v_world_pos.xz;
    vec3 w_norm = normalize(v_world_normal);
    float up_dot = clamp(w_norm.y, 0.0, 1.0);
    float slope_mask = smoothstep(0.95, 0.76, up_dot);

    vec2 uv = clamp((xz - map_origin) / map_size, vec2(0.0), vec2(1.0));
    // 用轻微有机扰动打散道路和草坪的生硬直线，呈现手绘水墨土路过渡。
    vec2 warp = vec2(fbm3(xz * 0.36 + vec2(3.1, 7.4)) - 0.5, fbm3(xz * 0.36 + vec2(-6.2, 2.8)) - 0.5) * 0.011;
    vec4 mask_road = texture(layout_map, clamp(uv + warp, vec2(0.0), vec2(1.0)));
    vec4 mask_sharp = texture(layout_map, uv);

    float road_m = smoothstep(0.18, 0.78, mask_road.r);
    float road_verge = smoothstep(0.04, 0.42, mask_road.r);
    float yard_m = smoothstep(0.22, 0.76, mask_sharp.g);
    float stone_m = smoothstep(0.32, 0.74, mask_sharp.b);
    float shade_m = clamp(mask_sharp.a, 0.0, 1.0);

    float macro = fbm3(xz * 0.11 + vec2(4.2, -2.9));
    float mid_n = fbm3(xz * 0.46 + vec2(-5.7, 8.3));
    float fine_grain = (perlin_noise(xz * 12.0) - 0.5) * 0.085 + (perlin_noise(xz * 32.0 + vec2(3.4, 9.2)) - 0.5) * 0.05;
    float paper_wash = (fbm3(xz * 0.28 + vec2(11.4, 1.7)) - 0.5) * 0.07;

    // 1. 边塞水墨草地：灰绿与枯黄交错，柔和耐看。
    vec3 meadow = mix(grass_deep.rgb, grass_base.rgb, smoothstep(0.18, 0.68, macro));
    meadow = mix(meadow, grass_dry.rgb, smoothstep(0.42, 0.86, mid_n) * 0.68);
    meadow += vec3(fine_grain * 0.7, fine_grain * 0.9, fine_grain * 0.55);

    // 2. 乡间黄土路：浅土黄主路 + 边缘暖褐过渡 + 细小碎石与压痕。
    float pebble = smoothstep(0.70, 0.88, perlin_noise(xz * 9.5 + vec2(6.1, -3.4)));
    float rut = (perlin_noise(xz * 1.85 + vec2(2.0, 5.5)) - 0.5) * 0.08;
    vec3 road = mix(road_edge.rgb, road_core.rgb, smoothstep(0.25, 0.82, mask_road.r));
    road = mix(road, road * 0.86, pebble * 0.35) + rut + fine_grain * 0.65;

    // 3. 院内夯土：比外路略明净细腻的浅暖黄土。
    vec3 yard = yard_earth.rgb * (0.94 + 0.12 * mid_n) + fine_grain * 0.48;

    // 4. 青石铺地 / 院中石板汀步 / 水井卵石。
    vec2 tile_id = floor(xz * 2.1);
    float tile_var = hash12(tile_id) * 0.12 - 0.06;
    vec2 tile_f = fract(xz * 2.1);
    float grout = smoothstep(0.05, 0.11, min(min(tile_f.x, 1.0 - tile_f.x), min(tile_f.y, 1.0 - tile_f.y)));
    vec3 stone = (stone_color.rgb + tile_var) * mix(0.76, 1.02, grout) + fine_grain * 0.35;

    // 5. 山坡岩石露头（村外高坡）。
    vec3 rock = slope_rock.rgb * (0.86 + 0.24 * mid_n) + fine_grain * 0.5;

    vec3 albedo = mix(meadow, road_edge.rgb * 0.92, road_verge * 0.42);
    albedo = mix(albedo, road, road_m);
    albedo = mix(albedo, yard, yard_m);
    albedo = mix(albedo, stone, stone_m);
    albedo = mix(albedo, bank_mud.rgb, shade_m * 0.55);
    albedo = mix(albedo, rock, slope_mask * 0.68);
    albedo += paper_wash;

    // 轻微地形法线微起伏，增强阳光下土路与草地的颗粒立体感。
    float h_c = mix(mid_n * 0.32 + fine_grain, fine_grain * 0.45, max(road_m, yard_m));
    vec2 dpdx = dFdx(xz);
    vec2 dpdy = dFdy(xz);
    float dhdx_s = dFdx(h_c);
    float dhdy_s = dFdy(h_c);
    float det = dpdx.x * dpdy.y - dpdx.y * dpdy.x;
    float inv_det = abs(det) > 1e-6 ? 1.0 / det : 0.0;
    float dh_dx = clamp((dhdx_s * dpdy.y - dhdy_s * dpdx.y) * inv_det, -5.0, 5.0);
    float dh_dz = clamp((dpdx.x * dhdy_s - dpdy.x * dhdx_s) * inv_det, -5.0, 5.0);
    float n_str = mix(0.24, 0.10, max(road_m, max(yard_m, stone_m)));
    vec3 perturbed_n = normalize(w_norm + vec3(-dh_dx, 0.0, -dh_dz) * (n_str * up_dot));

    NORMAL = normalize((VIEW_MATRIX * vec4(perturbed_n, 0.0)).xyz);
    ALBEDO = clamp(albedo, 0.0, 1.0);
    ROUGHNESS = mix(0.92, 0.84, stone_m);
    SPECULAR = mix(0.14, 0.24, stone_m);
}
