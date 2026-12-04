
using UnityEngine;

public class FaceTrackingDiagnostic : MonoBehaviour
{
    private OVRFaceExpressions face;

    void Start()
    {
        face = GetComponent<OVRFaceExpressions>();
    }

    void Update()
    {
        if (face == null || Time.frameCount % 120 != 0)
            return;

        Debug.Log(
            $"FACE TRACKING | " +
            $"Enabled: {face.FaceTrackingEnabled} | " +
            $"Valid: {face.ValidExpressions}"
        );


        if (!face.ValidExpressions)
            return;

        float jaw = face[
            OVRFaceExpressions.FaceExpression.JawDrop
        ];

        float smileLeft = face[
            OVRFaceExpressions.FaceExpression.LipCornerPullerL
        ];

        float smileRight = face[
            OVRFaceExpressions.FaceExpression.LipCornerPullerR
        ];

        float eyeClosedLeft = face[
    OVRFaceExpressions.FaceExpression.EyesClosedL
];

        float eyeClosedRight = face[
            OVRFaceExpressions.FaceExpression.EyesClosedR
        ];

        Debug.Log(
      $"[FACE VALUES] Jaw={jaw:F3} " +
      $"SmileL={smileLeft:F3} " +
      $"SmileR={smileRight:F3} " +
      $"EyeClosedL={eyeClosedLeft:F3} " +
      $"EyeClosedR={eyeClosedRight:F3}"
  );

    }
}
