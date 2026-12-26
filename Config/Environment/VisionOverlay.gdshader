shader_type spatial;
render_mode unshaded, depth_test_disabled, depth_draw_never, blend_mix, cull_disabled, fog_disabled;

uniform sampler2D depth_texture : hint_depth_texture, filter_nearest;
uniform sampler2D visibility_tex : filter_linear, repeat_disable;
// Seamless prebaked 256x256 cloud LUT: R=cloud SDF, G=sun-offset SDF, B=medium cumulus tuft FBM, A=fine cotton fibers.
uniform sampler2D cloud_lut : filter_linear, repeat_enable;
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

// Project orthographic camera ray backwards onto horizontal world plane y = plane_y for 3D parallax.
vec2 project_plane_xz(vec3 hit_pos, vec3 ray_dir, float plane_y) {
    float dy = max(0.0, plane_y - hit_pos.y);
    float t_back = dy / max(0.20, -ray_dir.y);
    return hit_pos.xz - ray_dir.xz * t_back;
}

// Shade a single marshmallow cloud deck using 2 hardware-filtered prebaked LUT lookups (replaces ~144 per-pixel SDF evaluations).
vec4 shade_marshmallow_deck(vec2 xz, vec2 tile_size, vec2 uv_offset, float size_mul, float coverage_bias, float max_alpha) {
    vec2 uv_a = xz / tile_size + uv_offset;
    vec4 s_a = texture(cloud_lut, uv_a);
    // Secondary rotated/scaled octave breaks long-range periodicity and enriches scalloped cloud edges.
    vec2 uv_b = vec2(uv_a.x * 0.68 - uv_a.y * 0.52, uv_a.x * 0.52 + uv_a.y * 0.68) * 1.37 + uv_offset * 1.9;
    vec4 s_b = texture(cloud_lut, uv_b);

    float d_base = ((s_a.r - 0.5) * 14.0 + (s_b.r - 0.5) * 3.2) * size_mul + coverage_bias;
    if (d_base > 1.85 * size_mul) {
        return vec4(0.0);
    }

    float tuft = mix(s_a.b, s_b.b, 0.38);
    float cotton_fine = mix(s_a.a, s_b.a, 0.45);
    float d_core = d_base + (tuft - 0.5) * 0.95 * size_mul + (cotton_fine - 0.5) * 0.34 * size_mul;
    float d_fringe = d_base + (tuft - 0.5) * 1.25 * size_mul + (cotton_fine - 0.5) * 0.58 * size_mul;

    float core = 1.0 - smoothstep(-0.62 * size_mul, 0.24 * size_mul, d_core);
    float outer_fringe = (1.0 - smoothstep(-0.12 * size_mul, 1.05 * size_mul, d_fringe)) * (0.48 + 0.52 * cotton_fine);
    float density = clamp(core * 0.84 + outer_fringe * 0.34, 0.0, 1.0);
    float alpha = density * max_alpha;
    if (alpha <= 0.002) {
        return vec4(0.0);
    }

    float d_sun = ((s_a.g - 0.5) * 14.0 + (s_b.g - 0.5) * 3.2) * size_mul + coverage_bias;
    float slope_lit = smoothstep(-0.85 * size_mul, 0.85 * size_mul, d_sun - d_base);
    float pillow = smoothstep(0.45 * size_mul, -2.55 * size_mul, d_core);
    float outer_shell = smoothstep(-0.75 * size_mul, 0.10 * size_mul, d_core) * (1.0 - smoothstep(0.10 * size_mul, 1.05 * size_mul, d_fringe));
    float billow_bump = smoothstep(0.28, 0.78, tuft) * 0.26 + (cotton_fine - 0.5) * 0.14;

    float lit = clamp(slope_lit * 0.58 + pillow * 0.22 + billow_bump + outer_shell * (0.20 + 0.24 * slope_lit), 0.0, 1.0);
    vec3 col = mix(fog_belly_color.rgb, fog_body_color.rgb, smoothstep(0.14, 0.56, lit));
    col = mix(col, fog_crest_color.rgb, smoothstep(0.50, 0.88, lit));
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

    // Sample prebaked seamless FBM channels for world-space domain-warped mist (zero procedural Perlin ALU).
    vec2 w_uv = world_pos.xz * 0.015 + vec2(-fog_time * 0.014, fog_time * 0.004);
    vec4 warp_sample = texture(cloud_lut, w_uv);
    vec2 warp = vec2(warp_sample.b - 0.5, warp_sample.a - 0.5);
    float mist_pattern = texture(cloud_lut, world_pos.xz * 0.019 + warp * 0.075 + vec2(-fog_time * 0.022, fog_time * 0.007)).b;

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

    // Two world-space drifting marshmallow cumulus cloud decks driven by prebaked cloud LUT.
    vec3 out_color = base_color;
    float out_alpha = base_alpha;
    if (fog_wisp_strength > 0.001) {
        float d_low = clamp((1.0 - fog_density_scale) / 0.75, 0.0, 1.0);
        float d_high = clamp((fog_density_scale - 1.0), 0.0, 1.0);
        float size_scale = 1.0 - d_low * 0.16 + d_high * 0.18;
        float coverage_bias = d_low * 1.15 - d_high * 0.85;
        float alpha_scale = 1.0 - d_low * 0.56 + d_high * 0.28;

        float sight_veil = mix(1.0, clamp(0.48 + d_high * 0.18 - d_low * 0.10, 0.32, 0.72), smoothstep(0.18, 0.94, vis));

        // Deck 1: Large low-mid marshmallow cloud banks hugging valley, flat ground & lower slopes (y = 1.65m).
        float h1 = smoothstep(0.0, 1.45, 1.65 - world_pos.y);
        vec4 c1 = vec4(0.0);
        if (h1 > 0.001) {
            vec2 p1 = project_plane_xz(world_pos.xyz, ray_dir, 1.65) - vec2(fog_time * 0.95, fog_time * 0.18);
            c1 = shade_marshmallow_deck(p1, vec2(44.0, 38.0), vec2(0.13, 0.29), 1.24 * size_scale, coverage_bias, clamp(0.72 * alpha_scale, 0.22, 0.90) * h1 * sight_veil * fog_wisp_strength);
        }

        // Deck 2: Higher drifting airy marshmallow clouds passing over slopes & highland (y = 3.85m).
        float h2 = smoothstep(0.0, 1.50, 3.85 - world_pos.y);
        vec4 c2 = vec4(0.0);
        if (h2 > 0.001) {
            vec2 p2 = project_plane_xz(world_pos.xyz, ray_dir, 3.85) - vec2(fog_time * 1.45, -fog_time * 0.24);
            c2 = shade_marshmallow_deck(p2, vec2(54.0, 46.0), vec2(0.57, 0.71), 1.12 * size_scale, coverage_bias + 0.25, clamp(0.46 * alpha_scale, 0.14, 0.68) * h2 * sight_veil * fog_wisp_strength);
        }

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
