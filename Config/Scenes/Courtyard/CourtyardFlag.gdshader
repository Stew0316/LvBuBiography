shader_type spatial;
render_mode cull_disabled;
uniform float wind_time;
uniform vec3 camp_color = vec3(.24,.065,.05);
void vertex(){ float free=UV.y; VERTEX.z += sin(wind_time*1.7+UV.x*4.0+UV.y*3.0)*free*.065; }
void fragment(){
    float edge=step(.06,UV.x)*step(UV.x,.94)*step(.05,UV.y)*step(UV.y,.95);
    ALBEDO=mix(vec3(.38,.29,.13),camp_color,edge);
    ROUGHNESS=1.0;
}
