shader_type canvas_item;

// 三国战火残破「漢」字小旗着色器：常态微风轻拂，每隔数秒一阵战风扫过令旗面波浪飘扬并伴随灼边余烬微光。
uniform float banner_time = 0.0;

void fragment() {
    // 约 5.4 秒一个自然周期：大部分时间常态微风，中间 2.2 秒顺滑起风飘扬
    float cycle = fract(banner_time * 0.185);
    float gust = smoothstep(0.14, 0.34, cycle) * (1.0 - smoothstep(0.52, 0.78, cycle));
    float wind = 0.12 + 0.88 * gust;

    // 顶部横梁（UV.y < 0.17）完全固定不动，越往下旗摆幅度越明显
    float free_y = clamp((UV.y - 0.17) / 0.83, 0.0, 1.0);
    float wave = sin(UV.y * 13.0 - banner_time * 9.2 + UV.x * 3.8);
    float wave2 = cos(UV.y * 7.5 - banner_time * 5.6);

    vec2 uv = UV;
    uv.x -= free_y * wind * (0.044 * wave + 0.046 * free_y);
    uv.y += free_y * free_y * wind * 0.016 * wave2;

    if (uv.x < 0.0 || uv.x > 1.0 || uv.y < 0.0 || uv.y > 1.0) {
        discard;
    }

    vec4 tex = texture(TEXTURE, uv);
    if (tex.a <= 0.01) {
        discard;
    }

    // 阵风波浪产生的丝绸明暗褶皱反光
    float fold_shade = 1.0 + wave * 0.18 * free_y * wind;
    vec3 col = tex.rgb * fold_shade;

    // 底部战火灼烧边随阵风微微泛红余烬呼吸
    float hem = smoothstep(0.74, 0.96, uv.y);
    float ember_pulse = 0.55 + 0.45 * sin(banner_time * 5.2 + uv.x * 11.0);
    col += vec3(0.42, 0.12, 0.02) * hem * ember_pulse * (0.35 + 0.65 * gust);

    COLOR = vec4(col, tex.a);
}
