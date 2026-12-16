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

    private bool ready;
    private bool rebuildRequested = false;
    private bool raceSelectionCompleted;
    private string targetRace;
    private bool rebuilding;
    private bool initializedOnce;

    [Header("Experimental Retargeting")]
    [Tooltip("Neutralizes Meta's HipsScale compensation. Enable only in validated UMA configurations.")]
    [SerializeField] private bool overrideHipsScale = false;

    [Header("Multiplayer Retargeting")]
    [SerializeField] private bool compensateParentTransform = false;

    [SerializeField] private bool loadSavedPartnerForTesting = false;

    public override void Awake()
    {
        base.Awake();

        umaAvatar = GetComponent<DynamicCharacterAvatar>();
        umaAnimator = GetComponent<Animator>();

        if (umaAvatar != null)
        {
            umaAvatar.CharacterUpdated.AddListener(OnUMAUpdated);
        }
    }

    public override void Start()
    {
        StartCoroutine(PrepareSelectedAvatar());
    }

    private IEnumerator PrepareSelectedAvatar()
    {
        if (umaAvatar == null)
        {
            Debug.LogError("[UMA Movement] Avatar mancante.");
            yield break;
        }

        // Attendiamo la generazione iniziale di UMA.
        while (GetHips() == null)
        {
            umaAnimator = GetComponent<Animator>();
            yield return null;
        }

        var onlinePlayer = GetComponentInParent<UMAOnlinePlayerController>();


        if (onlinePlayer != null && !onlinePlayer.isLocalPlayer)
        {
            string definition = PartnerAppearanceStore.CurrentDefinition;

            // Recupero da disco consentito soltanto per i test.
            if (string.IsNullOrEmpty(definition) &&
                loadSavedPartnerForTesting)
            {
                if (PartnerAppearanceStore.TryLoadSaved(out string error))
                {
                    definition = PartnerAppearanceStore.CurrentDefinition;
                }
                else
                {
                    Debug.LogWarning("[UMA Partner] " + error);
                }
            }

            if (!string.IsNullOrEmpty(definition))
            {
                raceSelectionCompleted = false;
                rebuildRequested = false;

                umaAvatar.LoadAvatarDefinition(definition);

                targetRace = umaAvatar.activeRace.name;

                Debug.Log(
                    "[UMA Partner] Personalizzazione caricata. Race: " +
                    targetRace);

                umaAvatar.BuildCharacter(false);

                yield break;
            }

            Debug.LogWarning(
                "[UMA Partner] Nessuna personalizzazione disponibile.");

            targetRace = umaAvatar.activeRace.name;
        }
        else
        {
            targetRace = SelfAvatarSelection.SelectedRace;
        }


        // Fallback per i test diretti della scena.
        if (string.IsNullOrEmpty(targetRace))
        {
            targetRace = umaAvatar.activeRace.name;
        }

        Debug.Log("[UMA Movement] Race richiesta: " + targetRace);

        if (umaAvatar.activeRace.name == targetRace)
        {
            raceSelectionCompleted = true;
            rebuildRequested = true;
            yield break;
        }

        raceSelectionCompleted = false;

        if (!umaAvatar.ChangeRace(targetRace))
        {
            Debug.LogError(
                "[UMA Movement] Cambio Race fallito: " + targetRace);
        }
    }

    private void OnUMAUpdated(UMAData data)
    {
        if (initializedOnce || raceSelectionCompleted)
            return;

        if (string.IsNullOrEmpty(targetRace))
            return;

        if (umaAvatar.activeRace == null ||
            umaAvatar.activeRace.name != targetRace)
            return;

        umaAnimator = GetComponent<Animator>();

        raceSelectionCompleted = true;
        rebuildRequested = true;

        Debug.Log(
            "[UMA Movement] Avatar selezionato generato: " +
            targetRace);
    }

    public override void Update()
    {
        if (raceSelectionCompleted &&
            !initializedOnce &&
            rebuildRequested &&
            !rebuilding)
        {
            StartCoroutine(RebuildAfterUMA());
        }

        if (ready)
        {
            base.Update();
        }
    }

    private void CompensateRootTransform()
    {
        Transform playerRoot = transform.parent;

        if (playerRoot == null)
            return;

        int rootIndex = SkeletonRetargeter.RootJointIndex;
        Transform rootBone = _jointPairs[rootIndex].Joint;

        if (rootBone == null)
            return;

        Vector3 correctedPosition =
            playerRoot.InverseTransformPoint(rootBone.position);

        Quaternion correctedRotation =
            Quaternion.Inverse(playerRoot.rotation) *
            rootBone.rotation;

        rootBone.SetPositionAndRotation(
            correctedPosition,
            correctedRotation);
    }

    public override void LateUpdate()
    {
        if (!ready)
            return;

        base.LateUpdate();

        if (compensateParentTransform &&
            SkeletonRetargeter.AppliedPose)
        {
            CompensateRootTransform();
        }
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

        yield return new WaitForEndOfFrame();

        while (GetHips() == null)
            yield return null;

        if (RebuildJointPairs())
        {
            // Inizializzazione del retargeter di Meta.
            base.Start();

            if (!SkeletonRetargeter.IsInitialized)
            {
                Debug.LogError(
                    "[UMA Movement] Inizializzazione fallita.");

                ready = false;
                rebuilding = false;
                yield break;
            }

            Vector3 originalHipsScale = SkeletonRetargeter.HipsScale;
            if (overrideHipsScale)
                SkeletonRetargeter.HipsScale = Vector3.one;

            Debug.Log(
                $"[UMA Scale] Original: {originalHipsScale:F4}, " +
                $"Applied: {SkeletonRetargeter.HipsScale:F4}, " +
                $"Override: {overrideHipsScale}");

            int rootIndex = SkeletonRetargeter.RootJointIndex;

            Transform mappedRoot = _jointPairs[rootIndex].Joint;

            Debug.Log(
                $"[UMA ROOT CHECK] Index: {rootIndex}, " +
                $"Bone: {mappedRoot.name}, " +
                $"Parent: {mappedRoot.parent.name}");



            initializedOnce = true;
            ready = true;

            Debug.Log(
                "[UMA Movement] Retargeter inizializzato.");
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
            if (!MSDKUtility.CreateOrUpdateHandle(Config, out handle))
            {
                Debug.LogError("[UMA Movement] Impossibile creare il mapping dal JSON.");
                return false;
            }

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

                if (parent != MSDKUtility.INVALID_JOINT_INDEX &&
                    (parent < 0 || parent >= pairs.Length))
                {
                    Debug.LogError($"[UMA Movement] Parent index non valido: {parent}");
                    return false;
                }

                pairs[i].ParentJoint =
                    parent != MSDKUtility.INVALID_JOINT_INDEX
                    ? pairs[parent].Joint
                    : null;
            }

            if (!ValidateJointMapping(pairs))
                return false;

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

        if (partialMatch != null)
        {
            Debug.LogWarning(
                $"[UMA Mapping] Corrispondenza parziale: " +
                $"{name} -> {partialMatch.name}");
        }

        return partialMatch;
    }

    private bool ValidateJointMapping(JointPair[] pairs)
    {
        var mappedBones = new HashSet<Transform>();

        int duplicates = 0;
        int parentMismatches = 0;

        foreach (var pair in pairs)
        {
            Transform bone = pair.Joint;
            Transform parent = pair.ParentJoint;

            if (bone == null)
                continue;

            if (!mappedBones.Add(bone))
            {
                duplicates++;

                Debug.LogWarning(
                    $"[UMA Mapping] Osso duplicato: {bone.name}");
            }

            if (parent != null &&
                (bone == parent || !bone.IsChildOf(parent)))
            {
                parentMismatches++;

                Debug.LogWarning(
                    $"[UMA Mapping] Gerarchia errata: " +
                    $"{bone.name} - Parent atteso: {parent.name}");
            }
        }

        Debug.Log(
            $"[UMA Mapping] Joint totali: {pairs.Length}, " +
            $"Ossa uniche: {mappedBones.Count}, " +
            $"Duplicati: {duplicates}, " +
            $"Errori gerarchia: {parentMismatches}");

        return duplicates == 0 && parentMismatches == 0;
    }

    public override void OnDestroy()
    {
        if (umaAvatar != null)
            umaAvatar.CharacterUpdated.RemoveListener(OnUMAUpdated);

        base.OnDestroy();
    }
}
