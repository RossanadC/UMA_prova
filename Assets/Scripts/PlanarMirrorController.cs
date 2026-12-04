
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Camera))]
public class PlanarMirrorController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera viewerCamera;
    [SerializeField] private Transform mirrorSurface;

    [Header("Clipping")]
    [SerializeField, Range(0.001f, 0.1f)]
    private float clipOffset = 0.01f;

    private Camera reflectionCamera;
    private bool previousInvertCulling;
    private bool renderingReflection;

    private void OnEnable()
    {
        reflectionCamera = GetComponent<Camera>();

        RenderPipelineManager.beginCameraRendering +=
            OnBeginCameraRendering;

        RenderPipelineManager.endCameraRendering +=
            OnEndCameraRendering;
    }

    private void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -=
            OnBeginCameraRendering;

        RenderPipelineManager.endCameraRendering -=
            OnEndCameraRendering;

        if (renderingReflection)
        {
            GL.invertCulling = previousInvertCulling;
            renderingReflection = false;
        }

        if (reflectionCamera != null)
        {
            reflectionCamera.ResetWorldToCameraMatrix();
            reflectionCamera.ResetProjectionMatrix();
        }
    }

    private void LateUpdate()
    {
        if (viewerCamera == null || mirrorSurface == null)
            return;

        if (reflectionCamera == null)
            reflectionCamera = GetComponent<Camera>();

        Vector3 normal = mirrorSurface.forward.normalized;
        Vector3 point = mirrorSurface.position;

        // La normale deve puntare verso l'osservatore.
        if (Vector3.Dot(
            viewerCamera.transform.position - point,
            normal) < 0f)
        {
            normal = -normal;
        }

        // Equazione del piano.
        float d = -Vector3.Dot(normal, point);

        Vector4 plane = new Vector4(
            normal.x, normal.y, normal.z, d);

        // Matrice che riflette lo spazio rispetto allo specchio.
        Matrix4x4 reflection = Matrix4x4.identity;

        for (int row = 0; row < 3; row++)
        {
            for (int col = 0; col < 3; col++)
            {
                reflection[row, col] =
                    (row == col ? 1f : 0f)
                    - 2f * plane[row] * plane[col];
            }

            reflection[row, 3] =
                -2f * plane[row] * plane.w;
        }

        // Posizione virtuale riflessa.
        Vector3 sourcePosition =
            viewerCamera.transform.position;

        Vector3 reflectedPosition =
            reflection.MultiplyPoint3x4(sourcePosition);

        transform.position = reflectedPosition;

        Vector3 reflectedForward = Vector3.Reflect(
            viewerCamera.transform.forward, normal);

        Vector3 reflectedUp = Vector3.Reflect(
            viewerCamera.transform.up, normal);

        transform.rotation = Quaternion.LookRotation(
            reflectedForward, reflectedUp);

        // La matrice di vista deve includere la riflessione.
        Matrix4x4 view =
            viewerCamera.worldToCameraMatrix * reflection;

        reflectionCamera.worldToCameraMatrix = view;

        reflectionCamera.projectionMatrix =
            viewerCamera.projectionMatrix;

        // Piano di taglio espresso nello spazio della camera.
        Vector3 clipPoint = point + normal * clipOffset;

        Vector3 cameraPoint = view.MultiplyPoint(clipPoint);
        Vector3 cameraNormal =
            view.MultiplyVector(normal).normalized;

        Vector4 clipPlane = new Vector4(
            cameraNormal.x,
            cameraNormal.y,
            cameraNormal.z,
            -Vector3.Dot(cameraPoint, cameraNormal));

        reflectionCamera.projectionMatrix =
            reflectionCamera.CalculateObliqueMatrix(clipPlane);
    }

    private void OnBeginCameraRendering(
        ScriptableRenderContext context, Camera camera)
    {
        if (camera != reflectionCamera)
            return;

        previousInvertCulling = GL.invertCulling;
        GL.invertCulling = !previousInvertCulling;
        renderingReflection = true;
    }

    private void OnEndCameraRendering(
        ScriptableRenderContext context, Camera camera)
    {
        if (camera != reflectionCamera ||
            !renderingReflection)
            return;

        GL.invertCulling = previousInvertCulling;
        renderingReflection = false;
    }
}
