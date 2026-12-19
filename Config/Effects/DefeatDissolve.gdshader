shader_type spatial;
render_mode cull_disabled;

uniform sampler2D base_map : source_color, hint_default_white, filter_linear_mipmap;
uniform vec4 base_tint : source_color = vec4(1.0);
uniform float progress : hint_range(0.0, 1.0);
uniform vec3 center;
uniform vec3 axis;
uniform int style = 1;
uniform float effect_time = 0.0;
varying vec3 body_position;

void vertex() {
    body_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz - center;
}

float hash_cell(vec3 v) {
    v = fract(v * vec3(0.1031, 0.1030, 0.0973));
    v += dot(v, v.yxz + 33.33);
    return fract((v.x + v.y) * v.z);
}

float surface_noise(vec3 p) {
    vec3 cell = floor(p);
    vec3 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    vec2 x0 = vec2(hash_cell(cell), hash_cell(cell + vec3(0, 0, 1)));
    vec2 x1 = vec2(hash_cell(cell + vec3(1, 0, 0)), hash_cell(cell + vec3(1, 0, 1)));
    vec2 y0 = vec2(hash_cell(cell + vec3(0, 1, 0)), hash_cell(cell + vec3(0, 1, 1)));
    vec2 y1 = vec2(hash_cell(cell + vec3(1, 1, 0)), hash_cell(cell + vec3(1, 1, 1)));
    vec2 xy = mix(mix(x0, x1, f.x), mix(y0, y1, f.x), f.y);
    return mix(xy.x, xy.y, f.z);
}

void fragment() {
    vec4 surface = texture(base_map, UV) * base_tint;
    vec3 p = body_position;
    float cloud = surface_noise(p * 4.6);
    float crystal = surface_noise(p * 22.0);
    float grain = surface_noise(p * 68.0);
    // A continuous front across separate skinned pieces, with irregular melting pockets.
    float sweep = clamp((0.98 - dot(p, axis)) / 2.68, 0.0, 1.0);
    float melt = 0.20 + 0.57 * sweep + 0.25 * (cloud - 0.45) + 0.13 * (crystal - 0.5)
                + 0.06 * (grain - 0.5) - 0.055 * clamp(p.y, 0.0, 1.0);
    if (style == 3) {
        // 化水前沿带轻微流体起伏，使边缘呈现液态浪花融化感。
        float wave_shift = surface_noise(p * 6.5 + vec3(0.0, -effect_time * 1.4, effect_time * 1.1)) - 0.5;
        melt += wave_shift * 0.065;
    }
    float gap = clamp(melt, 0.10, 0.985) - progress;
    if (gap < 0.0 || surface.a < 0.25) discard;
    float onset = smoothstep(0.0, 0.095, progress);
    float rim = 1.0 - smoothstep(0.0, 0.068, gap);
    float facet = pow(max(0.0, 1.0 - abs(dot(normalize(NORMAL), normalize(VIEW)))), 2.0);
    if (style == 2) {
        // 吕布火焰：焦黑逐渐吞没原材质，裂隙和燃烧前沿亮起赤红色。
        float heat = onset * (1.0 - smoothstep(0.035, 0.37, gap));
        float cracks = 1.0 - smoothstep(0.008, 0.050, abs(crystal + 0.21 * grain - 0.59));
        vec3 charcoal = vec3(0.013, 0.002, 0.004) * (cloud + 0.24) + surface.rgb * 0.045;
        ALBEDO = mix(surface.rgb, charcoal, onset * (0.72 + 0.28 * heat));
        ROUGHNESS = 0.95;
        EMISSION = vec3(1.0, 0.01, 0.002) * (0.27 * facet * onset + heat * (0.24 + cracks * 1.55))
                 + vec3(3.0, 0.23, 0.013) * rim * (0.52 + grain) + vec3(1.7, 0.52, 0.035) * rim * rim;
    } else if (style == 3) {
        // 赵云化水（参考 effect/src/fx/water/_lib.js & water-orb.js）：高光液态碧蓝 + 流动焦散 + 白沫浪花边。
        float wet = onset * (0.48 + 0.52 * (1.0 - smoothstep(0.02, 0.36, gap)));
        float flow = surface_noise(p * 7.2 + vec3(effect_time * 0.6, -effect_time * 1.9, effect_time * 1.2));
        float caustic = pow(smoothstep(0.46, 0.82, flow * 0.68 + crystal * 0.32), 1.8);
        vec3 deep_water = vec3(0.07, 0.19, 0.39);
        vec3 mid_water = vec3(0.16, 0.50, 0.77);
        vec3 aqua_light = vec3(0.53, 0.83, 0.96);
        vec3 water_col = mix(deep_water, mid_water, clamp(flow * 0.7 + facet * 0.45, 0.0, 1.0));
        water_col = mix(water_col, aqua_light, clamp(caustic * 0.85 + facet * 0.35, 0.0, 1.0));
        ALBEDO = mix(surface.rgb, water_col, wet);
        ROUGHNESS = mix(0.72, 0.07, wet);
        SPECULAR = mix(0.5, 0.95, wet);
        float foam = rim * (0.65 + 0.55 * smoothstep(0.32, 0.78, crystal * 0.6 + grain * 0.4));
        EMISSION = water_col * wet * (0.14 + 0.48 * caustic + 0.36 * facet)
                 + vec3(0.78, 0.95, 1.0) * foam * 1.35
                 + vec3(1.0, 1.0, 1.0) * rim * rim * 1.2;
    } else {
        // 魏延冰霜：结冻冰晶边缘与冷蓝高光。
        float ice = onset * (0.53 + 0.47 * (1.0 - smoothstep(0.02, 0.34, gap)));
        vec3 frost = mix(vec3(0.025, 0.21, 0.51), vec3(0.64, 0.93, 1.0), crystal * 0.48 + grain * 0.18 + facet * 0.34);
        ALBEDO = mix(surface.rgb, frost, ice);
        ROUGHNESS = mix(0.76, 0.34, ice);
        EMISSION = frost * ice * (0.13 + 0.41 * facet) + vec3(0.42, 0.90, 1.0) * rim * (1.0 + grain);
    }
}
