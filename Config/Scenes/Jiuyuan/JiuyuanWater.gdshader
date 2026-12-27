shader_type spatial;
render_mode blend_mix, cull_disabled, diffuse_burley, specular_schlick_ggx;

// 九原吕布家后院小池塘水面着色器：淡青水墨池水 + 细腻涟漪与岸边浅波。
uniform vec4 deep_color : source_color = vec4(0.32, 0.50, 0.54, 0.90);
uniform vec4 shallow_color : source_color = vec4(0.57, 0.72, 0.73, 0.80);
uniform vec4 foam_color : source_color = vec4(0.86, 0.90, 0.87, 0.92);
uniform float ripple_speed = 0.85;

varying vec2 v_uv;
varying vec3 v_world;

void vertex() {
    v_uv = UV;
    vec4 wp = MODEL_MATRIX * vec4(VERTEX, 1.0);
    float wave = sin(wp.x * 3.1 + TIME * ripple_speed) * cos(wp.z * 2.8 - TIME * ripple_speed * 0.8);
    VERTEX.y += wave * 0.012;
    v_world = wp.xyz;
}

void fragment() {
    vec2 centered = (v_uv - vec2(0.5)) * 2.0;
    float radial = clamp(length(centered), 0.0, 1.0);
    float r1 = sin(radial * 16.0 - TIME * ripple_speed * 1.4 + sin(v_world.x * 2.2) * 1.5);
    float r2 = cos(v_world.x * 4.5 + v_world.z * 3.9 + TIME * ripple_speed);
    float ripple = (r1 * 0.5 + r2 * 0.5) * 0.5 + 0.5;

    vec3 col = mix(deep_color.rgb, shallow_color.rgb, smoothstep(0.25, 0.92, radial));
    float edge_ring = smoothstep(0.78, 0.98, radial) * (0.55 + 0.45 * ripple);
    col = mix(col, foam_color.rgb, edge_ring * 0.55 + smoothstep(0.84, 0.99, ripple) * 0.16);

    ALBEDO = col;
    ALPHA = mix(deep_color.a, shallow_color.a, radial);
    ROUGHNESS = 0.18;
    SPECULAR = 0.72;
}
