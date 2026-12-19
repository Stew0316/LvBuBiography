using Godot;
using System;

namespace LvBuBiography;

// Mounted casts keep the shared skill's damage, cooldown and impact phases.
// Only the seated upper-body motion and mounted charge distance differ.
public static class MountedSkillSettings
{
    public const string DashLabel="马上破阵  E", ThunderLabel="马上雷击  Q", EarthshakerLabel="马上震天戟  Q";
    public const string BusyHint="正在马上释放技能，收招后可下马";
    public const string ReadyHint="J 就近选侧三连斩 · C 双扫 · E 破阵 · Q 震天戟 · F 武神 / 终结 · G 下马";
    public const float ChargeDistance=5.2f;
    private static readonly MountedHitWindow[] NoBladeHits=Array.Empty<MountedHitWindow>();
    private static readonly MountedStrikePose Raised=new(new(0.42f,1.04f,0.02f),new(0.20f,0.97f,0.12f),-18,-5,2,0.10f);
    private static readonly MountedStrikePose Thrust=new(new(0.48f,0.65f,0.58f),new(0.17f,-0.12f,0.98f),-12,17,3,0.08f);
    private static readonly MountedStrikePose Down=new(new(0.62f,0.39f,0.39f),new(0.63f,-0.49f,0.60f),18,14,8,0.25f);
    public static readonly MountedStrikeMotion Dash=new(LvBuSkillSettings.DashId,"马上破阵突刺",1.10f,0,ImpactWeight.Light,
        new[]{0f,0.22f,0.32f,0.53f,0.64f,1},new[]{default(MountedStrikePose),
            new(new(0.48f,0.65f,-0.06f),new(0.30f,-0.05f,0.95f),28,7,3,0),Thrust,Thrust,
            new(new(0.51f,0.62f,0.43f),new(0.25f,0.08f,0.97f),-6,10,2,0),Raised},NoBladeHits);
    public static readonly MountedStrikeMotion Thunder=new(CharacterCombat.DefaultSpecialSkill,"马上雷击",1.05f,0,ImpactWeight.Heavy,
        new[]{0f,0.24f,0.34f,0.49f,0.64f,1},new[]{default(MountedStrikePose),Raised,
            new(new(0.44f,1.09f,0.14f),new(0.23f,0.88f,0.42f),-25,-7,2,0.15f),Down,Down,Raised},NoBladeHits);
    public static readonly MountedStrikeMotion Earthshaker=new(LvBuSkillSettings.EarthshakerId,"马上震天戟",1.05f,0,ImpactWeight.Heavy,
        new[]{0f,0.24f,0.36f,0.56f,0.70f,1},new[]{default(MountedStrikePose),Raised,
            new(new(0.44f,1.09f,0.14f),new(0.23f,0.88f,0.42f),-25,-7,2,0.15f),Down,Down,Raised},NoBladeHits);
    public static readonly MountedStrikeMotion Awaken=new(WarGodSettings.AwakenId,"马上武神降临",0.95f,0,ImpactWeight.Light,
        new[]{0f,0.24f,0.40f,0.72f,1},new[]{default(MountedStrikePose),Raised,
            new(new(0.35f,1.21f,0.08f),new(0.10f,0.99f,0.02f),0,-9,0,0.65f),
            new(new(0.38f,1.12f,0.10f),new(0.15f,0.98f,0.03f),0,-4,0,0.35f),Raised},NoBladeHits);
    public static readonly MountedStrikeMotion Finish=new(WarGodSettings.FinishId,"马上焚天重劈",1.35f,0,ImpactWeight.Heavy,
        new[]{0f,0.25f,0.43f,0.64f,0.76f,1},new[]{default(MountedStrikePose),Raised,
            new(new(0.39f,1.20f,-0.06f),new(0.15f,0.97f,-0.17f),-32,-11,3,0.40f),Down,Down,Raised},NoBladeHits);

    // 按技能标识返回对应的骑乘挥招动作模板，同时兼容震天戟与技能池中的雷击。
    public static MountedStrikeMotion ForSkill(CharacterSkillDefinition skill)=>skill==null?null:
        skill.Id==LvBuSkillSettings.DashId?Dash:skill.Id==LvBuSkillSettings.EarthshakerId?Earthshaker:
        skill.Id==WarGodSettings.AwakenId?Awaken:skill.Id==WarGodSettings.FinishId?Finish:skill.Lightning?Thunder:null;
}
