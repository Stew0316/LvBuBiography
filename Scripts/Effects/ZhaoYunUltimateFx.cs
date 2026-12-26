using Godot;
using System.Collections.Generic;
using System.Linq;
using C = LvBuBiography.ZhaoYunUltimateFxSettings;
using ZU = LvBuBiography.ZhaoYunUltimateSettings;
using D = LvBuBiography.CharacterDefaults;

namespace LvBuBiography;

// 赵云专属三维特效：聚束枪芒、四芒星爆、360° 霜风环、盘龙卷云聚怪龙卷风柱与惊龙坠裂地冲击波。
public partial class ZhaoYunUltimateFx : Node3D
{
    private readonly ImmediateMesh _mesh = new();
    private readonly List<ThrustBurst> _bursts = new();
    private readonly List<WhirlRing> _whirls = new();
    private readonly List<TornadoVortex> _tornadoes = new();
    private readonly Stack<PooledTornadoRig> _tornadoPool = new();
    private readonly List<SkySlamBurst> _slams = new();
    private ActorGhostTrail _ghostTrail;
    private readonly RandomNumberGenerator _rng = new() { Seed = 777 };
    private OmniLight3D _flash;
    private AudioStreamPlayer3D _sound;
    private AudioStream _chargeSound, _thrustSound, _finishSound;
    private Shader _tornadoShader;
    private ArrayMesh _tornadoOuterMesh, _tornadoInnerMesh;
    private float _clock;
    private float _chargeBorn = -10f;
    private Vector3 _chargeOrigin;
    private bool _surfaceOpen;
    private bool _hasGeometry;

    private readonly record struct PooledTornadoRig(MeshInstance3D Outer, MeshInstance3D Inner, ShaderMaterial OuterMat, ShaderMaterial InnerMat);

    private sealed class ThrustBurst
    {
        public Vector3 Origin, Forward, Right, Up;
        public float Born, Life, Reach;
        public bool Final;
        public List<Vector3> SparkVelocities = new();
    }

    private sealed class WhirlRing
    {
        public Vector3 Center;
        public float Born, Life, MaxRadius;
    }

    private sealed class TornadoVortex
    {
        public CharacterActor Source;
        public CharacterSkillDefinition Skill;
        public Vector3 Center;
        public float Born, Life, NextTick, TickDamage;
        public MeshInstance3D OuterFunnel, InnerFunnel;
        public ShaderMaterial OuterMat, InnerMat;
    }

    private sealed class SkySlamBurst
    {
        public Vector3 Center;
        public float Born, Life, MaxRadius;
        public List<Vector3[]> Cracks = new();
        public List<Vector3> SparkVelocities = new();
    }

    // 初始化透明叠加发光材质、残影池、点光源闪光与三维音效节点。
    public override void _Ready()
    {
        TopLevel = true;
        GlobalTransform = Transform3D.Identity;
        _ghostTrail = new ActorGhostTrail(this, BaseMaterial3D.BlendModeEnum.Add);
        var material = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            VertexColorUseAsAlbedo = true,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            EmissionEnabled = true,
            Emission = C.Core,
            EmissionOperator = BaseMaterial3D.EmissionOperatorEnum.Multiply,
            EmissionEnergyMultiplier = C.Emission
        };
        AddChild(new MeshInstance3D { Mesh = _mesh, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _flash = new OmniLight3D { LightColor = C.SilverBlue, OmniRange = C.FlashRange, LightEnergy = 0f };
        AddChild(_flash);
        _sound = AudioUtils.CreateCombatPlayer3D(this);
        _chargeSound = AudioUtils.LoadCached(C.ChargeSound);
        _thrustSound = AudioUtils.LoadCached(C.ThrustSound);
        _finishSound = AudioUtils.LoadCached(C.FinishSound);
        _tornadoShader = GD.Load<Shader>(C.TornadoShaderPath);
        _sharedTornadoFunnelMesh ??= BuildTornadoFunnelMesh(1.0f);
        _tornadoOuterMesh = _sharedTornadoFunnelMesh;
        _tornadoInnerMesh = _sharedTornadoFunnelMesh;
    }

    private static ArrayMesh _sharedTornadoFunnelMesh;

    // 按 effect/blizzard-vortex 与 tornado 的下窄上宽曲线构建平滑三维龙卷风漏斗网格。
    private static ArrayMesh BuildTornadoFunnelMesh(float radiusScale)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        int rings = C.TornadoRings;
        int segs = C.TornadoRadialSegments;
        for (int r = 0; r < rings; r++)
        {
            float u0 = (float)r / rings;
            float u1 = (float)(r + 1) / rings;
            float y0 = u0 * ZU.TornadoHeight;
            float y1 = u1 * ZU.TornadoHeight;
            float rad0 = TornadoRadiusAt(u0) * radiusScale;
            float rad1 = TornadoRadiusAt(u1) * radiusScale;
            for (int s = 0; s < segs; s++)
            {
                float v0 = (float)s / segs;
                float v1 = (float)(s + 1) / segs;
                float a0 = v0 * Mathf.Tau;
                float a1 = v1 * Mathf.Tau;
                Vector3 p00 = new(Mathf.Cos(a0) * rad0, y0, Mathf.Sin(a0) * rad0);
                Vector3 p10 = new(Mathf.Cos(a1) * rad0, y0, Mathf.Sin(a1) * rad0);
                Vector3 p01 = new(Mathf.Cos(a0) * rad1, y1, Mathf.Sin(a0) * rad1);
                Vector3 p11 = new(Mathf.Cos(a1) * rad1, y1, Mathf.Sin(a1) * rad1);

                st.SetUV(new Vector2(v0, u0)); st.AddVertex(p00);
                st.SetUV(new Vector2(v1, u0)); st.AddVertex(p10);
                st.SetUV(new Vector2(v1, u1)); st.AddVertex(p11);

                st.SetUV(new Vector2(v0, u0)); st.AddVertex(p00);
                st.SetUV(new Vector2(v1, u1)); st.AddVertex(p11);
                st.SetUV(new Vector2(v0, u1)); st.AddVertex(p01);
            }
        }
        st.GenerateNormals();
        return st.Commit();
    }

    // 计算高度归一化比例 u∈[0,1] 处的龙卷风漏斗半径（底部极细收尖、腰身纤长蛇曲、顶部云口骤然外张）。
    private static float TornadoRadiusAt(float u)
    {
        float crown = Mathf.SmoothStep(0.68f, 1.0f, u);
        return C.TornadoFootRadius + C.TornadoBodyFlare * Mathf.Pow(u, C.TornadoBodyExponent) + C.TornadoCrownFlare * crown * crown;
    }

    // 计算高度 u 与时间 age 处的蛇形龙卷风中心偏移，与着色器顶点变形严格同步。
    private static Vector3 TornadoAxisOffset(float u, float age)
    {
        float ph = age * 4.4f;
        float sx = (Mathf.Sin(ph - 3.0f * u) * 0.78f + Mathf.Sin(ph * 1.9f + 1.2f - 5.2f * u) * 0.24f) * C.TornadoOuterSway * u;
        float sz = (Mathf.Cos(ph * 0.85f - 2.6f * u) * 0.72f + Mathf.Cos(ph * 1.7f - 4.4f * u) * 0.22f) * C.TornadoOuterSway * u;
        return new Vector3(sx, 0f, sz);
    }

    // 招式起势时播放聚气音效。
    public void Begin(CharacterActor actor)
    {
        _sound.Position = actor.GlobalPosition;
        _sound.PitchScale = C.ThrustPitch;
        _sound.Stream = _chargeSound;
        _sound.Play();
    }

    // 生成一次银蓝聚束枪芒、四芒星爆、穿刺气环、飞溅火花与可选残影。
    public void SpawnThrust(CharacterActor actor, Vector3 forward, float lateralOffset, float heightOffset, int beatIndex, bool isFinal, bool forceGhost = false, float reachOverride = 0f)
    {
        Vector3 fwd = new Vector3(forward.X, 0f, forward.Z).Normalized();
        if (fwd.LengthSquared() <= 0f) fwd = Vector3.Back;
        Vector3 right = Vector3.Up.Cross(fwd).Normalized();
        Vector3 origin = actor.GlobalPosition + Vector3.Up * heightOffset + right * lateralOffset + fwd * C.OriginForwardOffset;
        float reach = reachOverride > 0f ? reachOverride : (isFinal ? C.FinalReach : C.RegularReach);
        var burst = new ThrustBurst
        {
            Origin = origin,
            Forward = fwd,
            Right = right,
            Up = Vector3.Up,
            Born = _clock,
            Life = isFinal ? C.FinalLife : C.RegularLife,
            Reach = reach,
            Final = isFinal
        };
        int sparks = isFinal ? C.FinalSparkCount : C.RegularSparkCount;
        for (int i = 0; i < sparks; i++)
        {
            float spreadX = _rng.RandfRange(-0.55f, 0.55f);
            float spreadY = _rng.RandfRange(-0.35f, 0.45f);
            float speed = _rng.RandfRange(C.SparkSpeed * 0.55f, C.SparkSpeed * (isFinal ? 1.45f : 1.0f));
            burst.SparkVelocities.Add((fwd + right * spreadX + Vector3.Up * spreadY).Normalized() * speed);
        }
        _bursts.Add(burst);
        _flash.Position = origin + fwd * (burst.Reach * 0.7f);
        _flash.LightEnergy = isFinal ? C.FinalFlashEnergy : C.RegularFlashEnergy;
        _sound.Position = actor.GlobalPosition;
        _sound.PitchScale = isFinal ? C.FinalPitch : C.ThrustPitch + (beatIndex % 6) * 0.04f;
        _sound.Stream = isFinal ? _finishSound : _thrustSound;
        _sound.Play();
        if (forceGhost || C.GhostBeats.Contains(beatIndex)) SnapshotGhost(actor);
    }

    // 在赵云脚下展开 360° 银蓝霜风扫月双层气环（回风扫月 E 技能）。
    public void SpawnWhirlRing(CharacterActor actor, float maxRadius)
    {
        _whirls.Add(new WhirlRing
        {
            Center = actor.GlobalPosition + Vector3.Up * 0.65f,
            Born = _clock,
            Life = 0.46f,
            MaxRadius = maxRadius
        });
        _flash.Position = actor.GlobalPosition + Vector3.Up * 0.85f;
        _flash.LightEnergy = C.FinalFlashEnergy * 0.75f;
        _sound.Position = actor.GlobalPosition;
        _sound.PitchScale = 1.20f;
        _sound.Stream = _finishSound;
        _sound.Play();
        SnapshotGhost(actor);
    }

    // 在前方生成或复用池化体积龙卷风漏斗（双层着色器旋风 + 螺旋风丝 + 飞屑，无底面光圈），持续聚怪并切割。
    public void SpawnTornado(CharacterActor actor, CharacterSkillDefinition skill, Vector3 center, float tickDamage)
    {
        var rig = AcquireTornadoRig(center);
        _tornadoes.Add(new TornadoVortex
        {
            Source = actor,
            Skill = skill,
            Center = center,
            Born = _clock,
            Life = ZU.TornadoDuration,
            NextTick = _clock + 0.05f,
            TickDamage = tickDamage,
            OuterFunnel = rig.Outer,
            InnerFunnel = rig.Inner,
            OuterMat = rig.OuterMat,
            InnerMat = rig.InnerMat
        });
        _flash.Position = center + Vector3.Up * 1.4f;
        _flash.LightEnergy = C.FinalFlashEnergy * 0.75f;
        _sound.Position = center;
        _sound.PitchScale = 1.15f;
        _sound.Stream = _thrustSound;
        _sound.Play();
        SnapshotGhost(actor);
    }

    // 从对象池获取一套双层龙卷风漏斗网格与材质，不足时创建新实例。
    private PooledTornadoRig AcquireTornadoRig(Vector3 center)
    {
        if (_tornadoPool.Count > 0)
        {
            var rig = _tornadoPool.Pop();
            if (GodotObject.IsInstanceValid(rig.Outer) && GodotObject.IsInstanceValid(rig.Inner))
            {
                rig.Outer.Position = center;
                rig.Outer.Scale = Vector3.One;
                rig.Outer.Visible = true;
                rig.OuterMat.SetShaderParameter(C.ParamOpacity, 0.0f);
                rig.Inner.Position = center;
                rig.Inner.Scale = new Vector3(C.TornadoInnerScale, 1f, C.TornadoInnerScale);
                rig.Inner.Visible = true;
                rig.InnerMat.SetShaderParameter(C.ParamOpacity, 0.0f);
                return rig;
            }
        }
        var outerMat = new ShaderMaterial { Shader = _tornadoShader };
        outerMat.SetShaderParameter(C.ParamSpinSpeed, C.TornadoOuterSpin);
        outerMat.SetShaderParameter(C.ParamSwayAmp, C.TornadoOuterSway);
        outerMat.SetShaderParameter(C.ParamOpacity, 0.0f);
        var innerMat = new ShaderMaterial { Shader = _tornadoShader };
        innerMat.SetShaderParameter(C.ParamSpinSpeed, C.TornadoInnerSpin);
        innerMat.SetShaderParameter(C.ParamSwayAmp, C.TornadoInnerSway);
        innerMat.SetShaderParameter(C.ParamColorDeep, C.TornadoInnerDeep);
        innerMat.SetShaderParameter(C.ParamColorMid, C.TornadoInnerMid);
        innerMat.SetShaderParameter(C.ParamColorBright, C.TornadoInnerBright);
        innerMat.SetShaderParameter(C.ParamOpacity, 0.0f);

        var outerNode = new MeshInstance3D
        {
            Mesh = _tornadoOuterMesh,
            MaterialOverride = outerMat,
            Position = center,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        var innerNode = new MeshInstance3D
        {
            Mesh = _tornadoInnerMesh,
            MaterialOverride = innerMat,
            Position = center,
            Scale = new Vector3(C.TornadoInnerScale, 1f, C.TornadoInnerScale),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        };
        AddChild(innerNode);
        AddChild(outerNode);
        return new PooledTornadoRig(outerNode, innerNode, outerMat, innerMat);
    }

    // 隐藏龙卷风漏斗并回收到对象池供下次技能复用。
    private void RecycleTornadoMeshes(TornadoVortex vortex)
    {
        if (GodotObject.IsInstanceValid(vortex.OuterFunnel) && GodotObject.IsInstanceValid(vortex.InnerFunnel))
        {
            vortex.OuterFunnel.Visible = false;
            vortex.InnerFunnel.Visible = false;
            _tornadoPool.Push(new PooledTornadoRig(vortex.OuterFunnel, vortex.InnerFunnel, vortex.OuterMat, vortex.InnerMat));
        }
    }

    // 退出场景树时安全清理全部活跃与池化的龙卷风和残影节点。
    public override void _ExitTree()
    {
        foreach (var vortex in _tornadoes) FreeTornadoMeshes(vortex);
        _tornadoes.Clear();
        while (_tornadoPool.Count > 0)
        {
            var rig = _tornadoPool.Pop();
            if (GodotObject.IsInstanceValid(rig.Outer)) rig.Outer.QueueFree();
            if (GodotObject.IsInstanceValid(rig.Inner)) rig.Inner.QueueFree();
        }
        _ghostTrail?.DisposeNodes();
    }

    // 释放单个龙卷风的体积漏斗网格节点。
    private static void FreeTornadoMeshes(TornadoVortex vortex)
    {
        if (GodotObject.IsInstanceValid(vortex.OuterFunnel)) vortex.OuterFunnel.QueueFree();
        if (GodotObject.IsInstanceValid(vortex.InnerFunnel)) vortex.InnerFunnel.QueueFree();
    }

    // 在「惊龙坠」砸地落点引爆银蓝裂地光纹、双层扩散冲击波、冲天龙柱与飞溅冰晶火花（参考 ground-slam.js）。
    public void SpawnSkySlam(CharacterActor actor, Vector3 impactCenter, float maxRadius)
    {
        var slam = new SkySlamBurst
        {
            Center = impactCenter,
            Born = _clock,
            Life = 1.15f,
            MaxRadius = maxRadius
        };
        for (int i = 0; i < 10; i++)
        {
            float baseAngle = i * Mathf.Tau / 10f + _rng.RandfRange(-0.18f, 0.18f);
            float len = maxRadius * _rng.RandfRange(0.68f, 1.02f);
            var pts = new Vector3[5];
            pts[0] = impactCenter + Vector3.Up * 0.06f;
            for (int k = 1; k < pts.Length; k++)
            {
                float frac = (float)k / (pts.Length - 1);
                float jitter = _rng.RandfRange(-0.22f, 0.22f);
                float a = baseAngle + jitter;
                pts[k] = impactCenter + new Vector3(Mathf.Cos(a) * len * frac, 0.06f, Mathf.Sin(a) * len * frac);
            }
            slam.Cracks.Add(pts);
        }
        for (int i = 0; i < 36; i++)
        {
            float a = _rng.Randf() * Mathf.Tau;
            float horiz = _rng.RandfRange(2.4f, 7.6f);
            float vert = _rng.RandfRange(3.2f, 8.8f);
            slam.SparkVelocities.Add(new Vector3(Mathf.Cos(a) * horiz, vert, Mathf.Sin(a) * horiz));
        }
        _slams.Add(slam);
        _flash.Position = impactCenter + Vector3.Up * 1.2f;
        _flash.LightEnergy = C.FinalFlashEnergy * 1.45f;
        _sound.Position = impactCenter;
        _sound.PitchScale = 0.88f;
        _sound.Stream = _finishSound;
        _sound.Play();
        SnapshotGhost(actor);
    }

    // 在高空滞空或蓄力瞬间触发银蓝聚气收缩环与残影预告。
    public void SpawnChargeGlint(CharacterActor actor, float extraHeight = 0f)
    {
        _chargeBorn = _clock;
        _chargeOrigin = actor.GlobalPosition + Vector3.Up * (C.ChargeGlintHeight + extraHeight);
        _flash.Position = _chargeOrigin;
        _flash.LightEnergy = C.RegularFlashEnergy * 1.5f;
        _sound.Position = actor.GlobalPosition;
        _sound.PitchScale = 1.08f;
        _sound.Stream = _chargeSound;
        _sound.Play();
        SnapshotGhost(actor);
    }

    // 同步演武场暂停状态到三维音效播放器。
    public void SetAudioPaused(bool paused)
    {
        if (_sound != null) _sound.StreamPaused = paused;
    }

    // 中断技能时停止当前音效。
    public void CancelAction() => _sound?.Stop();

    // 清空所有枪芒、龙卷漏斗、裂地冲击波与残影实例并回收至对象池。
    public void Clear()
    {
        CancelAction();
        _bursts.Clear();
        _whirls.Clear();
        foreach (var v in _tornadoes) RecycleTornadoMeshes(v);
        _tornadoes.Clear();
        _slams.Clear();
        _chargeBorn = -10f;
        _mesh.ClearSurfaces();
        _hasGeometry = false;
        if (_flash != null) _flash.LightEnergy = 0f;
        _ghostTrail?.Clear();
    }

    // 推进所有特效、龙卷聚怪牵引、周期风刃伤害与残影生命周期并重绘网格。
    public void Advance(float delta)
    {
        _clock += delta;
        for (int i = _bursts.Count - 1; i >= 0; i--) if (_clock - _bursts[i].Born >= _bursts[i].Life) _bursts.RemoveAt(i);
        for (int i = _whirls.Count - 1; i >= 0; i--) if (_clock - _whirls[i].Born >= _whirls[i].Life) _whirls.RemoveAt(i);
        for (int i = _slams.Count - 1; i >= 0; i--) if (_clock - _slams[i].Born >= _slams[i].Life) _slams.RemoveAt(i);
        for (int i = _tornadoes.Count - 1; i >= 0; i--)
        {
            var vortex = _tornadoes[i];
            if (_clock - vortex.Born >= vortex.Life || !GodotObject.IsInstanceValid(vortex.Source) || vortex.Source.IsDefeated)
            {
                RecycleTornadoMeshes(vortex);
                _tornadoes.RemoveAt(i);
                continue;
            }
            AdvanceTornadoVortex(vortex, delta);
        }
        _ghostTrail?.Advance(delta);
        if (_bursts.Count == 0 && _whirls.Count == 0 && _tornadoes.Count == 0 && _slams.Count == 0 &&
            _clock - _chargeBorn >= C.ChargeGlintLife && _flash != null)
            _flash.LightEnergy = 0f;
    }

    // 执行盘龙卷云风眼牵引吸怪与定时风刃切割判定（通过 MoveAndCollide 防止拉扯穿墙）。
    private void AdvanceTornadoVortex(TornadoVortex vortex, float delta)
    {
        if (delta <= 0f) return;
        var pulled = AttackResolver.TargetsInSector(vortex.Source, vortex.Center, ZU.TornadoPullRadius, 360f, ZU.TornadoHeight);
        foreach (var target in pulled)
        {
            Vector3 toCenter = vortex.Center - AttackResolver.TargetOrigin(target);
            toCenter.Y = 0f;
            float dist = toCenter.Length();
            if (dist <= ZU.TornadoPullMinRadius) continue;
            float step = Mathf.Min(ZU.TornadoPullSpeed * delta, dist - ZU.TornadoPullMinRadius);
            Vector3 dir = toCenter / dist;
            Vector3 tangent = new Vector3(-dir.Z, 0f, dir.X) * (step * 0.28f);
            Vector3 motion = dir * step + tangent;
            if (target is CharacterBody3D body)
                body.MoveAndCollide(motion);
        }
        if (_clock >= vortex.NextTick)
        {
            vortex.NextTick += ZU.TornadoTickInterval;
            foreach (var target in AttackResolver.TargetsInSector(vortex.Source, vortex.Center, ZU.TornadoDamageRadius, 360f, ZU.TornadoHeight))
            {
                Vector3 dir = (AttackResolver.TargetOrigin(target) - vortex.Center);
                dir.Y = 0f;
                dir = dir.LengthSquared() > 1e-4f ? dir.Normalized() : Vector3.Back;
                AttackResolver.ApplyHit(vortex.Source, target, (IAttackTarget)target, AttackKind.Skill, vortex.TickDamage, dir, ImpactWeight.Light, false);
            }
        }
    }

    // 将当前赵云骨架姿势烘焙到复用的银蓝色半透明残影槽位。
    private void SnapshotGhost(CharacterActor actor)
    {
        if (DisplayServer.GetName() == C.Headless) return;
        _ghostTrail?.Snapshot(actor, C.GhostLife, C.GhostTint, C.GhostOpacity, includeHeadgear: false);
    }

    // 绘制全部存活的聚束枪芒、360° 霜风环、盘龙龙卷风柱、惊龙坠裂地冲击波与聚气环（空闲时跳过无效清除）。
    public void Draw()
    {
        bool hasCharge = _clock - _chargeBorn < C.ChargeGlintLife;
        if (_bursts.Count == 0 && _whirls.Count == 0 && _tornadoes.Count == 0 && _slams.Count == 0 && !hasCharge)
        {
            if (_hasGeometry) { _mesh.ClearSurfaces(); _hasGeometry = false; }
            return;
        }
        _mesh.ClearSurfaces();
        _hasGeometry = true;
        var cam = GetViewport()?.GetCamera3D();
        if (cam == null) return;
        Vector3 camPos = cam.GlobalPosition;
        _surfaceOpen = false;
        float maxLight = 0f;

        if (hasCharge)
        {
            float ct = Mathf.Clamp((_clock - _chargeBorn) / C.ChargeGlintLife, 0f, 1f);
            float cFade = 1f - ct;
            float r = C.ChargeGlintRadius * (1.15f - 0.85f * ct);
            maxLight = Mathf.Max(maxLight, C.RegularFlashEnergy * 1.4f * cFade);
            DrawRingHorizontal(camPos, _chargeOrigin, r, C.RingWidth * 1.3f * cFade, new Color(C.IceWhite, cFade));
        }

        foreach (var w in _whirls)
        {
            float wt = Mathf.Clamp((_clock - w.Born) / w.Life, 0f, 1f);
            float wFade = 1f - wt;
            float easeOut = 1f - Mathf.Pow(1f - wt, 3f);
            maxLight = Mathf.Max(maxLight, C.FinalFlashEnergy * 0.7f * wFade * wFade);
            for (int layer = 0; layer < 2; layer++)
            {
                float r = w.MaxRadius * (0.35f + 0.65f * easeOut) * (layer == 0 ? 1.0f : 0.72f);
                Color col = layer == 0 ? new Color(C.IceWhite, wFade * 0.95f) : new Color(C.SilverBlue, wFade * 0.78f);
                DrawRingHorizontal(camPos, w.Center + Vector3.Up * (layer * 0.25f), r, (layer == 0 ? 0.085f : 0.055f) * wFade, col);
            }
        }

        // 更新体积龙卷风着色器参数，并在外围绘制渐细短弧螺旋风丝、盘旋碎屑与底部气浪（无平底光圈！）
        foreach (var v in _tornadoes)
        {
            float age = _clock - v.Born;
            float t = Mathf.Clamp(age / v.Life, 0f, 1f);
            float rise = Mathf.Clamp(age / C.TornadoRiseDuration, 0f, 1f);
            float env = rise * Mathf.Clamp((1f - t) / 0.25f, 0f, 1f);
            maxLight = Mathf.Max(maxLight, C.RegularFlashEnergy * 0.9f * env);

            // 更新双层体积漏斗网格缩放（起风时自下而上迅速拔高成型）与着色器时间
            float growScale = 0.25f + 0.75f * (1f - Mathf.Pow(1f - rise, 3f));
            if (GodotObject.IsInstanceValid(v.OuterFunnel))
            {
                v.OuterFunnel.Scale = new Vector3(growScale, growScale, growScale);
                v.OuterMat.SetShaderParameter(C.ParamAge, age);
                v.OuterMat.SetShaderParameter(C.ParamOpacity, env * C.TornadoOuterOpacity);
            }
            if (GodotObject.IsInstanceValid(v.InnerFunnel))
            {
                v.InnerFunnel.Scale = new Vector3(growScale, growScale, growScale);
                v.InnerMat.SetShaderParameter(C.ParamAge, age);
                v.InnerMat.SetShaderParameter(C.ParamOpacity, env * C.TornadoInnerOpacity);
            }

            // 1. 丝滑细长短弧螺旋风丝（高分段贴合漏斗曲面、两头柔化消隐，低处转得更快）
            for (int j = 0; j < C.TornadoStreakCount; j++)
            {
                float seed = (j * 0.618034f) % 1f;
                float uBase = (seed + age * (0.28f + 0.14f * (j % 3))) % 1f;
                float uVis = uBase * growScale;
                if (uVis < 0.05f || uVis > 0.94f) continue;
                float streakFade = env * Mathf.Sin(uBase * Mathf.Pi);
                float angularVel = (8.8f + (j % 4) * 1.4f) * (1.45f - 0.58f * uVis);
                float headAngle = j * 2.13f + age * angularVel;
                float span = 1.15f + 0.65f * ((j * 7) % 3) * 0.5f;
                int segs = C.TornadoStreakSegments;
                Vector3 prev = Vector3.Zero;
                for (int s = 0; s <= segs; s++)
                {
                    float frac = (float)s / segs;
                    float a = headAngle - frac * span;
                    float u = Mathf.Clamp(uVis - frac * 0.11f, 0.03f, 0.97f);
                    float r = TornadoRadiusAt(u) * (1.02f + 0.07f * (j % 2)) * growScale;
                    Vector3 axisOff = TornadoAxisOffset(u, age) * growScale;
                    Vector3 cur = v.Center + axisOff + new Vector3(Mathf.Cos(a) * r, u * ZU.TornadoHeight * growScale, Mathf.Sin(a) * r);
                    if (s > 0)
                    {
                        float headSoft = Mathf.Clamp(frac * 5f, 0f, 1f);
                        float tailAlpha = streakFade * headSoft * (1f - frac) * (1f - frac * 0.35f) * 0.72f;
                        float width = Mathf.Lerp(C.TornadoStreakHeadWidth, C.TornadoStreakTailWidth, frac) * headSoft * env;
                        Color col = frac < 0.25f ? new Color(C.IceWhite, tailAlpha)
                            : new Color(C.SilverBlue, tailAlpha * 0.82f);
                        DrawLine(camPos, prev, cur, width, col);
                    }
                    prev = cur;
                }
            }

            // 2. 沿风柱螺旋上升并在顶端甩出的纤细冰晶风屑（参考 blizzard-vortex.js orbiters）
            for (int d = 0; d < C.TornadoDebrisCount; d++)
            {
                float cyc = ((age * (0.62f + 0.12f * (d % 4)) + d * 0.137f) % 1f);
                float u = Mathf.Clamp(cyc * growScale, 0.05f, 0.98f);
                float fling = Mathf.SmoothStep(0.74f, 1.0f, cyc);
                float r = (TornadoRadiusAt(u) * (1.10f + 0.68f * fling) + 0.10f * (d % 3)) * growScale;
                float a = d * 1.71f + age * (9.5f - 2.6f * u);
                float aBack = a - 0.22f;
                Vector3 axisOff = TornadoAxisOffset(u, age) * growScale;
                float y = u * ZU.TornadoHeight * growScale;
                Vector3 head = v.Center + axisOff + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                Vector3 tail = v.Center + axisOff + new Vector3(Mathf.Cos(aBack) * r, Mathf.Max(0.06f, y - 0.10f), Mathf.Sin(aBack) * r);
                float dAlpha = env * Mathf.Min(1f, cyc * 6f) * (1f - Mathf.SmoothStep(0.76f, 1.0f, cyc)) * 0.78f;
                Color dCol = d % 3 == 0 ? new Color(C.Core, dAlpha) : new Color(C.IceWhite, dAlpha * 0.85f);
                DrawLine(camPos, tail, head, (d % 4 == 0 ? C.TornadoDebrisMaxWidth : C.TornadoDebrisMinWidth) * dAlpha, dCol);
            }

            // 3. 贴近龙卷风尖脚的卷尘短气丝（自然散碎气流，绝非平底圆环）
            for (int f = 0; f < C.TornadoFootWispCount; f++)
            {
                float cyc = ((age * 1.15f + f * 0.19f) % 1f);
                float a = f * 1.25f + age * 7.2f;
                float r = (0.16f + cyc * 0.72f) * growScale;
                float y = 0.06f + cyc * 0.38f;
                float fAlpha = env * Mathf.Min(1f, cyc * 5f) * (1f - cyc) * 0.58f;
                Vector3 p0 = v.Center + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
                Vector3 p1 = v.Center + new Vector3(Mathf.Cos(a - 0.42f) * (r * 0.90f), y * 0.70f, Mathf.Sin(a - 0.42f) * (r * 0.90f));
                DrawLine(camPos, p1, p0, C.TornadoFootWispWidth * fAlpha, new Color(C.IceWhite, fAlpha));
            }
        }

        // 绘制惊龙坠大招砸地特效（参考 effect/src/fx/impacts/ground-slam.js 的裂地光纹 + 双层冲击波 + 冲天龙柱 + 飞溅火花）
        foreach (var sl in _slams)
        {
            float age = _clock - sl.Born;
            float t = Mathf.Clamp(age / sl.Life, 0f, 1f);
            float fade = 1f - t;
            float shockT = Mathf.Clamp(age / 0.58f, 0f, 1f);
            float shockEase = 1f - Mathf.Pow(1f - shockT, 3f);
            maxLight = Mathf.Max(maxLight, C.FinalFlashEnergy * 1.45f * fade * fade);

            // 1. 10 条银蓝冰裂地缝光纹
            float crackGrow = Mathf.Clamp(age / 0.14f, 0f, 1f);
            foreach (var crack in sl.Cracks)
            {
                for (int k = 1; k < crack.Length; k++)
                {
                    float segMax = (float)k / (crack.Length - 1);
                    if (crackGrow < segMax - 0.25f) continue;
                    Color cCol = k <= 2 ? new Color(C.Core, fade) : new Color(C.SilverBlue, fade * 0.9f);
                    DrawLine(camPos, crack[k - 1], crack[k], (0.095f - k * 0.014f) * fade, cCol);
                }
            }

            // 2. 双层高速扩散地面冲击波环
            if (shockT < 1f)
            {
                float sFade = 1f - shockT;
                float r1 = 0.55f + (sl.MaxRadius - 0.55f) * shockEase;
                DrawRingHorizontal(camPos, sl.Center + Vector3.Up * 0.14f, r1, 0.18f * sFade, new Color(C.Core, sFade));
                DrawRingHorizontal(camPos, sl.Center + Vector3.Up * 0.30f, r1 * 0.84f, 0.14f * sFade, new Color(C.SilverBlue, sFade * 0.92f));
            }

            // 3. 冲天银龙光柱（砸地瞬间喷涌 5.6m 高银白龙柱）
            float pillarT = Mathf.Clamp(age / 0.52f, 0f, 1f);
            if (pillarT < 1f)
            {
                float pFade = 1f - pillarT;
                float pH = 5.6f * (0.45f + 0.55f * Mathf.Min(1f, age / 0.12f));
                DrawLine(camPos, sl.Center, sl.Center + Vector3.Up * pH, 0.42f * pFade, new Color(C.DeepBlue, pFade * 0.55f));
                DrawLine(camPos, sl.Center, sl.Center + Vector3.Up * pH, 0.22f * pFade, new Color(C.IceWhite, pFade * 0.95f));
                DrawLine(camPos, sl.Center, sl.Center + Vector3.Up * (pH * 0.88f), 0.10f * pFade, new Color(C.Core, pFade));
            }

            // 4. 36 道受重力抛物线飞溅的冰晶火花
            foreach (var vel in sl.SparkVelocities)
            {
                Vector3 pos = sl.Center + Vector3.Up * 0.15f + vel * age - Vector3.Up * (9.5f * age * age * 0.5f);
                if (pos.Y < 0.02f) continue;
                Vector3 curVel = vel - Vector3.Up * (9.5f * age);
                DrawLine(camPos, pos, pos - curVel.Normalized() * (0.34f * fade), 0.036f * fade, new Color(C.IceWhite, fade));
            }
        }

        foreach (var b in _bursts)
        {
            float age = _clock - b.Born;
            float t = Mathf.Clamp(age / b.Life, 0f, 1f);
            float outRatio = Mathf.Clamp(age / C.OutDuration, 0f, 1f);
            float head = 1f - Mathf.Pow(1f - outRatio, 3f);
            float fade = 1f - t;
            maxLight = Mathf.Max(maxLight, (b.Final ? C.FinalFlashEnergy : C.RegularFlashEnergy) * fade * fade);

            Vector3 tip = b.Origin + b.Forward * (b.Reach * head);
            Vector3 tail = b.Origin + b.Forward * (b.Reach * Mathf.SmoothStep(0.18f, 0.92f, t) * 0.72f);
            float wCore = (b.Final ? C.FinalStreakWidth : C.StreakWidth) * (0.4f + 0.6f * fade);

            for (int s = 0; s < C.StreakCount; s++)
            {
                float frac = (float)s / (C.StreakCount - 1) * 2f - 1f;
                float angle = s * 1.05f;
                float fan = C.StreakSpread * (b.Final ? 1.45f : 1.0f) * Mathf.Abs(frac);
                Vector3 offset = (b.Right * Mathf.Cos(angle) + b.Up * Mathf.Sin(angle)) * fan;
                Vector3 sStart = tail + offset * (1f - t * 0.5f);
                Vector3 sEnd = tip + offset * 0.08f;
                bool hot = s == C.StreakCount / 2;
                Color col = hot ? new Color(C.Core, fade) : new Color(Mathf.Abs(frac) < 0.5f ? C.IceWhite : C.SilverBlue, fade * 0.85f);
                DrawLine(camPos, sStart, sEnd, hot ? wCore * 1.55f : wCore * 0.75f, col);
            }
            DrawLine(camPos, tail, tip, wCore * 2.4f, new Color(C.DeepBlue, fade * 0.42f));

            float starGrow = Mathf.Clamp(age / 0.05f, 0f, 1f) * fade;
            float starLen = (b.Final ? C.FinalStarLength : C.StarLength) * starGrow;
            float starW = (b.Final ? C.FinalStarWidth : C.StarWidth) * starGrow;
            if (starLen > 0.04f)
            {
                DrawLine(camPos, tip - b.Forward * (starLen * 0.7f), tip + b.Forward * starLen, starW, new Color(C.Core, fade));
                DrawLine(camPos, tip - b.Up * (starLen * C.StarCrossRatio), tip + b.Up * (starLen * C.StarCrossRatio), starW * 0.8f, new Color(C.IceWhite, fade * 0.9f));
                DrawLine(camPos, tip - b.Right * (starLen * C.StarCrossRatio), tip + b.Right * (starLen * C.StarCrossRatio), starW * 0.8f, new Color(C.SilverBlue, fade * 0.85f));
            }

            int ringCount = b.Final ? 3 : 1;
            for (int rIdx = 0; rIdx < ringCount; rIdx++)
            {
                float rFrac = Mathf.Clamp((t - rIdx * 0.08f) / 0.75f, 0f, 1f);
                if (rFrac <= 0f || rFrac >= 1f) continue;
                float rFade = 1f - rFrac;
                float radius = C.RingBaseRadius + (b.Final ? C.FinalRingExpandRadius : C.RingExpandRadius) * (1f - Mathf.Pow(1f - rFrac, 2f)) * (1f - rIdx * 0.22f);
                Vector3 center = tip - b.Forward * (0.25f - C.RingTravel * rFrac + rIdx * 0.45f);
                Color ringCol = rIdx == 0 ? new Color(C.IceWhite, rFade * 0.9f) : new Color(C.SilverBlue, rFade * 0.75f);
                for (int seg = 0; seg < C.RingSegments; seg++)
                {
                    float a0 = seg * Mathf.Tau / C.RingSegments;
                    float a1 = (seg + 1) * Mathf.Tau / C.RingSegments;
                    Vector3 p0 = center + (b.Right * Mathf.Cos(a0) + b.Up * Mathf.Sin(a0)) * radius;
                    Vector3 p1 = center + (b.Right * Mathf.Cos(a1) + b.Up * Mathf.Sin(a1)) * radius;
                    DrawLine(camPos, p0, p1, C.RingWidth * (b.Final ? 1.4f : 1.0f) * rFade, ringCol);
                }
            }

            foreach (var vel in b.SparkVelocities)
            {
                Vector3 pos = tip + vel * age;
                DrawLine(camPos, pos, pos - vel.Normalized() * (C.SparkLength * fade), C.SparkWidth * fade, new Color(C.IceWhite, fade));
            }
        }
        if (_surfaceOpen)
        {
            _mesh.SurfaceEnd();
            _surfaceOpen = false;
        }
        if (_flash != null) _flash.LightEnergy = maxLight;
    }

    // 围绕水平圆周绘制一条水平闭合发光气环（复用上一点方向减少一半三角函数计算）。
    private void DrawRingHorizontal(Vector3 camPos, Vector3 center, float radius, float width, Color color, int segments = C.RingSegments)
    {
        Vector3 prev = center + new Vector3(radius, 0f, 0f);
        for (int seg = 1; seg <= segments; seg++)
        {
            float a1 = seg * Mathf.Tau / segments;
            Vector3 next = center + new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
            DrawLine(camPos, prev, next, width, color);
            prev = next;
        }
    }

    // 面向镜头展开一条带颜色的广告牌线段四边形（每片只需一次 SurfaceSetColor）。
    private void DrawLine(Vector3 camPos, Vector3 start, Vector3 end, float width, Color color)
    {
        Vector3 dir = end - start;
        if (dir.LengthSquared() <= 1e-6f || width <= 1e-5f) return;
        Vector3 view = camPos - (start + end) * D.Half;
        Vector3 side = dir.Cross(view);
        if (side.LengthSquared() <= 1e-6f) return;
        if (!_surfaceOpen)
        {
            _mesh.SurfaceBegin(Mesh.PrimitiveType.Triangles);
            _surfaceOpen = true;
        }
        side = side.Normalized() * width;
        Vector3 a = start - side, b = start + side, c = end + side, d = end - side;
        _mesh.SurfaceSetColor(color);
        _mesh.SurfaceAddVertex(a);
        _mesh.SurfaceAddVertex(b);
        _mesh.SurfaceAddVertex(c);
        _mesh.SurfaceAddVertex(a);
        _mesh.SurfaceAddVertex(c);
        _mesh.SurfaceAddVertex(d);
    }
}
