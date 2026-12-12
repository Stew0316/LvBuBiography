using Godot;
using C = LvBuBiography.TrainingDummySettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

public partial class TrainingDummy : StaticBody3D, IAttackTarget
{
    public float HitRadius => C.Radius;
    public Color CurrentHitColor { get; private set; } = C.Wood;
    public int HitCount { get; private set; }
    public float PlaybackRate { get; set; } = D.Unit;
    private ShaderMaterial _wood;
    private float _remaining;

    public void SetActive(bool active)
    {
        Visible = active;
        CollisionLayer = active ? D.GroundLayer | AttackSettings.TargetLayer : 0;
        CollisionMask = active ? D.ActorLayer : 0;
    }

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
        AddChild(new Label3D
        {
            Text = C.Label, Position = Vector3.Up * C.LabelHeight,
            Font = new SystemFont { FontNames = LvBuCourtyard.Fonts },
            FontSize = C.LabelFontSize, OutlineSize = C.LabelOutlineSize, PixelSize = C.LabelPixelSize,
            Billboard = BaseMaterial3D.BillboardModeEnum.Enabled
        });
    }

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

    public void ReceiveHit(AttackKind kind)
    {
        HitCount++;
        CurrentHitColor = kind == AttackKind.BasicAttack ? C.BasicHit : C.SkillHit;
        _remaining = C.FlashDuration;
        _wood.SetShaderParameter(C.ColorParameter, CurrentHitColor);
        _wood.SetShaderParameter(C.AmountParameter, D.Unit);
    }

    public override void _Process(double delta) => AdvanceFeedback((float)delta * PlaybackRate);

    // The scene supplies the character's playback rate and pause mode.
    public void AdvanceFeedback(float delta)
    {
        if (_remaining <= 0) return;
        _remaining = Mathf.Max(0, _remaining - delta);
        _wood.SetShaderParameter(C.AmountParameter, Mathf.Min(D.Unit, _remaining / (C.FlashDuration - C.FlashHold)));
        if (_remaining <= 0) CurrentHitColor = C.Wood;
    }

    public void ResetFeedback()
    {
        _remaining = 0;
        HitCount = 0;
        CurrentHitColor = C.Wood;
        _wood.SetShaderParameter(C.AmountParameter, 0);
    }
}
