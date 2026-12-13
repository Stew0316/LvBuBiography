shader_type spatial;
render_mode unshaded, cull_disabled, blend_mix, depth_draw_never, shadows_disabled;

// 每簇火焰都落在角色身上，按局部燃尽时间依次熄灭。
uniform float effect_time = 0.0;
uniform float progress = 0.0;
varying vec4 seed;
varying vec2 coords;

float hash2(vec2 v) {
    vec3 p = fract(v.xyx * vec3(0.1031,0.103,0.0973));
    p += dot(p,p.yzx+33.33);
    return fract((p.x+p.y)*p.z);
}

float turbulence(vec2 p) {
    vec2 b = floor(p), f = fract(p);
    f = f*f*(3.0-2.0*f);
    return mix(mix(hash2(b),hash2(b+vec2(1,0)),f.x),
               mix(hash2(b+vec2(0,1)),hash2(b+vec2(1,1)),f.x),f.y);
}

void vertex() {
    seed = INSTANCE_CUSTOM;
    coords = vec2(VERTEX.x*2.0,VERTEX.y+0.5);
    float t = effect_time;
    float reach = 0.28+0.57*seed.x;
    float rise = smoothstep(0.0,0.095,progress);
    float out_fade = 1.0-smoothstep(reach,reach+0.15,progress);
    float phase = t*9.5+seed.y*41.0;
    float intensity = rise*out_fade*(0.70+0.30*smoothstep(reach-0.4,reach,progress));
    float height = (0.96+0.76*seed.z)*(1.0+0.12*sin(phase)+0.08*sin(phase*1.74))*intensity;
    float width = (0.66+0.55*seed.w)*sqrt(intensity);
    vec4 root_view = VIEW_MATRIX*MODEL_MATRIX[3];
    root_view.xy += vec2(VERTEX.x*width,(coords.y-0.105)*height);
    POSITION = PROJECTION_MATRIX*root_view;
}

void fragment() {
    float y = coords.y;
    float x = coords.x;
    float t = effect_time;
    vec2 flow = vec2(x*2.1+23.0*seed.y,y*3.7-t*4.8);
    float noise_a = turbulence(flow);
    float noise_b = turbulence(flow*2.17+noise_a*1.1);
    float curl = (noise_a-0.5)*0.57+(noise_b-0.5)*0.24;
    float bend = sin(y*7.1-t*5.7+seed.y*23.0)*0.27*y;
    float side = abs(x+bend+curl*(0.26+y));
    float field = (0.54-0.63*y) + curl*0.60 - side;
    float bottom = smoothstep(0.0,0.16,y);
    float top = 1.0-smoothstep(0.78,1.0,y);
    float mask = bottom*top*(1.0-smoothstep(0.78,1.0,abs(x)));
    float flame = smoothstep(-0.045,0.02,field);
    float black = smoothstep(0.07,0.20,field-0.06*noise_b);
    float edge = 1.0-smoothstep(0.0,0.08,abs(field-0.052));
    float glow = exp(-max(0.0,-field)*7.0);
    float smoke = smoothstep(0.36,0.76,y)*smoothstep(0.43,0.81,noise_a+noise_b*0.25)
                *(1.0-smoothstep(0.12,0.65,side));
    vec3 red = vec3(1.45,0.014,0.002)+vec3(1.4,0.14,0.004)*edge*(1.0-y);
    vec3 coal = vec3(0.012+0.08*noise_b,0.001,0.003);
    vec3 color = mix(red,coal,black);
    color = mix(vec3(0.95,0.001,0.001),color,flame);
    color = mix(color,vec3(0.013,0.008,0.016),smoke*(1.0-flame));
    ALBEDO = color;
    ALPHA = mask*(flame*0.94+(1.0-flame)*(0.21*glow+0.33*smoke));
}
