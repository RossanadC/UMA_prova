using System;
using System.Collections;
using System.IO;
using UMA.CharacterSystem;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Management;

// Local appearance chosen for the other participant. Load this on the remote
// player's visual avatar when OnlineScene is implemented.
public static class PartnerAppearanceStore
{
    public static string CurrentDefinition { get; private set; }

    public static string SavePath =>
        Path.Combine(Application.persistentDataPath, "partner-appearance.json");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        CurrentDefinition = null;
    }

    public static void Save(string definition)
    {
        if (string.IsNullOrWhiteSpace(definition))
        {
            throw new ArgumentException("La configurazione UMA è vuota.");
        }

        Directory.CreateDirectory(Application.persistentDataPath);
        string temporaryPath = SavePath + ".tmp";
        File.WriteAllText(temporaryPath, definition);
        if (File.Exists(SavePath))
        {
            File.Replace(temporaryPath, SavePath, null);
        }
        else
        {
            File.Move(temporaryPath, SavePath);
        }

        CurrentDefinition = definition;
    }

    // Call explicitly when restoring a saved session after restarting the app.
    public static bool TryLoadSaved(out string error)
    {
        error = null;
        try
        {
            if (!File.Exists(SavePath))
            {
                error = "Nessuna configurazione salvata su questo PC.";
                return false;
            }

            string definition = File.ReadAllText(SavePath);
            if (string.IsNullOrWhiteSpace(definition))
            {
                error = "Il file di configurazione è vuoto.";
                return false;
            }

            CurrentDefinition = definition;
            return true;
        }
        catch (Exception exception)
        {
            error = exception.Message;
            return false;
        }
    }
}

public sealed class OfflineSceneFlow : MonoBehaviour
{
    [SerializeField] private DynamicCharacterAvatar previewAvatar;
    [SerializeField] private Camera desktopCamera;
    [SerializeField] private GameObject customizationCanvas;
    [SerializeField] private OVRCameraRig waitingRigPrefab;
    [SerializeField] private string familiarizationScene = "FamiliarizzazioneVR";
    [SerializeField] private GameObject selfAvatarSelectionCanvas;
    [SerializeField] private Button maleButton;
    [SerializeField] private Button femaleButton;
    [SerializeField] private Button confirmButton;

    private OVRCameraRig waitingRig;
    private XRManagerSettings xrManager;
    private bool transitionRunning;
    private bool waitingForConfirmation;
    private bool buttonReleased;
    private bool loadingScene;
    private bool startedXR;
    private bool canvasWasActive;
    private bool desktopCameraWasEnabled;
    private StereoTargetEyeMask desktopStereoTarget;
    private string status;
    private bool partnerSaved;

    private void Start()
    {
        Application.runInBackground = true;

        selfAvatarSelectionCanvas.SetActive(false);
        confirmButton.interactable = false;
    }


    public void SavePartnerAndContinue()
    {
        if (previewAvatar == null ||
            previewAvatar.umaData == null)
        {
            ReportError("Attendi la generazione dell'avatar.");
            return;
        }

        try
        {
            PartnerAppearanceStore.Save(
                previewAvatar.GetAvatarDefinitionString(false));
        }
        catch (Exception exception)
        {
            ReportError("Salvataggio non riuscito: " +
                        exception.Message);
            return;
        }

        partnerSaved = true;
        status = null;

        Debug.Log("[Offline] Avatar del partner salvato.");

        customizationCanvas.SetActive(false);
        selfAvatarSelectionCanvas.SetActive(true);
    }

    public void SelectSelfMale()
    {
        SelectSelfRace("Human Male 3.0");
    }

    public void SelectSelfFemale()
    {
        SelectSelfRace("Human Female 3.0");
    }

    private void SelectSelfRace(string race)
    {
        SelfAvatarSelection.SelectedRace = race;

        Color selectedColor = new Color(0.35f, 0.65f, 0.95f);

        maleButton.image.color =
            race == "Human Male 3.0"
            ? selectedColor : Color.white;

        femaleButton.image.color =
            race == "Human Female 3.0"
            ? selectedColor : Color.white;

        confirmButton.interactable = true;

        Debug.Log("[Self Avatar] Selezionato: " + race);
    }

    // Connect the desktop confirmation button to this method.
    //public void SaveAndPrepareVR()
    //{
    //    if (transitionRunning)
    //    {
    //        return;
    //    }

    //    if (previewAvatar == null || desktopCamera == null ||
    //        customizationCanvas == null || waitingRigPrefab == null)
    //    {
    //        ReportError("Completa i quattro riferimenti in Offline Scene Flow.");
    //        return;
    //    }

    //    if (customizationCanvas == gameObject ||
    //        transform.IsChildOf(customizationCanvas.transform))
    //    {
    //        ReportError("Metti Offline Scene Flow su un oggetto fuori dal Canvas.");
    //        return;
    //    }

    //    if (!Application.CanStreamedLevelBeLoaded(familiarizationScene))
    //    {
    //        ReportError("Aggiungi la scena " + familiarizationScene +
    //            " alla Scene List e controlla il nome nel componente.");
    //        return;
    //    }

    //    if (previewAvatar.umaData == null)
    //    {
    //        ReportError("Attendi che UMA abbia generato l'avatar.");
    //        return;
    //    }

    //    xrManager = XRGeneralSettings.Instance != null
    //        ? XRGeneralSettings.Instance.Manager : null;
    //    if (xrManager == null)
    //    {
    //        ReportError("Configura OpenXR per Windows in XR Plug-in Management.");
    //        return;
    //    }

    //    try
    //    {
    //        PartnerAppearanceStore.Save(previewAvatar.GetAvatarDefinitionString(false));
    //    }
    //    catch (Exception exception)
    //    {
    //        ReportError("Salvataggio non riuscito: " + exception.Message);
    //        return;
    //    }

    //    Debug.Log("Aspetto dell'altro partecipante salvato in " +
    //        PartnerAppearanceStore.SavePath, this);
    //    transitionRunning = true;
    //    status = "Configurazione salvata. Preparazione del visore...";
    //    StartCoroutine(PrepareVR());
    //}



    public void SaveAndPrepareVR()
    {
        if (transitionRunning)
            return;

        if (!partnerSaved)
        {
            ReportError("Salva prima l'avatar del partner.");
            return;
        }

        if (!SelfAvatarSelection.HasSelection)
        {
            ReportError("Seleziona il sesso del tuo avatar.");
            return;
        }

        if (desktopCamera == null ||
            customizationCanvas == null ||
            selfAvatarSelectionCanvas == null ||
            waitingRigPrefab == null)
        {
            ReportError("Completa i riferimenti nell'Inspector.");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(
            familiarizationScene))
        {
            ReportError("Scena FamiliarizzazioneVR non disponibile.");
            return;
        }

        xrManager = XRGeneralSettings.Instance != null
            ? XRGeneralSettings.Instance.Manager : null;

        if (xrManager == null)
        {
            ReportError("Configura OpenXR per Windows.");
            return;
        }

        transitionRunning = true;

        status = "Preparazione del visore...";

        StartCoroutine(PrepareVR());
    }





    private IEnumerator PrepareVR()
    {
        yield return null;
        desktopStereoTarget = desktopCamera.stereoTargetEye;
        desktopCameraWasEnabled = desktopCamera.enabled;
        canvasWasActive = customizationCanvas.activeSelf;
        desktopCamera.stereoTargetEye = StereoTargetEyeMask.None;

        if (xrManager.activeLoader == null)
        {
            yield return xrManager.InitializeLoader();
        }

        if (xrManager.activeLoader == null)
        {
            RestoreDesktop();
            ReportError("Visore non disponibile. Avvia Quest Link e riprova. " +
                "La configurazione è già salvata.");
            yield break;
        }

        xrManager.StartSubsystems();
        startedXR = true;
        customizationCanvas.SetActive(false);
        selfAvatarSelectionCanvas.SetActive(false);
        desktopCamera.enabled = false;

        waitingRig = Instantiate(waitingRigPrefab, Vector3.zero, Quaternion.identity);
        waitingRig.name = "WaitingForVRConfirmation";
        waitingRig.gameObject.SetActive(true);

        foreach (Camera camera in waitingRig.GetComponentsInChildren<Camera>(true))
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.04f, 0.05f, 0.08f);
            camera.cullingMask = 1 << 5;
        }

        CreateWaitingMessage();
        status = "Indossa il visore e avvia Quest Link.\n" +
            "Quando sei pronto, premi A sul controller destro.\n" +
            "La familiarizzazione inizierà dopo la tua conferma.";
        waitingForConfirmation = true;
    }

    private void Update()
    {
        if (!waitingForConfirmation || OVRManager.instance == null ||
            !OVRManager.hasInputFocus)
        {
            return;
        }

        bool pressed = OVRInput.Get(OVRInput.Button.One, OVRInput.Controller.RTouch);
        if (!pressed)
        {
            buttonReleased = true;
        }

        if (buttonReleased && OVRInput.GetDown(
                OVRInput.Button.One, OVRInput.Controller.RTouch))
        {
            waitingForConfirmation = false;
            StartCoroutine(LoadFamiliarization());
        }
    }

    private IEnumerator LoadFamiliarization()
    {
        status = "Avvio della familiarizzazione...";
        AsyncOperation operation;
        try
        {
            operation = SceneManager.LoadSceneAsync(familiarizationScene);
            if (operation == null)
            {
                throw new InvalidOperationException("Caricamento scena non avviato.");
            }
        }
        catch (Exception exception)
        {
            ReportError(exception.Message);
            RestoreDesktop();
            yield break;
        }

        // XR itself and PartnerAppearanceStore survive this scene change.
        loadingScene = true;
        waitingRig.gameObject.SetActive(false);
        Destroy(waitingRig.gameObject);
        yield return operation;
    }

    private void CreateWaitingMessage()
    {
        GameObject message = new GameObject("WaitingMessage",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        message.layer = 5;
        message.transform.SetParent(waitingRig.centerEyeAnchor, false);
        message.transform.localPosition = new Vector3(0f, 0f, 1.5f);
        message.transform.localScale = Vector3.one * 0.002f;
        message.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        message.GetComponent<RectTransform>().sizeDelta = new Vector2(800f, 350f);

        GameObject label = new GameObject("Instructions", typeof(RectTransform), typeof(Text));
        label.layer = 5;
        label.transform.SetParent(message.transform, false);
        RectTransform rectangle = label.GetComponent<RectTransform>();
        rectangle.anchorMin = Vector2.zero;
        rectangle.anchorMax = Vector2.one;
        rectangle.offsetMin = Vector2.zero;
        rectangle.offsetMax = Vector2.zero;
        Text text = label.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 38;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.raycastTarget = false;
        text.text = "Configurazione salvata\n\n" +
            "Quando sei pronto, premi A\nsul controller destro\n" +
            "per iniziare la familiarizzazione.";
    }

    private void ReportError(string message)
    {
        status = message;
        Debug.LogError(message, this);
    }

    private void OnGUI()
    {
        if (string.IsNullOrEmpty(status))
        {
            return;
        }

        GUILayout.BeginArea(new Rect(20f, 20f, Mathf.Min(620f, Screen.width - 40f), 240f),
            GUI.skin.box);
        GUILayout.Label(status);
        if (waitingForConfirmation && GUILayout.Button("Torna alla personalizzazione"))
        {
            RestoreDesktop();
        }
        GUILayout.EndArea();
    }

    private void RestoreDesktop()
    {
        waitingForConfirmation = false;
        buttonReleased = false;
        if (waitingRig != null)
        {
            waitingRig.gameObject.SetActive(false);
            Destroy(waitingRig.gameObject);
            waitingRig = null;
        }

        if (startedXR)
        {
            xrManager.StopSubsystems();
            startedXR = false;
        }

        desktopCamera.stereoTargetEye = desktopStereoTarget;
        desktopCamera.enabled = desktopCameraWasEnabled;
        customizationCanvas.SetActive(!partnerSaved);
        selfAvatarSelectionCanvas.SetActive(partnerSaved);
        transitionRunning = false;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        if (transitionRunning && !loadingScene)
        {
            RestoreDesktop();
        }
    }
}
