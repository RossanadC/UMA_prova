
using UnityEngine;
using Unity.Collections;
using Meta.XR.Movement.Retargeting;
using static Meta.XR.Movement.MSDKUtility;

public class UMASourceDataSelector : MonoBehaviour, ISourceDataProvider
{
    [Header("Data Providers")]
    [SerializeField]
    private MetaSourceDataProvider localProvider;

    [SerializeField]
    private RemoteSourceDataProvider remoteProvider;

    private bool useRemote;

    public NativeTransform[] LatestLocalPose { get; private set; }
    public NativeTransform[] LatestLocalTPose { get; private set; }

    public bool LatestLocalPoseValid { get; private set; }
    public string LatestLocalManifestation { get; private set; }

    private ISourceDataProvider ActiveProvider =>
        useRemote
            ? (ISourceDataProvider)remoteProvider
            : localProvider;

    public void SetRemoteMode(bool value)
    {
        useRemote = value;

        LatestLocalPose = null;
        LatestLocalTPose = null;
        LatestLocalPoseValid = false;
        LatestLocalManifestation = null;

        Debug.Log("[UMA Source] Provider: " +
            (useRemote ? "Remote" : "Local"));
    }

    public NativeArray<NativeTransform> GetSkeletonPose()
    {
        var pose = ActiveProvider.GetSkeletonPose();

        if (!useRemote)
        {
            LatestLocalPoseValid =
                localProvider.IsPoseValid();

            LatestLocalManifestation =
                localProvider.GetManifestation();

            if (LatestLocalPoseValid &&
                pose.IsCreated &&
                pose.Length > 0)
            {
                LatestLocalPose = pose.ToArray();
            }
            else
            {
                LatestLocalPose = null;
            }
        }

        return pose;
    }

    public NativeArray<NativeTransform> GetSkeletonTPose()
    {
        var tPose = ActiveProvider.GetSkeletonTPose();

        if (!useRemote &&
            tPose.IsCreated &&
            tPose.Length > 0)
        {
            LatestLocalTPose = tPose.ToArray();
        }

        return tPose;
    }

    public string GetManifestation()
    {
        return ActiveProvider.GetManifestation();
    }

    public bool IsPoseValid()
    {
        return ActiveProvider.IsPoseValid();
    }

    public bool IsNewTPoseAvailable()
    {
        return ActiveProvider.IsNewTPoseAvailable();
    }
}
