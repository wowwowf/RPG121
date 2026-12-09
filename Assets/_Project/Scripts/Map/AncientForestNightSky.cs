using UnityEngine;

public sealed class AncientForestNightSky : MonoBehaviour
{
    [SerializeField] private float startZ = 98f;
    [SerializeField] private float endZ = 163f;
    [SerializeField, Range(0.01f, 1f)] private float nightExposure = 0.11f;
    [SerializeField] private Color nightTint = new Color(0.26f, 0.40f, 0.68f);

    private static readonly int Exposure = Shader.PropertyToID("_Exposure");
    private static readonly int SkyTint = Shader.PropertyToID("_SkyTint");
    private static readonly int Tint = Shader.PropertyToID("_Tint");
    private static readonly int SunSize = Shader.PropertyToID("_SunSize");
    private Material originalSky;
    private Material runtimeSky;
    private float exposure, sunSize, ambient, reflections;
    private int tintProperty;
    private Color tint;

    private void OnEnable()
    {
        originalSky = RenderSettings.skybox;
        if (originalSky == null || !originalSky.HasProperty(Exposure))
        {
            Debug.LogWarning("Ancient Forest 夜色需要带 Exposure 的天空盒材质。", this);
            return;
        }

        runtimeSky = new Material(originalSky) { hideFlags = HideFlags.DontSave };
        exposure = originalSky.GetFloat(Exposure);
        tintProperty = originalSky.HasProperty(SkyTint) ? SkyTint : Tint;
        if (originalSky.HasProperty(tintProperty)) tint = originalSky.GetColor(tintProperty);
        if (originalSky.HasProperty(SunSize)) sunSize = originalSky.GetFloat(SunSize);
        ambient = RenderSettings.ambientIntensity;
        reflections = RenderSettings.reflectionIntensity;
        RenderSettings.skybox = runtimeSky;
    }

    private void LateUpdate()
    {
        if (runtimeSky == null) return;
        float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(startZ, endZ, transform.position.z));
        runtimeSky.SetFloat(Exposure, exposure * Mathf.Lerp(1f, nightExposure, blend));
        if (runtimeSky.HasProperty(tintProperty))
            runtimeSky.SetColor(tintProperty, Color.Lerp(tint, nightTint, blend));
        if (runtimeSky.HasProperty(SunSize))
            runtimeSky.SetFloat(SunSize, Mathf.Lerp(sunSize, 0f, blend));
        RenderSettings.ambientIntensity = ambient * Mathf.Lerp(1f, 0.32f, blend);
        RenderSettings.reflectionIntensity = reflections * Mathf.Lerp(1f, 0.48f, blend);
    }

    private void OnDisable()
    {
        if (runtimeSky == null) return;
        if (RenderSettings.skybox == runtimeSky) RenderSettings.skybox = originalSky;
        RenderSettings.ambientIntensity = ambient;
        RenderSettings.reflectionIntensity = reflections;
        Destroy(runtimeSky);
        runtimeSky = null;
    }
}
