shader_type canvas_item;
uniform float skew_x = 0.3;
uniform vec2 pivot = vec2(0.0, 0.0);

void vertex() {
    // 围绕 pivot 做 X 方向斜切：x' = x + skew_x * y
    vec2 p = VERTEX - pivot;
    p.x += skew_x * p.y;
    VERTEX = p + pivot;
}
