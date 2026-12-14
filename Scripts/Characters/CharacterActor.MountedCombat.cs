using Godot;

namespace LvBuBiography;

public partial class CharacterActor
{
    public bool MountedMovementLocked=>IsMounted && (IsDefeated || IsPostureBroken || IsCapturedByCombo || _hitStunRemaining>0);
    public bool CanDismount=>MountedInputReady && !IsActing && HitStopRemaining<=0;
    internal float MountedRecoil=>_hitFeedback?.RecoilPulse??0;

    // The rider never moves its disabled physics body. All displacement goes
    // through the horse's existing collider and MoveAndSlide.
    internal Vector3 MountedKnockback(float elapsed)
    {
        if(IsDefeated || IsCapturedByCombo || _knockRemaining<=0)return Vector3.Zero;
        return KnockbackTravel(Mathf.Max(0,elapsed-HitStopRemaining));
    }
    private void AdvanceMountedStagger(float elapsed)
    {
        if(!IsCapturedByCombo)_comboCaptor=null;
        AdvanceStagger(elapsed);
    }
    internal void RefreshMountedCombatPose()
    {
        if(IsMounted && (Mount.State==MountState.Seated || Mount.State==MountState.Stopping))PoseRider();
    }
}
