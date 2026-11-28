shader_type spatial;
uniform vec4 tint : source_color;
varying vec3 world;
float hash(vec3 p) { return fract(sin(dot(p,vec3(12.9898,78.233,45.164)))*43758.5453); }
void vertex(){ world=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz; }
void fragment(){
    float grain=hash(floor(world*95.0));
    float patches=hash(floor(world*7.0));
    ALBEDO=tint.rgb*(0.87+grain*0.13+patches*0.12);
    ROUGHNESS=0.92;
}
