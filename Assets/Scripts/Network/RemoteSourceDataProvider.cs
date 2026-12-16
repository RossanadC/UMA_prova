
using UnityEngine;
using Unity.Collections;
using Meta.XR.Movement.Retargeting;
using static Meta.XR.Movement.MSDKUtility;

public class RemoteSourceDataProvider : MonoBehaviour, ISourceDataProvider
{
    private NativeTransform[] currentPose;
    private NativeTransform[] referencePose;

    private string manifestation;
    private bool poseValid;
    private bool newTPoseAvailable;

    public void SetPose(NativeTransform[] pose,string sourceManifestation,bool isValid)
    {
        currentPose = pose != null
            ? (NativeTransform[])pose.Clone()
            : null;

        manifestation = sourceManifestation;
        poseValid = isValid && pose != null && pose.Length > 0;
    }

    public void SetTPose(NativeTransform[] tPose)
    {
        if (tPose == null || tPose.Length == 0)
            return;

        referencePose = (NativeTransform[])tPose.Clone();
        newTPoseAvailable = true;
    }

    public NativeArray<NativeTransform> GetSkeletonPose()
    {
        return CreateNativeArray(currentPose);
    }

    public NativeArray<NativeTransform> GetSkeletonTPose()
    {
        var result = CreateNativeArray(referencePose);

        if (result.Length > 0)
            newTPoseAvailable = false;

        return result;
    }

    public string GetManifestation()
    {
        return manifestation;
    }

    public bool IsPoseValid()
    {
        return poseValid
            && currentPose != null
            && referencePose != null
            && currentPose.Length == referencePose.Length;
    }

    public bool IsNewTPoseAvailable()
    {
        return newTPoseAvailable;
    }

    private NativeArray<NativeTransform> CreateNativeArray(
        NativeTransform[] source)
    {
        if (source == null)
        {
            return new NativeArray<NativeTransform>(
                0, Allocator.Temp);
        }

        return new NativeArray<NativeTransform>(
            source, Allocator.Temp);
    }
}
