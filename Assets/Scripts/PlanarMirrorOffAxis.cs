using UnityEngine;

/// <summary>
/// Experimental mono off-axis mirror for a Unity Quad.
/// Attach to a dedicated Camera rendering to a RenderTexture.
/// The Quad bounds define the projection window.
/// This is NOT a stereo-correct VR mirror yet.
/// </summary>
[RequireComponent(typeof(Camera))]
public sealed class PlanarMirrorOffAxis : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform viewer;        // TrackingSpace/CenterEyeAnchor
    [SerializeField] private Transform mirrorSurface; // Quad (MirrorSurface)

    [Header("Clipping")]
    [SerializeField, Min(0.001f)] private float nearPlaneOffset = 0.02f;
    [SerializeField, Min(5f)] private float viewDepth = 100f;

    private Camera reflectionCamera;

    private void Awake()
    {
        reflectionCamera = GetComponent<Camera>();
    }

    private void LateUpdate()
    {
        if (viewer == null || mirrorSurface == null)
            return;

        if (reflectionCamera == null)
            reflectionCamera = GetComponent<Camera>();

        // The default Unity Quad is 1x1, centered on its Transform.
        Vector3 bottomLeft = mirrorSurface.TransformPoint(new Vector3(-0.5f, -0.5f, 0f));
        Vector3 bottomRight = mirrorSurface.TransformPoint(new Vector3(0.5f, -0.5f, 0f));
        Vector3 topLeft = mirrorSurface.TransformPoint(new Vector3(-0.5f, 0.5f, 0f));

        Vector3 planePoint = mirrorSurface.position;
        Vector3 normal = mirrorSurface.forward.normalized;

        Vector3 eye = viewer.position;
        Vector3 toEye = eye - planePoint;
        Vector3 reflectedEye = eye - 2f * Vector3.Dot(toEye, normal) * normal;

        // Set the virtual camera's orientation from the mirror's own axes.
        // Unlike a standard camera view, this does not track the user's head rotation:
        // the OFF-AXIS frustum accounts for the user's changing eye position.
        Quaternion cameraRotation = Quaternion.LookRotation(-normal, mirrorSurface.up);
        transform.SetPositionAndRotation(reflectedEye, cameraRotation);

        Vector3 forward = transform.forward;
        Vector3 right = transform.right;
        Vector3 up = transform.up;

        float distanceToMirror = Vector3.Dot(planePoint - reflectedEye, forward);
        if (distanceToMirror <= 0.03f)
        {
            // Mirror turned away, viewer passed through mirror, or bad mirror orientation.
            return;
        }

        // Clip just beyond the physical mirror, to avoid rendering anything behind it.
        float near = distanceToMirror + nearPlaneOffset;
        float far = near + viewDepth;

        Vector3 va = bottomLeft - reflectedEye;
        Vector3 vb = bottomRight - reflectedEye;
        Vector3 vc = topLeft - reflectedEye;

        float left = Vector3.Dot(va, right) * near / distanceToMirror;
        float rightExtent = Vector3.Dot(vb, right) * near / distanceToMirror;
        float bottom = Vector3.Dot(va, up) * near / distanceToMirror;
        float top = Vector3.Dot(vc, up) * near / distanceToMirror;

        if (Mathf.Abs(rightExtent - left) < 0.001f || Mathf.Abs(top - bottom) < 0.001f)
            return;

        reflectionCamera.nearClipPlane = near;
        reflectionCamera.farClipPlane = far;
        reflectionCamera.projectionMatrix = PerspectiveOffCenter(
            left, rightExtent, bottom, top, near, far);
    }

    private static Matrix4x4 PerspectiveOffCenter(
        float left, float right, float bottom, float top, float near, float far)
    {
        Matrix4x4 m = new Matrix4x4();
        m[0, 0] = 2f * near / (right - left);
        m[0, 2] = (right + left) / (right - left);
        m[1, 1] = 2f * near / (top - bottom);
        m[1, 2] = (top + bottom) / (top - bottom);
        m[2, 2] = -(far + near) / (far - near);
        m[2, 3] = -(2f * far * near) / (far - near);
        m[3, 2] = -1f;
        return m;
    }

    private void OnDisable()
    {
        if (reflectionCamera != null)
            reflectionCamera.ResetProjectionMatrix();
    }
}
