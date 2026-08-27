using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Authoring and diagnostics for the external plant models stored under
/// Assets/Art. Runtime placement is handled by PlantVisualizer.
/// </summary>
public static class PlantAssetAuthoringSetup
{
    private const string GeneratedRoot = "Assets/Art/Generated/Plants";
    private const string PrefabFolder = GeneratedRoot + "/Prefabs";
    private const string MaterialFolder = GeneratedRoot + "/Materials";
    private const string MeshFolder = GeneratedRoot + "/Meshes";
    private const string TextureFolder = GeneratedRoot + "/Textures";
    private const string CatalogPath = "Assets/Resources/PlantVisualCatalog.asset";

    private static readonly Dictionary<EntityType, string> ModelPaths = new()
    {
        { EntityType.Grass, "Assets/Art/grass/source/Grass.fbx" },
        { EntityType.Bush, "Assets/Art/stylized-bush/source/stylized bush.fbx" },
        { EntityType.Tree, "Assets/Art/pine-tree-low-poly/source/pine tree.fbx" },
        { EntityType.Carrot, "Assets/Art/carrot-c4d-and-fbx/source/carrot1.fbx" },
        { EntityType.Sunflower, "Assets/Art/sunflower-pvz-garden-warfare/source/Sunflower.fbx" },
        { EntityType.Pumpkin, "Assets/Art/pumpkin/source/pumpkin 1.fbx" },
        { EntityType.Cactus, "Assets/Art/low-poly-cactus/source/2.fbx" },
    };

    [MenuItem("Tools/CodeFarm/Art/Build Plant Visual Assets")]
    public static void Run()
    {
        SanitizeModelImports();
        RecreateGeneratedFolders();

        // The imported Grass FBX is only crossed image cards. Gameplay grass
        // now uses authored low-poly blade geometry instead of that billboard.
        Texture2D grassTexture = null;
        Texture2D bushTexture = BuildAlbedoAlpha(
            "Bush_AlbedoAlpha",
            "Assets/Art/stylized-bush/textures/9.png",
            "Assets/Art/stylized-bush/textures/9 alpha.png");

        var generatedPrefabs = new Dictionary<EntityType, GameObject>();
        foreach (KeyValuePair<EntityType, string> pair in ModelPaths)
        {
            GameObject instance;
            if (pair.Key == EntityType.Grass)
            {
                instance = BuildVolumetricGrassModel();
            }
            else
            {
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(pair.Value);
                if (model == null)
                    throw new FileNotFoundException($"Missing {pair.Key} model", pair.Value);

                instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
                if (instance == null) instance = Object.Instantiate(model);
            }
            instance.name = pair.Key + "_Model";
            RemoveEmbeddedSceneComponents(instance);
            RemoveColliders(instance);
            if (pair.Key == EntityType.Cactus)
                RemoveCactusPot(instance);
            if (pair.Key == EntityType.Tree)
                DensifyTreeCanopy(instance);
            if (pair.Key != EntityType.Grass)
                AssignGeneratedMaterials(pair.Key, instance, grassTexture, bushTexture);
            if (pair.Key == EntityType.Tree)
                AddTreeCanopyCore(instance);
            if (pair.Key == EntityType.Pumpkin)
                AddUprightPumpkinStem(instance);

            if (pair.Key == EntityType.Cactus)
            {
                GameObject combined = CombineStaticMeshes(instance, pair.Key);
                Object.DestroyImmediate(instance);
                instance = combined;
            }

            string prefabPath = $"{PrefabFolder}/{pair.Key}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, prefabPath);
            Object.DestroyImmediate(instance);
            if (prefab == null) throw new System.InvalidOperationException("Could not save " + prefabPath);
            generatedPrefabs[pair.Key] = prefab;

            Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
            Debug.Log($"[PlantAsset] Built {pair.Key}: {renderers.Length} renderer(s) -> {prefabPath}");
        }

        PlantVisualCatalog catalog = AssetDatabase.LoadAssetAtPath<PlantVisualCatalog>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<PlantVisualCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        catalog.entries = new[]
        {
            Entry(EntityType.Grass, generatedPrefabs, 1.55f, 0.72f),
            Entry(EntityType.Bush, generatedPrefabs, 1.48f, 0.86f),
            Entry(EntityType.Tree, generatedPrefabs, 1.90f, 2.05f),
            Entry(EntityType.Carrot, generatedPrefabs, 0.58f, 0.86f, 4, 0.22f,
                new Vector3(0f, 0f, 90f), 0.31f, useGridLayout: true),
            Entry(EntityType.Pumpkin, generatedPrefabs, 1.55f, 0.78f),
            // FBX mặc định quay mặt hoa ra xa camera gameplay. Cố định yaw
            // thay vì random để mọi bông cùng hướng phần đầu hoa về camera.
            Entry(EntityType.Sunflower, generatedPrefabs, 1.34f, 1.58f,
                rotation: new Vector3(0f, 180f, 0f)),
            Entry(EntityType.Cactus, generatedPrefabs, 1.46f, 1.62f),
        };
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[PlantAsset] BUILD COMPLETE - generated prefabs and PlantVisualCatalog are ready.");
    }

    /// <summary>
    /// Plant FBX files are presentation assets, never scene rigs. Some source
    /// packages (notably Carrot) contain an authoring camera; importing it
    /// would multiply that camera once per spawned plant cluster.
    /// </summary>
    [MenuItem("Tools/CodeFarm/Art/Sanitize Plant Model Imports")]
    public static void SanitizeModelImports()
    {
        int changed = 0;
        foreach (string path in ModelPaths.Values.Distinct())
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
                continue;

            if (!importer.importCameras && !importer.importLights)
                continue;

            importer.importCameras = false;
            importer.importLights = false;
            importer.SaveAndReimport();
            changed++;
        }

        Debug.Log($"[PlantAsset] Sanitized plant model imports: {changed} source file(s) changed; " +
                  "embedded cameras and lights are disabled.");
    }

    [MenuItem("Tools/CodeFarm/Art/Capture Plant Visual Preview")]
    public static void CapturePreview()
    {
        AmbientMode previousAmbientMode = RenderSettings.ambientMode;
        Color previousAmbientLight = RenderSettings.ambientLight;
        float previousAmbientIntensity = RenderSettings.ambientIntensity;
        Material previousSkybox = RenderSettings.skybox;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.72f, 0.75f, 0.78f);
        RenderSettings.ambientIntensity = 1.15f;
        RenderSettings.skybox = null;

        GameObject root = new GameObject("PlantVisualPreview");
        Material tileMaterial = new Material(
            Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard"));
        tileMaterial.color = new Color(0.42f, 0.22f, 0.10f);
        if (tileMaterial.HasProperty("_BaseColor"))
            tileMaterial.SetColor("_BaseColor", new Color(0.42f, 0.22f, 0.10f));

        EntityType[] types =
        {
            EntityType.Grass, EntityType.Bush, EntityType.Tree, EntityType.Carrot,
            EntityType.Pumpkin, EntityType.Sunflower, EntityType.Cactus,
        };
        Vector3[] positions =
        {
            new(-2.4f, 0f, 0.8f), new(-0.8f, 0f, 0.8f), new(0.8f, 0f, 0.8f),
            new(2.4f, 0f, 0.8f), new(-1.6f, 0f, -1.0f), new(0f, 0f, -1.0f),
            new(1.6f, 0f, -1.0f),
        };

        for (int i = 0; i < types.Length; i++)
        {
            GameObject tile = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tile.name = "PreviewTile_" + types[i];
            tile.transform.SetParent(root.transform, false);
            tile.transform.position = positions[i];
            tile.transform.localScale = new Vector3(0.92f, 0.12f, 0.92f);
            tile.GetComponent<Renderer>().sharedMaterial = tileMaterial;
            Object.DestroyImmediate(tile.GetComponent<Collider>());

            GameObject visual = PlantVisualizer.CreateVisual(types[i], tile.transform);
            PlantBase plant = PlantFactory.Create(types[i]);
            if (plant != null)
            {
                plant.ElapsedTime = plant.MaxGrowTime;
                PlantVisualizer.UpdateVisual(visual, plant);
            }
        }

        GameObject lightObject = new GameObject("PreviewLight");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.35f;
        light.color = new Color(1f, 0.94f, 0.82f);
        light.shadows = LightShadows.None;
        lightObject.transform.rotation = Quaternion.Euler(42f, -32f, 0f);

        GameObject fillLightObject = new GameObject("PreviewFillLight");
        Light fillLight = fillLightObject.AddComponent<Light>();
        fillLight.type = LightType.Directional;
        fillLight.intensity = 0.8f;
        fillLight.color = new Color(0.68f, 0.78f, 1f);
        fillLight.shadows = LightShadows.None;
        fillLightObject.transform.rotation = Quaternion.Euler(52f, 145f, 0f);

        GameObject cameraObject = new GameObject("PreviewCamera");
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.40f, 0.39f, 0.37f);
        camera.orthographic = true;
        camera.orthographicSize = 3.8f;
        Vector3 target = new Vector3(0f, 0.55f, -0.05f);
        camera.transform.position = target + new Vector3(5.8f, 6.8f, -7.5f);
        camera.transform.LookAt(target);

        const int width = 1600;
        const int height = 900;
        var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        RenderTexture previousActive = RenderTexture.active;
        camera.targetTexture = renderTexture;
        camera.Render();
        RenderTexture.active = renderTexture;
        var screenshot = new Texture2D(width, height, TextureFormat.RGBA32, false);
        screenshot.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
        screenshot.Apply();

        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string outputDirectory = Path.Combine(projectRoot, "output", "plant-visual-qa");
        Directory.CreateDirectory(outputDirectory);
        string outputPath = Path.Combine(outputDirectory, "plant-assets-preview.png");
        File.WriteAllBytes(outputPath, screenshot.EncodeToPNG());

        camera.targetTexture = null;
        RenderTexture.active = previousActive;
        Object.DestroyImmediate(screenshot);
        Object.DestroyImmediate(renderTexture);
        Object.DestroyImmediate(cameraObject);
        Object.DestroyImmediate(lightObject);
        Object.DestroyImmediate(fillLightObject);
        Object.DestroyImmediate(root);
        Object.DestroyImmediate(tileMaterial);
        RenderSettings.ambientMode = previousAmbientMode;
        RenderSettings.ambientLight = previousAmbientLight;
        RenderSettings.ambientIntensity = previousAmbientIntensity;
        RenderSettings.skybox = previousSkybox;
        AssetDatabase.Refresh();
        Debug.Log("[PlantAsset] PREVIEW CAPTURED: " + outputPath);
    }

    private static PlantVisualCatalog.Entry Entry(EntityType type,
        Dictionary<EntityType, GameObject> prefabs, float width, float height,
        int count = 1, float scatter = 0f, Vector3 rotation = default,
        float groundSinkRatio = 0f, bool useGridLayout = false)
    {
        return new PlantVisualCatalog.Entry
        {
            entityType = type,
            prefab = prefabs[type],
            instanceWidth = width,
            instanceHeight = height,
            instanceCount = count,
            scatterRadius = scatter,
            rotationEuler = rotation,
            groundSinkRatio = groundSinkRatio,
            useGridLayout = useGridLayout,
            randomizeYaw = type != EntityType.Sunflower && !useGridLayout,
        };
    }

    private static void RecreateGeneratedFolders()
    {
        if (AssetDatabase.IsValidFolder(GeneratedRoot)) AssetDatabase.DeleteAsset(GeneratedRoot);
        EnsureFolder("Assets/Art", "Generated");
        EnsureFolder("Assets/Art/Generated", "Plants");
        EnsureFolder(GeneratedRoot, "Prefabs");
        EnsureFolder(GeneratedRoot, "Materials");
        EnsureFolder(GeneratedRoot, "Meshes");
        EnsureFolder(GeneratedRoot, "Textures");
    }

    private static void EnsureFolder(string parent, string child)
    {
        string path = parent + "/" + child;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
    }

    private static GameObject BuildVolumetricGrassModel()
    {
        const int shadeCount = 3;
        const int bladeCount = 42;
        string[] shadeNames = { "Dark", "Mid", "Light" };
        Color[] shadeColors =
        {
            new(0.10f, 0.38f, 0.08f),
            new(0.18f, 0.56f, 0.12f),
            new(0.34f, 0.72f, 0.16f),
        };

        GameObject root = new GameObject("Grass_VolumetricModel");
        for (int shade = 0; shade < shadeCount; shade++)
        {
            Mesh mesh = BuildGrassBladeMesh(shade, shadeCount, bladeCount);
            string meshPath = $"{MeshFolder}/Grass_Blades_{shadeNames[shade]}.asset";
            AssetDatabase.CreateAsset(mesh, meshPath);

            Material material = CreateSolidUnlitMaterial(
                "Grass_Blades_" + shadeNames[shade], shadeColors[shade]);

            GameObject child = new GameObject("GrassBlades_" + shadeNames[shade]);
            child.transform.SetParent(root.transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        return root;
    }

    private static Mesh BuildGrassBladeMesh(int shadeIndex, int shadeCount, int bladeCount)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        const float goldenAngle = 137.50776f * Mathf.Deg2Rad;

        for (int blade = shadeIndex; blade < bladeCount; blade += shadeCount)
        {
            var random = new System.Random(7341 + blade * 977);
            float radial01 = (blade + 0.5f) / bladeCount;
            float angle = blade * goldenAngle + RandomRange(random, -0.16f, 0.16f);
            float radius = 0.48f * Mathf.Sqrt(radial01);
            Vector3 center = new(
                Mathf.Cos(angle) * radius + RandomRange(random, -0.035f, 0.035f),
                0f,
                Mathf.Sin(angle) * radius + RandomRange(random, -0.035f, 0.035f));
            float height = RandomRange(random, 0.66f, 1.04f);
            float width = RandomRange(random, 0.085f, 0.145f);
            float thickness = RandomRange(random, 0.025f, 0.052f);
            float yaw = RandomRange(random, 0f, Mathf.PI * 2f);
            Vector3 lean = new(
                RandomRange(random, -0.13f, 0.13f),
                0f,
                RandomRange(random, -0.13f, 0.13f));
            AppendGrassBlade(vertices, triangles, center, height, width, thickness, yaw, lean);
        }

        var mesh = new Mesh
        {
            name = "Grass_VolumetricBlades_" + shadeIndex,
            indexFormat = IndexFormat.UInt32,
        };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void AppendGrassBlade(List<Vector3> vertices, List<int> triangles,
        Vector3 center, float height, float width, float thickness, float yaw, Vector3 lean)
    {
        Vector3 right = new(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
        Vector3 forward = new(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
        Vector3 baseRight = right * (width * 0.5f);
        Vector3 baseForward = forward * (thickness * 0.5f);
        Vector3 middle = center + Vector3.up * (height * 0.58f) + lean * 0.45f;
        Vector3 middleRight = right * (width * 0.31f);
        Vector3 middleForward = forward * (thickness * 0.34f);
        Vector3 tip = center + Vector3.up * height + lean;
        int start = vertices.Count;

        vertices.Add(center - baseRight - baseForward);
        vertices.Add(center + baseRight - baseForward);
        vertices.Add(center + baseRight + baseForward);
        vertices.Add(center - baseRight + baseForward);
        vertices.Add(middle - middleRight - middleForward);
        vertices.Add(middle + middleRight - middleForward);
        vertices.Add(middle + middleRight + middleForward);
        vertices.Add(middle - middleRight + middleForward);
        vertices.Add(tip);

        int[] bladeTriangles =
        {
            0, 2, 1, 0, 3, 2,
            0, 1, 5, 0, 5, 4,
            1, 2, 6, 1, 6, 5,
            2, 3, 7, 2, 7, 6,
            3, 0, 4, 3, 4, 7,
            4, 5, 8, 5, 6, 8, 6, 7, 8, 7, 4, 8,
        };
        for (int i = 0; i < bladeTriangles.Length; i++)
            triangles.Add(start + bladeTriangles[i]);
    }

    private static float RandomRange(System.Random random, float min, float max)
    {
        return Mathf.Lerp(min, max, (float)random.NextDouble());
    }

    private static Material CreateSolidUnlitMaterial(string name, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
        var material = new Material(shader) { name = name, color = color };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0f);
        AssetDatabase.CreateAsset(material, $"{MaterialFolder}/{name}.mat");
        return material;
    }

    private static void AssignGeneratedMaterials(EntityType type, GameObject instance,
        Texture2D grassTexture, Texture2D bushTexture)
    {
        var generated = new Dictionary<Material, Material>();
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer renderer in renderers)
        {
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            Material[] sourceMaterials = renderer.sharedMaterials;
            var replacements = new Material[sourceMaterials.Length];
            for (int i = 0; i < sourceMaterials.Length; i++)
            {
                Material source = sourceMaterials[i];
                if (source == null) continue;
                if (!generated.TryGetValue(source, out Material replacement))
                {
                    replacement = CreateGeneratedMaterial(type, source, grassTexture, bushTexture);
                    generated[source] = replacement;
                }
                replacements[i] = replacement;
            }
            renderer.sharedMaterials = replacements;
        }
    }

    private static Material CreateGeneratedMaterial(EntityType type, Material source,
        Texture2D grassTexture, Texture2D bushTexture)
    {
        // Plant readability must not depend on the light rig of each gameplay scene.
        // The source packs use several incompatible material pipelines, so normalize
        // every generated plant to the same stylized URP Unlit presentation.
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        shader ??= Shader.Find("Standard");
        Material material = new Material(shader) { name = type + "_" + Sanitize(source.name) };
        material.shader = shader;
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.22f);
        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 0f);
        if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 1f);
        material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        ApplyPalette(type, source != null ? source.name : string.Empty, material);

        Texture2D texture = ResolveTexture(type, source != null ? source.name : string.Empty,
            grassTexture, bushTexture);
        if (texture == null && source != null) texture = source.mainTexture as Texture2D;
        if (texture != null)
        {
            material.mainTexture = texture;
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
        }

        bool alphaClip = type == EntityType.Grass || type == EntityType.Bush ||
                         type == EntityType.Sunflower;
        if (alphaClip)
        {
            if (material.HasProperty("_AlphaClip")) material.SetFloat("_AlphaClip", 1f);
            if (material.HasProperty("_Cutoff")) material.SetFloat("_Cutoff", 0.32f);
            if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0f);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)RenderQueue.AlphaTest;
        }

        string path = $"{MaterialFolder}/{Sanitize(material.name)}.mat";
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void ApplyPalette(EntityType type, string sourceName, Material material)
    {
        string name = sourceName.ToLowerInvariant();
        Color? color = null;
        switch (type)
        {
            case EntityType.Tree:
                color = name.Contains("005")
                    ? new Color(0.38f, 0.20f, 0.08f)
                    : name.Contains("014")
                        ? new Color(0.18f, 0.48f, 0.15f)
                        : new Color(0.28f, 0.64f, 0.20f);
                break;
            case EntityType.Pumpkin:
                // The source's second submesh protrudes sideways and does not
                // read as an upright stem. Blend it into the fruit; a clean
                // vertical green stem is authored separately below.
                color = new Color(1f, 0.43f, 0.04f);
                break;
            case EntityType.Cactus:
                color = name.Contains("002") ? new Color(0.88f, 0.86f, 0.72f) :
                    name.Contains("003") ? new Color(0.38f, 0.22f, 0.07f) :
                    name.Contains("004") ? new Color(0.08f, 0.46f, 0.15f) :
                    name.Contains("005") ? new Color(0.90f, 0.14f, 0.38f) :
                    name.Contains("006") ? new Color(0.92f, 0.78f, 0.08f) :
                    name.Contains("007") ? new Color(0.34f, 0.22f, 0.04f) :
                    new Color(0.12f, 0.62f, 0.22f);
                break;
        }

        if (!color.HasValue) return;
        material.color = color.Value;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color.Value);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color.Value);
    }

    private static Texture2D ResolveTexture(EntityType type, string materialName,
        Texture2D grassTexture, Texture2D bushTexture)
    {
        if (type == EntityType.Grass) return grassTexture;
        if (type == EntityType.Bush) return bushTexture;
        if (type != EntityType.Sunflower) return null;

        string normalized = materialName.ToLowerInvariant();
        string file = normalized.Contains("hand") ? "sunflower_hand_d.png" :
            normalized.Contains("head") ? "sunflower_head_d.png" :
            normalized.Contains("eyeball_r") ? "eyeball_r.png" :
            normalized.Contains("eyeball_l") ? "eyeball_l.png" :
            "sunflower_body_d.png";
        return AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/Art/sunflower-pvz-garden-warfare/textures/" + file);
    }

    private static Texture2D BuildAlbedoAlpha(string assetName, string albedoPath, string maskPath)
    {
        bool albedoReadable = SetReadable(albedoPath, true);
        bool maskReadable = SetReadable(maskPath, true);
        Texture2D albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
        Texture2D mask = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
        if (albedo == null || mask == null || albedo.width != mask.width || albedo.height != mask.height)
            throw new System.InvalidOperationException("Invalid albedo/alpha pair: " + albedoPath);

        Color32[] colors = albedo.GetPixels32();
        Color32[] masks = mask.GetPixels32();
        for (int i = 0; i < colors.Length; i++)
            colors[i].a = (byte)Mathf.Max(masks[i].r, Mathf.Max(masks[i].g, masks[i].b));

        var combined = new Texture2D(albedo.width, albedo.height, TextureFormat.RGBA32, true)
        {
            name = assetName,
        };
        combined.SetPixels32(colors);
        combined.Apply(true, false);
        string outputPath = $"{TextureFolder}/{assetName}.png";
        File.WriteAllBytes(Path.GetFullPath(outputPath), combined.EncodeToPNG());
        Object.DestroyImmediate(combined);
        AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceSynchronousImport);

        TextureImporter generatedImporter = AssetImporter.GetAtPath(outputPath) as TextureImporter;
        if (generatedImporter != null)
        {
            generatedImporter.alphaIsTransparency = true;
            generatedImporter.mipmapEnabled = true;
            generatedImporter.SaveAndReimport();
        }
        SetReadable(albedoPath, albedoReadable);
        SetReadable(maskPath, maskReadable);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(outputPath);
    }

    private static bool SetReadable(string path, bool readable)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return false;
        bool previous = importer.isReadable;
        if (previous != readable)
        {
            importer.isReadable = readable;
            importer.SaveAndReimport();
        }
        return previous;
    }

    private static GameObject CombineStaticMeshes(GameObject source, EntityType type)
    {
        var groups = new Dictionary<Material, List<CombineInstance>>();
        foreach (MeshRenderer renderer in source.GetComponentsInChildren<MeshRenderer>(true))
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) continue;
            Material[] materials = renderer.sharedMaterials;
            for (int subMesh = 0; subMesh < filter.sharedMesh.subMeshCount; subMesh++)
            {
                Material material = materials[Mathf.Min(subMesh, materials.Length - 1)];
                if (material == null) continue;
                if (!groups.TryGetValue(material, out List<CombineInstance> combines))
                    groups[material] = combines = new List<CombineInstance>();
                combines.Add(new CombineInstance
                {
                    mesh = filter.sharedMesh,
                    subMeshIndex = subMesh,
                    transform = source.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix,
                });
            }
        }

        GameObject result = new GameObject(type + "_OptimizedModel");
        int index = 0;
        foreach (KeyValuePair<Material, List<CombineInstance>> group in groups)
        {
            var mesh = new Mesh
            {
                name = type + "_Combined_" + index,
                indexFormat = IndexFormat.UInt32,
            };
            mesh.CombineMeshes(group.Value.ToArray(), true, true, false);
            mesh.RecalculateBounds();
            string meshPath = $"{MeshFolder}/{mesh.name}.asset";
            AssetDatabase.CreateAsset(mesh, meshPath);

            GameObject child = new GameObject("Combined_" + Sanitize(group.Key.name));
            child.transform.SetParent(result.transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial = group.Key;
            index++;
        }

        if (groups.Count == 0)
            throw new System.InvalidOperationException("Cactus optimization found no static meshes.");
        return result;
    }

    private static void DensifyTreeCanopy(GameObject root)
    {
        MeshRenderer trunk = root.GetComponentsInChildren<MeshRenderer>(true)
            .FirstOrDefault(renderer => renderer.name == "Cylinder.469");
        MeshRenderer[] foliage = root.GetComponentsInChildren<MeshRenderer>(true)
            .Where(renderer => renderer.name.StartsWith("Circle.",
                System.StringComparison.Ordinal))
            .ToArray();
        if (trunk == null || foliage.Length != 2)
            throw new System.InvalidOperationException(
                $"Expected one Tree trunk and two foliage renderers; found " +
                $"trunk={(trunk != null ? 1 : 0)}, foliage={foliage.Length}.");

        Bounds canopyBounds = foliage[0].bounds;
        canopyBounds.Encapsulate(foliage[1].bounds);
        float lowerOffset = canopyBounds.size.y * 0.16f;
        foreach (MeshRenderer renderer in foliage)
        {
            renderer.transform.localScale = Vector3.Scale(renderer.transform.localScale,
                new Vector3(1.12f, 1.04f, 1.12f));

            GameObject denseLayer = Object.Instantiate(
                renderer.gameObject, renderer.transform.parent);
            denseLayer.name = "DenseFoliage_" + renderer.name;
            denseLayer.transform.position = renderer.transform.position +
                                            Vector3.down * lowerOffset;
            denseLayer.transform.rotation = Quaternion.AngleAxis(24f, Vector3.up) *
                                            renderer.transform.rotation;
            denseLayer.transform.localScale = Vector3.Scale(denseLayer.transform.localScale,
                new Vector3(1.22f, 1.10f, 1.22f));

            GameObject fillLayer = Object.Instantiate(
                renderer.gameObject, renderer.transform.parent);
            fillLayer.name = "FillFoliage_" + renderer.name;
            fillLayer.transform.position = renderer.transform.position +
                                           Vector3.down * (lowerOffset * 0.52f);
            fillLayer.transform.rotation = Quaternion.AngleAxis(48f, Vector3.up) *
                                           renderer.transform.rotation;
            fillLayer.transform.localScale = Vector3.Scale(fillLayer.transform.localScale,
                new Vector3(1.18f, 1.12f, 1.18f));
        }

        MeshFilter trunkFilter = trunk.GetComponent<MeshFilter>();
        Object.DestroyImmediate(trunk);
        if (trunkFilter != null) Object.DestroyImmediate(trunkFilter);
    }

    private static void AddTreeCanopyCore(GameObject root)
    {
        Renderer[] foliage = root.GetComponentsInChildren<Renderer>(true);
        if (foliage.Length == 0)
            throw new System.InvalidOperationException("Tree foliage was not found.");
        Bounds canopy = foliage[0].bounds;
        for (int i = 1; i < foliage.Length; i++) canopy.Encapsulate(foliage[i].bounds);

        GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        core.name = "DenseCanopyCore";
        core.transform.position = canopy.center + Vector3.down * (canopy.size.y * 0.10f);
        core.transform.localScale = new Vector3(
            canopy.size.x * 0.26f,
            canopy.size.y * 0.38f,
            canopy.size.z * 0.26f);
        core.transform.SetParent(root.transform, true);
        Object.DestroyImmediate(core.GetComponent<Collider>());

        MeshRenderer renderer = core.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = CreateSolidUnlitMaterial(
            "Tree_DenseCanopyCore", new Color(0.12f, 0.43f, 0.11f));
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    private static void AddUprightPumpkinStem(GameObject root)
    {
        MeshFilter bodyFilter = root.GetComponentsInChildren<MeshFilter>(true)
            .FirstOrDefault(filter => filter.sharedMesh != null &&
                                      filter.sharedMesh.subMeshCount > 0);
        MeshRenderer bodyRenderer = bodyFilter != null
            ? bodyFilter.GetComponent<MeshRenderer>()
            : null;
        if (bodyFilter == null || bodyRenderer == null)
            throw new System.InvalidOperationException("Pumpkin body mesh was not found.");

        int bodySubMesh = 0;
        Material[] materials = bodyRenderer.sharedMaterials;
        for (int i = 0; i < materials.Length; i++)
        {
            if (materials[i] != null && materials[i].name.Contains("Material_001"))
            {
                bodySubMesh = i;
                break;
            }
        }

        Bounds bodyBounds = TransformBounds(bodyFilter.transform,
            bodyFilter.sharedMesh.GetSubMesh(bodySubMesh).bounds);
        float bodyDiameter = Mathf.Max(0.0001f,
            Mathf.Min(bodyBounds.size.x, bodyBounds.size.z));
        float stemHeight = Mathf.Max(bodyBounds.size.y * 0.34f, bodyDiameter * 0.18f);
        float stemDiameter = bodyDiameter * 0.105f;

        GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stem.name = "UprightGreenStem";
        stem.transform.position = new Vector3(
            bodyBounds.center.x,
            bodyBounds.max.y + stemHeight * 0.43f,
            bodyBounds.center.z);
        stem.transform.rotation = Quaternion.identity;
        stem.transform.localScale = new Vector3(
            stemDiameter, stemHeight * 0.5f, stemDiameter);
        stem.transform.SetParent(root.transform, true);
        Object.DestroyImmediate(stem.GetComponent<Collider>());

        MeshRenderer stemRenderer = stem.GetComponent<MeshRenderer>();
        stemRenderer.sharedMaterial = CreateSolidUnlitMaterial(
            "Pumpkin_UprightGreenStem", new Color(0.16f, 0.56f, 0.12f));
        stemRenderer.shadowCastingMode = ShadowCastingMode.Off;
        stemRenderer.receiveShadows = false;
        stemRenderer.lightProbeUsage = LightProbeUsage.Off;
        stemRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    private static Bounds TransformBounds(Transform transform, Bounds localBounds)
    {
        Vector3 min = localBounds.min;
        Vector3 max = localBounds.max;
        Vector3 first = transform.TransformPoint(min);
        Bounds worldBounds = new Bounds(first, Vector3.zero);
        for (int x = 0; x < 2; x++)
        for (int y = 0; y < 2; y++)
        for (int z = 0; z < 2; z++)
        {
            worldBounds.Encapsulate(transform.TransformPoint(new Vector3(
                x == 0 ? min.x : max.x,
                y == 0 ? min.y : max.y,
                z == 0 ? min.z : max.z)));
        }
        return worldBounds;
    }

    private static void RemoveCactusPot(GameObject root)
    {
        // In this specific source FBX, Cylinder.001 is the complete flowerpot
        // (Material.002 exterior + Material.003 soil). The cactus body, spines
        // and flower are separate renderers and must remain untouched.
        MeshRenderer[] potRenderers = root.GetComponentsInChildren<MeshRenderer>(true)
            .Where(renderer => string.Equals(renderer.name, "Cylinder.001",
                System.StringComparison.Ordinal))
            .ToArray();
        if (potRenderers.Length != 1)
            throw new System.InvalidOperationException(
                $"Expected exactly one Cactus pot renderer, found {potRenderers.Length}.");

        foreach (MeshRenderer renderer in potRenderers)
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            Object.DestroyImmediate(renderer);
            if (filter != null) Object.DestroyImmediate(filter);
        }

        Debug.Log("[PlantAsset] Removed Cactus flowerpot; body, spines and flower retained.");
    }

    private static void RemoveColliders(GameObject root)
    {
        foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            Object.DestroyImmediate(collider);
    }

    private static void RemoveEmbeddedSceneComponents(GameObject root)
    {
        // Defense in depth for an already-imported or newly supplied model.
        // Generated plant prefabs must contain render data only, never objects
        // that compete with the gameplay scene's camera, lighting or audio.
        foreach (Camera camera in root.GetComponentsInChildren<Camera>(true))
            Object.DestroyImmediate(camera);
        foreach (Light light in root.GetComponentsInChildren<Light>(true))
            Object.DestroyImmediate(light);
        foreach (AudioListener listener in root.GetComponentsInChildren<AudioListener>(true))
            Object.DestroyImmediate(listener);
    }

    private static string Sanitize(string value)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        return new string(value.Select(c => invalid.Contains(c) ? '_' : c).ToArray())
            .Replace(' ', '_').Replace('.', '_');
    }

    [MenuItem("Tools/CodeFarm/Art/Report Plant Model Imports")]
    public static void Report()
    {
        foreach (KeyValuePair<EntityType, string> pair in ModelPaths)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(pair.Value);
            if (model == null)
            {
                Debug.LogError($"[PlantAsset] Missing {pair.Key}: {pair.Value}");
                continue;
            }

            GameObject instance = Object.Instantiate(model);
            instance.name = "PlantAssetDiagnostic_" + pair.Key;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            instance.transform.localScale = Vector3.one;

            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                Debug.LogError($"[PlantAsset] {pair.Key} contains no Renderer: {pair.Value}");
                Object.DestroyImmediate(instance);
                continue;
            }

            Bounds bounds = renderers[0].bounds;
            var details = new System.Text.StringBuilder();
            foreach (Renderer renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                details.Append("\n    ").Append(renderer.name).Append(" -> ");
                Material[] materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    Material material = materials[i];
                    if (i > 0) details.Append(", ");
                    if (material == null)
                    {
                        details.Append("<null>");
                        continue;
                    }
                    details.Append(material.name)
                        .Append(" [").Append(material.shader != null ? material.shader.name : "no shader")
                        .Append(", tex=").Append(material.mainTexture != null ? material.mainTexture.name : "none")
                        .Append(']');
                }
            }

            Debug.Log($"[PlantAsset] {pair.Key}\n  path={pair.Value}\n" +
                      $"  renderers={renderers.Length}, bounds={bounds.size}, center={bounds.center}" + details);
            Object.DestroyImmediate(instance);
        }

        Debug.Log("[PlantAsset] REPORT COMPLETE");
    }

}
