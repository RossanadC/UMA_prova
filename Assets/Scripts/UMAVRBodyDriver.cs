using UnityEngine;
using UnityEngine.XR;
using UMA;
using UMA.CharacterSystem;

/// <summary>
/// Standing prototype: headset alignment and analytical two-bone arm IK.
/// Does not provide facial tracking, finger tracking, leg IK or networking.
/// Attach to the same root GameObject as DynamicCharacterAvatar.
/// Keep the camera rig independent of the avatar skeleton.
/// </summary>
[DefaultExecutionOrder(10000)]
[RequireComponent(typeof(DynamicCharacterAvatar))]
public sealed class UMAVRBodyDriver : MonoBehaviour
{
    [Header("Drag anchors from the scene Camera Rig")]
    public Transform trackingHead;
    public Transform leftHandAnchor;
    public Transform rightHandAnchor;
    [Tooltip("The Camera Rig root. Its world Y must be the virtual floor height.")]
    public Transform floorOrigin;

    [Header("Standing calibration")]
    public bool calibrateWithRightA = true;
    [Range(0.5f, 2f)] public float minimumScaleFactor = 0.65f;
    [Range(0.5f, 2f)] public float maximumScaleFactor = 1.5f;
    [Tooltip("Limits vertical displacement of the whole avatar after calibration. This is not crouching IK.")]
    [Range(0f, 0.2f)] public float maximumVerticalFollow = 0.06f;

    [Header("Controller to wrist offsets (adjust after first test)")]
    public Vector3 leftWristPositionOffset;
    public Vector3 rightWristPositionOffset;
    public bool rotateWrists = false;
    public Vector3 leftWristRotationOffset;
    public Vector3 rightWristRotationOffset;

    [Header("Runtime status (read only)")]
    [SerializeField] private bool skeletonReady;
    [SerializeField] private bool calibrated;
    [SerializeField] private string status = "Waiting for UMA";

    private DynamicCharacterAvatar avatar;
    private Animator animator;
    private Avatar boundAvatar;
    private Transform headBone;
    private Transform leftUpper, leftLower, leftWrist;
    private Transform rightUpper, rightLower, rightWrist;
    private Vector3 eyeOffsetInHead;
    private Quaternion neutralHeadRotation;
    private Vector3 originalScale;
    private float calibratedRootY;
    private int bindAfterFrame;
    private bool needsBinding;
    private bool calibrationRequested;
    private bool aReleased;
    private bool previousA;
 

    private void Awake()
    {
        avatar = GetComponent<DynamicCharacterAvatar>();
        originalScale = transform.localScale;
        avatar.applyRootMotion = false;
        avatar.animatorCullingMode = AnimatorCullingMode.AlwaysAnimate;
    }

    private void OnEnable()
    {
        if (avatar == null) avatar = GetComponent<DynamicCharacterAvatar>();
        avatar.CharacterUpdated.AddListener(OnAvatarUpdated);
        RequestBinding();
    }

    private void OnDisable()
    {
        if (avatar != null) avatar.CharacterUpdated.RemoveListener(OnAvatarUpdated);
        calibrated = false;
        //aReleased = false;
    }

    private void OnAvatarUpdated(UMAData data) { RequestBinding(); }

    private void RequestBinding()
    {
        skeletonReady = false;
        calibrated = false;
        calibrationRequested = false;
        //aReleased = false;
        needsBinding = true;
        bindAfterFrame = Time.frameCount + 2;
        status = "Avatar aggiornato: attendi, poi premi A in piedi guardando lo specchio.";
    }

    private bool IsTracked(XRNode node)
    {
        var device = InputDevices.GetDeviceAtXRNode(node);
        return device.isValid && device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked;
    }


    private void Update()  //new
    {
        if (!calibrateWithRightA)
            return;

        if (OVRInput.GetDown(
            OVRInput.Button.One,
            OVRInput.Controller.RTouch))
        {
            Calibrate();
        }
    }


    [ContextMenu("Calibrate standing avatar (Play Mode)")]
    public void Calibrate()
    {
        if (!Application.isPlaying) return;
        calibrationRequested = true;
    }

    private bool BindSkeleton()
    {
        animator = GetComponent<Animator>();
        if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.isHuman)
        {
            status = "In attesa di un Animator Humanoid valido generato da UMA.";
            return false;
        }
        headBone = animator.GetBoneTransform(HumanBodyBones.Head);
        leftUpper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        leftLower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        leftWrist = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        rightUpper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        rightLower = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        rightWrist = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (headBone == null || leftUpper == null || leftLower == null || leftWrist == null ||
            rightUpper == null || rightLower == null || rightWrist == null)
        {
            status = "Mancano le ossa Humanoid di testa o braccia.";
            return false;
        }
        transform.localScale = originalScale;
        var leftEye = animator.GetBoneTransform(HumanBodyBones.LeftEye);
        var rightEye = animator.GetBoneTransform(HumanBodyBones.RightEye);
        Vector3 eye = leftEye != null && rightEye != null
            ? (leftEye.position + rightEye.position) * 0.5f
            : headBone.position + transform.up * 0.08f + transform.forward * 0.08f;
        eyeOffsetInHead = headBone.InverseTransformPoint(eye);
        neutralHeadRotation = Quaternion.Inverse(transform.rotation) * headBone.rotation;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        boundAvatar = animator.avatar;
        skeletonReady = true;
        needsBinding = false;
        status = "In piedi, guarda lo specchio e premi A per calibrare.";
        return true;
    }

    private void LateUpdate()
    {
        if (!needsBinding && (animator == null || animator.avatar != boundAvatar || headBone == null)) RequestBinding();
        if (needsBinding && (Time.frameCount < bindAfterFrame || !BindSkeleton())) return;
        if (!skeletonReady || trackingHead == null || floorOrigin == null)
        {
            status = "Assegna Tracking Head e Floor Origin nell'Inspector.";
            return;
        }
        if (!IsTracked(XRNode.Head))
        {
            status = "Tracking del visore non disponibile. Verifica Quest Link.";
            return;
        }
        if (calibrationRequested)
        {
            calibrationRequested = false;
            transform.localScale = originalScale;
            float virtualHeight = Vector3.Dot(headBone.TransformPoint(eyeOffsetInHead) - transform.position, Vector3.up);
            float userHeight = trackingHead.position.y - floorOrigin.position.y;
            if (virtualHeight < 0.5f || userHeight < 0.7f || userHeight > 2.4f)
            {
                status = "Altezza non valida: calibra in piedi e controlla Floor Level e quota del rig.";
                calibrated = false;
                return;
            }
            float factor = userHeight / virtualHeight;
            if (factor < minimumScaleFactor || factor > maximumScaleFactor)
            {
                status = "Scala fuori limite: controlla quota del pavimento e dimensioni dell'avatar.";
                calibrated = false;
                return;
            }
            transform.localScale = originalScale * factor;
            calibratedRootY = floorOrigin.position.y;
            calibrated = true;
            Debug.Log("UMA VR: calibrazione completata. Fattore scala: " + factor.ToString("F3"), this);
        }
        if (!calibrated) return;


        // corpo sul livello del pavimento.
        Vector3 root = transform.position;
        root.y = calibratedRootY;
        transform.position = root;

        // La testa segue la rotazione del visore.
        headBone.rotation =
            trackingHead.rotation * neutralHeadRotation;

        // differenza tra gli occhi dell'avatar e quelli dell'utente.
        Vector3 delta =
            trackingHead.position -
            headBone.TransformPoint(eyeOffsetInHead);

        // limite per la correzione verticale.
        delta.y = Mathf.Clamp(
            delta.y,
            -maximumVerticalFollow,
            maximumVerticalFollow
        );

        // allineamento avatar con visore.
        transform.position += delta;



        //if (leftHandAnchor != null && IsTracked(XRNode.LeftHand))
        //    SolveArm(leftUpper, leftLower, leftWrist, leftHandAnchor, leftWristPositionOffset,
        //        leftWristRotationOffset, -transform.right - transform.up * 0.6f);
        //if (rightHandAnchor != null && IsTracked(XRNode.RightHand))
        //    SolveArm(rightUpper, rightLower, rightWrist, rightHandAnchor, rightWristPositionOffset,
        //        rightWristRotationOffset, transform.right - transform.up * 0.6f);


        if (leftHandAnchor != null)
        {
            SolveArm(
                leftUpper, leftLower, leftWrist,
                leftHandAnchor,
                leftWristPositionOffset,
                leftWristRotationOffset,
                -transform.right - transform.up * 0.6f
            );
        }

        if (rightHandAnchor != null)
        {
            SolveArm(
                rightUpper, rightLower, rightWrist,
                rightHandAnchor,
                rightWristPositionOffset,
                rightWristRotationOffset,
                transform.right - transform.up * 0.6f
            );
        }

        status = "Tracking testa e braccia attivo. A ricalibra. Gambe e volto non ancora collegati.";
    }

    private void SolveArm(Transform upper, Transform lower, Transform wrist, Transform target,
        Vector3 positionOffset, Vector3 rotationOffset, Vector3 bendDirection)
    {
        Vector3 origin = upper.position;
        Vector3 goal = target.TransformPoint(positionOffset);
        float a = Vector3.Distance(origin, lower.position);
        float b = Vector3.Distance(lower.position, wrist.position);
        Vector3 toGoal = goal - origin;
        if (a < 0.001f || b < 0.001f || toGoal.sqrMagnitude < 0.000001f) return;
        Vector3 direction = toGoal.normalized;
        float distance = Mathf.Clamp(toGoal.magnitude, Mathf.Abs(a - b) + 0.0001f, a + b - 0.0001f);
        Vector3 bend = Vector3.ProjectOnPlane(bendDirection, direction).normalized;
        if (bend.sqrMagnitude < 0.01f) bend = Vector3.ProjectOnPlane(transform.forward, direction).normalized;
        float along = (a * a - b * b + distance * distance) / (2f * distance);
        float height = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        Vector3 elbow = origin + direction * along + bend * height;
        upper.rotation = Quaternion.FromToRotation(lower.position - origin, elbow - origin) * upper.rotation;
        Vector3 reachableGoal = origin + direction * distance;
        lower.rotation = Quaternion.FromToRotation(wrist.position - lower.position, reachableGoal - lower.position) * lower.rotation;
        if (rotateWrists) wrist.rotation = target.rotation * Quaternion.Euler(rotationOffset);
    }
}
