
using UnityEngine;

public class BodyTrackingDiagnostic : MonoBehaviour
{
    private OVRSkeleton skeleton;

    private void Start()
    {
        skeleton = GetComponent<OVRSkeleton>();
    }

    private void Update()
    {
        if (skeleton == null) return;

        if (Time.frameCount % 60 != 0) return;

        int boneCount = skeleton.Bones != null
            ? skeleton.Bones.Count
            : 0;

        Debug.Log(
            $"[Body Tracking] " +
            $"Initialized: {skeleton.IsInitialized} | " +
            $"Valid: {skeleton.IsDataValid} | " +
            $"Confidence: {skeleton.IsDataHighConfidence} | " +
            $"Bones: {boneCount}"
        );

        LogBodyJoints();
    }


    private void LogBodyJoints()
    {
        if (!skeleton.IsInitialized || !skeleton.IsDataValid)
            return;

        foreach (var bone in skeleton.Bones)
        {
            if (bone.Id == OVRSkeleton.BoneId.Body_Hips ||
                bone.Id == OVRSkeleton.BoneId.FullBody_LeftUpperLeg ||
                bone.Id == OVRSkeleton.BoneId.FullBody_LeftFootAnkle)
            {
                Debug.Log(
                    $"[Body Joint] {bone.Id}: " +
                    $"Position = {bone.Transform.position}"
                );
            }

            if (bone.Id == OVRSkeleton.BoneId.Body_Hips)
            {
                Debug.Log(
                    $"[Hips] Position: {bone.Transform.position} | " +
                    $"Rotation: {bone.Transform.eulerAngles}"
                );
            }
        }
    }
}
