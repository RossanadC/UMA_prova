using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.XR;

// Temporary, read-only diagnostic. Attach to the scene Camera Rig.
public sealed class XRHeightDiagnostic : MonoBehaviour
{
    [Tooltip("Drag TrackingSpace/CenterEyeAnchor from the scene here.")]
    public Transform centerEyeAnchor;

    [Header("Read only while playing")]
    [SerializeField, TextArea(5, 12)] private string latestSample;
    private readonly List<XRInputSubsystem> inputs = new List<XRInputSubsystem>();
    private float nextLog;
    private string renderSample = "not sampled yet";

    private void OnEnable()
    {
        nextLog = 0f;
        Application.onBeforeRender += SampleBeforeRender;
    }

    private void OnDisable()
    {
        Application.onBeforeRender -= SampleBeforeRender;
        if (!string.IsNullOrEmpty(latestSample))
            Debug.Log("[XRHeight] Last sample before disabling:\n" + latestSample, this);
    }

    private void SampleBeforeRender()
    {
        if (centerEyeAnchor != null)
            renderSample = "eyeLocal=" + V(centerEyeAnchor.localPosition)
                + " eyeWorld=" + V(centerEyeAnchor.position);
    }

    private void LateUpdate()
    {
        if (Time.unscaledTime < nextLog) return;
        nextLog = Time.unscaledTime + 2f;

        InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        Vector3 raw;
        bool tracked, present;
        bool hasPosition = head.TryGetFeatureValue(CommonUsages.devicePosition, out raw);
        bool hasTracked = head.TryGetFeatureValue(CommonUsages.isTracked, out tracked);
        bool hasPresence = head.TryGetFeatureValue(CommonUsages.userPresence, out present);

        inputs.Clear();
        SubsystemManager.GetSubsystems(inputs);
        string origins = "";
        foreach (XRInputSubsystem input in inputs)
            origins += "\nInput running=" + input.running
                + " origin=" + input.GetTrackingOriginMode()
                + " supported=" + input.GetSupportedTrackingOriginModes();

        latestSample = "time=" + Time.unscaledTime.ToString("F1", CultureInfo.InvariantCulture)
            + " head=" + head.name + " valid=" + head.isValid
            + " tracked=" + (hasTracked ? tracked.ToString() : "unavailable")
            + " present=" + (hasPresence ? present.ToString() : "unavailable")
            + "\nrawHead=" + (hasPosition ? V(raw) : "unavailable")
            + "\nrigWorld=" + V(transform.position) + " rigScale=" + V(transform.lossyScale)
            + origins;

        if (centerEyeAnchor != null)
        {
            latestSample += "\nLateUpdate: eyeLocal=" + V(centerEyeAnchor.localPosition)
                + " eyeWorld=" + V(centerEyeAnchor.position);
            if (centerEyeAnchor.parent != null)
                latestSample += "\nEyeParent world=" + V(centerEyeAnchor.parent.position)
                    + " scale=" + V(centerEyeAnchor.parent.lossyScale);
        }
        else latestSample += "\nERROR: Center Eye Anchor is not assigned.";

        latestSample += "\nPrevious before-render: " + renderSample;
        Debug.Log("[XRHeight]\n" + latestSample, this);
    }

    private static string V(Vector3 value)
    {
        return string.Format(CultureInfo.InvariantCulture, "({0:F3}, {1:F3}, {2:F3})",
            value.x, value.y, value.z);
    }
}
