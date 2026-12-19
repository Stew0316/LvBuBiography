shader_type spatial;
render_mode unshaded, cull_disabled, blend_mix, depth_draw_never, shadows_disabled;

// 赵云化水消融地面水洼与扩散涟漪（参考 effect/src/fx/water/ripples.js 与 _lib.js 8 阶水色）。
uniform float effect_time = 0.0;
uniform float progress : hint_range(0.0, 1.0) = 0.0;
uniform float fade_out : hint_range(0.0, 1.0) = 1.0;

float hash2(vec2 v) {
    vec3 p = fract(v.xyx * vec3(0.1031, 0.103, 0.0973));
    p += dot(p, p.yzx + 33.33);
    return fract((p.x + p.y) * p.z);
}

float noise2(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash2(i), hash2(i + vec2(1.0, 0.0)), f.x),
               mix(hash2(i + vec2(0.0, 1.0)), hash2(i + vec2(1.0, 1.0)), f.x), f.y);
}

void fragment() {
    vec2 uv = UV * 2.0 - 1.0;
    float wobble = (noise2(uv * 3.2 + vec2(effect_time * 0.35, -effect_time * 0.28)) - 0.5) * 0.14;
    float r = length(uv) + wobble;

    // 水洼随身体化水进度从内向外铺开，最终在身体消失后慢慢渗入地砖淡出。
    float spread = mix(0.24, 0.94, smoothstep(0.0, 0.85, progress));
    float pool_mask = (1.0 - smoothstep(spread * 0.58, spread, r)) * smoothstep(0.0, 0.08, progress) * fade_out;
    if (pool_mask < 0.005) discard;

    // 3 道交错向外扩散的同心涟漪（ripples.js 节奏）。
    float ripple_crest = 0.0;
    float ripple_trough = 0.0;
    for (int k = 0; k < 3; k++) {
        float age = fract(effect_time * 0.55 + float(k) / 3.0);
        float ring_r = mix(0.06, spread * 0.96, 1.0 - pow(1.0 - age, 3.0));
        float width = 0.032 + age * 0.035;
        float dist = r - ring_r;
        float band = exp(-(dist * dist) / (width * width));
        float env = pow(1.0 - age, 1.4) * smoothstep(0.0, 0.10, age);
        ripple_crest += band * env * smoothstep(-width, width * 0.6, dist);
        ripple_trough += band * env * smoothstep(width, -width * 0.6, dist);
    }

    // 焦散闪光与浪花边缘。
    float caustic = pow(smoothstep(0.48, 0.85, noise2(uv * 5.8 - vec2(effect_time * 0.7, effect_time * 0.55))), 2.0);
    float rim_foam = smoothstep(spread * 0.62, spread * 0.88, r) * (1.0 - smoothstep(spread * 0.88, spread, r));

    vec3 deep_col = vec3(0.04, 0.09, 0.19);
    vec3 body_col = vec3(0.11, 0.33, 0.59);
    vec3 bright_col = vec3(0.53, 0.83, 0.96);
    vec3 foam_col = vec3(0.84, 0.96, 1.0);

    vec3 col = mix(body_col, deep_col, clamp(ripple_trough * 0.65 + (1.0 - r / max(spread, 0.01)) * 0.25, 0.0, 1.0));
    col = mix(col, bright_col, clamp(caustic * 0.55 + ripple_crest * 0.75, 0.0, 1.0));
    col = mix(col, foam_col, clamp(ripple_crest * 0.55 + rim_foam * 0.45, 0.0, 1.0));

    float alpha = pool_mask * (0.48 + 0.36 * clamp(ripple_crest + rim_foam * 0.6, 0.0, 1.0));
    ALBEDO = col;
    ALPHA = clamp(alpha, 0.0, 0.88);
}
