using Godot;
using C = LvBuBiography.HalberdEarthshakerSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 吕布 Q 技「震天戟 · 裂岳砸地」三维特效：参考 effect/src/fx/impacts/ground-slam.js 与 fire/fire-ring.js。
public partial class LvBuEarthshakerFx : Node3D
{
    private readonly ImmediateMesh _mesh = new();
    private StandardMaterial3D _material;
    private OmniLight3D _light;
    private AudioStreamPlayer3D _sound;
    private AudioStream _chargeSound, _impactSound;
    private Vector3 _origin;
    private float _heading, _age;
    private bool _active, _struck;

    // 初始化震天戟的赤金自发光网格、冲击点光源与蓄力/砸地音效播放器。
    public override void _Ready()
    {
        TopLevel = true;
        GlobalTransform = Transform3D.Identity;
        _material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            VertexColorIsSrgb = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Mix,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            EmissionEnabled = true,
            Emission = C.EmissionTint,
            EmissionOperator = BaseMaterial3D.EmissionOperatorEnum.Multiply,
            EmissionEnergyMultiplier = C.EmissionEnergy
        };
        AddChild(new MeshInstance3D { Mesh = _mesh, MaterialOverride = _material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _light = new OmniLight3D { LightColor = C.MoltenGold, OmniRange = C.LightRange, LightEnergy = 0f, ShadowEnabled = false };
        AddChild(_light);
        _sound = new AudioStreamPlayer3D
        {
            UnitSize = HitFeedbackSettings.SoundUnitSize,
            VolumeDb = C.ImpactVolumeDb,
            MaxDistance = HitFeedbackSettings.SoundMaxDistance
        };
        AddChild(_sound);
        _chargeSound = GD.Load<AudioStream>(C.ChargeSound);
        _impactSound = GD.Load<AudioStream>(C.ImpactSound);
    }

    // 启动震天戟蓄力阶段的前摇光环与戟尖蓄能提示音效。
    public void Start(CharacterActor actor, CharacterSkillDefinition skill)
    {
        if (skill?.Id != LvBuSkillSettings.EarthshakerId) return;
        Vector3 forward = Vector3.Back.Rotated(Vector3.Up, actor.Heading);
        _origin = actor.CombatOrigin + forward * C.ImpactForwardOffset + Vector3.Up * C.GroundHeight;
        _heading = actor.Heading;
        _active = true;
        _struck = false;
        _age = 0f;
        _sound.Position = _origin;
        _sound.Stream = _chargeSound;
        _sound.Play();
    }

    // 在砸地命中帧触发裂地火纹、双环震波、飞石余烬与重砸音效。
    public void Strike(Vector3 impactOrigin)
    {
        if (!_active) _active = true;
        _origin = new Vector3(impactOrigin.X, impactOrigin.Y + C.GroundHeight, impactOrigin.Z);
        _struck = true;
        _age = 0f;
        _sound.Position = _origin;
        _sound.Stream = _impactSound;
        _sound.Play();
    }

    // 同步暂停或恢复震天戟音效。
    public void SetAudioPaused(bool paused)
    {
        if (_sound != null) _sound.StreamPaused = paused;
    }

    // 中断或复位时立即清空震天戟特效网格、光源与音效。
    public void Cancel()
    {
        _active = false;
        _struck = false;
        _mesh.ClearSurfaces();
        if (_light != null) _light.LightEnergy = 0f;
        _sound?.Stop();
    }

    // 按战斗时钟逐帧推进蓄力戟芒或砸地后的裂纹、震波、碎石与余烬绘制。
    public void Advance(float delta, CharacterActor actor)
    {
        _mesh.ClearSurfaces();
        if (!_active)
        {
            if (_light != null) _light.LightEnergy = 0f;
            return;
        }
        if (_struck)
        {
            _age += delta;
            if (_age >= C.ImpactLife)
            {
                _active = false;
                if (_light != null) _light.LightEnergy = 0f;
                return;
            }
        }
        else if (actor.ActiveSkill?.Id != LvBuSkillSettings.EarthshakerId)
        {
            Cancel();
            return;
        }

        var camera = GetViewport().GetCamera3D();
        Vector3 right = camera?.GlobalBasis.X ?? Vector3.Right;
        right.Y = 0f;
        right = right.Normalized();
        Vector3 up = Vector3.Up;

        _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles, _material);
        if (!_struck)
        {
            float charge = Mathf.Clamp(actor.ActionPhase / Mathf.Max(actor.ActiveSkill.ImpactPhase, D.Half), 0f, D.Unit);
            float pulse = D.Half + D.Half * Mathf.Sin(charge * C.ChargePulseRate);
            Vector3 forward = Vector3.Back.Rotated(Vector3.Up, actor.Heading);
            _origin = actor.CombatOrigin + forward * C.ImpactForwardOffset + up * C.GroundHeight;
            Ring(_origin, C.ChargeRingRadius * (D.Half + D.Half * charge), C.ChargeRingWidth, new Color(C.CrimsonFire, D.Half * charge));
            Ring(_origin, C.ChargeRingRadius * D.Half * charge, C.ChargeRingWidth * D.Half, new Color(C.MoltenGold, charge * (D.Half + D.Half * pulse)));
            Vector3 tip = actor.BladeTip;
            Vector3 camUp = camera?.GlobalBasis.Y ?? up;
            Vector3 camRight = camera?.GlobalBasis.X ?? right;
            float rayLen = (C.ChargeRayLength + C.ChargeRayGrowth * charge) * (D.Half + D.Half * pulse);
            float rayW = C.ChargeRayWidth * (D.Half + D.Half * charge);
            float coreS = C.ChargeCoreSize * (D.Half + D.Half * charge);
            // 细长十字星芒 + 聚拢赤金火丝替代实心方块，消除戟尖块状贴图感。
            Quad(tip - camRight * rayLen, tip + camUp * rayW, tip + camRight * rayLen, tip - camUp * rayW, new Color(C.MoltenGold, charge * C.ChargeRayOpacity));
            Quad(tip - camUp * rayLen, tip + camRight * rayW, tip + camUp * rayLen, tip - camRight * rayW, new Color(C.MoltenGold, charge * C.ChargeRayOpacity));
            Quad(tip - camRight * (rayLen * D.Half), tip + camUp * (rayW * D.Half), tip + camRight * (rayLen * D.Half), tip - camUp * (rayW * D.Half), new Color(C.CoreGold, charge));
            Quad(tip - camUp * (rayLen * D.Half), tip + camRight * (rayW * D.Half), tip + camUp * (rayLen * D.Half), tip - camRight * (rayW * D.Half), new Color(C.CoreGold, charge));
            Quad(tip - camRight * coreS, tip + camUp * coreS, tip + camRight * coreS, tip - camUp * coreS, new Color(C.CoreGold, charge));
            for (int i = 0; i < C.ChargeStreakCount; i++)
            {
                float phase = Mathf.PosMod(charge * C.ChargeSpinCycles + i / (float)C.ChargeStreakCount, D.Unit);
                float angle = Mathf.Tau * i / C.ChargeStreakCount + charge * Mathf.Pi;
                Vector3 radial = (camRight * Mathf.Cos(angle) + camUp * Mathf.Sin(angle));
                Vector3 perp = (-camRight * Mathf.Sin(angle) + camUp * Mathf.Cos(angle)) * C.ChargeStreakWidth;
                float outerR = C.ChargeStreakRadius * (D.Unit - phase);
                float innerR = Mathf.Max(0f, outerR - C.ChargeRayLength * D.Half);
                float streakAlpha = Mathf.Sin(Mathf.Pi * phase) * charge;
                Quad(tip + radial * outerR - perp, tip + radial * outerR + perp,
                     tip + radial * innerR + perp * D.Half, tip + radial * innerR - perp * D.Half,
                     new Color(i % 2 == 0 ? C.CrimsonFire : C.MoltenGold, streakAlpha));
            }
            if (_light != null)
            {
                _light.GlobalPosition = tip;
                _light.LightEnergy = charge * C.LightEnergy * D.Half;
            }
        }
        else
        {
            float t = _age / C.ImpactLife;
            float easeOut = D.Unit - Mathf.Pow(D.Unit - t, 3f);
            float fade = D.Unit - t;
            float outerRadius = Mathf.Lerp(C.ShockStartRadius, C.ShockwaveRadius, easeOut);

            // 外圈 360° 赤金震波与内圈烈焰冲击环。
            Ring(_origin, outerRadius, C.ShockWidth * fade, new Color(C.CrimsonFire, fade));
            Ring(_origin, outerRadius * C.InnerRingScale, C.InnerRingWidth * fade, new Color(C.MoltenGold, fade));
            if (_age < C.FlashLife)
            {
                float flashFade = D.Unit - _age / C.FlashLife;
                Ring(_origin, Mathf.Lerp(C.ShockStartRadius, C.ShockwaveRadius * C.InnerRingScale, easeOut), C.ShockWidth * D.Half * flashFade, new Color(C.CoreGold, flashFade));
            }

            // 中心向四周辐射的熔岩裂地火纹（10 道折线裂痕）。
            for (int i = 0; i < C.CrackCount; i++)
            {
                float baseAngle = _heading + Mathf.Tau * i / C.CrackCount;
                float lenFactor = C.RadialFactorMin + C.RadialFactorSpan * Mathf.PosMod(i * C.SeedMultiplier, D.Unit);
                float len = C.ShockwaveRadius * lenFactor * Mathf.Min(D.Unit, easeOut / D.Half);
                Vector3 dir = Vector3.Back.Rotated(up, baseAngle);
                Vector3 side = up.Cross(dir);
                float sideSign = (i % 2 == 0) ? D.Unit : -D.Unit;
                Vector3 mid = _origin + dir * (len * C.CrackMidRatio) + side * (C.CrackZigzag * sideSign);
                Vector3 tip = _origin + dir * len;
                Line(_origin, mid, C.CrackWidth * fade, new Color(C.DeepCrack, fade));
                Line(_origin, mid, C.CrackWidth * D.Half * fade, new Color(C.CoreGold, fade));
                Line(mid, tip, C.CrackWidth * D.Half * fade, new Color(C.MoltenGold, fade));
            }

            // 抛射碎石与升腾余烬。
            for (int i = 0; i < C.RockCount; i++)
            {
                float angle = _heading + Mathf.Tau * i / C.RockCount + C.SeedMultiplier;
                float speedScale = C.RadialFactorMin + C.RadialFactorSpan * Mathf.PosMod((i + 1) * C.SeedMultiplier, D.Unit);
                float dist = C.ShockwaveRadius * C.InnerRingScale * speedScale * easeOut;
                float arcY = C.RockLift * speedScale * Mathf.Sin(Mathf.Pi * t);
                Vector3 p = _origin + Vector3.Back.Rotated(up, angle) * dist + up * arcY;
                float s = C.RockSize * (D.Half + D.Half * fade);
                Quad(p - right * s, p + up * s, p + right * s, p - up * s, new Color(C.StoneDust, fade));
            }

            for (int i = 0; i < C.EmberCount; i++)
            {
                float angle = _heading + Mathf.Tau * (i + D.Half) / C.EmberCount;
                float radial = C.ShockwaveRadius * C.EmberSpread * Mathf.PosMod((i + 3) * C.SeedMultiplier, D.Unit) * easeOut;
                Vector3 p = _origin + Vector3.Back.Rotated(up, angle) * radial + up * (C.EmberLift * t);
                float s = C.EmberSize * fade;
                Quad(p - right * s, p + up * (s * 2f), p + right * s, p - up * (s * 2f), new Color(C.MoltenGold, fade));
            }

            if (_light != null)
            {
                _light.GlobalPosition = _origin + up * C.LightHeight;
                _light.LightEnergy = C.LightEnergy * fade * fade;
            }
        }
        _mesh.SurfaceEnd();
    }

    // 绘制水平地面圆环网格。
    private void Ring(Vector3 center, float radius, float width, Color color)
    {
        float inner = Mathf.Max(0f, radius - width);
        for (int i = 0; i < C.RingSegments; i++)
        {
            Vector3 a = Vector3.Back.Rotated(Vector3.Up, Mathf.Tau * i / C.RingSegments);
            Vector3 b = Vector3.Back.Rotated(Vector3.Up, Mathf.Tau * (i + 1) / C.RingSegments);
            Quad(center + a * radius, center + b * radius, center + b * inner, center + a * inner, color);
        }
    }

    // 绘制单段水平地裂线段网格。
    private void Line(Vector3 a, Vector3 b, float width, Color color)
    {
        Vector3 dir = b - a;
        if (dir.LengthSquared() <= MultiGeneralSettings.DirectionEpsilon) return;
        Vector3 side = Vector3.Up.Cross(dir).Normalized() * width;
        Quad(a - side, a + side, b + side, b - side, color);
    }

    // 向 ImmediateMesh 写入一个四边形面片。
    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        _mesh.SurfaceSetColor(color);
        _mesh.SurfaceAddVertex(a);
        _mesh.SurfaceAddVertex(b);
        _mesh.SurfaceAddVertex(c);
        _mesh.SurfaceAddVertex(a);
        _mesh.SurfaceAddVertex(c);
        _mesh.SurfaceAddVertex(d);
    }
}
