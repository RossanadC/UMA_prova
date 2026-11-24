
using UnityEngine;

public class UMABlendShapeDiagnostic : MonoBehaviour
{
    [ContextMenu("Print All BlendShapes")]
    public void PrintAllBlendShapes()
    {
        var renderers =
            GetComponentsInChildren<SkinnedMeshRenderer>(true);

        Debug.Log($"Trovati {renderers.Length} SkinnedMeshRenderer.");

        foreach (var renderer in renderers)
        {
            Mesh mesh = renderer.sharedMesh;

            if (mesh == null)
                continue;

            Debug.Log(
                $"Oggetto: {renderer.gameObject.name} | " +
                $"Mesh: {mesh.name} | " +
                $"BlendShapes: {mesh.blendShapeCount}"
            );

            for (int i = 0; i < mesh.blendShapeCount; i++)
            {
                Debug.Log($"  [{i}] {mesh.GetBlendShapeName(i)}");
            }
        }
    }
}
