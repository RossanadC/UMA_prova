using UnityEngine;
using UnityEngine.XR;
using UMA;
using UMA.CharacterSystem;

/// <summary>
/// UMA VR prototype with tracked head rotation, analytic two-bone arm/leg IK,
/// and explicitly controlled crouching. Quest Pro HMD + controllers do NOT
/// provide a reliable hip/feet pose. Head height is therefore NOT used to
/// drive the pelvis (nodding or leaning cannot accidentally trigger a squat).
/// Attach to the same GameObject as DynamicCharacterAvatar.
/// Keep the XR camera rig independent from the UMA skeleton.
/// </summary>
[DefaultExecutionOrder(10000)]
[RequireComponent(typeof(DynamicCharacterAvatar))]
public sealed class UMAVRBodyDriver : MonoBehaviour
{
    [Header("XR anchors (from the Camera Rig)")]
    public Transform trackingHead;
    public Transform leftHandAnchor;
    public Transform rightHandAnchor;
    [Tooltip("Camera Rig origin: world Y must correspond to the virtual floor.")]
    public Transform floorOrigin;

    [Header("Standing calibration")]
    public bool calibrateWithRightA = true;
    [Range(0.5f, 2f)] public float minimumScaleFactor = 0.65f;
    [Range(0.5f, 2f)] public float maximumScaleFactor = 1.5f;

    [Header("Hand offsets")]
    public Vector3 leftWristPositionOffset;
    public Vector3 rightWristPositionOffset;
    public bool rotateWrists = false;
    public Vector3 leftWristRotationOffset;
    public Vector3 rightWristRotationOffset;

    [Header("Lower body - explicit prototype control")]
    [Tooltip("Use DOWN on the right controller thumbstick to crouch. Disable if the stick is already used elsewhere.")]
    public bool useRightThumbstickForCrouch = true;
    [Tooltip("For testing in the Inspector, or when thumbstick control is disabled. Metres.")]
    [Range(0f, 0.35f)] public float manualCrouchDepth = 0f;
    [Range(0.05f, 0.35f)] public float maxCrouchDepth = 0.30f;
    [Tooltip("How fast the requested crouch depth is applied, in metres per second.")]
    [Range(0.1f, 3f)] public float crouchSpeed = 1.5f;

    [Header("Runtime status (read only)")]
    [SerializeField] private bool skeletonReady;
    [SerializeField] private bool calibrated;
    [SerializeField] private string status = "Waiting for UMA";
    [SerializeField] private float currentCrouchDepth;

    private DynamicCharacterAvatar avatar;
    private Animator animator;
    private Avatar boundAvatar;

    private Transform headBone;
    private Transform leftUpper, leftLower, leftWrist;
    private Transform rightUpper, rightLower, rightWrist;
    private Transform hips;
    private Transform leftThigh, leftShin, leftFoot;
    private Transform rightThigh, rightShin, rightFoot;

    private Vector3 eyeOffsetInHead;
    private Quaternion neutralHeadRotation;
    private Vector3 originalScale;
    private Vector3 initialHipsLocalPosition;
    private Vector3 leftFootTarget, rightFootTarget;
    private Quaternion leftFootTargetRotation, rightFootTargetRotation;
    private float calibratedRootY;
    private int bindAfterFrame;
    private bool needsBinding;
    private bool calibrationRequested;
    private bool feetTargetsInitialized;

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
    }

    private void OnAvatarUpdated(UMAData data) => RequestBinding();

    private void RequestBinding()
    {
        skeletonReady = false;
        calibrated = false;
        calibrationRequested = false;
        feetTargetsInitialized = false;
        currentCrouchDepth = 0f;
        needsBinding = true;
        bindAfterFrame = Time.frameCount + 2;
        status = "Avatar updated. Stand upright and press A to calibrate.";
    }

    private static bool IsTracked(XRNode node)
    {
        var device = InputDevices.GetDeviceAtXRNode(node);
        return device.isValid &&
               device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) &&
               tracked;
    }

    private void Update()
    {
        if (calibrateWithRightA &&
            OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch))
        {
            Calibrate();
        }
    }

    [ContextMenu("Calibrate standing avatar (Play Mode)")]
    public void Calibrate()
    {
        if (Application.isPlaying) calibrationRequested = true;
    }

    private bool BindSkeleton()
    {
        animator = GetComponent<Animator>();
        if (animator == null || animator.avatar == null ||
            !animator.avatar.isValid || !animator.isHuman)
        {
            status = "Waiting for a valid UMA Humanoid Animator.";
            return false;
        }

        headBone = animator.GetBoneTransform(HumanBodyBones.Head);
        leftUpper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        leftLower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        leftWrist = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        rightUpper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        rightLower = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        rightWrist = animator.GetBoneTransform(HumanBodyBones.RightHand);
        hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        leftThigh = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        leftShin = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
        leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        rightThigh = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        rightShin = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
        rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);

        if (headBone == null ||
            leftUpper == null || leftLower == null || leftWrist == null ||
            rightUpper == null || rightLower == null || rightWrist == null ||
            hips == null ||
            leftThigh == null || leftShin == null || leftFoot == null ||
            rightThigh == null || rightShin == null || rightFoot == null)
        {
            status = "Missing Humanoid head, arms, hips or leg bones.";
            Debug.LogError("[UMAVRBodyDriver] " + status, this);
            return false;
        }

        transform.localScale = originalScale;
        initialHipsLocalPosition = hips.localPosition;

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
        needsBinding = false;
        skeletonReady = true;
        status = "Stand upright and press A to calibrate.";
        return true;
    }

    private bool CalibrateNow()
    {
        transform.localScale = originalScale;
        hips.localPosition = initialHipsLocalPosition;

        float virtualHeight = Vector3.Dot(
            headBone.TransformPoint(eyeOffsetInHead) - transform.position,
            Vector3.up);
        float userHeight = trackingHead.position.y - floorOrigin.position.y;

        if (virtualHeight < 0.5f || userHeight < 0.7f || userHeight > 2.4f)
        {
            status = "Invalid height: stand upright and check Floor Level.";
            Debug.LogWarning("[UMAVRBodyDriver] " + status, this);
            return false;
        }

        float factor = userHeight / virtualHeight;
        if (factor < minimumScaleFactor || factor > maximumScaleFactor)
        {
            status = "Scale out of bounds: check floor and avatar dimensions.";
            Debug.LogWarning("[UMAVRBodyDriver] " + status, this);
            return false;
        }

        transform.localScale = originalScale * factor;
        calibratedRootY = floorOrigin.position.y;
        Vector3 root = transform.position;
        root.y = calibratedRootY;
        transform.position = root;

        // Align the avatar to the headset ONCE. We do not chase every
        // head translation: leaning and nodding must not drag the pelvis.
        Vector3 eyeError = trackingHead.position - headBone.TransformPoint(eyeOffsetInHead);
        eyeError.y = 0f;
        transform.position += eyeError;

        leftFootTarget = leftFoot.position;
        rightFootTarget = rightFoot.position;
        leftFootTargetRotation = leftFoot.rotation;
        rightFootTargetRotation = rightFoot.rotation;
        feetTargetsInitialized = true;
        currentCrouchDepth = 0f;
        calibrated = true;

        Debug.Log("[UMAVRBodyDriver] Calibrated; scale=" + factor.ToString("F3"), this);
        return true;
    }

    private float RequestedCrouchDepth()
    {
        float depth = Mathf.Clamp(manualCrouchDepth, 0f, maxCrouchDepth);
        if (useRightThumbstickForCrouch)
        {
            // Right thumbstick DOWN: 0 -> 1. Independent of HMD height.
            Vector2 stick = OVRInput.Get(OVRInput.Axis2D.SecondaryThumbstick,
                                        OVRInput.Controller.RTouch);
            float stickDepth = Mathf.Clamp01(-stick.y) * maxCrouchDepth;
            depth = Mathf.Max(depth, stickDepth);
        }
        return depth;
    }

    private void LateUpdate()
    {
        if (!needsBinding &&
            (animator == null || animator.avatar != boundAvatar || headBone == null))
            RequestBinding();

        if (needsBinding &&
            (Time.frameCount < bindAfterFrame || !BindSkeleton()))
            return;

        if (!skeletonReady || trackingHead == null || floorOrigin == null)
        {
            status = "Assign Tracking Head and Floor Origin in Inspector.";
            return;
        }
        if (!IsTracked(XRNode.Head))
        {
            status = "Quest headset tracking unavailable.";
            return;
        }

        if (calibrationRequested)
        {
            calibrationRequested = false;
            if (!CalibrateNow())
            {
                calibrated = false;
                return;
            }
        }
        if (!calibrated || !feetTargetsInitialized) return;

        // This is a fixed-root prototype. A separate body/locomotion estimator
        // is needed for tracked walking, leaning, or real-life hip tracking.
        Vector3 root = transform.position;
        root.y = calibratedRootY;
        transform.position = root;

        // Restore neutral hip translation before applying crouch for this frame.
        hips.localPosition = initialHipsLocalPosition;
        currentCrouchDepth = Mathf.MoveTowards(
            currentCrouchDepth, RequestedCrouchDepth(),
            crouchSpeed * Time.deltaTime);
        hips.position += Vector3.down * currentCrouchDepth;

        // Leg IK: keep the original foot positions and orientations.
        //SolveLeg(leftThigh, leftShin, leftFoot, leftFootTarget, transform.forward);
        //SolveLeg(rightThigh, rightShin, rightFoot, rightFootTarget, transform.forward);
        leftFoot.rotation = leftFootTargetRotation;
        rightFoot.rotation = rightFootTargetRotation;

        // Hands follow the tracked controllers.
        if (leftHandAnchor != null)
        {
            SolveArm(leftUpper, leftLower, leftWrist, leftHandAnchor,
                     leftWristPositionOffset, leftWristRotationOffset,
                     -transform.right - transform.up * 0.6f);
        }
        if (rightHandAnchor != null)
        {
            SolveArm(rightUpper, rightLower, rightWrist, rightHandAnchor,
                     rightWristPositionOffset, rightWristRotationOffset,
                     transform.right - transform.up * 0.6f);
        }

        // Head orientation is tracked, but head POSITION is not solved yet.
        // This avoids pretending that HMD movement reveals hip movement.
        headBone.rotation = trackingHead.rotation * neutralHeadRotation;
        status = "Head rotation + arm IK + explicit crouch IK. Body pose tracking not available.";
    }

    private void SolveArm(Transform upper, Transform lower, Transform wrist,
                          Transform target, Vector3 positionOffset,
                          Vector3 rotationOffset, Vector3 bendDirection)
    {
        Vector3 origin = upper.position;
        Vector3 goal = target.TransformPoint(positionOffset);
        float a = Vector3.Distance(origin, lower.position);
        float b = Vector3.Distance(lower.position, wrist.position);
        Vector3 toGoal = goal - origin;
        if (a < 0.001f || b < 0.001f || toGoal.sqrMagnitude < 0.000001f) return;
        Vector3 direction = toGoal.normalized;
        float distance = Mathf.Clamp(toGoal.magnitude,
            Mathf.Abs(a - b) + 0.0001f, a + b - 0.0001f);
        Vector3 bend = Vector3.ProjectOnPlane(bendDirection, direction).normalized;
        if (bend.sqrMagnitude < 0.01f)
            bend = Vector3.ProjectOnPlane(transform.forward, direction).normalized;
        if (bend.sqrMagnitude < 0.01f) return;
        float along = (a * a - b * b + distance * distance) / (2f * distance);
        float height = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
        Vector3 elbow = origin + direction * along + bend * height;
        upper.rotation = Quaternion.FromToRotation(lower.position - origin,
                        elbow - origin) * upper.rotation;
        Vector3 reachableGoal = origin + direction * distance;
        lower.rotation = Quaternion.FromToRotation(wrist.position - lower.position,
                        reachableGoal - lower.position) * lower.rotation;
        if (rotateWrists)
            wrist.rotation = target.rotation * Quaternion.Euler(rotationOffset);
    }

    private void SolveLeg(Transform thigh, Transform shin, Transform foot,
                          Vector3 footTarget, Vector3 bendDirection)
    {
        Vector3 hipPosition = thigh.position;
        float upperLength = Vector3.Distance(thigh.position, shin.position);
        float lowerLength = Vector3.Distance(shin.position, foot.position);
        Vector3 toTarget = footTarget - hipPosition;
        if (upperLength < 0.001f || lowerLength < 0.001f ||
            toTarget.sqrMagnitude < 0.000001f) return;

        Vector3 direction = toTarget.normalized;
        float distance = Mathf.Clamp(toTarget.magnitude,
            Mathf.Abs(upperLength - lowerLength) + 0.0001f,
            upperLength + lowerLength - 0.0001f);
        Vector3 bend = Vector3.ProjectOnPlane(bendDirection, direction).normalized;
        if (bend.sqrMagnitude < 0.01f)
            bend = Vector3.ProjectOnPlane(transform.forward, direction).normalized;
        if (bend.sqrMagnitude < 0.01f) return;

        float along = (upperLength * upperLength - lowerLength * lowerLength +
                       distance * distance) / (2f * distance);
        float height = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
        Vector3 kneeTarget = hipPosition + direction * along + bend * height;
        thigh.rotation = Quaternion.FromToRotation(shin.position - hipPosition,
                         kneeTarget - hipPosition) * thigh.rotation;
        Vector3 reachableFootTarget = hipPosition + direction * distance;
        shin.rotation = Quaternion.FromToRotation(foot.position - shin.position,
                        reachableFootTarget - shin.position) * shin.rotation;
    }
}
