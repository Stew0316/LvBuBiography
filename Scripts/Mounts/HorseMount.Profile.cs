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

    public bool EquipProfile(HorseProfile profile)
    {
        if(Rider!=null || IsCalling || IsTransitioning || profile==null || !profile.IsValidProfile())return false;
        Profile=profile;
        if(_model!=null)BindModel();
        RestoreStamina();
        return true;
    }

    private void RestoreStamina()
    {
        if(Profile==null || !Profile.IsValidProfile())throw new InvalidOperationException(P.Invalid);
        Stamina=Profile.MaxStamina;Exhausted=false;_restDelay=0;
    }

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
