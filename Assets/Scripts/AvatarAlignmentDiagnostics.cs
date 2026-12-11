using UnityEngine;

public class AvatarAlignmentDiagnostic : MonoBehaviour
{
    [SerializeField] private Transform centerEyeAnchor;
    [SerializeField] private Animator avatarAnimator;

    private float nextLogTime;

    private void LateUpdate()
    {
        if (Time.unscaledTime < nextLogTime)
            return;

        if (centerEyeAnchor == null ||
            avatarAnimator == null ||
            avatarAnimator.avatar == null ||
            !avatarAnimator.avatar.isValid ||
            !avatarAnimator.isHuman)
            return;

        Transform head = avatarAnimator.GetBoneTransform(
            HumanBodyBones.Head);

        Transform leftEye = avatarAnimator.GetBoneTransform(
            HumanBodyBones.LeftEye);

        Transform rightEye = avatarAnimator.GetBoneTransform(
            HumanBodyBones.RightEye);

        if (head == null)
            return;

        nextLogTime = Time.unscaledTime + 3f;

        Vector3 avatarEyes = head.position;

        if (leftEye != null && rightEye != null)
        {
            avatarEyes =
                (leftEye.position + rightEye.position) / 2f;
        }

        Vector3 headsetPosition = centerEyeAnchor.position;

        Vector3 offset = avatarEyes - headsetPosition;

        Vector3 localOffset =
            centerEyeAnchor.InverseTransformDirection(offset);

        Debug.Log(
            "[Avatar Alignment]\n" +
            $"Headset: {headsetPosition.ToString("F3")}\n" +
            $"Avatar Head: {head.position.ToString("F3")}\n" +
            $"Avatar Eyes: {avatarEyes.ToString("F3")}\n" +
            $"World Offset: {offset.ToString("F3")}\n" +
            $"Headset-relative Offset: {localOffset.ToString("F3")}\n" +
            $"Avatar Scale: {avatarAnimator.transform.lossyScale}"
        );
    }
}