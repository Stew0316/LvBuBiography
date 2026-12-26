using Godot;

namespace LvBuBiography;

// 通用 MultiMesh 连续浮点缓冲区打包工具（Transform3D 3x4 行主序 + RGBA 实例色，步长 16 浮点）。
public static class MultiMeshUtils
{
    public const int TransformColorStride = 16;

    // 使用 Basis 与世界位置向连续缓冲区写入单个实例的变换矩阵与颜色。
    public static void WriteTransformColor(float[] buffer, int index, Basis basis, Vector3 origin, Color color)
        => WriteTransformColor(buffer, index, basis.X, basis.Y, basis.Z, origin, color);

    // 使用正交三轴与世界位置向连续缓冲区写入单个实例的变换矩阵与颜色。
    public static void WriteTransformColor(float[] buffer, int index, Vector3 x, Vector3 y, Vector3 z, Vector3 origin, Color color)
    {
        int o = index * TransformColorStride;
        if (o + TransformColorStride > buffer.Length) return;
        buffer[o] = x.X; buffer[o + 1] = y.X; buffer[o + 2] = z.X; buffer[o + 3] = origin.X;
        buffer[o + 4] = x.Y; buffer[o + 5] = y.Y; buffer[o + 6] = z.Y; buffer[o + 7] = origin.Y;
        buffer[o + 8] = x.Z; buffer[o + 9] = y.Z; buffer[o + 10] = z.Z; buffer[o + 11] = origin.Z;
        buffer[o + 12] = color.R; buffer[o + 13] = color.G; buffer[o + 14] = color.B; buffer[o + 15] = color.A;
    }

    // 仅原地更新连续缓冲区中指定实例的平移坐标，保持预烘焙旋转缩放与颜色不变。
    public static void UpdateOrigin(float[] buffer, int index, Vector3 origin)
    {
        int o = index * TransformColorStride;
        buffer[o + 3] = origin.X;
        buffer[o + 7] = origin.Y;
        buffer[o + 11] = origin.Z;
    }
}
