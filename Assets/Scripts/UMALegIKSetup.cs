using System.Collections;
using UnityEngine;
using UnityEngine.Animations.Rigging;
using UMA;
using UMA.CharacterSystem;

/// <summary>
/// Connects Unity Animation Rigging Two Bone IK constraints to UMA's generated
/// humanoid leg bones. Rebinds after an UMA character rebuild.
/// Setup-only: IK weights stay at zero until another controller owns the feet.
/// </summary>
[RequireComponent(typeof(DynamicCharacterAvatar))]
[RequireComponent(typeof(RigBuilder))]
public sealed class UMALegIKSetup : MonoBehaviour
{
    [SerializeField] private Rig legRig;
    [SerializeField] private TwoBoneIKConstraint leftLegIK;
    [SerializeField] private TwoBoneIKConstraint rightLegIK;

    private DynamicCharacterAvatar character;
    private RigBuilder rigBuilder;
    private Coroutine pendingSetup;

    private void Awake()
    {
        character = GetComponent<DynamicCharacterAvatar>();
        rigBuilder = GetComponent<RigBuilder>();
    }

    private void OnEnable()
    {
        character.CharacterUpdated.AddListener(OnCharacterUpdated);
        QueueSetup();
    }

    private void OnDisable()
    {
        if (character != null)
            character.CharacterUpdated.RemoveListener(OnCharacterUpdated);
        if (pendingSetup != null)
        {
            StopCoroutine(pendingSetup);
            pendingSetup = null;
        }
    }

    private void OnCharacterUpdated(UMAData data)
    {
        QueueSetup();
    }

    private void QueueSetup()
    {
        if (pendingSetup != null)
            StopCoroutine(pendingSetup);
        pendingSetup = StartCoroutine(SetupAfterGeneration());
    }

    private IEnumerator SetupAfterGeneration()
    {
        // UMA may replace its Animator/Avatar during character generation.
        yield return null;
        yield return new WaitForEndOfFrame();
        pendingSetup = null;

        var animator = GetComponent<Animator>();
        if (animator == null || !animator.isHuman ||
            animator.avatar == null || !animator.avatar.isValid)
        {
            Debug.LogWarning("[UMALegIKSetup] Animator Humanoid UMA non pronto.", this);
            yield break;
        }

        Transform leftThigh = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        Transform leftShin  = animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
        Transform leftFoot  = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        Transform rightThigh = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        Transform rightShin  = animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);
        Transform rightFoot  = animator.GetBoneTransform(HumanBodyBones.RightFoot);

        if (!leftThigh || !leftShin || !leftFoot ||
            !rightThigh || !rightShin || !rightFoot)
        {
            Debug.LogWarning("[UMALegIKSetup] Ossa delle gambe mancanti.", this);
            yield break;
        }

        if (!legRig)
        {
            var existing = transform.Find("LegIKRig");
            var go = existing ? existing.gameObject : new GameObject("LegIKRig");
            if (!existing) go.transform.SetParent(transform, false);
            legRig = go.GetComponent<Rig>();
            if (!legRig) legRig = go.AddComponent<Rig>();
        }

        // Reuse the left-hand hierarchy already created in the Unity Editor.
        leftLegIK  = GetOrCreateConstraint("LeftLegIK", leftLegIK);
        rightLegIK = GetOrCreateConstraint("RightLegIK", rightLegIK);

        rigBuilder.Clear();

        ConfigureLeg(leftLegIK, "LeftFootTarget", "LeftKneeHint",
            leftThigh, leftShin, leftFoot);
        ConfigureLeg(rightLegIK, "RightFootTarget", "RightKneeHint",
            rightThigh, rightShin, rightFoot);

        if (!rigBuilder.layers.Exists(layer => layer.rig == legRig))
            rigBuilder.layers.Add(new RigLayer(legRig));

        // Do not run two IK solvers against the same legs yet.
        // UMAVRBodyDriver's existing SolveLeg can remain untouched at this step.
        leftLegIK.weight = 0f;
        rightLegIK.weight = 0f;

        bool success = rigBuilder.Build();
        Debug.Log("[UMALegIKSetup] Collegamento gambe UMA: " +
                  (success ? "OK" : "Build non riuscita") +
                  ". Vincoli IK mantenuti a Weight 0.", this);
    }

    private TwoBoneIKConstraint GetOrCreateConstraint(
        string name, TwoBoneIKConstraint current)
    {
        if (current) return current;

        Transform child = legRig.transform.Find(name);
        GameObject go = child ? child.gameObject : new GameObject(name);
        if (!child) go.transform.SetParent(legRig.transform, false);

        var constraint = go.GetComponent<TwoBoneIKConstraint>();
        if (!constraint) constraint = go.AddComponent<TwoBoneIKConstraint>();
        return constraint;
    }

    private Transform GetOrCreateControl(string name)
    {
        Transform child = legRig.transform.Find(name);
        if (child) return child;

        var go = new GameObject(name);
        go.transform.SetParent(legRig.transform, false);
        return go.transform;
    }

    private void ConfigureLeg(TwoBoneIKConstraint constraint,
        string targetName, string hintName,
        Transform thigh, Transform shin, Transform foot)
    {
        Transform target = GetOrCreateControl(targetName);
        Transform hint = GetOrCreateControl(hintName);

        // These are initial positions only; a future pose/locomotion controller
        // must update foot targets when the avatar moves.
        target.SetPositionAndRotation(foot.position, foot.rotation);
        hint.position = shin.position + transform.forward * 0.25f;
        hint.rotation = shin.rotation;

        // data is a struct: edit a local copy, then assign it back.
        var data = constraint.data;
        data.root = thigh;
        data.mid = shin;
        data.tip = foot;
        data.target = target;
        data.hint = hint;
        data.targetPositionWeight = 1f;
        data.targetRotationWeight = 0f;
        data.hintWeight = 1f;
        data.maintainTargetPositionOffset = false;
        data.maintainTargetRotationOffset = false;
        constraint.data = data;
    }
}
