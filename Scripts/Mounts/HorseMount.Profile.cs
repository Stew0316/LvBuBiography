using Godot;
using System;
using P=LvBuBiography.HorseProfileSettings;

namespace LvBuBiography;

public partial class HorseMount
{
    [Export] public HorseProfile Profile {get; private set;}
    public float Stamina {get;private set;}
    public bool Exhausted {get;private set;}
    private float _restDelay;

    // 在空闲时切换坐骑配置、外观和耐力上限。
    public bool EquipProfile(HorseProfile profile)
    {
        if(Rider!=null || IsCalling || IsTransitioning || profile==null || !profile.IsValidProfile())return false;
        Profile=profile;
        if(_model!=null)BindModel();
        RestoreStamina();
        return true;
    }

    // 校验配置并恢复满耐力，解除疲劳限制。
    private void RestoreStamina()
    {
        if(Profile==null || !Profile.IsValidProfile())throw new InvalidOperationException(P.Invalid);
        Stamina=Profile.MaxStamina;Exhausted=false;_restDelay=0;
    }

    // 按疾驰时间消耗耐力，休息后逐步恢复。
    private void AdvanceStamina(float elapsed,bool galloping)
    {
        if(galloping)
        {
            Stamina=Mathf.Max(0,Stamina-Profile.StaminaCost*elapsed);
            _restDelay=P.RecoveryDelay;
            if(Stamina<=0)Exhausted=true;
            return;
        }
        float rest=Mathf.Max(0,elapsed-_restDelay);
        _restDelay=Mathf.Max(0,_restDelay-elapsed);
        Stamina=Mathf.Min(Profile.MaxStamina,Stamina+rest*Profile.StaminaRecovery);
        if(Stamina>=Profile.MaxStamina*P.ResumeFraction)Exhausted=false;
    }
}
