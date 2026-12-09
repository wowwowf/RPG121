using UnityEngine;
using RPG.Core;

/// <summary>
/// Thins the protagonist out when the camera is jammed up against his back.
///
/// The situation this exists for: he stands in the doorway or against the hut wall,
/// CameraOrbit hits the stone behind him and pulls in until it is barely a metre from
/// his chest. His back then fills the frame and the player can no longer see the thing
/// he is standing next to - the door, the window, the path ahead. Instead of pushing the
/// camera through the wall, the character goes semi-transparent: his silhouette still
/// reads, and the world behind him shows through.
///
/// It triggers on camera distance rather than on "something is between us". A blocker
/// between the lens and the character is opaque stone, so making the character
/// transparent cannot reveal him; the only thing a fade can reveal is what is *behind
/// him*. And with CameraOrbit doing its own avoidance, scenery never stays between the
/// two for long - it pulls the camera in front of it, which is precisely the moment
/// worth fading for. Distance is the honest trigger, and it is free.
///
/// The mesh is Standard-opaque to begin with, so a private copy per renderer is
/// switched to alpha-blended once at startup; only _Color.a changes afterwards.
/// Shadow casting is turned off while faded - a translucent character casting a
/// solid shadow is the one detail that gives the trick away.
/// </summary>
[DisallowMultipleComponent]
public sealed class ProtagonistVisibilityFade : MonoBehaviour
{
    [Header("What to watch")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 pivot = new Vector3(0f, 1.15f, 0f);

    [Header("Fade")]
    [SerializeField] private float fadedAlpha = 0.32f;
    [SerializeField] private float fadeSpeed = 7f;

    [Tooltip("No fade at or beyond this distance from the chest. 2.2 m is about where his shoulders start eating the frame.")]
    [SerializeField] private float clearDistance = 2.2f;

    [Tooltip("Fully faded at or inside this distance. CameraOrbit's own floor is 0.45 m, and it settles near 1.2 m against a wall.")]
    [SerializeField] private float tightDistance = 1.4f;

    [SerializeField] private bool ghostShadows = false;

    private Camera cam;
    private SkinnedMeshRenderer[] skins;
    private Material[] mats;
    private float alpha = 1f;
    private bool reported;
    private bool transparentMode;

    /// <summary>Current alpha, for probes.</summary>
    public float Alpha => alpha;

    /// <summary>Distance from the camera to the chest pivot, for probes.</summary>
    public float Distance { get; private set; }

    /// <summary>Whether the camera is currently close enough to count as blocked.</summary>
    public bool Blocked { get; private set; }

    /// <summary>
    /// Holds the alpha at a fixed value while the component stops deciding it. Used by
    /// the editor probe to shoot the same framing twice, opaque and faded.
    /// </summary>
    public void ForceAlpha(float a)
    {
        alpha = a;
        Apply(a);
    }

    private void Awake()
    {
        if (target == null)
        {
            // The controller sits on the character root, which is the parent of the
            // mesh, so this works whatever the object is tagged. A tag lookup is only
            // a fallback: this project's player is not tagged "Player".
            var cc = GetComponentInParent<CharacterController>();
            if (cc != null) target = cc.transform;
        }
        if (target == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }
        if (target == null) { Debug.LogWarning("Visibility fade has no target", this); enabled = false; return; }

        skins = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        mats = new Material[skins.Length];
        for (int i = 0; i < skins.Length; i++)
        {
            var src = skins[i].sharedMaterial;
            if (src == null) continue;
            mats[i] = new Material(src) { name = src.name + " (fade)" };
            skins[i].sharedMaterial = mats[i];
        }
        Apply(1f);

        var camNow = Camera.main;
        Debug.Log($"FADE awake target={target.name} skins={skins.Length} mats={mats.Length} cam={(camNow ? camNow.name : "null")} shader={(mats.Length > 0 && mats[0] ? mats[0].shader.name : "?")}");
    }

    private void LateUpdate()
    {
        // Camera.main is resolved here, not in Awake: the component is added from an
        // editor script, where Awake runs before the play-mode camera exists and
        // disabling there left the fade permanently off.
        if (cam == null) cam = Camera.main;
        if (cam == null || target == null)
        {
            if (!reported) { reported = true; Debug.Log($"FADE late cam={(cam ? cam.name : "null")} target={(target ? target.name : "null")}"); }
            return;
        }

        Distance = Vector3.Distance(cam.transform.position, target.position + pivot);
        Blocked = Distance < clearDistance;

        // Smooth ramp instead of a switch: at 2.2 m he is still solid, at 1.4 m he is at
        // fadedAlpha, and nothing pops when the camera creeps in against a wall.
        float want = Mathf.Lerp(fadedAlpha, 1f, Mathf.InverseLerp(tightDistance, clearDistance, Distance));
        alpha = Mathf.MoveTowards(alpha, want, fadeSpeed * Time.deltaTime);
        Apply(alpha);
    }

    private void Apply(float a)
    {
        if (mats == null) return;

        // Back to fully opaque means back to the opaque queue. Leaving the material in
        // Fade mode at alpha 1 looks identical in isolation, but it stops writing depth,
        // so grass cards and other transparent geometry start drawing over the character.
        bool wantTransparent = a < 0.999f;
        if (wantTransparent != transparentMode)
        {
            transparentMode = wantTransparent;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null) continue;
                if (wantTransparent) MakeTransparent(mats[i]);
                else MakeOpaque(mats[i]);
            }
        }

        for (int i = 0; i < mats.Length; i++)
        {
            var m = mats[i];
            if (m == null) continue;
            var c = m.color;
            c.a = a;
            m.color = c;

            if (skins[i] != null)
                skins[i].shadowCastingMode = (a > 0.99f || ghostShadows)
                    ? UnityEngine.Rendering.ShadowCastingMode.On
                    : UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    /// <summary>Standard shader, opaque -> fade mode. Same recipe Unity writes when
    /// you set Rendering Mode to "Fade" in the material inspector.</summary>
    private static void MakeTransparent(Material m)
    {
        m.SetFloat("_Mode", 3f);
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON");
        m.EnableKeyword("_ALPHABLEND_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = 3000;
        m.SetOverrideTag("RenderType", "Transparent");
    }

    /// <summary>The original state, restored as soon as he is solid again.</summary>
    private static void MakeOpaque(Material m)
    {
        m.SetFloat("_Mode", 0f);
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
        m.SetInt("_ZWrite", 1);
        m.DisableKeyword("_ALPHABLEND_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.DisableKeyword("_ALPHATEST_ON");
        m.renderQueue = 2000;
        m.SetOverrideTag("RenderType", "Opaque");
    }
}
