using System;
using System.Collections.Generic;
using UMA;
using UnityEngine;

// Quest Pro facial expressions -> UMA 3 Dynamic Expression Player.
// This intentionally does NOT drive head, neck, hands or eye gaze.
public sealed class UMAFaceTrackingDriver : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private OVRFaceExpressions faceTracking;
    [SerializeField] private DynamicExpressionPlayer expressionPlayer;

    [Header("Enabled regions")]
    [SerializeField] private bool driveJaw = true;
    [SerializeField] private bool driveSmile = true;
    [SerializeField] private bool driveBrows = true;
    [SerializeField] private bool driveEyelids = true;
    [SerializeField] private bool driveLips = true;
    [SerializeField] private bool driveCheeksAndNose = true;
    [SerializeField] private bool driveTongue = false;

    [Header("Intensity - neutral UMA value is 0.5")]
    [Range(0f, 2f)] [SerializeField] private float jawSensitivity = 1f;
    [Range(0.5f, 1f)] [SerializeField] private float maxSmileUMA = 0.8f;
    [Range(0f, 0.5f)] [SerializeField] private float maxFrownUMA = 0.3f;
    [Range(0.5f, 1f)] [SerializeField] private float maxBrowUpUMA = 0.75f;
    [Range(0f, 0.5f)] [SerializeField] private float minBrowDownUMA = 0.15f;
    [Range(0f, 0.5f)] [SerializeField] private float minEyeClosedUMA = 0f;
    [Range(0.5f, 1f)] [SerializeField] private float maxEyeWideUMA = 0.65f;
    [Range(0f, 0.5f)] [SerializeField] private float subtleNegativeUMA = 0.35f;
    [Range(0.5f, 1f)] [SerializeField] private float subtlePositiveUMA = 0.7f;

    [Header("Expressiveness - tuning")]
    [Range(1f, 3f)] [SerializeField] private float smileInputGain = 1.5f;
    [Range(1f, 4f)] [SerializeField] private float browInputGain = 2.2f;
    [Range(0f, 1f)] [SerializeField] private float browLowerPriority = 0.75f;
    [Range(0f, 1f)] [SerializeField] private float smileToCheek = 0.4f;
    [Range(0f, 0.2f)] [SerializeField] private float smileToEyelid = 0.06f;
    [Range(0f, 1f)] [SerializeField] private float cheekInputGain = 1.4f;

    [Header("Diagnostics")]
    [SerializeField] private bool debugJawEverySecond;
    [SerializeField] private bool debugBrowsEverySecond;

    private readonly Dictionary<string, OVRFaceExpressions.FaceExpression> enumCache =
        new Dictionary<string, OVRFaceExpressions.FaceExpression>();
    private readonly HashSet<string> missingEnums = new HashSet<string>();
    private float nextLog;
    private float nextBrowLog;
    private readonly Dictionary<string, float> latestExpressions = new Dictionary<string, float>();
    public IReadOnlyDictionary<string, float> LatestExpressions =>
        latestExpressions;

    private void Awake()
    {
        if (expressionPlayer == null)
            expressionPlayer = GetComponent<DynamicExpressionPlayer>();
    }

    private bool Read(string metaName, out float value)
    {
        value = 0f;
        if (faceTracking == null) return false;
        if (missingEnums.Contains(metaName)) return false;
        if (!enumCache.TryGetValue(metaName, out var expression))
        {
            if (!Enum.TryParse(metaName, out expression) ||
                !Enum.IsDefined(typeof(OVRFaceExpressions.FaceExpression), expression))
            {
                missingEnums.Add(metaName);
                Debug.LogWarning($"[UMAFaceTracking] Meta expression not found: {metaName}", this);
                return false;
            }
            enumCache.Add(metaName, expression);
        }
        if (!faceTracking.TryGetFaceExpressionWeight(expression, out value)) return false;
        value = Mathf.Clamp01(value);
        return true;
    }

    private float Weight(string name) => Read(name, out float value) ? value : 0f;


    private void Set(string umaChannel, float value, bool hasSignal)
    {
        if (hasSignal)
        {
            float clampedValue = Mathf.Clamp01(value);

            latestExpressions[umaChannel] = clampedValue;

            expressionPlayer.SetExpression(
                umaChannel,
                clampedValue,
                ExpressionSource.Manual);
        }
        else
        {
            latestExpressions[umaChannel] = -1f;

            expressionPlayer.ResetExpression(
                umaChannel,
                ExpressionSource.Manual);
        }
    }


    private void Positive(string channel, string source, float maximum)
    {
        bool ok = Read(source, out float weight);
        Set(channel, Mathf.Lerp(0.5f, maximum, weight), ok);
    }

    private void Signed(string channel, string positiveSource, string negativeSource,
        float positiveMaximum, float negativeMinimum)
    {
        bool posOk = Read(positiveSource, out float pos);
        bool negOk = Read(negativeSource, out float neg);
        float value = 0.5f + pos * (positiveMaximum - 0.5f)
                          - neg * (0.5f - negativeMinimum);
        Set(channel, value, posOk || negOk);
    }

    private void Update()
    {
        if (expressionPlayer == null || faceTracking == null) return;

        // Jaw, with the already tested 0.5 (neutral) -> 1.0 (open) mapping.
        if (driveJaw)
        {
            bool validJaw = Read("JawDrop", out float jaw);
            Set("jawOpen_Close", 0.5f + 0.5f * Mathf.Clamp01(jaw * jawSensitivity), validJaw);
            Positive("jawForward_Back", "JawThrust", subtlePositiveUMA);
            Signed("jawLeft_Right", "JawSidewaysRight", "JawSidewaysLeft",
                subtlePositiveUMA, subtleNegativeUMA);
            if (debugJawEverySecond && validJaw && Time.time >= nextLog)
            {
                Debug.Log($"[UMAFaceTracking] JawDrop: {jaw:F2}", this);
                nextLog = Time.time + 1f;
            }
        }
        else Reset("jawOpen_Close", "jawForward_Back", "jawLeft_Right");

        // Smile and frown are separate signals for each side.
        if (driveSmile)
        {
            Smile("leftMouthSmile_Frown", "LipCornerPullerL", "LipCornerDepressorL");
            Smile("rightMouthSmile_Frown", "LipCornerPullerR", "LipCornerDepressorR");
        }
        else Reset("leftMouthSmile_Frown", "rightMouthSmile_Frown");

        if (driveBrows)
        {
            Brow("leftBrowUp_Down", "InnerBrowRaiserL", "OuterBrowRaiserL", "BrowLowererL");
            Brow("rightBrowUp_Down", "InnerBrowRaiserR", "OuterBrowRaiserR", "BrowLowererR");
            MidBrow();
        }
        else Reset("leftBrowUp_Down", "rightBrowUp_Down", "midBrowUp_Down");

        // EyesClosed controls eyelids, NOT the orientation of the eyeballs.
        if (driveEyelids)
        {
            Eyelid("leftEyeOpen_Close", "UpperLidRaiserL", "EyesClosedL", "CheekRaiserL", "LipCornerPullerL");
            Eyelid("rightEyeOpen_Close", "UpperLidRaiserR", "EyesClosedR", "CheekRaiserR", "LipCornerPullerR");
        }
        else Reset("leftEyeOpen_Close", "rightEyeOpen_Close");

        if (driveLips)
        {
            // Approximate UMA channels: adjust direction/amplitude after seeing the model.
            LipPucker();
            Signed("mouthLeft_Right", "MouthRight", "MouthLeft",
                subtlePositiveUMA, subtleNegativeUMA);
            Positive("leftUpperLipUp_Down", "UpperLipRaiserL", subtlePositiveUMA);
            Positive("rightUpperLipUp_Down", "UpperLipRaiserR", subtlePositiveUMA);
            Signed("leftLowerLipUp_Down", "ChinRaiserB", "LowerLipDepressorL",
                subtlePositiveUMA, subtleNegativeUMA);
            Signed("rightLowerLipUp_Down", "ChinRaiserB", "LowerLipDepressorR",
                subtlePositiveUMA, subtleNegativeUMA);
        }
        else Reset("mouthNarrow_Pucker", "mouthLeft_Right", "leftUpperLipUp_Down",
                   "rightUpperLipUp_Down", "leftLowerLipUp_Down", "rightLowerLipUp_Down");

        if (driveCheeksAndNose)
        {
            Cheek("leftCheekPuff_Squint", "CheekPuffL", "CheekRaiserL", "LipCornerPullerL");
            Cheek("rightCheekPuff_Squint", "CheekPuffR", "CheekRaiserR", "LipCornerPullerR");
            bool l = Read("NoseWrinklerL", out float lv);
            bool r = Read("NoseWrinklerR", out float rv);
            Set("noseSneer", Mathf.Lerp(0.5f, subtlePositiveUMA, Mathf.Max(lv, rv)), l || r);
        }
        else Reset("leftCheekPuff_Squint", "rightCheekPuff_Squint", "noseSneer");

        if (driveTongue) Positive("tongueOut", "TongueOut", subtlePositiveUMA);
        else Reset("tongueOut");
    }

    private void Smile(string channel, string puller, string depressor)
    {
        bool pullOk = Read(puller, out float pull);
        bool downOk = Read(depressor, out float down);
        float value = 0.5f + Mathf.Clamp01(pull * smileInputGain) * (maxSmileUMA - 0.5f)
                         - down * (0.5f - maxFrownUMA);
        Set(channel, value, pullOk || downOk);
    }

    private void Cheek(string channel, string puffSource, string raiserSource, string smileSource)
    {
        bool puffOk = Read(puffSource, out float puff);
        bool raiseOk = Read(raiserSource, out float raiser);
        bool smileOk = Read(smileSource, out float smile);
        // Mild smile-linked cheek lift complements rather than replaces tracked cheek movement.
        float lift = Mathf.Clamp01(Mathf.Max(raiser * cheekInputGain, smile * smileToCheek));
        float value = 0.5f + puff * (subtlePositiveUMA - 0.5f)
                         - lift * (0.5f - subtleNegativeUMA);
        Set(channel, value, puffOk || raiseOk || smileOk);
    }

    private void Eyelid(string channel, string openSource, string closeSource,
        string cheekSource, string smileSource)
    {
        bool openOk = Read(openSource, out float open);
        bool closeOk = Read(closeSource, out float close);
        bool cheekOk = Read(cheekSource, out float cheek);
        bool smileOk = Read(smileSource, out float smile);
        // Actual blinking dominates; smiling contributes at most a subtle squint.
        float closeAmount = close * (0.5f - minEyeClosedUMA);
        float smileSquint = Mathf.Max(cheek, smile * smileToCheek) * smileToEyelid;
        float value = 0.5f + open * (maxEyeWideUMA - 0.5f)
                         - Mathf.Max(closeAmount, smileSquint);
        Set(channel, value, openOk || closeOk || cheekOk || smileOk);
    }

    // Lowering the brow should not be cancelled by small simultaneous raising signals.
    // These controls still reproduce tracked motions, not a pre-made "angry" pose.
    private float BrowUMA(float raising, float lowering)
    {
        float raise = Mathf.Clamp01(raising * browInputGain);
        float lower = Mathf.Clamp01(lowering * browInputGain);
        float downDominance = Mathf.SmoothStep(0f, 1f, lower) * browLowerPriority;
        // As lowering becomes dominant, suppress the conflicting raised-brow contribution.
        float upContribution = raise * (1f - downDominance);
        float value = 0.5f
                    + upContribution * (maxBrowUpUMA - 0.5f)
                    - lower * (0.5f - minBrowDownUMA);
        return Mathf.Clamp01(value);
    }

    private void MidBrow()
    {
        bool leftUp = Read("InnerBrowRaiserL", out float lUp);
        bool rightUp = Read("InnerBrowRaiserR", out float rUp);
        bool leftDown = Read("BrowLowererL", out float lDown);
        bool rightDown = Read("BrowLowererR", out float rDown);
        float up = (lUp + rUp) * 0.5f;
        float down = (lDown + rDown) * 0.5f;
        Set("midBrowUp_Down", BrowUMA(up, down),
            leftUp || rightUp || leftDown || rightDown);
        if (debugBrowsEverySecond && Time.time >= nextBrowLog)
        {
            Debug.Log($"[UMAFaceTracking] InnerBrowUp={up:F2}, BrowLowerer={down:F2}, UMA midBrow={BrowUMA(up, down):F2}", this);
            nextBrowLog = Time.time + 1f;
        }
    }

    private void Brow(string channel, string inner, string outer, string lower)
    {
        bool innerOk = Read(inner, out float innerValue);
        bool outerOk = Read(outer, out float outerValue);
        bool lowerOk = Read(lower, out float lowerValue);
        float rise = Mathf.Max(innerValue, outerValue);
        Set(channel, BrowUMA(rise, lowerValue), innerOk || outerOk || lowerOk);
    }

    private void LipPucker()
    {
        bool l = Read("LipPuckerL", out float a);
        bool r = Read("LipPuckerR", out float b);
        bool sL = Read("LipStretcherL", out float c);
        bool sR = Read("LipStretcherR", out float d);
        float pucker = Mathf.Max(a, b);
        float stretch = Mathf.Max(c, d);
        Set("mouthNarrow_Pucker", 0.5f + pucker * (subtlePositiveUMA - 0.5f)
            - stretch * (0.5f - subtleNegativeUMA), l || r || sL || sR);
    }


    private void Reset(params string[] channels)
    {
        foreach (string channel in channels)
        {
            latestExpressions[channel] = -1f;

            if (expressionPlayer != null)
            {
                expressionPlayer.ResetExpression(
                    channel,
                    ExpressionSource.Manual);
            }
        }
    }


    private void OnDisable()
    {
        Reset("jawOpen_Close", "jawForward_Back", "jawLeft_Right",
              "leftMouthSmile_Frown", "rightMouthSmile_Frown",
              "leftBrowUp_Down", "rightBrowUp_Down", "midBrowUp_Down",
              "leftEyeOpen_Close", "rightEyeOpen_Close",
              "mouthNarrow_Pucker", "mouthLeft_Right",
              "leftUpperLipUp_Down", "rightUpperLipUp_Down",
              "leftLowerLipUp_Down", "rightLowerLipUp_Down",
              "leftCheekPuff_Squint", "rightCheekPuff_Squint",
              "noseSneer", "tongueOut");
    }
}
