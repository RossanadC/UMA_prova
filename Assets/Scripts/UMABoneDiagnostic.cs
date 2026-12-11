using UnityEngine;

public class UMABoneDiagnostic : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private readonly HumanBodyBones[] bones =
    {
        HumanBodyBones.Hips,
        HumanBodyBones.Spine,
        HumanBodyBones.Head,
        HumanBodyBones.LeftUpperArm,
        HumanBodyBones.LeftLowerArm,
        HumanBodyBones.LeftHand,
        HumanBodyBones.LeftUpperLeg,
        HumanBodyBones.LeftLowerLeg,
        HumanBodyBones.LeftFoot
    };

    [ContextMenu("Log Bone Transforms")]
    public void LogBones()
    {
        if (animator == null)
            animator = GetComponent<Animator>();

        if (animator == null ||
            animator.avatar == null ||
            !animator.avatar.isValid ||
            !animator.isHuman)
        {
            Debug.LogWarning("Animator non pronto.");
            return;
        }

        string log = "[UMA Bone Diagnostic]\n";

        log += $"Avatar Scale: {transform.lossyScale}\n";

        foreach (var bone in bones)
        {
            Transform t = animator.GetBoneTransform(bone);

            if (t == null)
                continue;

            log += $"{bone}:\n";
            log += $"  Local Position: {t.localPosition:F4}\n";
            log += $"  Local Scale: {t.localScale:F4}\n";
            log += $"  World Position: {t.position:F4}\n";
        }

        Debug.Log(log);
    }
}