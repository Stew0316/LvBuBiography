shader_type spatial;
render_mode unshaded, depth_test_disabled, depth_draw_never, blend_mix, cull_disabled, fog_disabled;

uniform sampler2D depth_texture : hint_depth_texture, filter_nearest;
uniform sampler2D visibility_tex : filter_linear, repeat_disable;
uniform vec4 world_bounds = vec4(-20.0, 50.0, -20.0, 20.0);
uniform vec4 shadow_color : source_color = vec4(0.03, 0.05, 0.09, 1.0);
uniform float shadow_strength : hint_range(0.0, 1.0) = 0.0;
uniform float valley_mist_strength : hint_range(0.0, 1.0) = 0.0;
uniform vec4 valley_mist_color : source_color = vec4(0.55, 0.65, 0.72, 1.0);
uniform float valley_mist_height = -0.35;
uniform float fog_time = 0.0;
uniform float fog_noise_strength : hint_range(0.0, 1.0) = 0.0;
uniform float fog_edge_warp : hint_range(0.0, 3.0) = 0.0;
uniform vec4 fog_highlight_color : source_color = vec4(0.72, 0.78, 0.82, 1.0);
uniform float fog_wisp_strength : hint_range(0.0, 1.0) = 0.0;
uniform vec4 fog_belly_color : source_color = vec4(0.56, 0.64, 0.71, 1.0);
uniform vec4 fog_body_color : source_color = vec4(0.86, 0.90, 0.93, 1.0);
uniform vec4 fog_crest_color : source_color = vec4(0.98, 0.99, 1.0, 1.0);
uniform float fog_density_scale : hint_range(0.25, 2.0) = 1.0;

float hash13(vec2 p, float k) {
    return fract(sin(dot(p, vec2(127.1, 311.7)) + k * 74.7) * 43758.5453123);
}

vec2 hash_grad(vec2 i) {
    float ang = hash13(i, 1.0) * 6.28318530718;
    return vec2(cos(ang), sin(ang));
}

// C2-continuous 2D Perlin gradient noise (zero grid creases or sharp facets).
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
    p = rotate_octave(p) * 2.04 + vec2(19.1, 7.3);
    v += 0.3333 * perlin_noise(p);
    return v;
}

float fbm3(vec2 p) {
    float v = 0.5714 * perlin_noise(p);
    p = rotate_octave(p) * 2.04 + vec2(13.7, 29.4);
    v += 0.2857 * perlin_noise(p);
    p = rotate_octave(p) * 2.04 + vec2(7.1, 19.3);
    v += 0.1429 * perlin_noise(p);
    return v;
}

// Smooth polynomial minimum for fusing overlapping cumulus puffs into pillowy marshmallow clouds.
float smin(float a, float b, float k) {
    float h = max(k - abs(a - b), 0.0) / k;
    return min(a, b) - h * h * k * 0.25;
}

// Project orthographic camera ray backwards onto horizontal world plane y = plane_y for 3D parallax.
vec2 project_plane_xz(vec3 hit_pos, vec3 ray_dir, float plane_y) {
    float dy = max(0.0, plane_y - hit_pos.y);
    float t_back = dy / max(0.20, -ray_dir.y);
    return hit_pos.xz - ray_dir.xz * t_back;
}

// Evaluate infinite randomized marshmallow cumulus cloud SDF (adapted from effect/src/fx/weather/clouds.js puff-heaping).
// Uses tighter smooth-min and multi-puff lobes so every cloud keeps a scalloped cumulus silhouette.
float marshmallow_cloud_sdf(vec2 xz, vec2 cell_size, float seed_off, float size_mul, float spawn_prob) {
    // Gentle low-frequency organic shape bend (keeps cloud billows round without sharp creases).
    vec2 bend = vec2(
        perlin_noise(xz * 0.16 + vec2(seed_off, 3.7)) - 0.5,
        perlin_noise(xz * 0.16 + vec2(19.3, seed_off + 8.1)) - 0.5
    );
    vec2 q = xz + bend * (1.15 * size_mul);

    // Staggered hexagonal-like row shift so clouds never align into a visible grid.
    float gz = floor(q.y / cell_size.y);
    float min_d = 99.0;

    for (int dz = -1; dz <= 1; dz++) {
        float cz_i = gz + float(dz);
        float row_shift = mod(abs(cz_i), 2.0) * 0.5 * cell_size.x;
        float gx = floor((q.x - row_shift) / cell_size.x);

        for (int dx = -1; dx <= 1; dx++) {
            float cx_i = gx + float(dx);
            vec2 cell_id = vec2(cx_i, cz_i);
            if (hash13(cell_id, seed_off + 0.5) > spawn_prob) {
                continue;
            }

            vec2 center = vec2(
                (cx_i + 0.16 + hash13(cell_id, seed_off + 1.1) * 0.68) * cell_size.x + row_shift,
                (cz_i + 0.16 + hash13(cell_id, seed_off + 2.3) * 0.68) * cell_size.y
            );
            vec2 rel = q - center;
            float max_r = 12.0 * size_mul;
            if (dot(rel, rel) > max_r * max_r) {
                continue;
            }

            float ang = hash13(cell_id, seed_off + 3.7) * 6.2831853;
            float ca = cos(ang);
            float sa = sin(ang);
            float aspect = 0.84 + hash13(cell_id, seed_off + 4.1) * 0.34;
            vec2 lp = vec2(rel.x * ca + rel.y * sa, (-rel.x * sa + rel.y * ca) * aspect);
            float sc = (0.72 + hash13(cell_id, seed_off + 4.9) * 0.72) * size_mul;
            float k_fuse = 0.46 * sc;

            // Central cumulus crown + 7 randomized shoulder/billow/wing puffs with crisp scalloped lobes.
            float cd = length(lp - vec2(0.0, -0.15 * sc)) - 2.65 * sc;

            vec2 p1 = vec2(-2.55 + (hash13(cell_id, seed_off + 11.1) - 0.5) * 1.15, 0.35 + (hash13(cell_id, seed_off + 11.5) - 0.5) * 0.95) * sc;
            float r1 = (1.75 + hash13(cell_id, seed_off + 11.9) * 0.85) * sc;
            cd = smin(cd, length(lp - p1) - r1, k_fuse);

            vec2 p2 = vec2(2.60 + (hash13(cell_id, seed_off + 12.3) - 0.5) * 1.15, 0.25 + (hash13(cell_id, seed_off + 12.7) - 0.5) * 0.95) * sc;
            float r2 = (1.80 + hash13(cell_id, seed_off + 13.1) * 0.85) * sc;
            cd = smin(cd, length(lp - p2) - r2, k_fuse);

            vec2 p3 = vec2(-1.25 + (hash13(cell_id, seed_off + 13.7) - 0.5) * 1.05, -1.75 + (hash13(cell_id, seed_off + 14.1) - 0.5) * 0.85) * sc;
            float r3 = (1.55 + hash13(cell_id, seed_off + 14.5) * 0.80) * sc;
            cd = smin(cd, length(lp - p3) - r3, k_fuse);

            vec2 p4 = vec2(1.45 + (hash13(cell_id, seed_off + 14.9) - 0.5) * 1.05, -1.55 + (hash13(cell_id, seed_off + 15.3) - 0.5) * 0.85) * sc;
            float r4 = (1.50 + hash13(cell_id, seed_off + 15.7) * 0.80) * sc;
            cd = smin(cd, length(lp - p4) - r4, k_fuse);

            vec2 p5 = vec2(0.15 + (hash13(cell_id, seed_off + 19.1) - 0.5) * 1.40, 1.80 + (hash13(cell_id, seed_off + 19.5) - 0.5) * 0.80) * sc;
            float r5 = (1.45 + hash13(cell_id, seed_off + 19.9) * 0.75) * sc;
            cd = smin(cd, length(lp - p5) - r5, k_fuse);

            if (hash13(cell_id, seed_off + 16.0) > 0.20) {
                vec2 p6 = vec2(4.25 + (hash13(cell_id, seed_off + 16.3) - 0.5) * 1.15, 0.75 + (hash13(cell_id, seed_off + 16.7) - 0.5) * 0.95) * sc;
                float r6 = (1.25 + hash13(cell_id, seed_off + 17.1) * 0.80) * sc;
                cd = smin(cd, length(lp - p6) - r6, 0.42 * sc);
            }
            if (hash13(cell_id, seed_off + 17.5) > 0.22) {
                vec2 p7 = vec2(-4.15 + (hash13(cell_id, seed_off + 17.9) - 0.5) * 1.15, 0.80 + (hash13(cell_id, seed_off + 18.3) - 0.5) * 0.95) * sc;
                float r7 = (1.20 + hash13(cell_id, seed_off + 18.7) * 0.80) * sc;
                cd = smin(cd, length(lp - p7) - r7, 0.42 * sc);
            }

            min_d = smin(min_d, cd, 0.72 * size_mul);
        }
    }

    return min_d;
}

// Shade a single marshmallow cloud deck at world plane xz: returns vec4(rgb, alpha).
// Combines a sculpted scalloped cumulus core with a fibrous cotton-candy outer halo.
vec4 shade_marshmallow_deck(vec2 xz, vec2 cell_size, float seed_off, float size_mul, float spawn_prob, float max_alpha) {
    float d_base = marshmallow_cloud_sdf(xz, cell_size, seed_off, size_mul, spawn_prob);
    if (d_base > 1.75 * size_mul) {
        return vec4(0.0);
    }

    // Two-scale cotton-candy fluff: medium cumulus tufts + fine spun-cotton outer fibers.
    float tuft = fbm3(xz * 0.46 + vec2(seed_off * 2.3, 11.4));
    float cotton_fine = fbm2(xz * 1.18 + vec2(seed_off * 4.1, -6.7));
    float d_core = d_base + (tuft - 0.5) * 0.95 * size_mul + (cotton_fine - 0.5) * 0.34 * size_mul;
    float d_fringe = d_base + (tuft - 0.5) * 1.25 * size_mul + (cotton_fine - 0.5) * 0.58 * size_mul;

    // Distinct pillowy marshmallow core + airy feathered cotton-candy outer shell.
    float core = 1.0 - smoothstep(-0.62 * size_mul, 0.24 * size_mul, d_core);
    float outer_fringe = (1.0 - smoothstep(-0.12 * size_mul, 1.05 * size_mul, d_fringe)) * (0.48 + 0.52 * cotton_fine);
    float density = clamp(core * 0.84 + outer_fringe * 0.34, 0.0, 1.0);
    float alpha = density * max_alpha;
    if (alpha <= 0.002) {
        return vec4(0.0);
    }

    // Directional lighting toward upper-left sun/moon + scalloped internal billow domes + cotton silver-lining.
    vec2 sun_step = vec2(-1.25, -1.10) * size_mul;
    float d_sun = marshmallow_cloud_sdf(xz + sun_step, cell_size, seed_off, size_mul, spawn_prob);
    float slope_lit = smoothstep(-0.85 * size_mul, 0.85 * size_mul, d_sun - d_base);
    float pillow = smoothstep(0.45 * size_mul, -2.55 * size_mul, d_core);
    float outer_shell = smoothstep(-0.75 * size_mul, 0.10 * size_mul, d_core) * (1.0 - smoothstep(0.10 * size_mul, 1.05 * size_mul, d_fringe));
    float billow_bump = smoothstep(0.28, 0.78, tuft) * 0.26 + (cotton_fine - 0.5) * 0.14;

    float lit = clamp(slope_lit * 0.58 + pillow * 0.22 + billow_bump + outer_shell * (0.20 + 0.24 * slope_lit), 0.0, 1.0);
    vec3 col = mix(fog_belly_color.rgb, fog_body_color.rgb, smoothstep(0.14, 0.56, lit));
    col = mix(col, fog_crest_color.rgb, smoothstep(0.50, 0.88, lit));
    // Soft luminous spun-cotton outer rim so the marshmallow edge glows gently like backlit fluff.
    col = mix(col, fog_crest_color.rgb, outer_shell * (0.26 + 0.30 * slope_lit));
    return vec4(col, alpha);
}

void vertex() {
    POSITION = vec4(VERTEX.xy, 1.0, 1.0);
}

void fragment() {
    float depth = texture(depth_texture, SCREEN_UV).x;
    if (depth <= 0.0001) {
        ALPHA = 0.0;
        discard;
    }
    vec3 ndc = vec3(SCREEN_UV * 2.0 - 1.0, depth);
    vec4 view_pos = INV_PROJECTION_MATRIX * vec4(ndc, 1.0);
    view_pos.xyz /= view_pos.w;
    vec4 world_pos = INV_VIEW_MATRIX * vec4(view_pos.xyz, 1.0);

    vec3 ray_dir = normalize(-INV_VIEW_MATRIX[2].xyz);

    vec2 span = max(vec2(0.001), vec2(world_bounds.y - world_bounds.x, world_bounds.w - world_bounds.z));
    vec2 uv = vec2(
        clamp((world_pos.x - world_bounds.x) / span.x, 0.0, 1.0),
        clamp((world_pos.z - world_bounds.z) / span.y, 0.0, 1.0)
    );

    // Smooth world-space domain-warped mist field for war-shadow boundary & valley mist.
    vec2 w_uv = world_pos.xz * 0.11 + vec2(-fog_time * 0.10, fog_time * 0.03);
    vec2 warp = vec2(
        fbm2(w_uv) - 0.5,
        fbm2(w_uv + vec2(11.7, 23.4)) - 0.5
    );
    float mist_pattern = fbm3(world_pos.xz * 0.14 + warp * 0.55 + vec2(-fog_time * 0.16, fog_time * 0.05));

    // Break circular visibility boundary organically in world space while preserving close combat clarity.
    vec2 warped_uv = clamp(uv + (warp * 2.0 * fog_edge_warp) / span, vec2(0.0), vec2(1.0));
    float vis_raw = texture(visibility_tex, uv).r;
    float vis_warped = texture(visibility_tex, warped_uv).r;
    float vis = mix(vis_warped, max(vis_warped, vis_raw), smoothstep(0.86, 0.99, vis_raw));

    float patchy = smoothstep(0.24, 0.78, mist_pattern);
    float density_mod = mix(1.0, 0.62 + patchy * 0.64, fog_noise_strength);
    float fog_alpha = clamp((1.0 - vis) * shadow_strength * density_mod, 0.0, 0.80);

    float valley_factor = smoothstep(valley_mist_height + 0.35, valley_mist_height - 1.0, world_pos.y);
    float valley_alpha = valley_factor * valley_mist_strength * (1.0 - vis * 0.45) * mix(1.0, 0.58 + patchy * 0.75, 0.72);

    vec3 fog_col = mix(shadow_color.rgb, fog_highlight_color.rgb, smoothstep(0.36, 0.82, mist_pattern) * fog_noise_strength * 0.52);
    vec3 base_color = mix(fog_col, valley_mist_color.rgb, clamp(valley_alpha / max(0.001, fog_alpha + valley_alpha), 0.0, 1.0));
    float base_alpha = clamp(fog_alpha + valley_alpha * 0.62, 0.0, 0.80);

    // Two world-space drifting marshmallow cumulus cloud decks (large random puffy clouds, zero following Lv Bu).
    vec3 out_color = base_color;
    float out_alpha = base_alpha;
    if (fog_wisp_strength > 0.001) {
        // Scale cloud coverage, puff fullness & opacity smoothly with fog_density_scale (1.0 = exact default baseline).
        float d_low = clamp((1.0 - fog_density_scale) / 0.75, 0.0, 1.0);
        float d_high = clamp((fog_density_scale - 1.0), 0.0, 1.0);
        float size_scale = 1.0 - d_low * 0.16 + d_high * 0.18;
        float prob_scale = 1.0 - d_low * 0.36 + d_high * 0.24;
        float alpha_scale = 1.0 - d_low * 0.56 + d_high * 0.28;

        // Gentle transparency modulation inside illuminated vision (hero / braziers / fires) so overhead clouds
        // stay lush and fluffy without completely obscuring combat silhouettes; cloud shapes & drift stay 100% world-locked.
        float sight_veil = mix(1.0, clamp(0.48 + d_high * 0.18 - d_low * 0.10, 0.32, 0.72), smoothstep(0.18, 0.94, vis));

        // Deck 1: Large low-mid marshmallow cloud banks hugging valley, flat ground & lower slopes (y = 1.65m).
        float h1 = smoothstep(0.0, 1.45, 1.65 - world_pos.y);
        vec4 c1 = vec4(0.0);
        if (h1 > 0.001) {
            vec2 p1 = project_plane_xz(world_pos.xyz, ray_dir, 1.65) - vec2(fog_time * 0.95, fog_time * 0.18);
            c1 = shade_marshmallow_deck(p1, vec2(19.5, 16.5), 3.0, 1.24 * size_scale, clamp(0.78 * prob_scale, 0.35, 0.98), clamp(0.72 * alpha_scale, 0.22, 0.90) * h1 * sight_veil * fog_wisp_strength);
        }

        // Deck 2: Higher drifting airy marshmallow clouds passing over slopes & highland (y = 3.85m).
        float h2 = smoothstep(0.0, 1.50, 3.85 - world_pos.y);
        vec4 c2 = vec4(0.0);
        if (h2 > 0.001) {
            vec2 p2 = project_plane_xz(world_pos.xyz, ray_dir, 3.85) - vec2(fog_time * 1.45, -fog_time * 0.24);
            c2 = shade_marshmallow_deck(p2, vec2(23.5, 19.5), 27.0, 1.12 * size_scale, clamp(0.68 * prob_scale, 0.30, 0.96), clamp(0.46 * alpha_scale, 0.14, 0.68) * h2 * sight_veil * fog_wisp_strength);
        }

        // Composite Deck 2 over Deck 1 over base war-shadow cleanly (standard over operator).
        float a12 = c2.a + c1.a * (1.0 - c2.a);
        vec3 col12 = a12 > 0.001 ? (c2.rgb * c2.a + c1.rgb * c1.a * (1.0 - c2.a)) / a12 : vec3(0.0);

        float combined_alpha = a12 + base_alpha * (1.0 - a12);
        out_color = combined_alpha > 0.001
            ? (col12 * a12 + base_color * base_alpha * (1.0 - a12)) / combined_alpha
            : base_color;
        out_alpha = clamp(combined_alpha, 0.0, clamp(0.86 + d_high * 0.06, 0.50, 0.92));
    }

    ALBEDO = out_color;
    ALPHA = out_alpha;
}
