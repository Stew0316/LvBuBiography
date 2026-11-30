shader_type canvas_item;
uniform float fill_level : hint_range(0.0, 1.0) = 1.0;
uniform float outline_width = 0.044;
uniform vec4 empty_color : source_color = vec4(0.012, 0.010, 0.008, 1.0);
uniform vec4 wine_color : source_color = vec4(0.13, 0.025, 0.006, 1.0);
uniform vec4 amber_color : source_color = vec4(0.62, 0.22, 0.035, 1.0);
uniform vec4 reflection_color : source_color = vec4(0.96, 0.86, 0.67, 1.0);
uniform float vessel_top = 0.18;
uniform float full_surface = 0.31;
uniform float vessel_bottom = 0.95;
uniform float wave_time = 0.0;
uniform float motion_strength : hint_range(0.0, 1.0) = 0.0;
uniform float drink_age = 10.0;
uniform float idle_wave = 0.003;
uniform float moving_wave = 0.008;
uniform float wave_frequency = 8.0;
uniform float wave_speed = 2.8;
uniform float tilt_strength = 0.10;
uniform float edge_threshold = 0.5;
uniform float surface_width = 0.004;
uniform float shell_brightness = 1.25;
uniform float rebound_strength = 0.016;
uniform float bubble_radius = 0.010;
uniform float bubble_speed = 0.19;
uniform float bubble_opacity = 0.85;
const int EDGE_SAMPLES = 16;
uniform float transmission_strength = 0.65;
uniform float liquid_opacity : hint_range(0.0, 1.0) = 0.68;
uniform float refraction_strength = 0.16;
uniform float bubble_shadow = 0.45;
const int BUBBLE_COUNT = 10;
float surface_at(float x) {
    float wave = sin(x * wave_frequency + wave_time * wave_speed);
    float tilt = (x - 0.5) * sin(wave_time * 2.1) * tilt_strength * motion_strength;
    float rebound = rebound_strength * sin(drink_age * 14.0) * exp(-drink_age * 3.5);
    return mix(vessel_bottom, full_surface, fill_level) + wave * mix(idle_wave, moving_wave, motion_strength) + tilt + rebound;
}
void fragment() {
    vec4 source = texture(TEXTURE, UV);
    float inner_alpha = source.a;
    for (int i = 0; i < EDGE_SAMPLES; i++) {
        float angle = float(i) * 6.2831853 / float(EDGE_SAMPLES);
        inner_alpha = min(inner_alpha, texture(TEXTURE, UV + vec2(cos(angle), sin(angle)) * outline_width).a);
    }
    float interior = smoothstep(edge_threshold - 0.1, edge_threshold + 0.1, inner_alpha) * step(vessel_top, UV.y);
    float surface = surface_at(UV.x);
    float has_wine = step(0.001, fill_level);
    float liquid = smoothstep(surface - surface_width, surface + surface_width, UV.y) * has_wine;
    float depth = clamp((UV.y - surface) / max(vessel_bottom - surface, surface_width), 0.0, 1.0);
    // Clear amber tint: dark volume with narrow transmitted light, no opaque orange fill.
    float center_light = exp(-pow((UV.x - 0.47) / 0.19, 2.0));
    float wall_shade = smoothstep(edge_threshold, 0.99, inner_alpha);
    float transmission = center_light * (0.78 - depth * 0.36) * wall_shade * transmission_strength;
    vec3 wine = mix(wine_color.rgb, amber_color.rgb, transmission);
    float ripple = sin(UV.y * 22.0 + wave_time * 0.75) * 0.009;
    float refraction = exp(-pow((UV.x - 0.39 - ripple) / 0.022, 2.0))
        + 0.35 * exp(-pow((UV.x - 0.59 + ripple) / 0.012, 2.0));
    wine += reflection_color.rgb * refraction * refraction_strength * (0.7 - depth * 0.45);
    float caustic = exp(-pow((depth - 0.89) / 0.07, 2.0)) * center_light;
    wine += amber_color.rgb * caustic * 0.11;
    // A broken, fine reflection follows the surface instead of a wide luminous stripe.
    float meniscus = exp(-pow((UV.y - surface - surface_width) / surface_width, 2.0));
    float glint = 0.16 + 0.34 * pow(0.5 + 0.5 * sin(UV.x * 19.0 + wave_time * 0.7), 2.0);
    wine = mix(wine, reflection_color.rgb, meniscus * glint);
    float sip = exp(-drink_age * 3.8);
    float agitation = clamp(motion_strength * 0.55 + sip, 0.0, 1.0);
    // Six clear rising bubbles plus four faint agitation bubbles, clipped to the liquid.
    for (int i = 0; i < BUBBLE_COUNT; i++) {
        float seed = float(i);
        float life = fract(wave_time * (bubble_speed + seed * 0.013) + seed * 0.271);
        float x = 0.35 + fract(seed * 0.417 + 0.16) * 0.29 + sin(wave_time * 1.3 + seed * 2.0) * 0.012;
        float y = mix(vessel_bottom - 0.055, surface_at(x) + 0.008, life);
        float radius = bubble_radius * (0.65 + fract(seed * 0.73) * 0.6);
        vec2 offset = UV - vec2(x, y);
        float d = length(offset) / radius;
        float ring = exp(-pow((d - 0.78) / 0.19, 2.0));
        float highlight = exp(-dot(offset + vec2(radius * 0.25), offset + vec2(radius * 0.25)) / (radius * radius * 0.11));
        float fade = smoothstep(0.0, 0.12, life) * (1.0 - smoothstep(0.82, 1.0, life));
        float activity = i < 6 ? 1.0 : agitation;
        float visibility = fade * activity * bubble_opacity;
        // A clear center, shaded lower edge and bright upper arc give the gas bubbles volume.
        float hollow = (1.0 - smoothstep(0.35, 0.72, d)) * visibility;
        wine *= 1.0 - hollow * bubble_shadow;
        float upper_arc = 0.22 + 0.78 * (1.0 - smoothstep(-radius * 0.5, radius * 0.5, offset.y));
        wine = mix(wine, reflection_color.rgb, clamp((ring * upper_arc + highlight) * visibility, 0.0, 0.85));
    }
    vec3 cavity = mix(empty_color.rgb, wine, liquid);
    vec3 shell = source.rgb * shell_brightness + reflection_color.rgb * sip * 0.22;
    // Only the filled liquid transmits the backdrop; the shell and empty cavity stay opaque.
    float opacity = mix(1.0, liquid_opacity, interior * liquid);
    COLOR = vec4(mix(shell, cavity, interior), source.a * opacity);
}
