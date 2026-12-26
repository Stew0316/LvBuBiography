shader_type spatial;
render_mode diffuse_burley, specular_schlick_ggx;

uniform int biome_id = 0; // 0 = Stone, 1 = Grassland, 2 = Desert, 3 = Snowfield
uniform vec4 flat_color : source_color = vec4(0.40, 0.39, 0.34, 1.0);
uniform vec4 slope_color : source_color = vec4(0.32, 0.34, 0.31, 1.0);
uniform vec4 valley_color : source_color = vec4(0.26, 0.29, 0.27, 1.0);
uniform vec4 accent_color : source_color = vec4(0.54, 0.52, 0.46, 1.0);
uniform float snow_amount : hint_range(0.0, 1.0) = 0.0;
// Optional dirt path parameters: (startX, endX, curveFreq, curveAmp); disabled when endX <= startX.
uniform vec4 path_params = vec4(16.4, 44.5, 0.15, 1.55);
uniform float path_center_z = 0.0;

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

// C2-continuous 2D Perlin gradient noise (zero grid blocks or boxy patches).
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

float fbm2(vec2 p) {
    float v = 0.6667 * perlin_noise(p);
    p = rotate_octave(p) * 2.03 + vec2(17.3, 9.1);
    v += 0.3333 * perlin_noise(p);
    return v;
}

float fbm3(vec2 p) {
    float v = 0.5714 * perlin_noise(p);
    p = rotate_octave(p) * 2.04 + vec2(13.7, 29.4);
    v += 0.2857 * perlin_noise(p);
    p = rotate_octave(p) * 2.03 + vec2(7.1, 19.3);
    v += 0.1429 * perlin_noise(p);
    return v;
}

// === DESERT: directional aeolian wind ripples + dune swells + dense fine sand grains ===
vec2 desert_height_and_swell(vec2 xz) {
    float dune_swell = (fbm3(xz * 0.085 + vec2(2.1, -4.3)) - 0.5) * 0.52;

    vec2 w_dir = vec2(0.80, 0.60);
    vec2 w_perp = vec2(-0.60, 0.80);
    float u = dot(xz, w_dir);
    float v = dot(xz, w_perp);

    float bend = (fbm3(vec2(u * 0.14, v * 0.24) + vec2(5.4, 11.2)) - 0.5) * 6.8;
    float p1 = u * 7.4 + bend;
    float r1 = sin(p1) + 0.28 * sin(2.0 * p1 - 0.45);

    float u2 = dot(xz, vec2(0.58, 0.81));
    float v2 = dot(xz, vec2(-0.81, 0.58));
    float bend2 = (fbm2(vec2(u2 * 0.22, v2 * 0.32) + vec2(19.0, 3.7)) - 0.5) * 5.2;
    float r2 = sin(u2 * 13.5 + bend2);

    float fine_sand = (perlin_noise(xz * 24.0) - 0.5) * 0.20
        + (perlin_noise(xz * 54.0 + vec2(7.3, 13.1)) - 0.5) * 0.12
        + (perlin_noise(xz * 96.0 + vec2(-11.4, 4.7)) - 0.5) * 0.06;

    float ripple_mask = 0.24 + 0.76 * smoothstep(0.24, 0.80, fbm2(xz * 0.19 + vec2(-8.2, 6.4)));
    float cross_mask = smoothstep(0.35, 0.82, perlin_noise(xz * 0.23 + vec2(13.5, -9.1)));
    return vec2(dune_swell + (r1 * 0.125 + r2 * 0.055 * cross_mask) * ripple_mask + fine_sand, dune_swell);
}

// === SNOWFIELD: isotropic pillowy snow mounds + flat glossy frozen ice hollows (ZERO sand-like parallel ripples) ===
float snow_ice_mask(vec2 xz, float slope_mask, float valley_mask) {
    vec2 warp = vec2(fbm2(xz * 0.16 + vec2(4.1, 7.3)) - 0.5, fbm2(xz * 0.16 + vec2(-9.2, 3.5)) - 0.5);
    float pool_n = fbm3(xz * 0.14 + warp * 0.95 + vec2(11.2, -6.4));
    // Frozen glazed ice sheets form naturally in flat pockets & valley basins, never on steep cliffs.
    float threshold = mix(0.515, 0.425, valley_mask);
    return smoothstep(threshold, threshold + 0.065, pool_n) * (1.0 - smoothstep(0.18, 0.50, slope_mask));
}

float snow_pillow_height(vec2 xz) {
    // Organic rounded snow blanket pillows (completely isotropic, soft & plump like deep fresh snowfall).
    vec2 w = vec2(perlin_noise(xz * 0.16 + vec2(3.1, 8.7)) - 0.5, perlin_noise(xz * 0.16 + vec2(-7.4, 2.3)) - 0.5);
    float big_pillow = fbm3(xz * 0.22 + w * 0.65);
    // Soft dome profile: rounded crests and gentle dimpled snow hollows.
    float domes = smoothstep(0.18, 0.85, big_pillow) * 0.72 + (fbm2(xz * 0.75 + vec2(-5.2, 9.1)) - 0.5) * 0.24;
    float soft_powder = (perlin_noise(xz * 14.0) - 0.5) * 0.10 + (perlin_noise(xz * 36.0 + vec2(6.2, -3.4)) - 0.5) * 0.05;
    return domes + soft_powder;
}

// === GRASSLAND: isotropic lush clover/turf clumps + fine blade speckles (completely distinct from sand ripples & snow pillows) ===
float grass_height(vec2 xz) {
    float clumpy_turf = (fbm3(xz * 0.92 + vec2(3.1, 8.4)) - 0.5) * 0.34;
    float clover_tuft = (fbm2(xz * 3.8 + vec2(11.3, 2.7)) - 0.5) * 0.28;
    float leaf_speckle = (perlin_noise(xz * 16.0) - 0.5) * 0.22
        + (perlin_noise(xz * 38.0 + vec2(-6.3, 14.2)) - 0.5) * 0.14
        + (perlin_noise(xz * 76.0 + vec2(9.1, 4.8)) - 0.5) * 0.07;
    return clumpy_turf + clover_tuft + leaf_speckle;
}

// === STONE: natural weathered earth & slate micro-relief ===
float stone_height(vec2 xz) {
    return fbm3(xz * 0.85) * 0.34 + (perlin_noise(xz * 12.0) - 0.5) * 0.10;
}

vec2 sample_biome_height(vec2 xz, int bid) {
    if (bid == 2) {
        return desert_height_and_swell(xz);
    }
    if (bid == 3) {
        return vec2(snow_pillow_height(xz), 0.0);
    }
    if (bid == 1) {
        return vec2(grass_height(xz), 0.0);
    }
    return vec2(stone_height(xz), 0.0);
}

// Subtle shimmering micro-facet glint (silica sand grains in Desert, frost crystals in Snow).
float micro_sparkle(vec2 xz, vec3 view_dir, float cell_freq, float threshold) {
    vec2 cell = floor(xz * cell_freq);
    float rnd = hash12(cell);
    float rnd2 = hash12(cell + vec2(37.2, 91.7));
    float az = rnd * 6.2831853;
    float tilt = 0.25 + rnd2 * 0.45;
    vec3 micro_n = normalize(vec3(cos(az) * tilt, 1.0, sin(az) * tilt));
    float align = dot(micro_n, normalize(view_dir + vec3(0.45, 0.82, 0.35)));
    return smoothstep(threshold, 0.999, align) * step(0.56, hash12(cell + vec2(12.4, 5.8)));
}

void fragment() {
    vec2 xz = v_world_pos.xz;
    vec3 w_norm = normalize(v_world_normal);
    float up_dot = clamp(w_norm.y, 0.0, 1.0);
    float slope_mask = smoothstep(0.96, 0.78, up_dot);
    float valley_mask = smoothstep(-0.12, -1.25, v_world_pos.y);
    float highland_mask = smoothstep(0.75, 2.25, v_world_pos.y);

    // Screen-space Jacobian height gradient: 1x height evaluation instead of 3x finite-difference samples.
    vec2 h_sample = sample_biome_height(xz, biome_id);
    float h_c = h_sample.x;
    float desert_swell = h_sample.y;
    vec2 dpdx = dFdx(xz);
    vec2 dpdy = dFdy(xz);
    float dhdx_s = dFdx(h_c);
    float dhdy_s = dFdy(h_c);
    float det = dpdx.x * dpdy.y - dpdx.y * dpdy.x;
    float inv_det = abs(det) > 1e-6 ? 1.0 / det : 0.0;
    float dh_dx = clamp((dhdx_s * dpdy.y - dhdy_s * dpdx.y) * inv_det, -8.0, 8.0);
    float dh_dz = clamp((dpdx.x * dhdy_s - dpdy.x * dhdx_s) * inv_det, -8.0, 8.0);

    float normal_strength = biome_id == 2 ? 0.42 : (biome_id == 3 ? 0.38 : (biome_id == 1 ? 0.46 : 0.24));
    vec3 view_dir = normalize(CAMERA_POSITION_WORLD - v_world_pos);

    vec3 albedo = flat_color.rgb;
    float rough = 0.88;
    float spec = 0.22;

    if (biome_id == 2) {
        // === DESERT: directional wind-rippled golden sand, warm ochre hollows, fine sand grains & quartz glint ===
        float macro_dune = fbm3(xz * 0.085 + vec2(4.7, -3.2));
        float ripple_shade = clamp(0.5 + (h_c - desert_swell) * 1.9, 0.0, 1.0);
        float fine_grain = (perlin_noise(xz * 30.0) - 0.5) * 0.105 + (perlin_noise(xz * 78.0 + vec2(3.1, 9.4)) - 0.5) * 0.075;

        vec3 sand_base = mix(valley_color.rgb, flat_color.rgb, smoothstep(0.20, 0.78, macro_dune));
        sand_base = mix(sand_base, accent_color.rgb, smoothstep(0.44, 0.90, ripple_shade) * 0.52 + highland_mask * 0.16);
        sand_base = mix(sand_base, valley_color.rgb * 0.90, valley_mask * 0.45);

        float strata = perlin_noise(vec2(xz.x * 0.35 + v_world_pos.y * 2.2, xz.y * 0.35 - v_world_pos.y * 1.8));
        float rock_blend = smoothstep(0.36, 0.90, slope_mask + (strata - 0.5) * 0.28);
        albedo = mix(sand_base, slope_color.rgb * (0.90 + 0.22 * strata), rock_blend * 0.68);
        albedo += vec3(fine_grain, fine_grain * 0.86, fine_grain * 0.64);

        float glint = micro_sparkle(xz, view_dir, 28.0, 0.966) * (1.0 - rock_blend * 0.7);
        albedo += vec3(0.24, 0.20, 0.12) * glint;
        rough = clamp(0.86 + (0.5 - ripple_shade) * 0.08 - glint * 0.35, 0.48, 0.96);
        spec = 0.26;
    } else if (biome_id == 1) {
        // === GRASSLAND: vibrant isotropic wildflower meadow, rich clover patches, earthy soil path & mossy slopes ===
        float macro_meadow = fbm3(xz * 0.13 + vec2(1.9, 6.3));
        float clover_patch = fbm3(xz * 0.55 + vec2(-5.4, 2.8));
        float sunny_patch = smoothstep(0.45, 0.82, fbm2(xz * 0.26 + vec2(-9.1, 4.4)));
        float leaf_grain = (perlin_noise(xz * 15.0) - 0.5) * 0.145
            + (perlin_noise(xz * 38.0 + vec2(5.2, 8.7)) - 0.5) * 0.095
            + (perlin_noise(xz * 78.0 + vec2(-3.4, 11.2)) - 0.5) * 0.055;

        // Distinct vibrant emerald-to-sunlit-meadow palette (no directional streaks).
        vec3 deep_emerald = mix(valley_color.rgb, flat_color.rgb, 0.35);
        vec3 meadow = mix(deep_emerald, flat_color.rgb, smoothstep(0.16, 0.70, macro_meadow));
        meadow = mix(meadow, accent_color.rgb, smoothstep(0.35, 0.80, clover_patch) * 0.78 + highland_mask * 0.18);
        meadow = mix(meadow, valley_color.rgb, valley_mask * 0.66);
        meadow = mix(meadow, vec3(0.56, 0.64, 0.26), sunny_patch * 0.28 * (1.0 - valley_mask * 0.7));

        float tuft_lit = smoothstep(-0.18, 0.26, h_c);
        meadow = mix(meadow * 0.86, meadow * 1.14, tuft_lit);

        // Optional scene-configured pebble dirt footpath (disabled automatically when path_params.y <= path_params.x).
        float path_core = 0.0;
        float path_verge = 0.0;
        vec3 soil_col = slope_color.rgb;
        if (path_params.y > path_params.x) {
            float path_curve = path_center_z + sin((xz.x - path_params.x) * path_params.z) * path_params.w;
            float edge_jag = (fbm2(xz * 0.82) - 0.5) * 1.05;
            float path_dist = abs(xz.y - path_curve) + edge_jag;
            float x_gate = smoothstep(path_params.x, path_params.x + 2.2, xz.x) * (1.0 - smoothstep(path_params.y - 6.0, path_params.y, xz.x));
            path_core = smoothstep(1.90, 0.68, path_dist) * x_gate;
            path_verge = smoothstep(2.85, 1.35, path_dist) * x_gate;
            float pebble = smoothstep(0.64, 0.84, perlin_noise(xz * 14.0 + vec2(3.3, 7.1)));
            soil_col = mix(slope_color.rgb * 0.88, vec3(0.58, 0.49, 0.34), 0.55 + pebble * 0.34) + leaf_grain * 0.50;
        }

        // Earthy loam & moss-rimmed rock on steep slopes.
        float slope_noise = (fbm3(xz * 0.48) - 0.5) * 0.34;
        float earth_blend = smoothstep(0.32, 0.84, slope_mask + slope_noise);
        vec3 slope_earth = slope_color.rgb * (0.84 + 0.30 * perlin_noise(xz * 2.8));

        albedo = mix(meadow, slope_earth, earth_blend * 0.72);
        albedo = mix(albedo, mix(albedo, soil_col, 0.52), path_verge);
        albedo = mix(albedo, soil_col, path_core * 0.88);
        albedo += vec3(leaf_grain * 0.78, leaf_grain * 1.08, leaf_grain * 0.58) * (1.0 - path_core * 0.55);

        // Multi-color meadow wildflower specks (white daisies, buttercups, pale lavender).
        float flower_zone = smoothstep(0.38, 0.76, perlin_noise(xz * 0.24 + vec2(8.4, -3.1))) * (1.0 - max(earth_blend, path_verge)) * (1.0 - valley_mask * 0.5);
        float flower_dot = smoothstep(0.80, 0.92, perlin_noise(xz * 10.5 + vec2(2.7, 5.1))) * flower_zone;
        float hue_pick = perlin_noise(xz * 3.8 + vec2(-4.1, 6.2));
        vec3 flower_col = hue_pick < 0.42 ? vec3(0.97, 0.95, 0.84)
            : (hue_pick < 0.76 ? vec3(0.97, 0.83, 0.34) : vec3(0.76, 0.68, 0.92));
        albedo = mix(albedo, flower_col, flower_dot * 0.75);

        normal_strength = mix(normal_strength, 0.22, path_core * 0.8);
        rough = mix(0.85, 0.96, max(earth_blend, path_core));
        spec = mix(0.18, 0.12, path_core);
    } else if (biome_id == 3) {
        // === SNOWFIELD: deep pillowy snow mounds + glossy glacial ice sheets with frost cracks + crisp slate cliffs ===
        float ice_mask = snow_ice_mask(xz, slope_mask, valley_mask);
        float pillow_shade = smoothstep(0.12, 0.82, h_c);
        float soft_flake = (perlin_noise(xz * 22.0) - 0.5) * 0.055 + (perlin_noise(xz * 56.0 + vec2(4.1, 9.8)) - 0.5) * 0.035;

        // Soft thick snow blanket: gentle lavender-blue dimple shadows to pure crisp snow pillows.
        vec3 snow_shadow = mix(valley_color.rgb, flat_color.rgb, 0.22);
        vec3 snow_base = mix(snow_shadow, flat_color.rgb, smoothstep(0.10, 0.58, pillow_shade));
        snow_base = mix(snow_base, accent_color.rgb, smoothstep(0.45, 0.88, pillow_shade) * 0.85 + highland_mask * 0.14);
        snow_base = mix(snow_base, valley_color.rgb * 0.86, valley_mask * 0.38);

        // Frozen translucent glacial blue ice sheets with delicate frosty stress cracks.
        float crack_a = abs(perlin_noise(xz * 1.45 + vec2(fbm2(xz * 0.6) * 0.9, 2.3)) - 0.5);
        float crack_b = abs(perlin_noise(rotate_octave(xz) * 2.35 + vec2(7.1, -4.8)) - 0.5);
        float frost_crack = smoothstep(0.055, 0.008, min(crack_a, crack_b));
        float ice_depth = fbm2(xz * 0.45 + vec2(-3.2, 5.4));
        vec3 glacial_ice = mix(vec3(0.46, 0.66, 0.82), vec3(0.72, 0.87, 0.96), ice_depth);
        glacial_ice = mix(glacial_ice, vec3(0.92, 0.97, 1.0), frost_crack * 0.78);
        // Frosted snowy rim hugging the border of each frozen ice patch.
        float ice_rim = smoothstep(0.08, 0.42, ice_mask) * (1.0 - smoothstep(0.42, 0.86, ice_mask));
        vec3 snow_and_ice = mix(snow_base, glacial_ice, smoothstep(0.28, 0.72, ice_mask));
        snow_and_ice = mix(snow_and_ice, vec3(0.95, 0.98, 1.0), ice_rim * 0.45);

        // Dark slate cliffs exposed cleanly on steeper slopes.
        float rock_strata = fbm3(vec2(xz.x * 0.55 + v_world_pos.y * 2.4, xz.y * 0.55 - v_world_pos.y * 1.6));
        float cliff_mask = smoothstep(0.34, 0.80, slope_mask + (rock_strata - 0.5) * 0.34);
        vec3 cold_rock = slope_color.rgb * (0.74 + 0.38 * rock_strata);

        albedo = mix(snow_and_ice, cold_rock, cliff_mask * 0.88)
            + vec3(soft_flake * 0.88, soft_flake * 0.95, soft_flake * 1.05) * (1.0 - ice_mask * 0.75);

        // Crisp snow powder diamond glints on fluffy snow; smooth glossy mirror-like sheen on frozen ice sheets.
        float glint1 = micro_sparkle(xz, view_dir, 22.0, 0.954);
        float glint2 = micro_sparkle(xz + vec2(17.3, -9.4), view_dir, 40.0, 0.960);
        float sparkle = clamp(glint1 + glint2 * 0.75, 0.0, 1.0) * (1.0 - max(cliff_mask * 0.85, ice_mask * 0.80));
        albedo += vec3(0.36, 0.42, 0.50) * sparkle;

        // Flatten normal smoothly over frozen ice sheets so they read as glass-smooth ice next to pillowy snow!
        normal_strength = mix(normal_strength, 0.06, smoothstep(0.25, 0.75, ice_mask));
        rough = mix(mix(0.80, 0.16, smoothstep(0.25, 0.75, ice_mask)), 0.90, cliff_mask) - sparkle * 0.25;
        spec = mix(mix(0.34, 0.86, smoothstep(0.25, 0.75, ice_mask)), 0.20, cliff_mask);
    } else {
        // === STONE: natural weathered earth & slate slopes ===
        float macro_n = fbm3(xz * 0.22);
        float fine_n = (perlin_noise(xz * 8.5) - 0.5) * 0.075;
        vec3 base_col = mix(flat_color.rgb, accent_color.rgb, smoothstep(0.32, 0.78, macro_n) * 0.45);
        base_col = mix(base_col, valley_color.rgb, valley_mask * 0.75);
        base_col = mix(base_col, slope_color.rgb * (0.88 + 0.22 * macro_n), smoothstep(0.24, 0.82, slope_mask));
        albedo = base_col + fine_n;
        rough = 0.88;
        spec = 0.22;
    }

    // Dynamic snowfall accumulation over non-snowfield biomes when Snowfall weather is active.
    if (biome_id != 3 && snow_amount > 0.001) {
        float pillow_h = snow_pillow_height(xz);
        float snow_cover = clamp(snow_amount * (1.0 - slope_mask * 0.62) + (pillow_h - 0.35) * 0.50 * snow_amount, 0.0, 1.0);
        float cover_blend = smoothstep(0.14, 0.72, snow_cover);
        vec3 snow_col = mix(vec3(0.72, 0.82, 0.92), vec3(0.95, 0.98, 1.0), smoothstep(0.15, 0.68, pillow_h));
        float sparkle = micro_sparkle(xz, view_dir, 24.0, 0.962) * cover_blend;
        albedo = mix(albedo, snow_col + vec3(0.26, 0.32, 0.40) * sparkle, cover_blend);
        rough = mix(rough, 0.68, cover_blend);
        spec = mix(spec, 0.38, cover_blend);
    }

    vec3 perturbed_world_n = normalize(w_norm + vec3(-dh_dx, 0.0, -dh_dz) * (normal_strength * up_dot));
    NORMAL = normalize((VIEW_MATRIX * vec4(perturbed_world_n, 0.0)).xyz);
    ALBEDO = clamp(albedo, 0.0, 1.0);
    ROUGHNESS = clamp(rough, 0.12, 0.98);
    SPECULAR = spec;
}
