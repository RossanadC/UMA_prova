using System.Collections;
using UnityEngine;
using UnityEngine.XR.Management;

// Temporary bootstrap for TestAltezzaVR only.
// Put this on a separate active object and assign an INACTIVE scene rig.
public sealed class XRManualStart : MonoBehaviour
{
    public GameObject cameraRig;
    [SerializeField, TextArea] private string status = "Avvia Link, indossa il visore e premi Avvia test VR sul PC.";
    private XRManagerSettings manager;
    private bool initializing;
    private bool startedHere;
    private bool testStarted;

    private void Start()
    {
        Application.runInBackground = true;
    }

    public void StartTest()
    {
        if (!Application.isPlaying || initializing || testStarted) return;
        if (cameraRig == null || cameraRig == gameObject || transform.IsChildOf(cameraRig.transform))
        {
            Fail("Assegna il Camera Rig della scena. Metti questo componente su un oggetto separato dal rig.");
            return;
        }
        if (cameraRig.activeInHierarchy)
        {
            Fail("Prima di Play, disattiva il Camera Rig nella Hierarchy. Lo attiva questo componente dopo l'avvio XR.");
            return;
        }
        manager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
        if (manager == null)
        {
            Fail("XR Manager non disponibile: controlla XR Plug-in Management per PC.");
            return;
        }
        initializing = true;
        StartCoroutine(Initialize());
    }

    private IEnumerator Initialize()
    {
        status = "Inizializzazione XR...";
        Debug.Log("[XRManualStart] Avvio diretto, senza cambio scena e senza rig di attesa.", this);
        if (manager.activeLoader == null)
            yield return manager.InitializeLoader();

        if (!manager.isInitializationComplete || manager.activeLoader == null)
        {
            initializing = false;
            Fail("Inizializzazione XR non riuscita. Controlla che Quest Link sia avviato.");
            yield break;
        }

        manager.StartSubsystems();
        startedHere = true;
        cameraRig.SetActive(true);
        testStarted = true;
        initializing = false;
        status = "Test VR avviato. Rimani in piedi per 10 secondi. Poi premi Ferma test sul PC.";
        Debug.Log("[XRManualStart] Loader=" + manager.activeLoader.name + "; rig attivato.", this);
    }

    public void StopTest()
    {
        if (initializing) return;
        if (testStarted && cameraRig != null) cameraRig.SetActive(false);
        StopOwnedSubsystems();
        // Keep the loader allocated. Unity handles Editor shutdown; this
        // diagnostic deliberately avoids an additional DeinitializeLoader call.
        if (testStarted) status = "Test terminato. Ferma Play e recupera Editor.log.";
    }

    private void StopOwnedSubsystems()
    {
        if (!startedHere) return;
        startedHere = false;
        if (manager != null && manager.isInitializationComplete && manager.activeLoader != null)
            manager.StopSubsystems();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        StopOwnedSubsystems();
        initializing = false;
    }

    private void Fail(string message)
    {
        status = message;
        Debug.LogError("[XRManualStart] " + message, this);
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(new Rect(15, 15, Mathf.Max(200, Mathf.Min(650, Screen.width - 30)), 220), GUI.skin.box);
        GUILayout.Label(status);
        GUI.enabled = !initializing && !testStarted;
        if (GUILayout.Button("Avvia test VR", GUILayout.Height(45))) StartTest();
        GUI.enabled = testStarted && startedHere;
        if (GUILayout.Button("Ferma test", GUILayout.Height(40))) StopTest();
        GUI.enabled = true;
        GUILayout.EndArea();
    }
}
