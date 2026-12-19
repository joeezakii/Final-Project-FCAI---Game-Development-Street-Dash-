using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// One-click editor utility that wires Street Dash scene references,
/// populates SpawnManager/WeaponSystem/TrackSpawner prefabs, adds side walls
/// and street-side scenery to Ground.prefab, and fixes Player & Camera setup.
/// </summary>
public static class StreetDashSceneAutoWirer
{
    private const string PrefabsFolder = "Assets/Prefabs";
    private const string GroundPrefabPath = "Assets/Prefabs/Ground.prefab";
    private const string MaterialsFolder = "Assets/Materials";
    private const string SceneryContainerName = "AutoWired_SideWallsAndScenery";
    private const string AnimatorControllerPath = "Assets/Course Library/_Source_Files/Misc/SimpleCharacter.controller";
    private const string DirtParticlePrefabPath = "Assets/Course Library/Particles/FX_DirtSplatter.prefab";
    private const string ExplosionParticlePrefabPath = "Assets/Course Library/Particles/FX_Explosion_Smoke.prefab";
    private const string MusicClipPath = "Assets/Course Library/Sound/Music/cron_audio_8-bit_modern01.ogg";

    private static readonly string[] DecorativeCourseLibraryPrefabs =
    {
        "Assets/Course Library/Obstacles/Prop_StoneWall_01.prefab",
        "Assets/Course Library/Obstacles/Barrel_01.prefab",
        "Assets/Course Library/Obstacles/Crate_01.prefab",
        "Assets/Course Library/Obstacles/Prob_Rock_Boulder_01.prefab",
        "Assets/Course Library/Obstacles/Prop_Tree_Log_02.prefab"
    };

    [MenuItem("Tools/Street Dash/Auto-Wire Everything")]
    public static void AutoWireEverything()
    {
        List<string> summary = new List<string>();

        GameManager gameManager = Object.FindFirstObjectByType<GameManager>();
        PlayerController playerController = Object.FindFirstObjectByType<PlayerController>();
        WeaponSystem weaponSystem = playerController != null
            ? playerController.GetComponent<WeaponSystem>()
            : null;
        if (weaponSystem == null)
        {
            weaponSystem = Object.FindFirstObjectByType<WeaponSystem>();
        }

        SpawnManager spawnManager = Object.FindFirstObjectByType<SpawnManager>();
        TrackSpawner trackSpawner = Object.FindFirstObjectByType<TrackSpawner>();

        if (gameManager == null)
        {
            Debug.LogWarning("[StreetDashSceneAutoWirer] GameManager not found in the active scene.");
        }
        if (playerController == null)
        {
            Debug.LogWarning("[StreetDashSceneAutoWirer] PlayerController not found in the active scene.");
        }
        if (weaponSystem == null)
        {
            Debug.LogWarning("[StreetDashSceneAutoWirer] WeaponSystem not found in the active scene.");
        }
        if (spawnManager == null)
        {
            Debug.LogWarning("[StreetDashSceneAutoWirer] SpawnManager not found in the active scene.");
        }
        if (trackSpawner == null)
        {
            Debug.LogWarning("[StreetDashSceneAutoWirer] TrackSpawner not found in the active scene.");
        }

        // Load all prefabs under Assets/Prefabs once.
        List<GameObject> allPrefabs = LoadAllPrefabs(PrefabsFolder);
        summary.Add($"Scanned {allPrefabs.Count} prefabs in {PrefabsFolder}.");

        // 1. Wire GameManager (+ reciprocal PlayerController / WeaponSystem links).
        WireGameManager(gameManager, playerController, weaponSystem, spawnManager, summary);

        // 2. Wire SpawnManager.
        WireSpawnManager(spawnManager, playerController, allPrefabs, summary);

        // 3. Wire WeaponSystem & TrackSpawner.
        GameObject groundPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GroundPrefabPath);
        WireWeaponSystem(weaponSystem, playerController, allPrefabs, summary);
        WireTrackSpawner(trackSpawner, playerController, groundPrefab, summary);

        // 4. Add Left/Right Side Walls & Background Scenery to Ground.prefab.
        UpdateGroundPrefabWithScenery(summary);

        // 5. Fix Player Start Position, Animator, Particles, & Camera.
        WirePlayerAnimatorAndParticles(playerController, summary);
        FixPlayerAndCamera(playerController, summary);

        // Mark active scene dirty so the user can press Ctrl+S and hit Play.
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.IsValid())
        {
            EditorSceneManager.MarkSceneDirty(activeScene);
            summary.Add($"Marked scene '{activeScene.name}' dirty.");
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[StreetDashSceneAutoWirer] Auto-Wire Complete:\n- " + string.Join("\n- ", summary));
    }

    private static List<GameObject> LoadAllPrefabs(string folderPath)
    {
        List<GameObject> prefabs = new List<GameObject>();
        string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { folderPath });

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
            {
                prefabs.Add(prefab);
            }
        }

        return prefabs.OrderBy(p => p.name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static void WireGameManager(
        GameManager gameManager,
        PlayerController playerController,
        WeaponSystem weaponSystem,
        SpawnManager spawnManager,
        List<string> summary)
    {
        if (gameManager != null)
        {
            SerializedObject so = new SerializedObject(gameManager);
            SetObjectReference(so, "playerController", playerController);
            SetObjectReference(so, "weaponSystem", weaponSystem);
            SetObjectReference(so, "spawnManager", spawnManager);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(gameManager);
            summary.Add($"Wired GameManager '{gameManager.name}' (playerController, weaponSystem, spawnManager).");
        }

        if (playerController != null && weaponSystem != null)
        {
            SerializedObject playerSo = new SerializedObject(playerController);
            SetObjectReference(playerSo, "weaponSystem", weaponSystem);
            playerSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(playerController);

            SerializedObject weaponSo = new SerializedObject(weaponSystem);
            SetObjectReference(weaponSo, "playerController", playerController);
            weaponSo.ApplyModifiedProperties();
            EditorUtility.SetDirty(weaponSystem);
            summary.Add("Linked PlayerController <-> WeaponSystem references.");
        }
    }

    private static void WireSpawnManager(
        SpawnManager spawnManager,
        PlayerController playerController,
        List<GameObject> allPrefabs,
        List<string> summary)
    {
        if (spawnManager == null)
        {
            return;
        }

        List<GameObject> cowPrefabs = allPrefabs
            .Where(p => p.name.StartsWith("Animal_Cow", StringComparison.OrdinalIgnoreCase))
            .ToList();

        List<GameObject> chickenPrefabs = allPrefabs
            .Where(p => p.name.StartsWith("Animal_Chick", StringComparison.OrdinalIgnoreCase))
            .ToList();

        List<GameObject> obstaclePrefabs = allPrefabs
            .Where(p =>
                p.name.StartsWith("Prop_Barrier", StringComparison.OrdinalIgnoreCase) ||
                p.name.IndexOf("Obstacle", StringComparison.OrdinalIgnoreCase) >= 0)
            .ToList();

        List<GameObject> powerUpPrefabs = allPrefabs
            .Where(p =>
                p.name.StartsWith("Bottle_Pickup", StringComparison.OrdinalIgnoreCase) ||
                p.name.StartsWith("Pizza_Pickup", StringComparison.OrdinalIgnoreCase))
            .ToList();

        SerializedObject so = new SerializedObject(spawnManager);
        SetObjectReference(so, "playerController", playerController);
        SetObjectArray(so, "cowPrefabs", cowPrefabs);
        SetObjectArray(so, "chickenPrefabs", chickenPrefabs);
        SetObjectArray(so, "obstaclePrefabs", obstaclePrefabs);
        SetObjectArray(so, "powerUpPrefabs", powerUpPrefabs);
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(spawnManager);

        summary.Add(
            $"Wired SpawnManager '{spawnManager.name}': " +
            $"{cowPrefabs.Count} cow, {chickenPrefabs.Count} chicken, " +
            $"{obstaclePrefabs.Count} obstacle, {powerUpPrefabs.Count} power-up prefabs.");
    }

    private static void WireWeaponSystem(
        WeaponSystem weaponSystem,
        PlayerController playerController,
        List<GameObject> allPrefabs,
        List<string> summary)
    {
        if (weaponSystem == null)
        {
            return;
        }

        GameObject bottleProjectile = allPrefabs.FirstOrDefault(
            p => p.name.Equals("Bottle_Projectile", StringComparison.OrdinalIgnoreCase))
            ?? allPrefabs.FirstOrDefault(
                p => p.name.IndexOf("Bottle_Projectile", StringComparison.OrdinalIgnoreCase) >= 0);

        GameObject pizzaProjectile = allPrefabs.FirstOrDefault(
            p => p.name.Equals("Pizza_Projectile", StringComparison.OrdinalIgnoreCase))
            ?? allPrefabs.FirstOrDefault(
                p => p.name.IndexOf("Pizza_Projectile", StringComparison.OrdinalIgnoreCase) >= 0);

        if (bottleProjectile == null)
        {
            Debug.LogWarning("[StreetDashSceneAutoWirer] Bottle_Projectile prefab not found in Assets/Prefabs.");
        }
        if (pizzaProjectile == null)
        {
            Debug.LogWarning("[StreetDashSceneAutoWirer] Pizza_Projectile prefab not found in Assets/Prefabs.");
        }

        SerializedObject so = new SerializedObject(weaponSystem);
        if (playerController != null)
        {
            SetObjectReference(so, "playerController", playerController);
        }
        SetObjectReference(so, "bottleProjectilePrefab", bottleProjectile);
        SetObjectReference(so, "pizzaProjectilePrefab", pizzaProjectile);
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(weaponSystem);

        summary.Add(
            $"Wired WeaponSystem '{weaponSystem.name}' (Bottle: {(bottleProjectile != null ? bottleProjectile.name : "MISSING")}, " +
            $"Pizza: {(pizzaProjectile != null ? pizzaProjectile.name : "MISSING")}).");
    }

    private static void WireTrackSpawner(
        TrackSpawner trackSpawner,
        PlayerController playerController,
        GameObject groundPrefab,
        List<string> summary)
    {
        if (trackSpawner == null)
        {
            return;
        }

        if (groundPrefab == null)
        {
            Debug.LogWarning($"[StreetDashSceneAutoWirer] Ground prefab not found at {GroundPrefabPath}.");
        }

        SerializedObject so = new SerializedObject(trackSpawner);
        SetObjectReference(so, "playerTransform", playerController != null ? playerController.transform : null);
        SetObjectReference(so, "startingSegmentPrefab", groundPrefab);
        SetObjectArray(
            so,
            "trackSegmentPrefabs",
            groundPrefab != null ? new List<GameObject> { groundPrefab } : new List<GameObject>());
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(trackSpawner);

        summary.Add(
            $"Wired TrackSpawner '{trackSpawner.name}' " +
            $"(Player: {(playerController != null ? playerController.name : "MISSING")}, " +
            $"Ground: {(groundPrefab != null ? groundPrefab.name : "MISSING")}).");
    }

    private static void UpdateGroundPrefabWithScenery(List<string> summary)
    {
        GameObject groundAsset = AssetDatabase.LoadAssetAtPath<GameObject>(GroundPrefabPath);
        if (groundAsset == null)
        {
            Debug.LogWarning($"[StreetDashSceneAutoWirer] Cannot update Ground prefab; missing at {GroundPrefabPath}.");
            return;
        }

        Material curbMat = GetOrCreateMaterial("StreetDash_CurbWall", new Color(0.55f, 0.56f, 0.58f));
        Material buildingMatA = GetOrCreateMaterial("StreetDash_BuildingA", new Color(0.76f, 0.72f, 0.66f));
        Material buildingMatB = GetOrCreateMaterial("StreetDash_BuildingB", new Color(0.58f, 0.63f, 0.68f));
        Material buildingMatC = GetOrCreateMaterial("StreetDash_BuildingC", new Color(0.72f, 0.56f, 0.50f));
        Material trunkMat = GetOrCreateMaterial("StreetDash_TreeTrunk", new Color(0.42f, 0.28f, 0.16f));
        Material foliageMat = GetOrCreateMaterial("StreetDash_TreeFoliage", new Color(0.24f, 0.52f, 0.22f));
        Material[] buildingMats = { buildingMatA, buildingMatB, buildingMatC };

        List<GameObject> decorativePrefabs = new List<GameObject>();
        foreach (string path in DecorativeCourseLibraryPrefabs)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
            {
                decorativePrefabs.Add(prefab);
            }
        }

        GameObject groundRoot = PrefabUtility.LoadPrefabContents(GroundPrefabPath);
        try
        {
            Transform existing = groundRoot.transform.Find(SceneryContainerName);
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            // Compensate for Ground root's non-uniform scale (e.g., 1.5, 1, 3) so child
            // coordinates and sizes are authored in 1:1 world units.
            Vector3 rootScale = groundRoot.transform.localScale;
            float invX = Mathf.Abs(rootScale.x) > 0.0001f ? 1f / rootScale.x : 1f;
            float invY = Mathf.Abs(rootScale.y) > 0.0001f ? 1f / rootScale.y : 1f;
            float invZ = Mathf.Abs(rootScale.z) > 0.0001f ? 1f / rootScale.z : 1f;

            GameObject container = new GameObject(SceneryContainerName);
            container.transform.SetParent(groundRoot.transform, false);
            container.transform.localPosition = Vector3.zero;
            container.transform.localRotation = Quaternion.identity;
            container.transform.localScale = new Vector3(invX, invY, invZ);

            // Side curb/wall borders running full 30-unit Z length at X = -8 and X = +8.
            CreateCurbWall(container.transform, "Left_CurbWall", -8f, curbMat);
            CreateCurbWall(container.transform, "Right_CurbWall", 8f, curbMat);

            int propCounter = 0;
            float[] propZPositions = { -12f, -6f, 0f, 6f, 12f };
            float[] treeZPositions = { -10f, -2f, 6f, 13f };
            float[] buildingZPositions = { -10f, -2f, 6f, 12f };

            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float side = sideIndex == 0 ? -1f : 1f;
                string sideLabel = side < 0f ? "Left" : "Right";

                // Decorative Course Library props at X = +-10.5.
                for (int i = 0; i < propZPositions.Length; i++)
                {
                    if (decorativePrefabs.Count == 0)
                    {
                        break;
                    }

                    GameObject prefab = decorativePrefabs[propCounter % decorativePrefabs.Count];
                    propCounter++;

                    GameObject instance = PrefabUtility.InstantiatePrefab(prefab, container.transform) as GameObject;
                    if (instance != null)
                    {
                        instance.name = $"{sideLabel}_Prop_{prefab.name}_{i}";
                        instance.transform.localPosition = new Vector3(side * 10.5f, 0f, propZPositions[i]);
                        instance.transform.localRotation = Quaternion.Euler(0f, side < 0f ? 90f : -90f, 0f);
                    }
                }

                // Simple stylized trees at X = +-11.5.
                for (int i = 0; i < treeZPositions.Length; i++)
                {
                    float xPos = side * 11.5f;
                    float zPos = treeZPositions[i];
                    CreateSimpleTree(container.transform, $"{sideLabel}_Tree_{i}", new Vector3(xPos, 0f, zPos), trunkMat, foliageMat);
                }

                // Stylized street buildings at X = +-15.
                for (int i = 0; i < buildingZPositions.Length; i++)
                {
                    float height = 6f + ((i * 2 + sideIndex * 3) % 7); // 6..12 units tall
                    float width = 5f;
                    float depth = 6.5f;
                    Material mat = buildingMats[(i + sideIndex) % buildingMats.Length];
                    CreateBuilding(
                        container.transform,
                        $"{sideLabel}_Building_{i}",
                        new Vector3(side * 15f, height * 0.5f, buildingZPositions[i]),
                        new Vector3(width, height, depth),
                        mat);
                }
            }

            PrefabUtility.SaveAsPrefabAsset(groundRoot, GroundPrefabPath);
            summary.Add(
                $"Updated {GroundPrefabPath}: added left/right curb walls at X=±8, " +
                $"{decorativePrefabs.Count} Course Library prop types, trees, and buildings on both sides.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(groundRoot);
        }
    }

    private static void CreateCurbWall(Transform parent, string name, float xPos, Material mat)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.SetParent(parent, false);
        wall.transform.localPosition = new Vector3(xPos, 0.5f, 0f);
        wall.transform.localRotation = Quaternion.identity;
        wall.transform.localScale = new Vector3(1f, 1f, 30f);

        Renderer renderer = wall.GetComponent<Renderer>();
        if (renderer != null && mat != null)
        {
            renderer.sharedMaterial = mat;
        }
    }

    private static void CreateSimpleTree(
        Transform parent,
        string name,
        Vector3 localPosition,
        Material trunkMat,
        Material foliageMat)
    {
        GameObject tree = new GameObject(name);
        tree.transform.SetParent(parent, false);
        tree.transform.localPosition = localPosition;
        tree.transform.localRotation = Quaternion.identity;

        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(tree.transform, false);
        trunk.transform.localPosition = new Vector3(0f, 1.25f, 0f);
        trunk.transform.localScale = new Vector3(0.45f, 1.25f, 0.45f);
        Renderer trunkRenderer = trunk.GetComponent<Renderer>();
        if (trunkRenderer != null && trunkMat != null)
        {
            trunkRenderer.sharedMaterial = trunkMat;
        }

        GameObject canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        canopy.name = "Canopy";
        canopy.transform.SetParent(tree.transform, false);
        canopy.transform.localPosition = new Vector3(0f, 3.1f, 0f);
        canopy.transform.localScale = new Vector3(2.2f, 2.2f, 2.2f);
        Renderer canopyRenderer = canopy.GetComponent<Renderer>();
        if (canopyRenderer != null && foliageMat != null)
        {
            canopyRenderer.sharedMaterial = foliageMat;
        }
    }

    private static void CreateBuilding(
        Transform parent,
        string name,
        Vector3 localPosition,
        Vector3 localScale,
        Material mat)
    {
        GameObject building = GameObject.CreatePrimitive(PrimitiveType.Cube);
        building.name = name;
        building.transform.SetParent(parent, false);
        building.transform.localPosition = localPosition;
        building.transform.localRotation = Quaternion.identity;
        building.transform.localScale = localScale;

        Renderer renderer = building.GetComponent<Renderer>();
        if (renderer != null && mat != null)
        {
            renderer.sharedMaterial = mat;
        }
    }

    private static Material GetOrCreateMaterial(string materialName, Color color)
    {
        if (!AssetDatabase.IsValidFolder(MaterialsFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Materials");
        }

        string path = $"{MaterialsFolder}/{materialName}.mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            return existing;
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = new Material(shader) { name = materialName };
        if (mat.HasProperty("_BaseColor"))
        {
            mat.SetColor("_BaseColor", color);
        }
        if (mat.HasProperty("_Color"))
        {
            mat.SetColor("_Color", color);
        }

        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static void WirePlayerAnimatorAndParticles(PlayerController playerController, List<string> summary)
    {
        if (playerController == null)
        {
            return;
        }

        GameObject playerObj = playerController.gameObject;

        // Assign SimpleCharacter Animator Controller if missing, and force applyRootMotion = false.
        Animator animator = playerObj.GetComponentInChildren<Animator>(true);
        if (animator != null)
        {
            Undo.RecordObject(animator, "Configure Player Animator");
            if (animator.runtimeAnimatorController == null)
            {
                RuntimeAnimatorController controller = LoadAnimatorController();
                if (controller != null)
                {
                    animator.runtimeAnimatorController = controller;
                    summary.Add($"Assigned Animator Controller '{controller.name}' to '{animator.name}'.");
                }
                else
                {
                    Debug.LogWarning("[StreetDashSceneAutoWirer] Could not find SimpleCharacter/SimpleFarmer Animator Controller in Course Library.");
                }
            }

            animator.applyRootMotion = false;
            EditorUtility.SetDirty(animator);
        }
        else
        {
            Debug.LogWarning($"[StreetDashSceneAutoWirer] No Animator found on '{playerObj.name}' or its children.");
        }

        // Attach FX_DirtSplatter and FX_Explosion_Smoke as children of Player with playOnAwake = false.
        ParticleSystem dirtParticle = EnsureChildParticle(
            playerObj.transform,
            DirtParticlePrefabPath,
            "FX_DirtSplatter",
            new Vector3(0f, 0.1f, -0.3f),
            summary);

        ParticleSystem explosionParticle = EnsureChildParticle(
            playerObj.transform,
            ExplosionParticlePrefabPath,
            "FX_Explosion_Smoke",
            new Vector3(0f, 1.0f, 0f),
            summary);

        SerializedObject playerSo = new SerializedObject(playerController);
        SetObjectReference(playerSo, "dirtParticle", dirtParticle);
        SetObjectReference(playerSo, "explosionParticle", explosionParticle);
        playerSo.ApplyModifiedProperties();
        EditorUtility.SetDirty(playerController);

        summary.Add(
            $"Wired PlayerController particles (dirtParticle: {(dirtParticle != null ? dirtParticle.name : "MISSING")}, " +
            $"explosionParticle: {(explosionParticle != null ? explosionParticle.name : "MISSING")}).");
    }

    private static RuntimeAnimatorController LoadAnimatorController()
    {
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimatorControllerPath);
        if (controller != null)
        {
            return controller;
        }

        string[] guids = AssetDatabase.FindAssets("t:AnimatorController", new[] { "Assets/Course Library" });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.IndexOf("SimpleCharacter", StringComparison.OrdinalIgnoreCase) >= 0 ||
                path.IndexOf("SimpleFarmer", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);
                if (controller != null)
                {
                    return controller;
                }
            }
        }

        return null;
    }

    private static ParticleSystem EnsureChildParticle(
        Transform parent,
        string prefabPath,
        string childName,
        Vector3 localPosition,
        List<string> summary)
    {
        Transform existing = parent.Find(childName);
        GameObject instance = existing != null ? existing.gameObject : null;

        if (instance == null)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[StreetDashSceneAutoWirer] Particle prefab not found at {prefabPath}.");
                return null;
            }

            instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (instance == null)
            {
                return null;
            }

            Undo.RegisterCreatedObjectUndo(instance, $"Add {childName} to Player");
            instance.name = childName;
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = Quaternion.identity;
            summary.Add($"Attached particle prefab '{childName}' as child of '{parent.name}'.");
        }

        ParticleSystem[] particleSystems = instance.GetComponentsInChildren<ParticleSystem>(true);
        foreach (ParticleSystem ps in particleSystems)
        {
            Undo.RecordObject(ps, $"Disable playOnAwake on {ps.name}");
            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            EditorUtility.SetDirty(ps);
        }

        ParticleSystem rootPs = instance.GetComponent<ParticleSystem>();
        return rootPs != null ? rootPs : instance.GetComponentInChildren<ParticleSystem>(true);
    }

    private static void FixPlayerAndCamera(PlayerController playerController, List<string> summary)
    {
        if (playerController == null)
        {
            return;
        }

        GameObject playerObj = playerController.gameObject;
        Undo.RecordObject(playerObj.transform, "Set Player Start Position");
        playerObj.transform.position = new Vector3(0f, 0.1f, 0f);
        playerObj.tag = "Player";

        Animator[] animators = playerObj.GetComponentsInChildren<Animator>(true);
        foreach (Animator animator in animators)
        {
            Undo.RecordObject(animator, "Disable Root Motion");
            animator.applyRootMotion = false;
            EditorUtility.SetDirty(animator);
        }

        EditorUtility.SetDirty(playerObj);
        summary.Add(
            $"Positioned Player '{playerObj.name}' at (0, 0.1, 0), tagged 'Player', " +
            $"disabled applyRootMotion on {animators.Length} Animator(s).");

        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            mainCamera = Object.FindFirstObjectByType<Camera>();
        }

        if (mainCamera != null)
        {
            Undo.SetTransformParent(mainCamera.transform, playerObj.transform, "Parent Main Camera to Player");
            mainCamera.transform.SetParent(playerObj.transform, false);
            mainCamera.transform.localPosition = new Vector3(0f, 5f, -7f);
            mainCamera.transform.localRotation = Quaternion.Euler(15f, 0f, 0f);
            EditorUtility.SetDirty(mainCamera.transform);
            summary.Add(
                $"Parented Camera '{mainCamera.name}' to Player at local (0, 5, -7), rotation (15, 0, 0).");

            AudioSource audioSource = mainCamera.GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = Undo.AddComponent<AudioSource>(mainCamera.gameObject);
            }
            else
            {
                Undo.RecordObject(audioSource, "Configure Main Camera Music AudioSource");
            }

            AudioClip musicClip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicClipPath);
            if (musicClip != null)
            {
                audioSource.clip = musicClip;
            }
            else
            {
                Debug.LogWarning($"[StreetDashSceneAutoWirer] Music clip not found at {MusicClipPath}.");
            }

            audioSource.loop = true;
            audioSource.volume = 0.3f;
            audioSource.playOnAwake = true;
            EditorUtility.SetDirty(audioSource);
            summary.Add(
                $"Configured AudioSource on '{mainCamera.name}' (clip: {(musicClip != null ? musicClip.name : "MISSING")}, loop: true, volume: 0.3).");
        }
        else
        {
            Debug.LogWarning("[StreetDashSceneAutoWirer] Main Camera not found in the active scene.");
        }
    }

    private static void SetObjectReference(SerializedObject so, string propertyName, Object value)
    {
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop == null)
        {
            Debug.LogWarning($"[StreetDashSceneAutoWirer] SerializedProperty '{propertyName}' not found on {so.targetObject.GetType().Name}.");
            return;
        }

        prop.objectReferenceValue = value;
    }

    private static void SetObjectArray(SerializedObject so, string propertyName, List<GameObject> values)
    {
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop == null || !prop.isArray)
        {
            Debug.LogWarning($"[StreetDashSceneAutoWirer] Array SerializedProperty '{propertyName}' not found on {so.targetObject.GetType().Name}.");
            return;
        }

        prop.ClearArray();
        prop.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++)
        {
            prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}
