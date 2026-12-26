using Godot;
using C = LvBuBiography.TrainingDummySettings;
using D = LvBuBiography.CharacterDefaults;
using L = LvBuBiography.LocalizationKeys;

namespace LvBuBiography;

public partial class TrainingDummy : StaticBody3D, IAttackTarget
{
    public float HitRadius => C.Radius;
    public Color CurrentHitColor { get; private set; } = C.Wood;
    public int HitCount { get; private set; }
    public float PlaybackRate { get; set; } = D.Unit;
    private ShaderMaterial _wood;
    private Label3D _label;
    private float _remaining;

    // 切换训练木人桩的可见性与碰撞激活状态。
    public void SetActive(bool active)
    {
        Visible = active;
        CollisionLayer = active ? D.GroundLayer | AttackSettings.TargetLayer : 0;
        CollisionMask = active ? D.ActorLayer : 0;
    }

    // 初始化木人桩外观网格、碰撞体、材质、头顶标签与语言监听。
    public override void _Ready()
    {
        SetActive(true);
        _wood = new ShaderMaterial { Shader = GD.Load<Shader>(C.ShaderPath) };
        _wood.SetShaderParameter(C.WoodParameter, C.Wood);
        AddCylinder(C.Radius, C.TopRadius, C.Height, Vector3.Up * C.Height * D.Half);
        AddCylinder(C.BaseRadius, C.BaseRadius, C.BaseHeight, Vector3.Up * C.BaseHeight * D.Half);
        var arm = AddCylinder(C.ArmRadius, C.ArmRadius, C.ArmLength, Vector3.Up * C.ArmHeight);
        arm.Rotation = Vector3.Forward * Mathf.Pi * D.Half;
        AddChild(new CollisionShape3D
        {
            Position = Vector3.Up * C.Height * D.Half,
            Shape = new CylinderShape3D { Radius = C.Radius, Height = C.Height }
        });
        _label = new Label3D
        {
            Text = Localization.Tr(L.DummyLabel), Position = Vector3.Up * C.LabelHeight,
            Font = Localization.UiFont,
            FontSize = C.LabelFontSize, OutlineSize = C.LabelOutlineSize, PixelSize = C.LabelPixelSize,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled
        };
        AddChild(_label);
        Localization.LanguageChanged += RefreshLocalizedLabel;
    }

    // 节点离树时取消语言切换事件监听。
    public override void _ExitTree() => Localization.LanguageChanged -= RefreshLocalizedLabel;

    // 语言切换时更新木桩头顶提示文字。
    private void RefreshLocalizedLabel()
    {
        if (_label != null) _label.Text = Localization.Tr(L.DummyLabel);
    }

    // 创建并挂载指定尺寸与位置的木质圆柱体部件。
    private MeshInstance3D AddCylinder(float bottom, float top, float height, Vector3 position)
    {
        var mesh = new MeshInstance3D
        {
            Position = position, MaterialOverride = _wood,
            Mesh = new CylinderMesh { BottomRadius = bottom, TopRadius = top, Height = height, RadialSegments = C.RadialSegments, Rings = C.Rings }
        };
        AddChild(mesh);
        return mesh;
    }

    // 受击时记录颜色并唤醒逐帧闪白衰减处理。
    public void ReceiveHit(AttackKind kind)
    {
        HitCount++;
        CurrentHitColor = kind == AttackKind.BasicAttack ? C.BasicHit : C.SkillHit;
        _remaining = C.FlashDuration;
        _wood.SetShaderParameter(C.ColorParameter, CurrentHitColor);
        _wood.SetShaderParameter(C.AmountParameter, D.Unit);
        SetProcess(true);
    }

    // 逐帧推进木人桩受击闪白衰减。
    public override void _Process(double delta) => AdvanceFeedback((float)delta * PlaybackRate);

    // 推进受击闪白衰减，归零后关闭空闲帧处理。
    public void AdvanceFeedback(float delta)
    {
        if (_remaining <= 0) { SetProcess(false); return; }
        _remaining = Mathf.Max(0, _remaining - delta);
        float denom = Mathf.Max(1e-4f, C.FlashDuration - C.FlashHold);
        _wood.SetShaderParameter(C.AmountParameter, Mathf.Min(D.Unit, _remaining / denom));
        if (_remaining <= 0)
        {
            CurrentHitColor = C.Wood;
            SetProcess(false);
        }
    }

    // 重置木人桩受击统计与材质状态。
    public void ResetFeedback()
    {
        _remaining = 0;
        HitCount = 0;
        CurrentHitColor = C.Wood;
        _wood.SetShaderParameter(C.AmountParameter, 0);
        SetProcess(false);
    }
}
