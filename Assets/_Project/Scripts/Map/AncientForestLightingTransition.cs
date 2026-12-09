using UnityEngine;

public sealed class AncientForestLightingTransition : MonoBehaviour
{
    [SerializeField] private Light sunlight;
    [SerializeField] private float transitionStartZ = 98f;
    [SerializeField] private float transitionEndZ = 163f;
    [SerializeField] private Color northSun = new Color(0.76f, 0.85f, 1f);
    [SerializeField, Range(0.1f, 1f)] private float northSunMultiplier = 0.58f;
    [SerializeField] private Color northFog = new Color(0.46f, 0.54f, 0.55f);
    [SerializeField, Min(0f)] private float northFogDensity = 0.025f;

    private Color originalSun, originalFog;
    private float originalIntensity, originalDensity;
    private FogMode originalFogMode;
    private bool originalFogEnabled;
    private bool captured;

    private void OnEnable()
    {
        if (sunlight == null)
            return;

        originalSun = sunlight.color;
        originalIntensity = sunlight.intensity;
        originalFog = RenderSettings.fogColor;
        originalFogMode = RenderSettings.fogMode;
        originalDensity = RenderSettings.fogDensity;
        originalFogEnabled = RenderSettings.fog;
        captured = true;
    }

    private void LateUpdate()
    {
        if (!captured || sunlight == null)
            return;

        float progress = Mathf.SmoothStep(0f, 1f,
            Mathf.InverseLerp(transitionStartZ, transitionEndZ, transform.position.z));
        sunlight.color = Color.Lerp(originalSun, northSun, progress);
        sunlight.intensity = originalIntensity * Mathf.Lerp(1f, northSunMultiplier, progress);
        RenderSettings.fog = originalFogEnabled || progress > 0.001f;
        RenderSettings.fogMode = progress > 0.001f ? FogMode.ExponentialSquared : originalFogMode;
        RenderSettings.fogColor = Color.Lerp(originalFog, northFog, progress);
        RenderSettings.fogDensity = Mathf.Lerp(originalFogEnabled ? originalDensity : 0f,
            northFogDensity, progress);
    }

    private void OnDisable()
    {
        if (!captured)
            return;

        if (sunlight != null)
        {
            sunlight.color = originalSun;
            sunlight.intensity = originalIntensity;
        }
        RenderSettings.fog = originalFogEnabled;
        RenderSettings.fogMode = originalFogMode;
        RenderSettings.fogColor = originalFog;
        RenderSettings.fogDensity = originalDensity;
        captured = false;
    }
}
