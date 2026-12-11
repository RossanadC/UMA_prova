using UnityEngine;

[DefaultExecutionOrder(10000)]
public class AvatarViewAlignment : MonoBehaviour
{
    [SerializeField]
    private Animator avatarAnimator;

    [SerializeField]
    private Transform centerEyeAnchor;

    [SerializeField]
    private Vector3 viewOffset = Vector3.zero;

    private void LateUpdate()
    {
        if (avatarAnimator == null ||
            avatarAnimator.avatar == null ||
            !avatarAnimator.avatar.isValid ||
            !avatarAnimator.isHuman ||
            centerEyeAnchor == null)
            return;

        Transform leftEye = avatarAnimator.GetBoneTransform(
            HumanBodyBones.LeftEye);

        Transform rightEye = avatarAnimator.GetBoneTransform(
            HumanBodyBones.RightEye);

        if (leftEye == null || rightEye == null)
            return;

        Vector3 avatarEyes =
            (leftEye.position + rightEye.position) * 0.5f;

        transform.position = avatarEyes + viewOffset;
        transform.rotation = centerEyeAnchor.rotation;
    }
}