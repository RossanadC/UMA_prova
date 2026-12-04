using UnityEngine;

[ExecuteAlways]
public class MirrorReflectionFollower : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform viewer;       // CenterEyeAnchor
    [SerializeField] private Transform mirrorPlane;  // MirrorSurface
    [SerializeField] private Camera sourceCamera;    // camera del visore / main camera

    private Camera mirrorCam;

    private void Awake()
    {
        mirrorCam = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        if (viewer == null || mirrorPlane == null)
            return;

        if (mirrorCam == null)
            mirrorCam = GetComponent<Camera>();

        // normale del piano dello specchio
        Vector3 normal =  mirrorPlane.forward;  //controla 

        // se il riflesso viene "dal lato sbagliato", dopo proveremo con:
        // Vector3 normal = -mirrorPlane.forward;

        Vector3 planePoint = mirrorPlane.position;

        // Riflette la posizione del viewer rispetto al piano
        Vector3 toViewer = viewer.position - planePoint;
        Vector3 reflectedPosition = viewer.position - 2f * Vector3.Dot(toViewer, normal) * normal;

        // Riflette forward e up del viewer
        Vector3 reflectedForward = Vector3.Reflect(viewer.forward, normal);
        Vector3 reflectedUp = Vector3.Reflect(viewer.up, normal);

        transform.position = reflectedPosition;
        transform.rotation = Quaternion.LookRotation(reflectedForward, reflectedUp);

        // copia alcuni parametri della camera reale, se disponibile
        if (sourceCamera != null && mirrorCam != null)
        {
            mirrorCam.fieldOfView = sourceCamera.fieldOfView;
            mirrorCam.nearClipPlane = sourceCamera.nearClipPlane;
            mirrorCam.farClipPlane = sourceCamera.farClipPlane;
        }
    }
}