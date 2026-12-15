
using UnityEngine;
using Mirror;

public class UMAOnlinePlayerController : NetworkBehaviour
{
    [Header("Avatar")]
    [SerializeField] private GameObject avatarVisual;

    [Header("Local XR Rig")]
    [SerializeField] private GameObject cameraRig;

    [Header("Local Tracking Components")]
    [SerializeField] private MonoBehaviour metaSourceDataProvider;
    [SerializeField] private MonoBehaviour movementRetargeter;
    [SerializeField] private MonoBehaviour faceTrackingDriver;

    public override void OnStartClient()
    {
        base.OnStartClient();

        Debug.Log($"[UMA Online] Avatar generato - NetID: {netId}");
    }

    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();

        Debug.Log($"[UMA Online] Questo è il mio avatar - NetID: {netId}");

        EnableLocalTracking();
    }

    private void EnableLocalTracking()
    {
        if (cameraRig != null)
            cameraRig.SetActive(true);

        if (metaSourceDataProvider != null)
            metaSourceDataProvider.enabled = true;

        if (movementRetargeter != null)
            movementRetargeter.enabled = true;

        if (faceTrackingDriver != null)
            faceTrackingDriver.enabled = true;

        Debug.Log($"[UMA Online] Tracking locale attivato - NetID: {netId}");
    }
}
