using Godot;

namespace LvBuBiography;

// 通用空间朝向、水平投影与相机公告板坐标轴计算工具。
public static class SpatialUtils
{
    // 根据角色偏航角（弧度）返回世界空间水平前向单位向量。
    public static Vector3 HeadingForward(float heading) => Vector3.Back.Rotated(Vector3.Up, heading);

    // 根据角色偏航角（弧度）返回世界空间水平右向单位向量。
    public static Vector3 HeadingRight(float heading) => Vector3.Right.Rotated(Vector3.Up, heading);

    // 提取向量的水平分量并清零垂直高度。
    public static Vector3 Flat(Vector3 value) => new(value.X, 0f, value.Z);

    // 计算从起点指向终点的水平归一化方向，距离过近时返回备用朝向。
    public static Vector3 FlatDirection(Vector3 from, Vector3 to, Vector3 fallback)
    {
        Vector3 delta = new(to.X - from.X, 0f, to.Z - from.Z);
        return delta.LengthSquared() > 1e-6f ? delta.Normalized() : fallback;
    }

    // 获取当前视口 3D 摄像机的右向与上向基向量（无相机时回退到世界标准轴）。
    public static void GetCameraAxes(Node node, out Vector3 right, out Vector3 up)
    {
        var camera = node?.GetViewport()?.GetCamera3D();
        right = camera?.GlobalBasis.X ?? Vector3.Right;
        up = camera?.GlobalBasis.Y ?? Vector3.Up;
    }
}
