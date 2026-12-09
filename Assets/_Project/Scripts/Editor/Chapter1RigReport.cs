using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Reads the protagonist rig as it actually is in the scene: bone transforms, the
/// Animator's humanoid mapping, the clips and their cycle lengths, and the
/// materials on the skinned mesh. Everything the foot IK and the cadence loop need
/// to be written against real numbers instead of assumed ones.
///
/// Run: -executeMethod Chapter1RigReport.Run
/// </summary>
public static class Chapter1RigReport
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";

    public static void Run()
    {
        EditorSceneManager.OpenScene(ScenePath);
        var sb = new StringBuilder("RIG\n");

        var player = GameObject.Find("TestPlayer") ?? GameObject.FindGameObjectWithTag("Player");
        if (!player) { Debug.LogError("RIG no player"); EditorApplication.Exit(1); return; }
        sb.AppendLine($"player '{player.name}' pos {player.transform.position.ToString("F3")} rot {player.transform.eulerAngles.ToString("F1")} scale {player.transform.localScale.ToString("F3")}");

        var cc = player.GetComponent<CharacterController>();
        if (cc)
            sb.AppendLine($"  CharacterController h={cc.height:F3} r={cc.radius:F3} centre={cc.center.ToString("F3")} skin={cc.skinWidth:F3} stepOffset={cc.stepOffset:F2} slope={cc.slopeLimit:F1}");

        Dump(player.transform, 0, sb);

        var anim = player.GetComponentInChildren<Animator>();
        if (!anim) { sb.AppendLine("  NO ANIMATOR"); Debug.Log(sb.ToString()); EditorApplication.Exit(0); return; }
        sb.AppendLine($"  animator '{anim.name}' human={anim.isHuman} avatar={(anim.avatar ? anim.avatar.name : "-")} " +
                      $"controller={(anim.runtimeAnimatorController ? anim.runtimeAnimatorController.name : "-")} " +
                      $"applyRootMotion={anim.applyRootMotion} updateMode={anim.updateMode} culling={anim.cullingMode}");


        foreach (var bone in new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest,
                                     HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot,
                                     HumanBodyBones.LeftToes, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg,
                                     HumanBodyBones.RightFoot, HumanBodyBones.RightToes })
        {
            var b = anim.GetBoneTransform(bone);
            if (b == null) { sb.AppendLine($"  {bone}: MISSING"); continue; }
            sb.AppendLine($"  {bone}: '{b.name}' localPos {b.localPosition.ToString("F4")} worldY {b.position.y:F4} " +
                          $"worldPos {b.position.ToString("F3")}");
        }

        // leg segment lengths, in world units (the model may be scaled)
        var lu = anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        var ll = anim.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
        var lf = anim.GetBoneTransform(HumanBodyBones.LeftFoot);
        if (lu && ll && lf)
        {
            sb.AppendLine($"  leg lengths: thigh {Vector3.Distance(lu.position, ll.position):F4} shin {Vector3.Distance(ll.position, lf.position):F4} " +
                          $"hipToAnkle {Vector3.Distance(lu.position, lf.position):F4}");
            sb.AppendLine($"  ground to ankle (rest pose, hips worldY {anim.GetBoneTransform(HumanBodyBones.Hips).position.y:F3}): " +
                          $"{lf.position.y - transform0Y(player):F4}");
        }

        foreach (var smr in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            sb.AppendLine($"  SMR '{smr.name}' root={(smr.rootBone ? smr.rootBone.name : "-")} bounds={smr.bounds.size.ToString("F3")}");
            foreach (var m in smr.sharedMaterials)
                sb.AppendLine($"    mat '{(m ? m.name : "null")}' shader '{(m ? m.shader.name : "-")}' " +
                              $"renderQueue={(m ? m.renderQueue : 0)}");
        }

        var rac = anim.runtimeAnimatorController;
        if (rac)
        {
            foreach (var c in rac.animationClips)
            {
                float len = c.length;
                sb.AppendLine($"  clip '{c.name}' len={len:F3}s loop={c.isLooping} " +
                              $"avgSpeed={c.averageSpeed.ToString("F3")} appFR={c.apparentSpeed:F3} " +
                              $"events={c.events.Length} rootCurves={(c.hasRootCurves ? "yes" : "no")} " +
                              $"muscle={(c.hasGenericRootTransform ? "g" : "-")}{(c.hasMotionCurves ? "m" : "-")}");
                // how far the hips travel horizontally over the cycle (proxy for stride)
                float travelled = 0f;
                if (c.hasRootCurves || true)
                {
                    try
                    {
                        var bindings = AnimationUtility.GetCurveBindings(c);
                        foreach (var b in bindings)
                        {
                            if (b.type != typeof(Transform)) continue;
                            if (b.propertyName != "m_LocalPosition.x" && b.propertyName != "m_LocalPosition.z") continue;
                            var curve = AnimationUtility.GetEditorCurve(c, b);
                            if (curve == null) continue;
                            sb.AppendLine($"    root curve {b.path}.{b.propertyName} {curve.Evaluate(0f):F4} -> {curve.Evaluate(len):F4}");
                        }
                    }
                    catch { }
                }
                sb.AppendLine($"    stride proxy {travelled:F3}");
            }
        }

        var ctrl = player.GetComponents<MonoBehaviour>();
        foreach (var m in ctrl)
            sb.AppendLine($"  component {m.GetType().Name} enabled={m.enabled}");

        Debug.Log(sb.ToString());
        System.IO.File.WriteAllText(System.IO.Path.GetFullPath(
            System.IO.Path.Combine(Application.dataPath, "../../reports/rig.txt")), sb.ToString());
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static float transform0Y(GameObject p) => p.transform.position.y;

    static int Depth(Transform t, Transform root)
    {
        int d = 0;
        while (t && t != root) { d++; t = t.parent; }
        return d;
    }

    static void Dump(Transform t, int depth, StringBuilder sb)
    {
        sb.AppendLine($"  {new string(' ', depth * 2)}{t.name} ({t.GetType().Name}) local {t.localPosition.ToString("F3")}" +
                      (t.GetComponent<Animator>() ? "  [Animator]" : "") +
                      (t.GetComponent<SkinnedMeshRenderer>() ? "  [SMR]" : "") +
                      (t.GetComponent<CharacterController>() ? "  [CC]" : "") +
                      (t.GetComponent<ProtagonistMoveAnimation>() ? "  [MoveAnim]" : ""));
        foreach (Transform c in t) Dump(c, depth + 1, sb);
    }
}
