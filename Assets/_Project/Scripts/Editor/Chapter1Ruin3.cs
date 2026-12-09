using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Fourth pass over the ruin. Replaces the Tripo "StoneHut" mesh - which is a
/// solid pile with a doorway-shaped recess, not a building - with the packed-stone
/// hut from work/tools/build_hut.py, then gives it box collision, moves the table
/// and the light to the new room, and sizes the player's capsule to the character.
/// Safe to re-run: everything it owns is rebuilt from scratch.
/// </summary>
public static class Chapter1Ruin3
{
    const string ScenePath = "Assets/_Project/Scenes/Maps/NorthGateSanctum/NorthGate_Sanctum.unity";
    const string Chapter = "Assets/_Project/Scenes/Maps/NorthGateSanctum/Chapter1/";
    const string Models = "Assets/_Project/Art/Models/Chapter1/";

    // --- the built hut, in metres, matching work/tools/build_hut.py ----------
    // Third pass, and the brief changed: this is not a ruin. It is the place the
    // register is kept - remote, hard to reach, still kept up - so the walls are
    // coursed and the roof closes. 5.86 x 4.46 inside, ceiling at 3.40, and a
    // corbelled roof stepping in over three courses to a paved crown with one
    // built skylight above the table.
    const float W = 7.30f;            // outer width  (local X)
    const float D = 5.90f;            // outer depth  (local Z, +Z is the doorway)
    const float T = 0.72f;            // wall thickness
    const float WALL_TOP = 3.40f;     // wall head, where both pitches start
    const float RIDGE = 4.85f;        // ridge above the wall head
    const float ROOF_PLATE = 4.72f;   // soffit of the skylight, just under the ridge
    const float TOP = 5.03f;          // top of the ridge stones (collider only)
    const float EAVE = 0.30f;         // how far the slabs overhang
    const float ROOF = WALL_TOP;
    const float DOOR_X0 = -2.15f, DOOR_X1 = -0.55f, DOOR_Z = 2.50f;
    const float SKY_X = 0.31f, SKY_Z0 = -0.52f, SKY_Z1 = 0.12f;
    const float TABLE_TOP = 0.93f;

    static Transform group;

    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var hut = GameObject.Find("Chapter1 StoneHut");
        if (!hut) { Debug.LogError("RUIN3 no hut"); EditorApplication.Exit(1); return; }

        var terrain = Terrain.activeTerrain;
        if (!terrain) { Debug.LogError("RUIN3 no terrain"); EditorApplication.Exit(1); return; }

        // ---- ground: the floor is flat, so it has to clear the highest point --
        float top = -9999f, bottom = 9999f;
        for (int i = -3; i <= 3; i++)
            for (int j = -3; j <= 3; j++)
            {
                float x = 124.8f + i * (W / 6.0f);
                float z = 186.9f + j * (D / 6.0f);
                float h = terrain.SampleHeight(new Vector3(x, 0f, z)) + terrain.transform.position.y;
                top = Mathf.Max(top, h);
                bottom = Mathf.Min(bottom, h);
            }
        Debug.Log($"RUIN3 terrain under footprint {bottom:F2}..{top:F2}");

        hut.transform.position = new Vector3(124.8f, top + 0.03f, 186.9f);
        hut.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        hut.transform.localScale = Vector3.one;

        // ---- material -------------------------------------------------------
        var mat = Rubble();
        foreach (var r in hut.GetComponentsInChildren<Renderer>(true))
        {
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
        }

        // ---- the original ruin is still solid --------------------------------
        // The first pass hid these by switching their renderers off, so they went
        // invisible but kept their colliders: an unseen wall stood in the doorway.
        foreach (var n in new[] { "Remains of the letter house", "Daylight register - old stone table" })
        {
            int off = 0;
            foreach (var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go.name != n || !go.scene.IsValid()) continue;
                foreach (var c in go.GetComponentsInChildren<Collider>(true))
                {
                    if (c.enabled) { c.enabled = false; off++; }
                }
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }
            Debug.Log($"RUIN3 retired '{n}' colliders={off}");
        }

        // ---- where is the doorway, really? -----------------------------------
        // The FBX round trip flips local X (Blender +X arrives as Unity -X), so the
        // door is not where the build script's numbers say it is. Rather than trust
        // a sign, walk a probe along the front face of the real mesh and find the
        // gap. Everything below is then placed from the answer.
        foreach (var c in hut.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        var probed = ProbeDoor(hut, out float doorA, out float doorB);
        Debug.Log($"RUIN3 doorway probe ok={probed} span x {doorA:F2}..{doorB:F2}");
        if (doorA > doorB) { float tmp = doorA; doorA = doorB; doorB = tmp; }
        bool doorFound = doorB - doorA > 0.9f && doorB - doorA < 2.6f;
        if (!doorFound) { doorA = -1.75f; doorB = -0.05f; Debug.LogWarning("RUIN3 doorway not found, using the build numbers"); }
        float doorCx = (doorA + doorB) * 0.5f;

        // ---- collision: boxes, not the mesh, so the doorway is unambiguous ---
        // Every earlier run left its own "Collision" group behind, so by now the
        // hut carried fourteen sets of walls on top of each other. Clear the
        // generated children first; anything with a Renderer is the mesh itself.
        PurgeGenerated(hut.transform);

        var col = new GameObject("Collision").transform;
        col.SetParent(hut.transform, false);
        float wh = WALL_TOP + 0.04f;
        // floor
        Box(col, "floor", new Vector3(0f, -0.20f, 0f), new Vector3(W, 0.40f, D));
        // back and sides
        Box(col, "wall back", new Vector3(0f, wh * 0.5f, -(D / 2f - T / 2f)), new Vector3(W, wh, T));
        Box(col, "wall left", new Vector3(-(W / 2f - T / 2f), wh * 0.5f, 0f), new Vector3(T, wh, D));
        Box(col, "wall right", new Vector3(W / 2f - T / 2f, wh * 0.5f, 0f), new Vector3(T, wh, D));
        // roof: the one surface the camera boom actually escapes through. The room
        // had no ceiling collider at all, only walls, so the boom's sphere cast had
        // nothing to hit going up and the camera rose straight through the slabs.
        // Two inclined boxes follow the pitches rather than one box over the lot,
        // otherwise the room's ceiling would sit at the wall head everywhere and the
        // camera could never rise under the ridge. Solid across the skylight too:
        // the light is a lamp, not a hole anything physical has to pass.
        float ang = Mathf.Atan2(RIDGE - WALL_TOP, D / 2f);
        float run = D / 2f + EAVE;
        float pitchLen = run / Mathf.Cos(ang);
        float midY = RIDGE - Mathf.Tan(ang) * run * 0.5f;
        for (int side = -1; side <= 1; side += 2)
        {
            var zAxis = new Vector3(0f, -Mathf.Sin(ang), side * Mathf.Cos(ang));
            var yAxis = new Vector3(0f, Mathf.Cos(ang), side * Mathf.Sin(ang));
            Slab(col, side > 0 ? "roof front" : "roof back",
                 new Vector3(0f, midY, side * run * 0.5f),
                 new Vector3(W, 0.16f, pitchLen),
                 Quaternion.LookRotation(zAxis, yAxis));
        }
        // front: two piers either side of the doorway plus the lintel over it
        float fz = D / 2f - T / 2f;
        Box(col, "pier low", new Vector3((-W / 2f + doorA) * 0.5f, wh * 0.5f, fz),
            new Vector3(doorA + W / 2f, wh, T));
        Box(col, "pier high", new Vector3((doorB + W / 2f) * 0.5f, wh * 0.5f, fz),
            new Vector3(W / 2f - doorB, wh, T));
        Box(col, "lintel", new Vector3(doorCx, (DOOR_Z + wh) * 0.5f, fz),
            new Vector3(doorB - doorA, wh - DOOR_Z, T));

        // ---- the doorway has to pass a player --------------------------------
        var capsule = PlayerCapsule();
        float passH = DOOR_Z - 0.02f, passW = doorB - doorA - 0.02f;
        int blocked = 0;
        Vector3 mid = hut.transform.TransformPoint(new Vector3(doorCx, 0.02f, fz));
        float ch = capsule ? capsule.height : 1.78f, cr = capsule ? capsule.radius : 0.32f;
        if (ch > passH || cr * 2f > passW) blocked |= 1;
        var hits = Physics.OverlapCapsule(mid + Vector3.up * (cr + 0.05f),
                                          mid + Vector3.up * (ch - cr),
                                          cr - 0.02f, ~0, QueryTriggerInteraction.Ignore);
        var names = new List<string>();
        foreach (var h in hits)
        {
            blocked |= 2;
            names.Add(h.transform.name + "@" + h.transform.parent?.name);
        }
        Debug.Log($"RUIN3 doorway pass h={passH:F2} w={passW:F2} capsule={ch:F2}/{cr:F2} blocked={blocked} by=[{string.Join(", ", names)}]");

        // ---- the two roof slabs made by the old pass live in the model now ---
        foreach (var n in new[] { "Roof slab west", "Roof slab east" })
        {
            var go = GameObject.Find(n);
            if (go) Object.DestroyImmediate(go);
        }

        // ---- the register table stands under the slit ------------------------
        var table = GameObject.Find("Chapter1 StoneTable");
        if (table)
        {
            table.transform.position = hut.transform.TransformPoint(new Vector3(0.10f, 0f, -0.20f));
            table.transform.rotation = Quaternion.Euler(0f, 180f + 7f, 0f);
            table.transform.localScale = Vector3.one;
        }

        // ---- the last finger of morning -------------------------------------
        var lamp = GameObject.Find("Daylight through the roof crack");
        if (lamp)
        {
            // Just under the crown paving, aimed straight down the skylight. A spot
            // far above the roof cannot pass a 68 cm opening - its cone is wider than
            // the opening long before it gets there, so the beam would never reach
            // the table.
            lamp.transform.position = hut.transform.TransformPoint(new Vector3(0f, ROOF_PLATE - 0.03f, -0.20f));
            lamp.transform.rotation = Quaternion.Euler(90f, 180f, 0f);
            var l = lamp.GetComponent<Light>();
            l.intensity = 4.4f;
            l.range = 8f;
            l.spotAngle = 14f;
            l.innerSpotAngle = 5f;
            var cookie = Cookie();
            if (cookie) l.cookie = cookie;
            l.color = new Color(1f, 0.885f, 0.72f);
            l.shadows = LightShadows.Soft;
            l.shadowBias = 0.02f;
        }

        var oldShaft = GameObject.Find("The last finger of morning");
        if (oldShaft) Object.DestroyImmediate(oldShaft);
        var shaftMat = AssetDatabase.LoadAssetAtPath<Material>(Chapter + "Daylight shaft.mat");
        if (shaftMat)
        {
            shaftMat.SetFloat("_Intensity", 0.05f);
            shaftMat.SetFloat("_Softness", 6f);
            shaftMat.SetColor("_Color", new Color(1f, 0.92f, 0.76f));
            EditorUtility.SetDirty(shaftMat);
        }
        var sBase = hut.transform.TransformPoint(new Vector3(0f, TABLE_TOP + 0.02f, -0.20f));
        var sTop = hut.transform.TransformPoint(new Vector3(0f, ROOF_PLATE, -0.20f));
        ShaftQuad("The last finger of morning",
                  new Vector3(sBase.x, sBase.y, sBase.z), 180f,
                  0.60f, 0.62f, sTop.y - sBase.y, shaftMat);

        // ---- a whisper of bounce so the room is not a black hole -------------
        var fill = GameObject.Find("Chapter1 hut bounce");
        if (fill) Object.DestroyImmediate(fill);
        var fg = new GameObject("Chapter1 hut bounce");
        fg.transform.SetParent(hut.transform, false);
        fg.transform.localPosition = new Vector3(0.3f, 2.5f, -0.8f);
        var fl = fg.AddComponent<Light>();
        fl.type = LightType.Point;
        fl.color = new Color(0.44f, 0.54f, 0.66f);
        fl.intensity = 0.95f;
        fl.range = 7.0f;
        fl.shadows = LightShadows.None;
        fl.renderMode = LightRenderMode.ForcePixel;

        // ---- sky bounce on the south face -----------------------------------
        // The north bank is lit from behind and above, so a vertical wall that
        // faces the approach receives almost nothing and reads as a black slab.
        // This stands in for the light the sky and the wet ground would kick back.
        var sky = GameObject.Find("Chapter1 hut sky bounce");
        if (sky) Object.DestroyImmediate(sky);
        var sg = new GameObject("Chapter1 hut sky bounce");
        sg.transform.SetParent(hut.transform, false);
        sg.transform.localPosition = new Vector3(0f, 3.45f, D / 2f + 3.00f);
        var sl = sg.AddComponent<Light>();
        sl.type = LightType.Point;
        sl.color = new Color(0.40f, 0.54f, 0.74f);
        sl.intensity = 1.9f;
        sl.range = 10f;
        sl.shadows = LightShadows.None;
        sl.renderMode = LightRenderMode.ForcePixel;

        // ---- keep the broken wall from leaning into the new, wider footprint -
        var wallA = GameObject.Find("Chapter1 WallA");
        if (wallA)
        {
            var b = Bounds(wallA);
            var hutB = Bounds(hut);
            if (b.max.z > hutB.min.z - 0.2f && b.min.z < hutB.max.z + 0.2f &&
                b.max.x > hutB.min.x - 0.2f && b.min.x < hutB.max.x + 0.2f)
            {
                var p = wallA.transform.position;
                wallA.transform.position = new Vector3(p.x, p.y, hutB.max.z + 2.15f);
                Debug.Log($"RUIN3 WallA pushed out z {p.z:F2} -> {wallA.transform.position.z:F2}");
            }
        }

        // ---- steps up to the floor, if the ground outside sits lower ----------
        var oldSteps = GameObject.Find("Chapter1 hut threshold");
        if (oldSteps) Object.DestroyImmediate(oldSteps);
        float floorY = hut.transform.position.y;
        Vector3 dOut = hut.transform.TransformPoint(new Vector3(doorCx, 0f, D / 2f + 0.8f));
        float gOut = terrain.SampleHeight(dOut) + terrain.transform.position.y;
        float rise = floorY - gOut;
        Debug.Log($"RUIN3 threshold floor={floorY:F2} outside={gOut:F2} rise={rise:F2}");
        if (rise > 0.16f)
        {
            var holder = new GameObject("Chapter1 hut threshold").transform;
            holder.SetParent(hut.transform.parent != null ? hut.transform.parent : null, false);
            int n = Mathf.Clamp(Mathf.CeilToInt(rise / 0.26f), 1, 4);
            for (int i = 0; i < n; i++)
            {
                float topY = gOut + rise * (i + 1) / n;
                float bottomY = gOut - 0.35f;
                float depth = (n - i) * 0.34f + 0.30f;
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = $"threshold {i}";
                go.transform.SetParent(holder, false);
                go.transform.localPosition = new Vector3(doorCx,
                                                          (topY + bottomY) * 0.5f - hut.transform.position.y,
                                                          (D / 2f - 0.06f) + depth / 2f);
                go.transform.localScale = new Vector3(doorB - doorA + 0.34f, topY - bottomY, depth);
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }
            holder.position = hut.transform.position;
            holder.rotation = hut.transform.rotation;
            holder.localScale = Vector3.one;
        }

        var oldMark = GameObject.Find("Chapter1 door mark");
        if (oldMark) Object.DestroyImmediate(oldMark);
        var mark = new GameObject("Chapter1 door mark");
        mark.transform.position = hut.transform.TransformPoint(new Vector3(doorCx, 0f, D / 2f));

        var rb = hut.GetComponentsInChildren<Renderer>(true);
        var hb = rb[0].bounds;
        for (int i = 1; i < rb.Length; i++) hb.Encapsulate(rb[i].bounds);
        Debug.Log($"RUIN3 hut pos={hut.transform.position} bounds min={hb.min} max={hb.max}");

        ClearRoom(hut.transform);
        SealRock(hut.transform, 16f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("RUIN3 SAVED");
        EditorApplication.Exit(0);
    }

    /// <summary>The cliff beside the hut was slid out along the room's +x when the
    /// footprint grew, and it kept no collider - so the player can walk into what
    /// reads as solid rock a few metres from the door of the place they are meant
    /// to enter. This gives every rock body big enough to be landscape, within
    /// reach of the hut, a surface. Mesh colliders rather than boxes: these are
    /// concave shapes, and a box round one would wall off the approach.</summary>
    static void SealRock(Transform hut, float metres)
    {
        var around = new Bounds(hut.position + Vector3.up * 2f,
                                new Vector3(metres * 2f, 12f, metres * 2f));
        int added = 0, skipped = 0;
        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            if (!mf.sharedMesh || !mf.gameObject.scene.IsValid()) continue;
            if (mf.transform.IsChildOf(hut)) continue;
            if (mf.GetComponentInParent<Terrain>()) continue;
            string n = mf.name.ToLowerInvariant();
            if (!(n.Contains("cliff") || n.Contains("ledge") || n.Contains("escarpment") ||
                  n.Contains("outcrop") || n.Contains("schist"))) continue;
            if (mf.GetComponent<Collider>()) continue;
            var r = mf.GetComponent<Renderer>();
            if (!r) continue;
            var rb = r.bounds;
            if (rb.size.x * rb.size.y * rb.size.z < 8f) continue;      // pebbles are not walls
            if (!around.Intersects(rb)) continue;
            int tris = mf.sharedMesh.triangles.Length / 3;
            if (tris > 200000) { skipped++; Debug.Log($"RUIN3 rock: '{mf.name}' {tris} tris, too heavy"); continue; }
            var mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            mc.convex = false;
            added++;
            Debug.Log($"RUIN3 rock: sealed '{mf.name}' tris={tris} bounds={rb.min}..{rb.max}");
        }
        Debug.Log($"RUIN3 rock: sealed {added}, skipped {skipped}");
    }

    /// <summary>Drops the generated collision groups of every previous run. The
    /// hut's own mesh is the only child that carries a Renderer, so anything else
    /// underneath it is ours to rebuild. Re-running this pass fourteen times had
    /// stacked fourteen sets of walls, door piers and roofs on the same spot.</summary>
    static void PurgeGenerated(Transform hut)
    {
        var dead = new List<GameObject>();
        foreach (Transform c in hut)
        {
            if (c.GetComponent<Renderer>() || c.GetComponent<MeshFilter>()) continue;
            dead.Add(c.gameObject);
        }
        foreach (var go in dead) Object.DestroyImmediate(go);
        if (dead.Count > 0) Debug.Log($"RUIN3 purged {dead.Count} generated groups left by earlier runs");
    }

    /// <summary>Growing the building is not only a mesh job: the meadow that used to
    /// stand where the room now is is still there, and the cliff behind the ruin now
    /// reaches through the east wall. This walks every mesh's vertices, and for those
    /// with real geometry inside the room either hides the small pieces (grass, ferns,
    /// loose stones) or slides the big ones out along the room's +x side.
    /// Idempotent: the push distance is measured from the intrusion itself, so a
    /// second run finds nothing and moves nothing.</summary>
    static void ClearRoom(Transform hut)
    {
        var room = new Bounds(new Vector3(0f, ROOF * 0.5f, 0f),
                              new Vector3(W - 2f * T - 0.08f, ROOF - 0.06f, D - 2f * T - 0.08f));
        var toLocal = hut.worldToLocalMatrix;

        var hide = new List<GameObject>();
        var push = new List<KeyValuePair<Transform, float>>();
        var skipped = new List<string>();

        foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
        {
            if (!mf.sharedMesh) continue;
            if (mf.transform.IsChildOf(hut)) continue;
            if (mf.GetComponentInParent<Terrain>()) continue;
            if (mf.name.StartsWith("Chapter1")) continue;              // our own props
            if (mf.name.StartsWith("The last finger") || mf.name.StartsWith("Daylight")) continue;
            if (mf.GetComponentInParent<Light>()) continue;
            var r = mf.GetComponent<Renderer>();
            if (r && !r.enabled) continue;

            var verts = mf.sharedMesh.vertices;
            if (verts.Length > 400000) continue;
            var m = toLocal * mf.transform.localToWorldMatrix;

            int inside = 0;
            float minX = 99f, maxY = -99f;
            for (int i = 0; i < verts.Length; i++)
            {
                var p = m.MultiplyPoint3x4(verts[i]);
                if (!room.Contains(p)) continue;
                inside++;
                minX = Mathf.Min(minX, p.x);
                maxY = Mathf.Max(maxY, p.y);
            }
            if (inside == 0) continue;

            var size = mf.sharedMesh.bounds.size;
            Vector3 scale = mf.transform.lossyScale;
            float footprint = Mathf.Max(size.x * Mathf.Abs(scale.x), size.z * Mathf.Abs(scale.z));

            if (footprint < 3.0f)
            {
                hide.Add(mf.transform.gameObject);
                Debug.Log($"RUIN3 room: hide '{mf.transform.name}' ({inside} verts in, up to y {maxY:F2})");
            }
            else if (mf.name.Contains("Foliage") || maxY < 0.70f)
            {
                // leaves belong to a tree too big to move, and anything below the floor
                // line is ground that the flagstones already cover
                skipped.Add($"{mf.transform.name} ({inside} verts, y<={maxY:F2})");
            }
            else
            {
                // slide it out along +x: the cliff and its shelf both reach in from that side.
                // One transform may carry several meshes, so keep the deepest requirement.
                float need = room.max.x - minX + 0.35f;
                if (need <= 0.05f) continue;
                int at = push.FindIndex(kv => kv.Key == mf.transform);
                if (at < 0) push.Add(new KeyValuePair<Transform, float>(mf.transform, need));
                else if (need > push[at].Value) push[at] = new KeyValuePair<Transform, float>(mf.transform, need);
            }
        }

        foreach (var go in hide)
        {
            foreach (var rr in go.GetComponents<Renderer>()) rr.enabled = false;
            foreach (var c in go.GetComponents<Collider>()) c.enabled = false;
        }
        foreach (var p in push)
        {
            p.Key.position += hut.TransformDirection(Vector3.right) * p.Value;
            Debug.Log($"RUIN3 room: push '{p.Key.name}' +{p.Value:F2} m along the room's +x");
        }
        if (skipped.Count > 0)
            Debug.Log($"RUIN3 room: left alone [{string.Join(", ", skipped)}]");
    }

    /// <summary>Finds the real doorway from the mesh itself. The FBX round trip
    /// flips local X, so the build script's numbers cannot be trusted to say which
    /// side the opening is on; this reads the vertex layout instead. It walks the
    /// front wall in 5 cm bins and takes the longest stretch with no vertices at
    /// chest height - which is the doorway, since the joints between stones only
    /// ever leave a bin or two empty.</summary>
    static bool ProbeDoor(GameObject hut, out float a, out float b)
    {
        a = 99f; b = -99f;
        var mf = hut.GetComponentInChildren<MeshFilter>();
        if (!mf || !mf.sharedMesh) return false;
        var mesh = mf.sharedMesh;

        const float bin = 0.05f;
        int n = Mathf.CeilToInt(W / bin);
        var count = new int[n];
        var verts = mesh.vertices;
        var toLocal = hut.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
        for (int i = 0; i < verts.Length; i++)
        {
            var p = toLocal.MultiplyPoint3x4(verts[i]);
            if (p.z < D / 2f - T - 0.06f || p.z > D / 2f + 0.14f) continue;   // front wall only
            if (p.y < 0.30f || p.y > 2.30f) continue;                          // at chest height
            count[Mathf.Clamp(Mathf.FloorToInt((p.x + W / 2f) / bin), 0, n - 1)]++;
        }

        int best = 0, bestStart = -1, run = 0, start = 0;
        for (int k = 0; k < n; k++)
        {
            if (count[k] == 0)
            {
                if (run == 0) start = k;
                run++;
                if (run > best) { best = run; bestStart = start; }
            }
            else run = 0;
        }
        if (bestStart < 0) return false;
        a = bestStart * bin - W / 2f;
        b = (bestStart + best) * bin - W / 2f;
        return (b - a) > 1.2f && (b - a) < 2.4f;
    }

    static Texture2D Cookie()
    {
        const string path = Chapter + "Daylight finger cookie.png";
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null && (imp.textureType != TextureImporterType.Cookie || imp.wrapMode != TextureWrapMode.Clamp))
        {
            imp.textureType = TextureImporterType.Cookie;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.alphaSource = TextureImporterAlphaSource.FromInput;
            imp.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (!tex) Debug.LogWarning("RUIN3 cookie missing");
        return tex;
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        var b = rs[0].bounds;
        for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
        return b;
    }

    /// <summary>The player's capsule, and the one fix that makes every doorway in
    /// the project usable: it was 3.00 m tall with a 0.32 m radius, on a 1.67 m
    /// character, so nothing shorter than three metres could be walked through.</summary>
    static CharacterController PlayerCapsule()
    {
        foreach (var m in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include))
        {
            if (m == null || m.GetType().Name != "PlayerMove") continue;
            var cc = m.GetComponent<CharacterController>();
            if (!cc) continue;
            // 2.00 m tall with its centre on the transform, so the capsule spans
            // transform.y -1..+1 and the model's feet sit on the bottom of it.
            // Only the step height is touched: the hut floor stands above the
            // terrain and the doorway needs to be walked up.
            var before = new Vector2(cc.height, cc.center.y);
            cc.height = 2.00f;
            cc.center = Vector3.zero;
            cc.radius = 0.32f;
            cc.stepOffset = 0.40f;
            cc.minMoveDistance = 0f;
            EditorUtility.SetDirty(cc);
            Debug.Log($"RUIN3 player capsule {before.x:F2}/{before.y:F2} -> {cc.height:F2}/{cc.center.y:F2} step={cc.stepOffset:F2}");
            return cc;
        }
        Debug.LogWarning("RUIN3 player capsule not found");
        return null;
    }

    static Material Rubble()
    {
        var mat = new Material(Shader.Find("Chapter1/Rubble stone"));
        var dir = Models + "StoneHut/";
        var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "StoneHut_basecolor.jpg");
        var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "StoneHut_normal.jpg");
        if (normal)
        {
            var imp = AssetImporter.GetAtPath(dir + "StoneHut_normal.jpg") as TextureImporter;
            if (imp != null && imp.textureType != TextureImporterType.NormalMap)
            {
                imp.textureType = TextureImporterType.NormalMap;
                imp.SaveAndReimport();
            }
        }
        mat.SetTexture("_MainTex", albedo);
        if (normal) mat.SetTexture("_BumpMap", normal);
        mat.SetColor("_Color", new Color(0.95f, 0.91f, 0.86f));
        mat.SetFloat("_BumpScale", 1.15f);
        mat.SetFloat("_Wet", 0.26f);
        mat.SetFloat("_Rough", 0.86f);
        mat.SetFloat("_AO", 0.80f);
        mat.SetFloat("_Tone", 1.0f);
        mat.SetFloat("_MossAmount", 0.16f);
        AssetDatabase.DeleteAsset(Chapter + "Chapter1 rubble.mat");
        AssetDatabase.CreateAsset(mat, Chapter + "Chapter1 rubble.mat");
        return mat;
    }

    static void Slab(Transform parent, string name, Vector3 localCentre, Vector3 size, Quaternion rot)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localCentre;
        go.transform.localRotation = rot;
        var bc = go.AddComponent<BoxCollider>();
        bc.size = size;
    }

    static void Box(Transform parent, string name, Vector3 localCentre, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localCentre;
        var bc = go.AddComponent<BoxCollider>();
        bc.size = size;
    }

    static void ShaftQuad(string name, Vector3 baseCentre, float yaw, float width, float depth, float height, Material mat)
    {
        var go = new GameObject(name);
        go.transform.position = baseCentre;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var verts = new List<Vector3>
        {
            new Vector3(-0.5f, 0f, 0f), new Vector3(0.5f, 0f, 0f),
            new Vector3(-0.5f, 1f, 0f), new Vector3(0.5f, 1f, 0f),
            new Vector3(0f, 0f, -0.5f), new Vector3(0f, 0f, 0.5f),
            new Vector3(0f, 1f, -0.5f), new Vector3(0f, 1f, 0.5f)
        };
        var uvs = new List<Vector2>
        {
            new Vector2(0,0), new Vector2(1,0), new Vector2(0,1), new Vector2(1,1),
            new Vector2(0,0), new Vector2(1,0), new Vector2(0,1), new Vector2(1,1)
        };
        var tris = new[] { 0, 2, 1, 2, 3, 1, 4, 6, 5, 6, 7, 5 };
        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0); mesh.RecalculateNormals();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        if (mat) mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        go.transform.localScale = new Vector3(width, height, depth);
    }
}
