using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Materializes the Level Select presentation into the scene so designers can
/// inspect and tune every section from the Hierarchy before entering Play Mode.
/// </summary>
public static class LevelSelectUIAuthoringSetup
{
    private const string ScenePath = "Assets/Scenes/LevelSelect.unity";

    [MenuItem("Tools/CodeFarm/UI/Bake Level Select UI Into Scene")]
    public static void Run()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        string originalScene = SceneManager.GetActiveScene().path;
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        LevelSelectUI[] screens = Object.FindObjectsByType<LevelSelectUI>(FindObjectsInactive.Include);
        if (screens.Length != 1)
            throw new System.InvalidOperationException(
                $"Expected exactly one LevelSelectUI in {ScenePath}, found {screens.Length}.");

        screens[0].BuildAuthoredHierarchy();
        RepairSceneFontReferences();
        EditorUtility.SetDirty(screens[0]);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new System.InvalidOperationException("Could not save authored Level Select scene.");

        AssetDatabase.SaveAssets();
        if (!string.IsNullOrEmpty(originalScene) && originalScene != ScenePath)
            EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);

        Debug.Log("[LevelSelectUIAuthoring] COMPLETE - Level Select UI is now scene-authored.");
    }

    private static void RepairSceneFontReferences()
    {
        UIThemeConfig config = AssetDatabase.LoadAssetAtPath<UIThemeConfig>(
            "Assets/Resources/UIThemeConfig.asset");
        if (config == null) return;

        TMP_Text[] texts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include);
        foreach (TMP_Text text in texts)
        {
            TMP_FontAsset current = text.font;
            if (current != null && AssetDatabase.Contains(current)) continue;

            bool heading = current != null && current.name.Contains("SemiBold");
            TMP_FontAsset replacement = heading ? config.semiboldFont : config.regularFont;
            if (replacement == null) replacement = config.font;
            if (replacement == null) continue;

            text.font = replacement;
            text.fontSharedMaterial = config.fontMaterial != null
                ? config.fontMaterial
                : replacement.material;
            EditorUtility.SetDirty(text);
        }
    }
}
