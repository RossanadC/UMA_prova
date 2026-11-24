using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameraFlip : MonoBehaviour
{
    public Camera currCamera;

    // Start is called before the first frame update
    void Start()
    {
        if (currCamera == null)
        {
            Debug.LogWarning("No camera mirror");
            return;
        }

        Matrix4x4 mat = currCamera.projectionMatrix; 
        mat *= Matrix4x4.Scale(new Vector3(-1, 1, 1));
        currCamera.projectionMatrix = mat;
    }
    
    // Set it to true so we can watch the flipped Objects
    void OnPreRender() 
    { 
        GL.invertCulling = true; 
    } 
    
    // Set it to false again because we dont want to affect all other cammeras.
    void OnPostRender() 
    { 
        GL.invertCulling = false; 
    }
}
