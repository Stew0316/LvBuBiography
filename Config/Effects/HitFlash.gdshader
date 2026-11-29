shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_back, shadows_disabled;
uniform float flash_amount = 0.0;
uniform vec4 flash_color : source_color = vec4(1.0);
uniform float expansion = 0.002;
void vertex() { VERTEX += NORMAL * expansion; }
void fragment() {
    ALBEDO = flash_color.rgb;
    ALPHA = flash_amount;
}
