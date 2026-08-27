using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// One-time/repeatable authoring pass that materializes CodeFarm's static
/// gameplay UI into each scene. The runtime controllers then bind these saved
/// objects instead of recreating the layout on every Play.
/// </summary>
public static class GameplayUIAuthoringSetup
{
    private static readonly string[] GameplayScenes =
    {
        "Assets/Scenes/GameScene.unity",
        "Assets/Scenes/Tutorial.unity",
        "Assets/Scenes/Sandbox.unity"
    };

    [MenuItem("Tools/CodeFarm/UI/Bake Gameplay UI Into Scenes")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EnsureSharedFontAssets();
        string originalScene = SceneManager.GetActiveScene().path;
        foreach (string scenePath in GameplayScenes)
            BakeScene(scenePath);

        AssetDatabase.SaveAssets();
        if (!string.IsNullOrEmpty(originalScene))
            EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);

        Debug.Log("[GameplayUIAuthoring] COMPLETE - gameplay UI is now scene-authored.");
    }

    private static void BakeScene(string scenePath)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        RemoveLegacyUiHelperComponents(scene);
        ConfigureGameplayCanvasScalers();

        ResearchUI[] researchUis = UnityEngine.Object.FindObjectsByType<ResearchUI>(
            FindObjectsInactive.Include);
        foreach (ResearchUI research in researchUis)
        {
            research.BuildAuthoredHierarchy();
            EditorUtility.SetDirty(research);
        }

        ObjectiveUI[] objectiveUis = UnityEngine.Object.FindObjectsByType<ObjectiveUI>(
            FindObjectsInactive.Include);
        foreach (ObjectiveUI objective in objectiveUis)
        {
            if (objective.levelManager == null) continue;
            objective.BuildAuthoredHierarchy();
            EditorUtility.SetDirty(objective);
        }

        GameUI[] gameUis = UnityEngine.Object.FindObjectsByType<GameUI>(
            FindObjectsInactive.Include);
        foreach (GameUI gameUi in gameUis)
        {
            gameUi.BuildAuthoredHierarchy();
            EditorUtility.SetDirty(gameUi);
        }

        TutorialManager[] tutorials = UnityEngine.Object.FindObjectsByType<TutorialManager>(
            FindObjectsInactive.Include);
        foreach (TutorialManager tutorial in tutorials)
        {
            tutorial.BuildAuthoredHierarchy();
            EditorUtility.SetDirty(tutorial);
        }

        RectTransform toolbar = gameUis.Length > 0 ? gameUis[0].AuthoredTopRightToolbar : null;
        if (toolbar != null)
        {
            foreach (ResearchUI research in researchUis)
            {
                research.AttachToggleToToolbar(toolbar);
                EditorUtility.SetDirty(research);
            }
        }

        MainMenu[] pauseControllers = UnityEngine.Object.FindObjectsByType<MainMenu>(
            FindObjectsInactive.Include);
        RemoveDuplicatePauseControllers(pauseControllers, scenePath);
        pauseControllers = UnityEngine.Object.FindObjectsByType<MainMenu>(
            FindObjectsInactive.Include);
        HashSet<GameObject> bakedPausePanels = new HashSet<GameObject>();
        foreach (MainMenu controller in pauseControllers)
        {
            if (controller.pausePanel == null || !bakedPausePanels.Add(controller.pausePanel)) continue;
            controller.BuildAuthoredPauseHierarchy();
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(controller.pausePanel);
        }

        RepairSceneFontReferences();

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new System.InvalidOperationException("Could not save authored UI scene: " + scenePath);

        Debug.Log("[GameplayUIAuthoring] Baked " + scenePath);
    }

    private static void ConfigureGameplayCanvasScalers()
    {
        CanvasScaler[] scalers = UnityEngine.Object.FindObjectsByType<CanvasScaler>(
            FindObjectsInactive.Include);
        foreach (CanvasScaler scaler in scalers)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            EditorUtility.SetDirty(scaler);
        }
    }

    /// <summary>
    /// Earlier authoring passes created these helpers from classes that lived in
    /// mismatched source files. Unity serialized scene-local MonoScript objects,
    /// which work in the Editor but become missing scripts in a player build.
    /// Remove both resolved instances and missing slots before the normal builders
    /// attach the stable, asset-backed versions from their matching .cs files.
    /// </summary>
    private static void RemoveLegacyUiHelperComponents(Scene scene)
    {
        int removed = 0;
        removed += DestroyUnstable<CodeWindowDragHandle>();
        removed += DestroyUnstable<UIThemeMotion>();
        removed += DestroyUnstable<CollapsiblePanelToggle>();

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform child in transforms)
                removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject);
        }

        if (removed > 0)
            Debug.Log($"[GameplayUIAuthoring] Removed {removed} legacy/missing UI helpers from {scene.path}.");
    }

    private static int DestroyUnstable<T>() where T : MonoBehaviour
    {
        T[] components = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include);
        int removed = 0;
        foreach (T component in components)
        {
            MonoScript script = MonoScript.FromMonoBehaviour(component);
            string scriptPath = script != null ? AssetDatabase.GetAssetPath(script) : string.Empty;
            if (!string.IsNullOrEmpty(scriptPath) &&
                scriptPath.EndsWith(".cs", System.StringComparison.OrdinalIgnoreCase))
                continue;

            UnityEngine.Object.DestroyImmediate(component);
            removed++;
        }
        return removed;
    }

    private static void EnsureSharedFontAssets()
    {
        UIThemeConfig config = AssetDatabase.LoadAssetAtPath<UIThemeConfig>(
            "Assets/Resources/UIThemeConfig.asset");
        if (config == null) return;

        config.regularFont = EnsureFontAsset(config.regularFont, config.regularFontSource,
            "Assets/Font/CodeFarm-Regular SDF.asset", "CodeFarm Regular SDF");
        config.semiboldFont = EnsureFontAsset(config.semiboldFont, config.semiboldFontSource,
            "Assets/Font/CodeFarm-SemiBold SDF.asset", "CodeFarm SemiBold SDF");
        EditorUtility.SetDirty(config);
        AssetDatabase.SaveAssets();
    }

    private static TMP_FontAsset EnsureFontAsset(TMP_FontAsset assigned, Font source,
        string assetPath, string assetName)
    {
        if (assigned != null && AssetDatabase.Contains(assigned)) return assigned;
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null) return existing;
        if (source == null) return null;

        TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(source);
        if (created == null) return null;
        created.name = assetName;
        Material material = created.material;
        Texture2D[] atlases = created.atlasTextures;
        AssetDatabase.CreateAsset(created, assetPath);
        if (material != null && !AssetDatabase.Contains(material))
        {
            material.name = assetName + " Material";
            AssetDatabase.AddObjectToAsset(material, created);
        }
        if (atlases != null)
        {
            foreach (Texture2D atlas in atlases)
            {
                if (atlas == null || AssetDatabase.Contains(atlas)) continue;
                atlas.name = assetName + " Atlas";
                AssetDatabase.AddObjectToAsset(atlas, created);
            }
        }
        EditorUtility.SetDirty(created);
        return created;
    }

    private static void RepairSceneFontReferences()
    {
        UIThemeConfig config = AssetDatabase.LoadAssetAtPath<UIThemeConfig>(
            "Assets/Resources/UIThemeConfig.asset");
        if (config == null) return;

        TMP_Text[] texts = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
        foreach (TMP_Text text in texts)
        {
            TMP_FontAsset current = text.font;
            if (current == null || AssetDatabase.Contains(current)) continue;

            TMP_FontAsset replacement = current.name.Contains("SemiBold")
                ? config.semiboldFont
                : config.regularFont;
            if (replacement == null) replacement = config.font;
            if (replacement == null) continue;

            text.font = replacement;
            text.fontSharedMaterial = config.fontMaterial != null
                ? config.fontMaterial
                : replacement.material;
            EditorUtility.SetDirty(text);
        }
    }

    private static void RemoveDuplicatePauseControllers(MainMenu[] controllers, string scenePath)
    {
        if (!scenePath.EndsWith("Sandbox.unity")) return;

        Dictionary<GameObject, MainMenu> owners = new Dictionary<GameObject, MainMenu>();
        foreach (MainMenu controller in controllers)
        {
            if (controller.pausePanel == null) continue;
            if (!owners.TryGetValue(controller.pausePanel, out MainMenu current))
            {
                owners[controller.pausePanel] = controller;
                continue;
            }

            MainMenu keep = current.gameObject.name == "PauseManager" ? current : controller;
            MainMenu remove = keep == current ? controller : current;
            owners[controller.pausePanel] = keep;
            string removedObjectName = remove.gameObject.name;
            UnityEngine.Object.DestroyImmediate(remove);
            Debug.Log("[GameplayUIAuthoring] Removed duplicate Sandbox MainMenu from " +
                removedObjectName + ".");
        }
    }
}
