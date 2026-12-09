using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class ForestLightVolume : MonoBehaviour
{
    public Shader shader;
    public Texture3D scattering;
    public Vector3 corner;
    public Vector3 extent;
    private Material effect;
    private Camera view;

    void OnEnable()
    {
        view = GetComponent<Camera>();
        view.depthTextureMode |= DepthTextureMode.Depth;
    }

    Vector3 Ray(float x, float y)
    {
        Vector3 d = view.ViewportPointToRay(new Vector3(x, y)).direction;
        return d / Vector3.Dot(d, view.transform.forward);
    }

    void OnRenderImage(RenderTexture source, RenderTexture dest)
    {
        if (!shader || !scattering || view.transform.position.z < corner.z - 30 || !SystemInfo.supports3DTextures)
        {
            Graphics.Blit(source, dest);
            return;
        }
        if (!effect) effect = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        effect.SetTexture("_Scatter", scattering);
        effect.SetVector("_Origin", view.transform.position);
        effect.SetVector("_Corner", corner);
        effect.SetVector("_Extent", extent);
        effect.SetVector("_Ray00", Ray(0, 0));
        effect.SetVector("_Ray10", Ray(1, 0));
        effect.SetVector("_Ray01", Ray(0, 1));
        effect.SetVector("_Ray11", Ray(1, 1));
        var buffer = RenderTexture.GetTemporary(Mathf.Max(1,source.width/2),Mathf.Max(1,source.height/2),0,RenderTextureFormat.ARGBHalf);
        try
        {
            buffer.filterMode = FilterMode.Bilinear;
            Graphics.Blit(source, buffer, effect, 0);
            effect.SetTexture("_Haze", buffer);
            Graphics.Blit(source, dest, effect, 1);
        }
        finally { RenderTexture.ReleaseTemporary(buffer); }
    }

    void OnDisable() { if (effect) DestroyImmediate(effect); }
}
