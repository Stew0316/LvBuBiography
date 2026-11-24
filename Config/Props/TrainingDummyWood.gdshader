shader_type spatial;
render_mode diffuse_burley;

uniform vec4 hit_color : source_color = vec4(1.0);
uniform float hit_amount = 0.0;
uniform vec4 wood_color : source_color = vec4(0.616, 0.4, 0.212, 1.0);

void fragment() {
    float grain = sin(UV.x * 160.0 + sin(UV.y * 12.0 + UV.x * 20.0) * 2.0);
    float fine_grain = sin(UV.x * 390.0 + UV.y * 5.0);
    vec3 wood = wood_color.rgb * (0.88 + grain * 0.14 + fine_grain * 0.05);
    ALBEDO = mix(wood, hit_color.rgb, hit_amount * 0.9);
    EMISSION = hit_color.rgb * hit_amount * 0.3;
    ROUGHNESS = 0.88;
}
