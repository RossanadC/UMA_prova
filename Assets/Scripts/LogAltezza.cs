using UnityEngine;

public class CheckTrackingOrigin : MonoBehaviour
{
    private void Update()
    {
        if (Time.frameCount % 120 != 0)
            return;

        if (OVRManager.instance == null)
        {
            Debug.LogWarning("OVRManager non trovato");
            return;
        }

        Debug.Log(
            "Tracking origin richiesto: " +
            OVRManager.instance.trackingOriginType
        );

        Debug.Log(
            "Tracking origin effettivo: " +
            OVRPlugin.GetTrackingOriginType()
        );
    }
}