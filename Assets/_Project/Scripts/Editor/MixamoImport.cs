using System.IO;
using UnityEditor;
using UnityEngine;

// Normalises the Mixamo locomotion pack so the clips drop straight into
// Protagonist_Locomotion.controller.
//
// Rig type: Humanoid. This is not a style choice. The hero FBX is already imported as
// Humanoid (animationType: 3), and a Humanoid Avatar only accepts Humanoid clips - import
// these as Generic and the Animator silently refuses them. Humanoid also retargets by bone
// length, so X Bot's 1.9 m proportions drive the hero's ~1.0-unit rig without stretching.
//
// Root motion: applyRootMotion stays false on the Animator. In Humanoid mode Unity extracts
// travel into the root-motion channel instead of leaving it on the hips, so with root motion
// off the character walks in place and the CharacterController owns the displacement.
// That is also why nothing is hand-flattened here - doing that under Generic was a dead end.
//
// loopTime: only the two steady gaits. Start / Stop / Turn are one-shots; looping them makes
// the character moonwalk during a blend.
public static class MixamoImport
{
    private const string Folder = "Assets/_Project/Art/Animations/Mixamo";

    public static void Run()
    {
        int touched = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!path.ToLowerInvariant().EndsWith(".fbx")) continue;
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer) continue;

            string file = Path.GetFileNameWithoutExtension(path);        // "X Bot@Walking Turn 180"
            string clipName = file.Contains("@") ? file.Split('@')[1] : file;
            bool loop = (clipName == "Walking" || clipName == "Running");

            importer.animationType = ModelImporterAnimationType.Human;
            importer.importAnimation = true;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;

            var clips = importer.defaultClipAnimations;
            if (clips.Length == 0) continue;

            for (int i = 0; i < clips.Length; i++)
            {
                var c = clips[i];
                c.name = clips.Length == 1 ? clipName : clipName + " " + i;
                c.loopTime = loop;
                c.loopPose = loop;
                clips[i] = c;
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
            touched++;
            Debug.Log($"[MixamoImport] {clipName}  loop={loop}");
        }

        AssetDatabase.Refresh();
        Debug.Log($"[MixamoImport] done, {touched} file(s)");
    }
}
