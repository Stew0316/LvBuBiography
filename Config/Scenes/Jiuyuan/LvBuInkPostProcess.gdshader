shader_type spatial;
render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, fog_disabled;

// 吕布家室内水墨手绘勾边 + 柔和宣纸水彩质感后处理：精确提取深度/法线折痕勾勒暖墨细线，乘法柔化纸纹杜绝暗部噪点，保持外围纯黑虚空不变。
uniform sampler2D screen_tex : hint_screen_texture, filter_linear;
uniform sampler2D depth_tex : hint_depth_texture, filter_nearest;
uniform sampler2D normal_tex : hint_normal_roughness_texture, filter_nearest;

uniform vec3 ink_color : source_color = vec3(0.08, 0.055, 0.038);
uniform float ink_opacity = 0.56;
uniform float depth_threshold = 0.14;
uniform float normal_threshold = 0.48;
uniform float paper_fiber_strength = 0.055;

float linear_depth(vec2 uv, mat4 inv_proj) {
    float raw_d = texture(depth_tex, uv).r;
    vec4 view_pos = inv_proj * vec4(uv * 2.0 - 1.0, raw_d, 1.0);
    return -view_pos.z / view_pos.w;
}

float hash21(vec2 p) {
    p = fract(p * vec2(127.1, 311.7));
    p += dot(p, p + 34.5);
    return fract(p.x * p.y);
}

float smooth_noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(
        mix(hash21(i), hash21(i + vec2(1.0, 0.0)), f.x),
        mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), f.x),
        f.y
    );
}

void vertex() {
    POSITION = vec4(VERTEX.xy, 0.5, 1.0);
}

void fragment() {
    vec2 uv = SCREEN_UV;
    vec3 col = texture(screen_tex, uv).rgb;
    float raw_d = texture(depth_tex, uv).r;

    // 保留外围纯黑虚空像素绝对纯净（Godot 4.3+ Reversed-Z 远平面 raw_d ≈ 0.0）
    if (raw_d <= 0.00001 || raw_d >= 0.99999) {
        ALBEDO = col;
    } else {
        vec2 px = 1.0 / VIEWPORT_SIZE;

        float d_c = linear_depth(uv, INV_PROJECTION_MATRIX);
        float d_r = linear_depth(uv + vec2(px.x, 0.0), INV_PROJECTION_MATRIX);
        float d_l = linear_depth(uv - vec2(px.x, 0.0), INV_PROJECTION_MATRIX);
        float d_u = linear_depth(uv + vec2(0.0, px.y), INV_PROJECTION_MATRIX);
        float d_d = linear_depth(uv - vec2(0.0, px.y), INV_PROJECTION_MATRIX);
        float d_edge = max(max(abs(d_c - d_r), abs(d_c - d_l)), max(abs(d_c - d_u), abs(d_c - d_d)));

        vec3 n_c = normalize(texture(normal_tex, uv).rgb * 2.0 - 1.0);
        vec3 n_r = normalize(texture(normal_tex, uv + vec2(px.x, 0.0)).rgb * 2.0 - 1.0);
        vec3 n_l = normalize(texture(normal_tex, uv - vec2(px.x, 0.0)).rgb * 2.0 - 1.0);
        vec3 n_u = normalize(texture(normal_tex, uv + vec2(0.0, px.y)).rgb * 2.0 - 1.0);
        vec3 n_d = normalize(texture(normal_tex, uv - vec2(0.0, px.y)).rgb * 2.0 - 1.0);
        float n_edge = max(
            max(length(n_c - n_r), length(n_c - n_l)),
            max(length(n_c - n_u), length(n_c - n_d))
        );

        float ink_d = smoothstep(depth_threshold, depth_threshold * 2.8, d_edge);
        float ink_n = smoothstep(normal_threshold, normal_threshold * 2.1, n_edge) * 0.68;
        float ink = clamp(max(ink_d, ink_n), 0.0, 1.0);

        // 平滑双层宣纸纤维（线性空间乘法调制，暗部绝不发白起噪点！）
        float fiber_a = smooth_noise(FRAGCOORD.xy * 0.22);
        float fiber_b = smooth_noise(FRAGCOORD.xy * 0.055 + vec2(4.2, 7.8));
        float paper = (fiber_a * 0.55 + fiber_b * 0.45 - 0.5) * 2.0;
        col *= (1.0 + paper * paper_fiber_strength);

        // 统一古卷淡暖褪色调色
        float luma = dot(col, vec3(0.299, 0.587, 0.114));
        vec3 aged_tint = vec3(luma * 1.04, luma * 0.99, luma * 0.89);
        col = mix(col, aged_tint, 0.14);

        ALBEDO = mix(col, ink_color, ink * ink_opacity);
    }
}
