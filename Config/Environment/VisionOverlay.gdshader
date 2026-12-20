shader_type spatial;
render_mode unshaded, depth_test_disabled, depth_draw_never, blend_mix, cull_disabled;

uniform sampler2D depth_texture : hint_depth_texture, filter_nearest;
uniform sampler2D visibility_tex : filter_linear, repeat_disable;
uniform vec4 world_bounds = vec4(-20.0, 50.0, -20.0, 20.0);
uniform vec4 shadow_color : source_color = vec4(0.03, 0.05, 0.09, 1.0);
uniform float shadow_strength : hint_range(0.0, 1.0) = 0.0;
uniform float valley_mist_strength : hint_range(0.0, 1.0) = 0.0;
uniform vec4 valley_mist_color : source_color = vec4(0.55, 0.65, 0.72, 1.0);
uniform float valley_mist_height = -0.35;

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

    vec2 uv = vec2(
        clamp((world_pos.x - world_bounds.x) / max(0.001, world_bounds.y - world_bounds.x), 0.0, 1.0),
        clamp((world_pos.z - world_bounds.z) / max(0.001, world_bounds.w - world_bounds.z), 0.0, 1.0)
    );
    float vis = texture(visibility_tex, uv).r;

    float fog_alpha = (1.0 - vis) * shadow_strength;
    float valley_factor = smoothstep(valley_mist_height + 0.35, valley_mist_height - 1.0, world_pos.y);
    float valley_alpha = valley_factor * valley_mist_strength * (1.0 - vis * 0.45);

    vec3 out_color = mix(shadow_color.rgb, valley_mist_color.rgb, clamp(valley_alpha / max(0.001, fog_alpha + valley_alpha), 0.0, 1.0));
    float out_alpha = clamp(fog_alpha + valley_alpha * 0.75, 0.0, 0.84);

    ALBEDO = out_color;
    ALPHA = out_alpha;
}
