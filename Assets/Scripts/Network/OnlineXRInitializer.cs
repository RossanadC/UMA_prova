
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Management;

public class OnlineXRInitializer : MonoBehaviour
{
    [SerializeField] private GameObject desktopCamera;

    private IEnumerator Start()
    {
#if UNITY_EDITOR
        if (ParrelSync.ClonesManager.IsClone())
        {
            if (desktopCamera != null)
                desktopCamera.SetActive(true);

            Debug.Log("[Online XR] Clone rilevato: XR disabilitato.");
            yield break;
        }
#endif

        if (desktopCamera != null)
            desktopCamera.SetActive(false);

        var manager = XRGeneralSettings.Instance.Manager;

        if (manager.activeLoader == null)
        {
            Debug.Log("[Online XR] Inizializzazione XR...");

            yield return manager.InitializeLoader();
        }

        if (manager.activeLoader == null)
        {
            Debug.LogError("[Online XR] Inizializzazione fallita.");
            yield break;
        }

        manager.StartSubsystems();

        Debug.Log("[Online XR] XR inizializzato correttamente.");
    }
}
