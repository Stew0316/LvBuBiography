shader_type spatial;
render_mode unshaded, cull_disabled, blend_mix, depth_draw_never, shadows_disabled;
// Hollow, overlapping tongues reference effect/src/fx/fire/spirit-flame.js.
// Alpha blending preserves both saturated yellow light and sparse dark-gold surface flecks.
uniform float effect_time=0.0;
uniform float intensity=0.0;
uniform float accent_strength : hint_range(0.0,1.0)=1.0;
uniform float lower_side_spread : hint_range(0.0,0.25)=0.16;
uniform vec2 lower_side_fade=vec2(0.20,0.58);
uniform vec2 aura_size=vec2(3.4,3.2);
uniform vec2 aura_depth=vec2(0.02,2.0);
uniform vec3 movement_lean=vec3(0.0);
uniform vec3 camera_right=vec3(1.0,0.0,0.0);
uniform vec3 camera_up=vec3(0.0,1.0,0.0);
uniform vec3 camera_depth=vec3(0.0,0.0,1.0);
uniform vec3 gold_color : source_color=vec3(1.0,0.90,0.015);
uniform vec3 core_color : source_color=vec3(1.0,0.99,0.22);
uniform vec3 edge_color : source_color=vec3(0.88,0.57,0.008);
uniform vec3 black_gold_color : source_color=vec3(0.12,0.085,0.028);
varying float front_layer;

float hash(vec2 p){return fract(sin(dot(p,vec2(127.1,311.7)))*43758.5453);}
float noise(vec2 p){
    vec2 i=floor(p),f=fract(p);f=f*f*(3.0-2.0*f);
    return mix(mix(hash(i),hash(i+vec2(1,0)),f.x),mix(hash(i+vec2(0,1)),hash(i+vec2(1,1)),f.x),f.y);
}
float fbm(vec2 p){return noise(p)*0.57+noise(p*2.03+9.2)*0.28+noise(p*4.07+21.5)*0.15;}

float tongue(vec2 p,vec2 root,vec2 tip,float width,float phase,float time){
    float u=clamp((p.y-root.y)/(tip.y-root.y),0.0,1.0);
    float bend=sin(u*6.4-time*8.0+phase)*0.032*u;
    float center=mix(root.x,tip.x,u*u)+bend;
    float radius=width*pow(1.0-u,0.9);
    return min(radius-abs(p.x-center),min(p.y-root.y,tip.y-p.y)*0.8);
}

void vertex(){
    front_layer=COLOR.r;
    VERTEX=camera_right*(UV.x-0.5)*aura_size.x+camera_up*UV.y*aura_size.y+
        camera_depth*mix(aura_depth.x,aura_depth.y,front_layer)+movement_lean*UV.y*UV.y;
}
void fragment(){
    float y=UV.y,x=(UV.x-0.5)*2.0,t=effect_time;
    vec2 flow=vec2(x*6.0,y*8.0-t*5.4);
    float n=fbm(flow),curl=fbm(flow+vec2(n*1.2,5.0));
    // Move the entire lower rim outward, including its inner edge and overlapping tongues.
    // Fade the offset toward the shoulders so the crown keeps its established shape.
    float spread=lower_side_spread*(1.0-smoothstep(lower_side_fade.x,lower_side_fade.y,y));
    float shape_x=sign(x)*max(abs(x)-spread,0.0);
    vec2 p=vec2(shape_x+(curl-0.5)*0.055*y,y);
    // A continuous arch carries the light. The center is transparent around the actor.
    float body_width=0.31+0.25*sin(clamp(y/0.80,0.0,1.0)*3.14159265);
    float body_top=0.72-abs(p.x)*0.22;
    float distance=min(body_width-abs(p.x),(body_top-y)*1.25);
    for(int i=0;i<9;i++){
        float k=float(i),lane=(k-4.0)/4.0,phase=k*2.39996;
        float height=0.91-abs(lane)*0.18+0.04*sin(t*8.1+phase)+0.025*sin(t*12.3-phase);
        vec2 root=vec2(lane*0.44,0.47-abs(lane)*0.06);
        vec2 tip=vec2(lane*0.49+sin(t*6.8+phase)*0.032,height);
        distance=max(distance,tongue(p,root,tip,0.105-abs(lane)*0.018,phase,t));
    }
    // Two staggered streams cross along each side, with no disconnected vertical bars.
    for(int side=0;side<2;side++){
        float s=float(side)*2.0-1.0;
        for(int i=0;i<5;i++){
            float k=float(i),phase=k*2.17+float(side)*1.63;
            float root_y=0.065+k*0.105+0.025*sin(t*6.2+phase);
            float root_x=0.29+0.19*sin((root_y+0.06)*4.0);
            float tip_x=0.72-0.05*k+0.05*sin(t*8.2+phase);
            float tip_y=root_y+0.24+0.04*sin(t*9.0+phase);
            distance=max(distance,tongue(p,vec2(s*root_x,root_y),vec2(s*tip_x,tip_y),0.102,phase,t));
        }
    }
    distance+=(n-0.5)*0.022*smoothstep(0.05,0.6,y);
    float mask=smoothstep(-0.008,0.010,distance);
    float band=mask*(1.0-smoothstep(0.025,0.145,distance));
    float base=smoothstep(0.0,0.07,y);
    float border=(1.0-smoothstep(0.94,1.0,y))*(1.0-smoothstep(0.90,1.0,abs(x)));
    float halo=exp(-max(-distance,0.0)*26.0)*(1.0-mask);

    // Opposing diagonal slopes both travel upward, weaving through the yellow rim.
    float stream_a=pow(0.5+0.5*sin(p.x*34.0+y*23.0-t*17.0+curl*4.0),3.0);
    float stream_b=pow(0.5+0.5*sin(p.x*29.0-y*19.0+t*14.0+n*3.0),3.0);
    float current=max(stream_a,stream_b);
    float flame=band*(0.48+0.52*current);
    float haze=mask*(1.0-band)*0.018;
    float heat=0.14+0.46*current;
    vec3 color=mix(gold_color,core_color,heat);
    color=mix(color,edge_color,(1.0-mask)*0.45);

    // Only thin, broken drifting filaments get a dark core and a gold lip.
    // Gate by the flame band so the face and the hollow center never receive black haze.
    float weave=abs(sin(p.x*31.0+y*17.0-t*10.0+sin(y*9.0-t*4.0)*1.5));
    float filament=1.0-smoothstep(0.08,0.27,weave);
    float islands=smoothstep(0.52,0.66,fbm(vec2(p.x*9.0,y*22.0-t*5.4)+12.7));
    islands*=smoothstep(0.24,0.68,sin(y*65.0-t*19.0+p.x*11.0));
    float accent=filament*islands*smoothstep(0.30,0.78,band)*accent_strength;
    float lip=(1.0-smoothstep(0.27,0.40,weave))*(1.0-filament)*islands*band;
    color=mix(color,core_color,lip*0.45);
    color=mix(color,black_gold_color,accent*0.88);

    float back_alpha=flame*0.86+haze+halo*0.20;
    float front_alpha=flame*0.20+haze*0.55+halo*0.035;
    float alpha=mix(back_alpha,front_alpha,front_layer);
    alpha=mix(alpha,max(alpha,mix(0.76,0.28,front_layer)),accent);
    float pulse=0.96+0.04*sin(t*15.0);
    ALBEDO=color;
    EMISSION=color*(0.72+current*0.38)*(1.0-accent*0.94);
    ALPHA=alpha*base*border*intensity*pulse;
}
