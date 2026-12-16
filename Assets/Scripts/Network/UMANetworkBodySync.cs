
using UnityEngine;
using Mirror;
using static Meta.XR.Movement.MSDKUtility;

public class UMANetworkBodySync : NetworkBehaviour
{
    [Header("Data Providers")]
    [SerializeField]
    private UMASourceDataSelector sourceSelector;

    [SerializeField]
    private RemoteSourceDataProvider remoteProvider;

    [SerializeField]
    private UMAMovementRetargeter movementRetargeter;

    [Header("Network Settings")]
    [SerializeField, Range(1f, 60f)]
    private float sendRate = 30f;

    private float nextSendTime;
    private float nextTPoseTime;

    private bool sentFirstPose;
    private bool sentFirstTPose;
    private bool receivedFirstPose;
    private bool receivedFirstTPose;

    private void Update()
    {
        if (isLocalPlayer)
            return;

        if (remoteProvider == null || movementRetargeter == null)
            return;

        if (movementRetargeter.enabled)
            return;

        if (!remoteProvider.IsPoseValid())
            return;

        movementRetargeter.enabled = true;

        Debug.Log(
            $"[UMA Body Sync] Retargeter remoto attivato. NetID: {netId}");
    }

    private void LateUpdate()
    {
        if (!isLocalPlayer || sourceSelector == null)
            return;

        if (Time.unscaledTime < nextSendTime)
            return;

        nextSendTime = Time.unscaledTime + 1f / sendRate;

        var pose = sourceSelector.LatestLocalPose;

        if (!sourceSelector.LatestLocalPoseValid ||
            pose == null || pose.Length == 0)
            return;

        ExtractPose(pose, out var positions, out var rotations);

        if (Time.unscaledTime >= nextTPoseTime)
        {
            var tPose = sourceSelector.LatestLocalTPose;

            if (tPose != null && tPose.Length > 0)
            {
                ExtractPose(
                    tPose,
                    out var tPositions,
                    out var tRotations);

                CmdSendTPose(tPositions, tRotations);

                nextTPoseTime = Time.unscaledTime + 1f;

                if (!sentFirstTPose)
                {
                    sentFirstTPose = true;

                    Debug.Log(
                        $"[UMA Body Sync] Prima T-Pose inviata. " +
                        $"NetID: {netId}, Joints: {tPose.Length}");
                }
            }
        }

        CmdSendPose(
            positions,
            rotations,
            sourceSelector.LatestLocalManifestation ?? "");

        if (!sentFirstPose)
        {
            sentFirstPose = true;

            Debug.Log(
                $"[UMA Body Sync] Prima posa inviata. " +
                $"NetID: {netId}, Joints: {pose.Length}");
        }
    }

    private static void ExtractPose(
        NativeTransform[] pose,
        out Vector3[] positions,
        out Quaternion[] rotations)
    {
        positions = new Vector3[pose.Length];
        rotations = new Quaternion[pose.Length];

        for (int i = 0; i < pose.Length; i++)
        {
            positions[i] = pose[i].Position;
            rotations[i] = pose[i].Orientation;
        }
    }

    private static NativeTransform[] RebuildPose(
        Vector3[] positions,
        Quaternion[] rotations)
    {
        var result = new NativeTransform[positions.Length];

        for (int i = 0; i < positions.Length; i++)
        {
            result[i] = new NativeTransform(
                rotations[i],
                positions[i],
                Vector3.one);
        }

        return result;
    }

    [Command]
    private void CmdSendPose(
        Vector3[] positions,
        Quaternion[] rotations,
        string manifestation)
    {
        RpcReceivePose(positions, rotations, manifestation);
    }

    [ClientRpc(includeOwner = false)]
    private void RpcReceivePose(
        Vector3[] positions,
        Quaternion[] rotations,
        string manifestation)
    {
        if (isLocalPlayer || remoteProvider == null)
            return;

        if (positions.Length != rotations.Length)
            return;

        remoteProvider.SetPose(
            RebuildPose(positions, rotations),
            string.IsNullOrEmpty(manifestation)
                ? null
                : manifestation,
            true);

        if (!receivedFirstPose)
        {
            receivedFirstPose = true;

            Debug.Log(
                $"[UMA Body Sync] Prima posa ricevuta. " +
                $"NetID: {netId}, Joints: {positions.Length}");
        }
    }

    [Command]
    private void CmdSendTPose(
        Vector3[] positions,
        Quaternion[] rotations)
    {
        RpcReceiveTPose(positions, rotations);
    }

    [ClientRpc(includeOwner = false)]
    private void RpcReceiveTPose(
        Vector3[] positions,
        Quaternion[] rotations)
    {
        if (isLocalPlayer || remoteProvider == null)
            return;

        if (positions.Length != rotations.Length)
            return;

        remoteProvider.SetTPose(
            RebuildPose(positions, rotations));

        if (!receivedFirstTPose)
        {
            receivedFirstTPose = true;

            Debug.Log(
                $"[UMA Body Sync] Prima T-Pose ricevuta. " +
                $"NetID: {netId}, Joints: {positions.Length}");
        }
    }
}
