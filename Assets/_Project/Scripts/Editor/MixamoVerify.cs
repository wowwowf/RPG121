using System.Text;
using UnityEditor;
using UnityEngine;

// Verification only: reads back what the importer actually produced, so "bake into pose"
// is a measured fact instead of a hope. Prints clip length, loop flag and the residual
// hips XZ travel that would leak out of the capsule if baking had not been applied.
public static class MixamoVerify
{
    public static void Run()
    {
        var sb = new StringBuilder("\n[MixamoVerify] ===== clips =====");
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_Project/Art/Animations/Mixamo" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.ToLowerInvariant().EndsWith(".fbx")) continue;

            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (var a in assets)
            {
                if (a is not AnimationClip clip || clip.name.StartsWith("__preview")) continue;
                var settings = AnimationUtility.GetAnimationClipSettings(clip);

                float x0 = 0, x1 = 0, z0 = 0, z1 = 0;
                bool hasX = false, hasZ = false;
                foreach (var b in AnimationUtility.GetCurveBindings(clip))
                {
                    if (b.path != "mixamorig:Hips") continue;
                    if (b.propertyName == "m_LocalPosition.x")
                    {
                        var c = AnimationUtility.GetEditorCurve(clip, b);
                        x0 = c.keys[0].value; x1 = c.keys[c.length - 1].value; hasX = true;
                    }
                    if (b.propertyName == "m_LocalPosition.z")
                    {
                        var c = AnimationUtility.GetEditorCurve(clip, b);
                        z0 = c.keys[0].value; z1 = c.keys[c.length - 1].value; hasZ = true;
                    }
                }

                sb.AppendLine($"\n  {clip.name,-22} len={clip.length:F3}s  loop={settings.loopTime,-5} human={clip.isHumanMotion,-5} " +
                              $"hipsDX={(hasX ? (x1 - x0) * 1000 : 0):F1}mm hipsDZ={(hasZ ? (z1 - z0) * 1000 : 0):F1}mm");
            }
        }
        Debug.Log(sb.ToString());
    }
}
