
using UnityEngine;
using Mirror;
using UMA;

public class UMANetworkFaceSync : NetworkBehaviour
{
    [Header("Face Tracking Components")]
    [SerializeField] private UMAFaceTrackingDriver faceTrackingDriver;
    [SerializeField] private DynamicExpressionPlayer expressionPlayer;

    [Header("Network Settings")]
    [SerializeField, Range(1f, 60f)]
    private float sendRate = 30f;

    private float nextSendTime;

    private bool sentFirstFrame;
    private bool receivedFirstFrame;

    private static readonly string[] channels =
    {
        "jawOpen_Close",
        "jawForward_Back",
        "jawLeft_Right",

        "leftMouthSmile_Frown",
        "rightMouthSmile_Frown",

        "leftBrowUp_Down",
        "rightBrowUp_Down",
        "midBrowUp_Down",

        "leftEyeOpen_Close",
        "rightEyeOpen_Close",

        "mouthNarrow_Pucker",
        "mouthLeft_Right",
        "leftUpperLipUp_Down",
        "rightUpperLipUp_Down",
        "leftLowerLipUp_Down",
        "rightLowerLipUp_Down",

        "leftCheekPuff_Squint",
        "rightCheekPuff_Squint",
        "noseSneer",

        "tongueOut"
    };

    private void LateUpdate()
    {
        if (!isLocalPlayer)
            return;

        if (faceTrackingDriver == null ||
            !faceTrackingDriver.isActiveAndEnabled)
            return;

        if (Time.unscaledTime < nextSendTime)
            return;

        var expressions = faceTrackingDriver.LatestExpressions;

        if (expressions.Count == 0)
            return;

        nextSendTime = Time.unscaledTime + 1f / sendRate;

        float[] values = new float[channels.Length];

        for (int i = 0; i < channels.Length; i++)
        {
            values[i] = expressions.TryGetValue(
                channels[i], out float value)
                ? value : -1f;
        }

        CmdSendExpressions(values);

        if (!sentFirstFrame)
        {
            sentFirstFrame = true;

            Debug.Log(
                $"[UMA Face Sync] Primo frame inviato. " +
                $"NetID: {netId}, Canali: {values.Length}");
        }
    }

    [Command]
    private void CmdSendExpressions(float[] values)
    {
        if (values == null ||
            values.Length != channels.Length)
            return;

        RpcReceiveExpressions(values);
    }

    [ClientRpc(includeOwner = false)]
    private void RpcReceiveExpressions(float[] values)
    {
        if (isLocalPlayer || expressionPlayer == null)
            return;

        if (values == null ||
            values.Length != channels.Length)
            return;

        for (int i = 0; i < channels.Length; i++)
        {
            if (values[i] < 0f)
            {
                expressionPlayer.ResetExpression(
                    channels[i],
                    ExpressionSource.Manual);
            }
            else
            {
                expressionPlayer.SetExpression(
                    channels[i],
                    Mathf.Clamp01(values[i]),
                    ExpressionSource.Manual);
            }
        }

        if (!receivedFirstFrame)
        {
            receivedFirstFrame = true;

            Debug.Log(
                $"[UMA Face Sync] Primo frame ricevuto. " +
                $"NetID: {netId}, Canali: {values.Length}");
        }
    }
}
