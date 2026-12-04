
using UnityEngine;

public class UMARetargeterDiagnostic : MonoBehaviour
{
    private OVRUnityHumanoidSkeletonRetargeter retargeter;
    private Animator animator;
    private float nextLogTime;

    private void Update()
    {
        if (Time.time < nextLogTime) return;
        nextLogTime = Time.time + 2f;

        if (retargeter == null)
            retargeter = GetComponent<OVRUnityHumanoidSkeletonRetargeter>();

        if (animator == null)
            animator = GetComponent<Animator>();

        string tracking = retargeter == null
            ? "Retargeter mancante"
            : $"Enabled={retargeter.enabled}, " +
              $"Initialized={retargeter.IsInitialized}, " +
              $"Valid={retargeter.IsDataValid}, " +
              $"Bones={retargeter.Bones?.Count ?? 0}";

        string avatar = animator == null
            ? "Animator mancante"
            : $"AnimatorEnabled={animator.enabled}, " +
              $"AvatarPresente={animator.avatar != null}, " +
              $"Humanoid={animator.avatar != null && animator.avatar.isHuman}";

        Debug.Log($"[UMA RETARGET DIAG] {tracking} | {avatar}");
    }
}
