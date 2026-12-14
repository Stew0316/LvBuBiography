shader_type spatial;
render_mode cull_disabled;
uniform sampler2D cloth_map : source_color, filter_linear_mipmap_anisotropic;
uniform vec4 dye : source_color;
varying float height;
void vertex() {
    height = VERTEX.y;
}
void fragment() {
    vec3 base = texture(cloth_map, UV).rgb;
    float light = dot(base, vec3(0.2126, 0.7152, 0.0722));
    float skin = smoothstep(0.17, 0.42, base.r) * smoothstep(0.045, 0.16, base.r-base.b);
    float trim = smoothstep(0.035, 0.11, base.r-base.g);
    float tunic = smoothstep(0.38, 0.68, height) * (1.0-smoothstep(1.3, 1.46, height));
    float crest = smoothstep(1.56, 1.72, height);
    float dyed = max(trim, max(tunic,crest) * 0.72) * (1.0-skin);
    vec3 tint = dye.rgb * (0.14 + 3.5 * light);
    ALBEDO = mix(base, tint, dyed * 0.93);
    ROUGHNESS = 0.84;
}
