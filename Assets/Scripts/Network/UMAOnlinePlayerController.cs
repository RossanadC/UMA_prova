
using UnityEngine;
using Mirror;
using Meta.XR.Movement.Retargeting;

public class UMAOnlinePlayerController : NetworkBehaviour
{
    [Header("Avatar")]
    [SerializeField] private GameObject avatarVisual;

    [Header("Local XR Rig")]
    [SerializeField] private GameObject cameraRig;

    [Header("Local Tracking Components")]
    [SerializeField] private MetaSourceDataProvider metaSourceDataProvider;
    [SerializeField] private MonoBehaviour movementRetargeter;
    [SerializeField] private MonoBehaviour faceTrackingDriver;

    [Header("Source Selector")]
    [SerializeField] private UMASourceDataSelector sourceSelector;

    public override void OnStartClient()
    {
        base.OnStartClient();

        Debug.Log($"[UMA Online] Avatar generato - NetID: {netId}");

        if (!isLocalPlayer)
        {
            ConfigureRemoteAvatar();
        }
    }

    public override void OnStartLocalPlayer()
    {
        base.OnStartLocalPlayer();

        ConfigureLocalAvatar();
    }

    private void ConfigureLocalAvatar()
    {
        sourceSelector.SetRemoteMode(false);

#if UNITY_EDITOR
        if (ParrelSync.ClonesManager.IsClone())
        {
            cameraRig.SetActive(false);
            metaSourceDataProvider.enabled = false;
            movementRetargeter.enabled = false;
            faceTrackingDriver.enabled = false;

            Debug.Log("[UMA Online] Avatar locale desktop - XR disabilitato.");
            return;
        }
#endif

        cameraRig.SetActive(true);
        metaSourceDataProvider.enabled = true;
        movementRetargeter.enabled = true;
        faceTrackingDriver.enabled = true;

        Debug.Log($"[UMA Online] Avatar locale - NetID: {netId}");
    }

    private void ConfigureRemoteAvatar()
    {
        sourceSelector.SetRemoteMode(true);

        cameraRig.SetActive(false);
        metaSourceDataProvider.enabled = false;
        faceTrackingDriver.enabled = false;

        // Lo attiveremo quando arriveranno i dati dalla rete.
        movementRetargeter.enabled = false;

        Debug.Log($"[UMA Online] Avatar remoto - NetID: {netId}");
    }
}
