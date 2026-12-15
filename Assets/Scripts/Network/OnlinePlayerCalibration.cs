using UnityEngine;

public class OnlinePlayerCalibration : MonoBehaviour
{
    [Header("Calibration References")]
    [SerializeField] private Transform playerRoot;
    [SerializeField] private Transform cameraRig;
    [SerializeField] private Transform centerEyeAnchor;

    [Header("Calibration Settings")]
    [SerializeField] private bool allowRecalibration = false;

    private bool calibrated = false;

    private void Update()
    {
        if (calibrated && !allowRecalibration)
            return;

        if (OVRInput.GetDown(
            OVRInput.Button.One,
            OVRInput.Controller.RTouch))
        {
            Calibrate();
        }
    }

    public void Calibrate()
    {
        if (playerRoot == null ||
            cameraRig == null ||
            centerEyeAnchor == null)
        {
            Debug.LogError("[Online Calibration] Riferimenti mancanti.");
            return;
        }

        // Direzione orizzontale attuale del visore.
        Vector3 currentForward = Vector3.ProjectOnPlane(
            centerEyeAnchor.forward, Vector3.up);

        // Direzione desiderata dello spawn.
        Vector3 targetForward = Vector3.ProjectOnPlane(
            playerRoot.forward, Vector3.up);

        if (currentForward.sqrMagnitude < 0.001f ||
            targetForward.sqrMagnitude < 0.001f)
            return;

        // Calcolo della correzione angolare.
        float yawCorrection = Vector3.SignedAngle(
            currentForward,
            targetForward,
            Vector3.up);

        // Rotazione attorno alla posizione del visore.
        cameraRig.RotateAround(
            centerEyeAnchor.position,
            Vector3.up,
            yawCorrection);

        // Correzione della posizione orizzontale.
        Vector3 positionCorrection =
            playerRoot.position - centerEyeAnchor.position;

        // Preserviamo l'altezza fisica.
        positionCorrection.y = 0f;

        cameraRig.position += positionCorrection;

        calibrated = true;

        Debug.Log(
            $"[Online Calibration] Completata. " +
            $"Yaw: {yawCorrection:F2}, " +
            $"Offset: {positionCorrection:F3}");
    }
}