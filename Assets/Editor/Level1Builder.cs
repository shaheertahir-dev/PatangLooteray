using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// EDITOR TOOL (not part of the game build).
// Menu: Tools > Patang Looteray > Build Level 1
// It places the obstacles, the building, the houses, the decorations and the guards into the
// Level1 scene as normal GameObjects, sets up the lighting, bakes the NavMesh and saves the scene.
// After running it once you can move or delete anything by hand in the Scene view.
// Running it again rebuilds everything inside "Level1Decor" from scratch.
public static class Level1Builder
{
    private const string ScenePath = "Assets/Scenes/Level1.unity";
    private const string MaterialFolder = "Assets/Materials/Level1";

    private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
    private static Transform root;

    // Lahore old-city house colours
    private static readonly Color[] houseColors =
    {
        new Color(0.91f, 0.73f, 0.42f), new Color(0.93f, 0.62f, 0.63f), new Color(0.52f, 0.72f, 0.86f),
        new Color(0.62f, 0.83f, 0.70f), new Color(0.82f, 0.47f, 0.33f), new Color(0.96f, 0.91f, 0.79f)
    };

    // Bright festival colours for flags and kites
    private static readonly Color[] festivalColors =
    {
        new Color(0.95f, 0.15f, 0.2f), new Color(1f, 0.8f, 0.1f), new Color(0.15f, 0.75f, 0.3f),
        new Color(0.9f, 0.2f, 0.75f), new Color(1f, 0.5f, 0.1f), new Color(0.2f, 0.5f, 0.95f)
    };

    [MenuItem("Tools/Patang Looteray/Build Level 1")]
    public static void Build()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath);
        materials.Clear();
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Materials", "Level1");

        // remove what an earlier run made
        DeleteRootObject("Level1Decor");
        DeleteRootObject("Guard_Floor1");
        DeleteRootObject("Guard_Floor2");
        root = new GameObject("Level1Decor").transform;

        SetUpExistingObjects();
        BuildObstacles();
        BuildKiteBuilding();
        BuildHouses();
        BuildBunting();
        BuildSkyKites();
        SetUpLighting();
        SetUpGuards();
        BakeNavMesh();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Level 1 built and saved.");
    }

    // ------------------------------------------------------------ ground, floors, lift

    private static void SetUpExistingObjects()
    {
        GameObject ground = FindRootObject("Ground");
        ground.transform.localScale = new Vector3(5f, 1f, 5f);   // 50 x 50 m courtyard
        ground.GetComponent<Renderer>().sharedMaterial = Mat("Ground", new Color(0.62f, 0.45f, 0.36f), 0.1f);

        // the two upper floors are made bigger so there is room to hide
        foreach (string floorName in new[] { "Floor1", "Floor2" })
        {
            GameObject floor = FindRootObject(floorName);
            Vector3 p = floor.transform.position;
            floor.transform.position = new Vector3(0f, p.y, 17.5f);
            floor.transform.localScale = new Vector3(16f, 0.2f, 12f);
            floor.GetComponent<Renderer>().sharedMaterial = Mat("Sandstone", new Color(0.86f, 0.72f, 0.54f), 0.15f);
        }

        GameObject lift = FindRootObject("Lift");
        lift.GetComponent<Renderer>().sharedMaterial = Mat("Steel", new Color(0.5f, 0.55f, 0.6f), 0.6f, 0.6f);
        // yellow safety stripes on the front and back edge (children, so they move with the lift)
        foreach (float z in new[] { 0.48f, -0.48f })
        {
            GameObject stripe = Box("Stripe", lift.transform, Vector3.zero, Vector3.one, Mat("Yellow", new Color(1f, 0.8f, 0.1f)), false);
            stripe.transform.localPosition = new Vector3(0f, 0f, z);
            stripe.transform.localScale = new Vector3(1f, 1.2f, 0.05f);
        }
    }

    // ------------------------------------------------------------ cover to hide behind

    private static void BuildObstacles()
    {
        Transform group = Group("Obstacles");

        // ground floor (y = 0)
        CrateStack(group, -4f, 0f, 4f);
        CrateStack(group, -9f, 0f, -3f);
        CrateStack(group, 14f, 0f, 0f);
        CrateStack(group, 3f, 0f, -12f);
        CrateStack(group, -4f, 0f, 19f);     // under the building
        CrateStack(group, 4f, 0f, 20f);
        Wall(group, new Vector3(5f, 0f, -4f), 6f, true);
        Wall(group, new Vector3(0f, 0f, -7f), 4f, true);
        Wall(group, new Vector3(-13f, 0f, 8f), 5f, true);
        Wall(group, new Vector3(-6f, 0f, -11f), 6f, false);
        Wall(group, new Vector3(-17f, 0f, -2f), 6f, false);
        Wall(group, new Vector3(18f, 0f, -4f), 5f, false);
        Cart(group, new Vector3(9f, 0f, 9f));
        WaterTank(group, new Vector3(12f, 0f, -12f), 1.5f);

        // first floor (top at y = 4.2)
        Crate(group, new Vector3(-3.2f, 4.2f, 21f), 1.8f, 0f);
        Crate(group, new Vector3(3.2f, 4.2f, 18f), 1.8f, 15f);
        Crate(group, new Vector3(-1f, 4.2f, 15.5f), 1.8f, -10f);

        // second floor / rooftop (top at y = 8.2)
        Crate(group, new Vector3(3.2f, 8.2f, 21f), 1.8f, 10f);
        Crate(group, new Vector3(-3.2f, 8.2f, 18f), 1.8f, -5f);
        Box("StairRoom", group, new Vector3(-5.8f, 8.2f + 1.4f, 14.2f), new Vector3(3f, 2.8f, 3f), Mat("Whitewash", new Color(0.93f, 0.9f, 0.84f)));
        Box("StairDoor", group, new Vector3(-5.8f, 8.2f + 1f, 12.68f), new Vector3(1f, 2f, 0.05f), Mat("DarkWood", new Color(0.3f, 0.18f, 0.1f)), false);
        WaterTank(group, new Vector3(5.5f, 8.2f, 14.3f), 1f);
    }

    // ------------------------------------------------------------ the building with the two floors

    private static void BuildKiteBuilding()
    {
        Transform group = Group("Building");
        Material pillar = Mat("Whitewash", new Color(0.93f, 0.9f, 0.84f));
        Material rail = Mat("Terracotta", new Color(0.78f, 0.38f, 0.25f));

        float[] xs = { -7.6f, 0f, 7.6f };
        float[] zs = { 11.8f, 17.5f, 23.2f };
        foreach (float x in xs)
        {
            foreach (float z in zs)
            {
                if (x == 0f && z != 23.2f) continue;   // keep the middle open
                Box("Pillar", group, new Vector3(x, 2f, z), new Vector3(0.6f, 4f, 0.6f), pillar);        // ground -> floor 1
                Box("Pillar", group, new Vector3(x, 6.1f, z), new Vector3(0.6f, 3.8f, 0.6f), pillar);     // floor 1 -> floor 2
            }
        }

        // back wall of the building
        Box("BackWall", group, new Vector3(0f, 4.6f, 23.75f), new Vector3(16f, 9.2f, 0.4f), Mat("Ochre", houseColors[0]));

        // railings round the edges of both floors (a gap at the front for the lift)
        foreach (float top in new[] { 4.2f, 8.2f })
        {
            float y = top + 0.5f;
            Box("Railing", group, new Vector3(0f, y, 23.35f), new Vector3(16f, 1f, 0.3f), rail);
            Box("Railing", group, new Vector3(-7.85f, y, 17.5f), new Vector3(0.3f, 1f, 12f), rail);
            Box("Railing", group, new Vector3(7.85f, y, 17.5f), new Vector3(0.3f, 1f, 12f), rail);
            Box("Railing", group, new Vector3(-5f, y, 11.65f), new Vector3(6f, 1f, 0.3f), rail);
            Box("Railing", group, new Vector3(5f, y, 11.65f), new Vector3(6f, 1f, 0.3f), rail);
        }
    }

    // ------------------------------------------------------------ colourful houses all around (they are also the outer walls)

    private static void BuildHouses()
    {
        Transform group = Group("Houses");
        System.Random random = new System.Random(7);   // same houses every time
        Material window = Mat("Window", new Color(0.12f, 0.28f, 0.32f), 0.6f);
        Material door = Mat("DarkWood", new Color(0.3f, 0.18f, 0.1f));
        Material trim = Mat("Whitewash", new Color(0.93f, 0.9f, 0.84f));

        int colorIndex = 0;
        for (int side = 0; side < 4; side++)
        {
            for (int i = 0; i < 9; i++)
            {
                float along = -26f + i * 6.5f;
                float height = 7f + random.Next(0, 4) * 2.5f;

                // side 0 = north, 1 = south, 2 = east, 3 = west. "inward" points to the middle of the level
                Vector3 center;
                Vector3 inward;
                Vector3 size;
                if (side == 0) { center = new Vector3(along, height / 2f, 28f); inward = Vector3.back; size = new Vector3(6.5f, height, 6f); }
                else if (side == 1) { center = new Vector3(along, height / 2f, -28f); inward = Vector3.forward; size = new Vector3(6.5f, height, 6f); }
                else if (side == 2) { center = new Vector3(28f, height / 2f, along); inward = Vector3.left; size = new Vector3(6f, height, 6.5f); }
                else { center = new Vector3(-28f, height / 2f, along); inward = Vector3.right; size = new Vector3(6f, height, 6.5f); }

                Color color = houseColors[colorIndex % houseColors.Length];
                colorIndex++;
                Transform house = Box("House", group, center, size, Mat("House" + (colorIndex % houseColors.Length), color)).transform;

                // flat roof edge
                Box("Roof", house.parent, center + Vector3.up * (height / 2f + 0.2f), size + new Vector3(0.3f, -height + 0.4f, 0.3f), trim, false);

                // windows on the side that faces the courtyard, 2 per storey
                Vector3 sideways = Vector3.Cross(Vector3.up, inward);
                Vector3 face = center + inward * 3.02f;
                for (float y = 1.8f; y < height - 1f; y += 3f)
                {
                    foreach (float offset in new[] { -1.6f, 1.6f })
                    {
                        bool isDoor = y < 2f && offset < 0f && i % 2 == 0;
                        Vector3 pos = face + sideways * offset;
                        pos.y = isDoor ? 1.1f : y;
                        GameObject w = Box(isDoor ? "Door" : "Window", group, pos, new Vector3(1f, isDoor ? 2.2f : 1.4f, 0.08f), isDoor ? door : window, false);
                        w.transform.rotation = Quaternion.LookRotation(inward);
                    }
                }
            }
        }
    }

    // ------------------------------------------------------------ strings of little flags over the courtyard

    private static void BuildBunting()
    {
        Transform group = Group("Bunting");
        BuntingLine(group, new Vector3(-25f, 7f, -12f), new Vector3(25f, 7f, -12f));
        BuntingLine(group, new Vector3(-25f, 7.5f, 2f), new Vector3(25f, 7.5f, 2f));
        BuntingLine(group, new Vector3(-8f, 9.8f, 11.6f), new Vector3(-25f, 8f, -5f));
        BuntingLine(group, new Vector3(8f, 9.8f, 11.6f), new Vector3(25f, 8f, -5f));
    }

    private static void BuntingLine(Transform parent, Vector3 from, Vector3 to)
    {
        Material rope = Mat("Rope", new Color(0.9f, 0.85f, 0.7f));
        int count = Mathf.RoundToInt(Vector3.Distance(from, to) / 1.2f);
        Vector3 previous = from;

        for (int i = 1; i <= count; i++)
        {
            float t = i / (float)count;
            Vector3 point = Vector3.Lerp(from, to, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 1.2f;   // the string sags in the middle

            // rope piece from the previous point to this one
            GameObject piece = Box("Rope", parent, (previous + point) / 2f, new Vector3(0.04f, 0.04f, Vector3.Distance(previous, point)), rope, false);
            piece.transform.rotation = Quaternion.LookRotation(point - previous);

            // a small diamond flag hanging under the rope
            Color color = festivalColors[i % festivalColors.Length];
            GameObject flag = Box("Flag", parent, point + Vector3.down * 0.3f, new Vector3(0.4f, 0.4f, 0.03f), Mat("Festival" + (i % festivalColors.Length), color), false);
            flag.transform.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, to - from)) * Quaternion.Euler(0f, 0f, 45f);
            previous = point;
        }
    }

    // ------------------------------------------------------------ kites flying in the sky (Basant!)

    private static void BuildSkyKites()
    {
        Transform group = Group("SkyKites");
        System.Random random = new System.Random(11);
        Material tail = Mat("Rope", new Color(0.9f, 0.85f, 0.7f));

        for (int i = 0; i < 16; i++)
        {
            float angle = i * (360f / 16f) + random.Next(0, 15);
            float distance = 22f + random.Next(0, 22);
            Vector3 pos = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * distance;
            pos.y = 16f + random.Next(0, 16);

            GameObject kite = new GameObject("SkyKite");
            kite.transform.SetParent(group);
            kite.transform.position = pos;
            Vector3 lookAtCenter = -pos;
            lookAtCenter.y = 0f;
            kite.transform.rotation = Quaternion.LookRotation(lookAtCenter) * Quaternion.Euler(-20f, 0f, 0f);
            kite.AddComponent<SkyKite>();

            Color color = festivalColors[i % festivalColors.Length];
            GameObject body = Box("Body", kite.transform, Vector3.zero, new Vector3(1.6f, 1.6f, 0.05f), Mat("Festival" + (i % festivalColors.Length), color), false);
            body.transform.localPosition = Vector3.zero;
            body.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            for (int k = 1; k <= 4; k++)
            {
                GameObject bit = Box("Tail", kite.transform, Vector3.zero, new Vector3(0.12f, 0.35f, 0.02f), tail, false);
                bit.transform.localPosition = new Vector3(Mathf.Sin(k) * 0.15f, -1.1f - k * 0.45f, 0f);
                bit.transform.localRotation = Quaternion.identity;
            }
        }
    }

    // ------------------------------------------------------------ warm late-afternoon light

    private static void SetUpLighting()
    {
        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.type != LightType.Directional) continue;
            light.transform.rotation = Quaternion.Euler(38f, -40f, 0f);
            light.color = new Color(1f, 0.86f, 0.68f);
            light.intensity = 1.4f;
            light.shadows = LightShadows.Soft;
            RenderSettings.sun = light;
        }

        string skyPath = MaterialFolder + "/SunsetSky.mat";
        Material sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if (sky == null)
        {
            sky = new Material(Shader.Find("Skybox/Procedural"));
            AssetDatabase.CreateAsset(sky, skyPath);
        }
        sky.SetColor("_SkyTint", new Color(0.5f, 0.5f, 0.5f));
        sky.SetColor("_GroundColor", new Color(0.55f, 0.45f, 0.4f));
        sky.SetFloat("_AtmosphereThickness", 0.9f);
        sky.SetFloat("_Exposure", 1.2f);
        EditorUtility.SetDirty(sky);
        RenderSettings.skybox = sky;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.68f, 0.85f);
        RenderSettings.ambientEquatorColor = new Color(0.8f, 0.66f, 0.55f);
        RenderSettings.ambientGroundColor = new Color(0.38f, 0.3f, 0.24f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.98f, 0.82f, 0.66f);
        RenderSettings.fogStartDistance = 35f;
        RenderSettings.fogEndDistance = 120f;
    }

    // ------------------------------------------------------------ guards: one per floor

    private static void SetUpGuards()
    {
        EnemyAI ground = Object.FindFirstObjectByType<EnemyAI>();
        ground.gameObject.name = "Guard_Ground";
        ground.patrolPoints = new[]
        {
            new Vector3(16f, 0f, 14f), new Vector3(-15f, 0f, 15f), new Vector3(-15f, 0f, -15f),
            new Vector3(0f, 0f, -15f), new Vector3(15f, 0f, -16f)
        };
        ground.patrolSpeed = 2.5f;
        ground.chaseSpeed = 4.2f;
        ground.viewDistance = 13f;
        EditorUtility.SetDirty(ground);

        MakeFloorGuard(ground, "Guard_Floor1", new Vector3(-6f, 4.2f, 14f), new[]
        {
            new Vector3(-6f, 4.2f, 14f), new Vector3(6f, 4.2f, 14f), new Vector3(6f, 4.2f, 22.5f), new Vector3(-6f, 4.2f, 22.5f)
        });
        MakeFloorGuard(ground, "Guard_Floor2", new Vector3(6f, 8.2f, 22.5f), new[]
        {
            new Vector3(6f, 8.2f, 22.5f), new Vector3(-6f, 8.2f, 22.5f), new Vector3(0f, 8.2f, 17f)
        });
    }

    private static void MakeFloorGuard(EnemyAI original, string guardName, Vector3 position, Vector3[] route)
    {
        GameObject copy = Object.Instantiate(original.gameObject, position, Quaternion.identity);
        copy.name = guardName;
        EnemyAI guard = copy.GetComponent<EnemyAI>();
        guard.patrolPoints = route;
        guard.patrolSpeed = 2f;
        guard.chaseSpeed = 3.6f;
        guard.viewDistance = 10f;
        EditorUtility.SetDirty(guard);
    }

    // ------------------------------------------------------------ NavMesh (so the guards walk round the new obstacles)

    private static void BakeNavMesh()
    {
        NavMeshSurface surface = FindRootObject("Ground").GetComponent<NavMeshSurface>();
        string path = "Assets/Scenes/Level1/NavMesh-Ground.asset";
        if (surface.navMeshData != null && AssetDatabase.GetAssetPath(surface.navMeshData) != "")
            path = AssetDatabase.GetAssetPath(surface.navMeshData);

        surface.BuildNavMesh();
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(surface.navMeshData, path);
        EditorUtility.SetDirty(surface);
    }

    // ------------------------------------------------------------ small helpers

    private static void CrateStack(Transform parent, float x, float y, float z)
    {
        Crate(parent, new Vector3(x, y, z), 1.8f, 0f);
        Crate(parent, new Vector3(x + 0.2f, y + 1.8f, z - 0.1f), 1.2f, 20f);
    }

    private static void Crate(Transform parent, Vector3 bottom, float size, float turn)
    {
        GameObject crate = Box("Crate", parent, bottom + Vector3.up * (size / 2f), Vector3.one * size, Mat("Wood", new Color(0.62f, 0.43f, 0.25f)));
        crate.transform.rotation = Quaternion.Euler(0f, turn, 0f);
    }

    private static void Wall(Transform parent, Vector3 bottom, float length, bool alongX)
    {
        Vector3 size = alongX ? new Vector3(length, 2.5f, 0.6f) : new Vector3(0.6f, 2.5f, length);
        Box("Wall", parent, bottom + Vector3.up * 1.25f, size, Mat("Whitewash", new Color(0.93f, 0.9f, 0.84f)));
        Vector3 capSize = size + new Vector3(0.2f, -2.3f, 0.2f);
        Box("WallTop", parent, bottom + Vector3.up * 2.6f, capSize, Mat("Terracotta", new Color(0.78f, 0.38f, 0.25f)));
    }

    private static void Cart(Transform parent, Vector3 bottom)
    {
        Box("Cart", parent, bottom + new Vector3(0f, 0.9f, 0f), new Vector3(3f, 0.8f, 1.6f), Mat("CartBlue", new Color(0.2f, 0.45f, 0.75f)));
        Box("Sacks", parent, bottom + new Vector3(0f, 1.7f, 0f), new Vector3(2.6f, 0.8f, 1.4f), Mat("Sack", new Color(0.88f, 0.8f, 0.62f)));
        foreach (float z in new[] { -0.85f, 0.85f })
        {
            GameObject wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name = "Wheel";
            wheel.transform.SetParent(parent);
            wheel.transform.position = bottom + new Vector3(0f, 0.5f, z);
            wheel.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            wheel.transform.localScale = new Vector3(1f, 0.08f, 1f);
            wheel.GetComponent<Renderer>().sharedMaterial = Mat("DarkWood", new Color(0.3f, 0.18f, 0.1f));
            Object.DestroyImmediate(wheel.GetComponent<Collider>());
        }
    }

    // the black water tank you see on every roof in Pakistan
    private static void WaterTank(Transform parent, Vector3 bottom, float radius)
    {
        GameObject tank = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tank.name = "WaterTank";
        tank.transform.SetParent(parent);
        tank.transform.position = bottom + Vector3.up * 1.3f;
        tank.transform.localScale = new Vector3(radius * 2f, 1.3f, radius * 2f);
        tank.GetComponent<Renderer>().sharedMaterial = Mat("TankBlack", new Color(0.12f, 0.12f, 0.13f), 0.5f);
    }

    private static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material, bool collider = true)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent);
        box.transform.position = center;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) Object.DestroyImmediate(box.GetComponent<Collider>());
        return box;
    }

    private static Transform Group(string name)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(root);
        return group;
    }

    // Saves a material in Assets/Materials/Level1 (or reuses the one already there)
    private static Material Mat(string name, Color color, float smoothness = 0.2f, float metallic = 0f)
    {
        if (materials.TryGetValue(name, out Material cached)) return cached;

        string path = MaterialFolder + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        material.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(material);
        materials[name] = material;
        return material;
    }

    // Only looks at top-level objects, because UI buttons are also called "Floor1" and "Floor2"
    private static GameObject FindRootObject(string name)
    {
        foreach (GameObject go in EditorSceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go.name == name) return go;
        }
        return null;
    }

    private static void DeleteRootObject(string name)
    {
        GameObject go = FindRootObject(name);
        if (go != null) Object.DestroyImmediate(go);
    }
}
