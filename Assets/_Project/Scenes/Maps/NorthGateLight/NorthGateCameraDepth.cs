using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class NorthGateCameraDepth : MonoBehaviour
{
    void OnEnable() { GetComponent<Camera>().depthTextureMode |= DepthTextureMode.Depth; }
}
