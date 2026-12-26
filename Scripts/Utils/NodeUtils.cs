using Godot;
using System.Collections.Generic;

namespace LvBuBiography;

// 通用场景树节点遍历工具，替代各模块中重复实现的递归查找。
public static class NodeUtils
{
    // 深度优先遍历返回指定根节点及其全部后代节点。
    public static IEnumerable<Node> Descendants(Node root)
    {
        if (root == null) yield break;
        yield return root;
        foreach (Node child in root.GetChildren())
            foreach (Node found in Descendants(child))
                yield return found;
    }
}
