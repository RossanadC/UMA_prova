
using System.Collections;
using System.Collections.Generic;
using Meta.XR.Movement;
using Meta.XR.Movement.Retargeting;
using UMA;
using UMA.CharacterSystem;
using Unity.Collections;
using UnityEngine;

public class UMAMovementRetargeter : CharacterRetargeter
{
    private DynamicCharacterAvatar umaAvatar;
    private Animator umaAnimator;
    private Transform lastHips;

    private bool ready;
    private bool rebuildRequested = true;
    private bool rebuilding;
    private bool initializedOnce;

    public override void Awake()
    {
        base.Awake();

        umaAvatar = GetComponent<DynamicCharacterAvatar>();
        umaAnimator = GetComponent<Animator>();

        if (umaAvatar != null)
            umaAvatar.CharacterUpdated.AddListener(OnUMAUpdated);
    }

    public override void Start()
    {
        // Non chiamiamo ancora base.Start():
        // attendiamo che UMA abbia uno scheletro valido.
    }

    private void OnUMAUpdated(UMAData data)
    {
        ready = false;
        rebuildRequested = true;
    }

    public override void Update()
    {
        if (ready && GetHips() != lastHips)
        {
            ready = false;
            rebuildRequested = true;
        }

        if (rebuildRequested && !rebuilding)
            StartCoroutine(RebuildAfterUMA());

        if (ready)
            base.Update();
    }

    public override void LateUpdate()
    {
        if (ready)
            base.LateUpdate();
    }

    private Transform GetHips()
    {
        if (umaAnimator == null ||
            umaAnimator.avatar == null ||
            !umaAnimator.avatar.isValid ||
            !umaAnimator.isHuman)
            return null;

        return umaAnimator.GetBoneTransform(HumanBodyBones.Hips);
    }

    private IEnumerator RebuildAfterUMA()
    {
        rebuilding = true;
        rebuildRequested = false;

        // Lasciamo completare le operazioni UMA del frame.
        yield return new WaitForEndOfFrame();

        while (GetHips() == null)
            yield return null;

        if (initializedOnce)
            Dispose();

        if (RebuildJointPairs())
        {
            // Ricrea il TransformAccessArray e il retargeter.
            base.Start();

            lastHips = GetHips();
            initializedOnce = true;
            ready = true;

            Debug.Log("[UMA Movement] Retargeter reinizializzato.");
        }
        else
        {
            Debug.LogError(
                "[UMA Movement] Mappatura incompleta.");
        }

        rebuilding = false;
    }

    private bool RebuildJointPairs()
    {
        ulong handle = 0;
        NativeArray<int> parentIndices = default;

        try
        {
            MSDKUtility.CreateOrUpdateHandle(Config, out handle);

            MSDKUtility.GetSkeletonInfo(
                handle,
                MSDKUtility.SkeletonType.TargetSkeleton,
                out var info);

            MSDKUtility.GetJointNames(
                handle,
                MSDKUtility.SkeletonType.TargetSkeleton,
                out var names);

            parentIndices = new NativeArray<int>(
                info.JointCount, Allocator.Temp);

            MSDKUtility.GetParentJointIndexesByRef(
                handle,
                MSDKUtility.SkeletonType.TargetSkeleton,
                ref parentIndices);

            MSDKUtilityHelper.GetRootJoint(
                handle, transform,
                out var rootIndex,
                out var rootJoint);

            if (rootJoint == null)
                return false;

            var pairs = new JointPair[info.JointCount];

            for (int i = 0; i < pairs.Length; i++)
            {
                pairs[i].Joint = i == rootIndex
                    ? rootJoint
                    : FindJoint(rootJoint, names[i]);

                if (pairs[i].Joint == null)
                {
                    Debug.LogError(
                        $"[UMA Movement] Osso mancante: {names[i]}");
                    return false;
                }
            }

            for (int i = 0; i < pairs.Length; i++)
            {
                int parent = parentIndices[i];

                pairs[i].ParentJoint =
                    parent != MSDKUtility.INVALID_JOINT_INDEX
                    ? pairs[parent].Joint
                    : null;
            }

            _jointPairs = pairs;
            return true;
        }
        finally
        {
            if (parentIndices.IsCreated)
                parentIndices.Dispose();

            if (handle != 0)
                MSDKUtility.DestroyHandle(handle);
        }
    }

    private static Transform FindJoint(Transform root, string name)
    {
        Transform partialMatch = null;
        var queue = new Queue<Transform>();
        queue.Enqueue(root);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();

            if (current.name == name)
                return current;

            if (partialMatch == null &&
                current.name.Contains(name))
                partialMatch = current;

            foreach (Transform child in current)
                queue.Enqueue(child);
        }

        return partialMatch;
    }

    public override void OnDestroy()
    {
        if (umaAvatar != null)
            umaAvatar.CharacterUpdated.RemoveListener(OnUMAUpdated);

        base.OnDestroy();
    }
}
