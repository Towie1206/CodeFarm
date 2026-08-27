// Editor-only smoke test invoked with:
// Unity.exe -batchmode -quit -projectPath <project> -executeMethod CodeFarmEditorSmokeTests.RunMaze
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class CodeFarmEditorSmokeTests
{
    public static void RunFullRegressionSuite()
    {
        RunP0VerticalSliceSuite();
        RunMaze();
        RunPower();
        RunTradeContract();
        RunPumpkinMegafarm();
        RunPolyculture();
        RunDinosaurHat();
        RunLevel3SustainableFarm();
        RunCodeReference();
        RunExecutionTrace();
        Debug.Log("[FullRegressionSuite] Passed.");
    }

    public static void RunP0VerticalSliceSuite()
    {
        RunProgressionSafety();
        RunLevel5VisualSlice();
        RunCameraHealth();
        RunCactusSorting();
        RunSunflowerField();
        RunSunflowerLessonEconomy();
        RunLearningObjectives();
        RunResearchObjectives();
        RunAdvancedCurriculumFarm();
        RunWaterAndFertilizer();
        RunCurriculumHealth();
        RunMazeCurriculum();
        RunGameplayVerticalSlice();
        RunCampaignUi();
        RunLevelSelectUi();
        RunSceneUiIntent();
        Debug.Log("[P0VerticalSliceSuite] Passed.");
    }

    /// <summary>
    /// Release-candidate gate used before a manual nine-lesson playtest.  This
    /// deliberately executes every authored starter through ScriptingEngine
    /// and LevelManager rather than treating a successful parse as a playthrough.
    /// </summary>
    public static void RunNineLevelReleaseCheck()
    {
        RunNineLevelPlaythrough();
        RunSandboxPlaythrough();
        RunAudioHealth();
        RunDroneVisualHealth();
        RunLevel5VisualSlice();
        RunCameraHealth();
        RunGameplayVerticalSlice();
        RunSceneUiIntent();
        Debug.Log("[NineLevelReleaseCheck] Passed.");
    }

    /// <summary>
    /// Runs the real starter source for all nine campaign entries through the
    /// ScriptingEngine facade.  Farm plants are matured after each yielded game
    /// action so an editor batch run can cover several real growth cycles
    /// without waiting minutes of wall-clock time.  No objective is completed
    /// by directly mutating its state.
    /// </summary>
    public static void RunNineLevelPlaythrough()
    {
        Require(LevelData.All.Count == 9,
            $"Nine-level playthrough expected 9 lessons, found {LevelData.All.Count}.");
        List<string> guideScripts = LoadPlaytestGuideScripts();
        Require(guideScripts.Count == 12,
            $"Playtest guide must contain 9 campaign and 3 Sandbox scripts; found {guideScripts.Count}.");

        for (int levelId = 0; levelId < LevelData.All.Count; levelId++)
        {
            LevelDef level = LevelData.Get(levelId);
            GameObject root = new GameObject($"NineLevelPlaythrough_{levelId + 1:00}");
            try
            {
                GameManager game = root.AddComponent<GameManager>();
                GridManager grid = root.AddComponent<GridManager>();
                InventorySystem inventory = root.AddComponent<InventorySystem>();
                UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
                Drone drone = root.AddComponent<Drone>();
                SoundManager sound = root.AddComponent<SoundManager>();
                ScriptingEngine engine = root.AddComponent<ScriptingEngine>();
                LevelManager levelManager = root.AddComponent<LevelManager>();

                game.gridManager = grid;
                game.inventory = inventory;
                game.unlocks = unlocks;
                game.drone = drone;
                game.scriptingEngine = engine;
                levelManager.gridManager = grid;
                levelManager.inventory = inventory;
                levelManager.scriptingEngine = engine;
                typeof(ScriptingEngine).GetField("drone",
                        BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(engine, drone);

                typeof(GameManager).GetMethod("Awake",
                        BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(game, null);
                typeof(SoundManager).GetMethod("Awake",
                        BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(sound, null);
                typeof(LevelManager).GetMethod("Awake",
                        BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(levelManager, null);

                int worldSize = level.mazeChallenge != null
                    ? level.mazeChallenge.size
                    : level.worldSize;
                grid.Initialize(worldSize);
                inventory.Initialize();
                unlocks.Initialize();
                drone.Initialize(grid);
                drone.actionDuration = 0f;
                game.droneManager.Initialize(drone, grid);
                game.mazeManager.Initialize(grid);
                levelManager.LoadLevel(levelId);

                RestoreLessonResearch(levelId, unlocks);
                SeedLessonPrerequisites(levelId, inventory);

                string runtimeError = null;
                engine.OnError += message => runtimeError = message;
                MethodInfo runCoroutine = typeof(ScriptingEngine).GetMethod("RunCoroutine",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Require(runCoroutine != null,
                    "ScriptingEngine.RunCoroutine is missing from the playthrough harness.");
                string playtestSource = guideScripts[levelId];
                IEnumerator execution = (IEnumerator)runCoroutine.Invoke(engine,
                    new object[] { playtestSource });

                const int maxYields = 30000;
                int yields = 0;
                while (!levelManager.IsComplete && execution.MoveNext())
                {
                    yields++;
                    MatureEveryPlant(grid);
                    Require(string.IsNullOrEmpty(runtimeError),
                        $"Bài {levelId + 1} starter raised {runtimeError}");
                    Require(yields <= maxYields,
                        $"Bài {levelId + 1} starter exceeded {maxYields} yielded actions " +
                        "without completing its objectives.");
                }

                // A finite script (notably lesson one and both mazes) may need
                // its final MoveNext() to fire ScriptingEngine.OnFinished.
                while (!levelManager.IsComplete && execution.MoveNext())
                {
                    yields++;
                    MatureEveryPlant(grid);
                    Require(string.IsNullOrEmpty(runtimeError),
                        $"Bài {levelId + 1} starter raised {runtimeError}");
                    Require(yields <= maxYields,
                        $"Bài {levelId + 1} did not finish within {maxYields} yields.");
                }

                Require(string.IsNullOrEmpty(runtimeError),
                    $"Bài {levelId + 1} starter raised {runtimeError}");
                Require(levelManager.IsComplete &&
                        level.objectives.All(objective => objective.completed),
                    $"Bài {levelId + 1} did not complete every objective: " +
                    string.Join(", ", level.objectives.Select(objective =>
                        $"{objective.description}={objective.current}/{objective.targetAmount}")));

                engine.Stop();
                Debug.Log($"[NineLevelPlaythrough] Bài {levelId + 1}/9 passed " +
                    $"({level.title}, {yields} yielded actions).");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        Debug.Log("[NineLevelPlaythrough] Passed all 9 lessons.");
    }

    /// <summary>Executes the three copy-paste Sandbox scripts from the guide.</summary>
    public static void RunSandboxPlaythrough()
    {
        List<string> scripts = LoadPlaytestGuideScripts();
        Require(scripts.Count == 12,
            $"Playtest guide must contain exactly 12 scripts; found {scripts.Count}.");
        GameObject root = new GameObject("SandboxPlaythroughSmokeTestRoot");
        try
        {
            GameManager game = root.AddComponent<GameManager>();
            GridManager grid = root.AddComponent<GridManager>();
            InventorySystem inventory = root.AddComponent<InventorySystem>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            Drone drone = root.AddComponent<Drone>();
            SoundManager sound = root.AddComponent<SoundManager>();
            game.gridManager = grid;
            game.inventory = inventory;
            game.unlocks = unlocks;
            game.drone = drone;
            typeof(GameManager).GetMethod("Awake",
                    BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            typeof(SoundManager).GetMethod("Awake",
                    BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(sound, null);
            grid.Initialize(6);
            inventory.Initialize();
            unlocks.Initialize();
            RestoreLessonResearch(6, unlocks);
            inventory.Add(ItemType.Hay, 1000f);
            inventory.Add(ItemType.Wood, 1000f);
            inventory.Add(ItemType.Carrot, 1000f);
            inventory.Add(ItemType.Pumpkin, 1000f);
            drone.Initialize(grid);
            drone.actionDuration = 0f;
            game.droneManager.Initialize(drone, grid);
            game.mazeManager.Initialize(grid);

            var output = new List<string>();
            RunScript(new ScriptInterpreter(drone, output.Add), scripts[9]);
            Require(drone.Position == Vector2Int.zero && output.Count == 1 &&
                    output[0].Contains("MOVE CHECK 0 0 -> 0 0"),
                "Sandbox movement script must wrap all four directions back to its start.");

            grid.Initialize(6);
            drone.RestorePosition(Vector2Int.zero);
            float hayBefore = inventory.Get(ItemType.Hay);
            float woodBefore = inventory.Get(ItemType.Wood);
            IEnumerator quickFarm = new ScriptInterpreter(drone, output.Add).Execute(
                new ScriptParser().Parse(new ScriptLexer().Tokenize(scripts[10])));
            for (int i = 0; i < 600; i++)
            {
                Require(quickFarm.MoveNext(),
                    $"Sandbox quick-farm script stopped unexpectedly at yield {i}.");
                MatureEveryPlant(grid);
            }
            Require(inventory.Get(ItemType.Hay) > hayBefore &&
                    inventory.Get(ItemType.Wood) > woodBefore,
                "Sandbox quick-farm script did not produce both Hay and Wood.");

            grid.Initialize(6);
            drone.RestorePosition(Vector2Int.zero);
            int varietyBefore = game.HarvestedCropVariety;
            IEnumerator gallery = new ScriptInterpreter(drone, output.Add).Execute(
                new ScriptParser().Parse(new ScriptLexer().Tokenize(scripts[11])));
            for (int i = 0; i < 900; i++)
            {
                Require(gallery.MoveNext(),
                    $"Sandbox crop-gallery script stopped unexpectedly at yield {i}.");
                MatureEveryPlant(grid);
            }
            Require(game.HarvestedCropVariety >= Mathf.Max(6, varietyBefore),
                $"Sandbox crop gallery harvested only {game.HarvestedCropVariety} crop types.");

            Debug.Log("[SandboxPlaythroughSmokeTest] Passed all 3 guide scripts.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    /// <summary>Validates every procedural fallback clip and its shared source.</summary>
    public static void RunAudioHealth()
    {
        const string volumeKey = "CF_Volume";
        bool hadVolume = PlayerPrefs.HasKey(volumeKey);
        float previousVolume = PlayerPrefs.GetFloat(volumeKey, 0.45f);
        GameObject root = new GameObject("AudioHealthSmokeTestRoot");
        FieldInfo singleton = typeof(SoundManager).GetField("_instance",
            BindingFlags.Static | BindingFlags.NonPublic);
        try
        {
            SoundManager sound = root.AddComponent<SoundManager>();
            typeof(SoundManager).GetMethod("Awake",
                    BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(sound, null);
            AudioSource[] sources = root.GetComponents<AudioSource>();
            Require(sources.Length == 1 && sources[0].enabled && !sources[0].playOnAwake &&
                    Mathf.Approximately(sources[0].spatialBlend, 0f),
                "SoundManager must own one enabled, non-spatial AudioSource with playOnAwake off.");

            MethodInfo getClip = typeof(SoundManager).GetMethod("GetClip",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Require(getClip != null, "SoundManager.GetClip is missing.");
            object[][] specs =
            {
                new object[] { "harvest", 440f, 0.08f, false, false, false, false },
                new object[] { "plant", 330f, 0.12f, false, false, true, false },
                new object[] { "move", 220f, 0.04f, false, false, false, false },
                new object[] { "click", 600f, 0.04f, false, false, false, false },
                new object[] { "error", 150f, 0.22f, true, false, false, false },
                new object[] { "timeup", 180f, 0.35f, true, false, true, false },
                new object[] { "levelcomplete", 523f, 0.35f, false, true, false, false },
                new object[] { "unlock", 660f, 0.18f, false, true, false, false },
                new object[] { "edgewrap", 220f, 0.10f, false, false, false, true },
            };

            foreach (object[] spec in specs)
            {
                string key = (string)spec[0];
                AudioClip clip = (AudioClip)getClip.Invoke(sound, spec);
                Require(clip != null && clip.samples > 0 && clip.channels >= 1 &&
                        clip.frequency > 0 && clip.length > 0f &&
                        !float.IsNaN(clip.length) && !float.IsInfinity(clip.length),
                    $"SFX '{key}' did not produce a valid AudioClip.");
                Require(ReferenceEquals(clip, getClip.Invoke(sound, spec)),
                    $"SFX '{key}' was not reused from SoundManager's cache.");

                // Real compressed clips may intentionally be non-readable.
                // The current procedural fallback must always expose finite,
                // non-silent sample data.
                if (Resources.Load<AudioClip>("SFX/" + key) == null)
                {
                    int sampleCount = Mathf.Min(4096, clip.samples * clip.channels);
                    var samples = new float[sampleCount];
                    Require(clip.GetData(samples, 0),
                        $"Procedural SFX '{key}' sample data could not be read.");
                    Require(samples.Any(sample => Mathf.Abs(sample) > 0.00001f) &&
                            samples.All(sample => !float.IsNaN(sample) &&
                                !float.IsInfinity(sample) && Mathf.Abs(sample) <= 1f),
                        $"Procedural SFX '{key}' is silent, non-finite, or clipping.");
                }
            }

            sound.SetVolume(0.37f);
            Require(Mathf.Approximately(sound.volume, 0.37f) &&
                    Mathf.Approximately(PlayerPrefs.GetFloat(volumeKey), 0.37f),
                "SoundManager volume did not update and persist together.");
            sound.SetVolume(-1f);
            Require(Mathf.Approximately(sound.volume, 0f),
                "SoundManager volume must clamp below zero.");
            sound.SetVolume(2f);
            Require(Mathf.Approximately(sound.volume, 1f),
                "SoundManager volume must clamp above one.");

            Debug.Log("[AudioHealthSmokeTest] Passed all 9 SFX clips.");
        }
        finally
        {
            if (hadVolume) PlayerPrefs.SetFloat(volumeKey, previousVolume);
            else PlayerPrefs.DeleteKey(volumeKey);
            PlayerPrefs.Save();
            UnityEngine.Object.DestroyImmediate(root);
            singleton?.SetValue(null, null);
        }
    }

    /// <summary>Guards the complete quadcopter hierarchy and render materials.</summary>
    public static void RunDroneVisualHealth()
    {
        GameObject root = new GameObject("DroneVisualHealthSmokeTestRoot");
        try
        {
            GameManager game = root.AddComponent<GameManager>();
            GridManager grid = root.AddComponent<GridManager>();
            InventorySystem inventory = root.AddComponent<InventorySystem>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            GameObject droneObject = new GameObject("Drone");
            droneObject.transform.SetParent(root.transform, false);
            Drone drone = droneObject.AddComponent<Drone>();
            game.gridManager = grid;
            game.inventory = inventory;
            game.unlocks = unlocks;
            game.drone = drone;
            typeof(GameManager).GetMethod("Awake",
                    BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            grid.Initialize(3);
            inventory.Initialize();
            unlocks.Initialize();
            drone.Initialize(grid);

            Transform body = drone.transform.Find("DroneBody");
            Transform nose = drone.transform.Find("DroneNose");
            Transform rotors = drone.transform.Find("RotorGroup");
            Renderer[] renderers = drone.GetComponentsInChildren<Renderer>(true)
                .Where(renderer => renderer.enabled)
                .ToArray();
            Require(body != null && nose != null && rotors != null && rotors.childCount == 8,
                "Drone must retain its body, direction nose and four arm/rotor pairs.");
            Require(renderers.Length == 10,
                $"Drone quadcopter must expose 10 visible renderers; found {renderers.Length}.");
            Require(renderers.All(renderer => renderer.sharedMaterial != null &&
                    renderer.sharedMaterial.shader != null &&
                    !renderer.sharedMaterial.shader.name.Contains("InternalErrorShader")),
                "Drone contains a missing or error-shader material.");
            Require(drone.GetComponentsInChildren<Collider>(true).Length == 0 &&
                    drone.GetComponentsInChildren<Camera>(true).Length == 0 &&
                    drone.GetComponentsInChildren<Light>(true).Length == 0 &&
                    drone.GetComponentsInChildren<AudioListener>(true).Length == 0,
                "Drone visual must not create colliders, cameras, lights or listeners.");

            Debug.Log("[DroneVisualHealthSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void CaptureUiPhasesTwoToFour()
    {
        string projectRoot = System.IO.Path.GetFullPath(
            System.IO.Path.Combine(Application.dataPath, ".."));
        string outputDirectory = System.IO.Path.Combine(projectRoot, "output", "ui-phase-qa");
        System.IO.Directory.CreateDirectory(outputDirectory);

        CaptureSceneUi("Assets/Scenes/Tutorial.unity",
            System.IO.Path.Combine(outputDirectory, "phase3-tutorial.png"), () =>
            {
                TutorialManager tutorial = UnityEngine.Object.FindAnyObjectByType<TutorialManager>();
                BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(TutorialManager).GetMethod("PrepareRoot", flags).Invoke(tutorial, null);
                typeof(TutorialManager).GetMethod("EnsureAuthoredHierarchy", flags).Invoke(tutorial, null);
                typeof(TutorialManager).GetMethod("BindAuthoredHierarchy", flags).Invoke(tutorial, null);
                typeof(TutorialManager).GetMethod("WireControls", flags).Invoke(tutorial, null);
                typeof(TutorialManager).GetMethod("SetupTutorialToggle", flags)
                    .Invoke(tutorial, new object[] { true });
                typeof(TutorialManager).GetMethod("DefineSteps", flags).Invoke(tutorial, null);
                typeof(TutorialManager).GetMethod("ShowStep", flags).Invoke(tutorial, new object[] { 2 });
            });

        CaptureSceneUi("Assets/Scenes/GameScene.unity",
            System.IO.Path.Combine(outputDirectory, "phase2-hud-phase4-completion.png"), () =>
            {
                ObjectiveUI objective = UnityEngine.Object.FindAnyObjectByType<ObjectiveUI>();
                BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(ObjectiveUI).GetMethod("WireOverlayButtons", flags).Invoke(objective, null);
                typeof(ObjectiveUI).GetMethod("OnLevelComplete", flags)
                    .Invoke(objective, new object[] { LevelData.Get(0) });
            });

        AssetDatabase.Refresh();
        Debug.Log("[UiPhaseCapture] Wrote " + outputDirectory);
    }

    public static void CaptureLevelSelectUi()
    {
        bool hadHighestLevel = PlayerPrefs.HasKey("HighestLevel");
        int previousHighestLevel = PlayerPrefs.GetInt("HighestLevel", 0);
        try
        {
            string projectRoot = System.IO.Path.GetFullPath(
                System.IO.Path.Combine(Application.dataPath, ".."));
            string outputDirectory = System.IO.Path.Combine(projectRoot, "output", "ui-phase-qa");
            string outputPath = System.IO.Path.Combine(outputDirectory,
                "level-select-journey-progress-3.png");
            System.IO.Directory.CreateDirectory(outputDirectory);

            PlayerPrefs.SetInt("HighestLevel", 3);
            PlayerPrefs.Save();
            CaptureSceneUi("Assets/Scenes/LevelSelect.unity", outputPath, () =>
            {
                LevelSelectUI ui = UnityEngine.Object.FindAnyObjectByType<LevelSelectUI>();
                Require(ui != null, "LevelSelect scene is missing LevelSelectUI for capture.");
                MethodInfo start = typeof(LevelSelectUI).GetMethod("Start",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Require(start != null, "LevelSelectUI.Start is missing for capture setup.");
                start.Invoke(ui, null);
                ui.ShowLevelDetails(3);
            });

            AssetDatabase.Refresh();
            Debug.Log("[LevelSelectUiCapture] Wrote " + outputPath);
        }
        finally
        {
            if (hadHighestLevel) PlayerPrefs.SetInt("HighestLevel", previousHighestLevel);
            else PlayerPrefs.DeleteKey("HighestLevel");
            PlayerPrefs.Save();
        }
    }

    public static void CaptureCompactCodeWindows()
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string outputDirectory = Path.Combine(projectRoot, "output", "ui-phase-qa");
        string outputPath = Path.Combine(outputDirectory, "compact-code-windows.png");
        Directory.CreateDirectory(outputDirectory);

        CaptureSceneUi("Assets/Scenes/GameScene.unity", outputPath, () =>
        {
            GameUI ui = UnityEngine.Object.FindAnyObjectByType<GameUI>();
            Require(ui != null, "GameScene is missing GameUI for compact editor capture.");
            BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(GameUI).GetMethod("Start", flags).Invoke(ui, null);
            MethodInfo createWindow = typeof(GameUI).GetMethod("CreateCodeWindow", flags);
            createWindow.Invoke(ui, null);
            createWindow.Invoke(ui, null);

            Transform slice = ui.transform.Find("GameplayVerticalSlice");
            Transform second = slice.Find("ScriptWindow_02");
            Transform third = slice.Find("ScriptWindow_03");
            second.GetComponent<RectTransform>().anchoredPosition = new Vector2(170f, 190f);
            third.GetComponent<RectTransform>().anchoredPosition = new Vector2(250f, -80f);

            TMP_InputField secondName = second.Find("EditorHeader/ScriptNameInput")
                .GetComponent<TMP_InputField>();
            secondName.onEndEdit.Invoke("Carrot Farm");
            second.Find("CodeInput_02").GetComponent<TMP_InputField>().text =
                "while True:\n    if can_harvest():\n        harvest()\n    else:\n        plant(Entities.Carrot)\n    move(East)";

            TMP_InputField thirdName = third.Find("EditorHeader/ScriptNameInput")
                .GetComponent<TMP_InputField>();
            thirdName.onEndEdit.Invoke("Trees");
            third.Find("CodeInput_03").GetComponent<TMP_InputField>().text =
                "def farm_trees():\n    if can_harvest():\n        harvest()\n    move(North)";
        });

        AssetDatabase.Refresh();
        Debug.Log("[CompactCodeWindowCapture] Wrote " + outputPath);
    }

    private static void CaptureSceneUi(string scenePath, string outputPath, Action setup)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        Camera camera = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
        Canvas canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        Require(camera != null && canvas != null, scenePath + " needs a Camera and Canvas for UI capture.");

        RenderMode previousMode = canvas.renderMode;
        Camera previousCanvasCamera = canvas.worldCamera;
        float previousPlaneDistance = canvas.planeDistance;
        RenderTexture previousTarget = camera.targetTexture;
        RenderTexture previousActive = RenderTexture.active;

        const int width = 1600;
        const int height = 900;
        RenderTexture target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        Texture2D image = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;
            setup?.Invoke();
            Canvas.ForceUpdateCanvases();

            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            System.IO.File.WriteAllBytes(outputPath, image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            canvas.renderMode = previousMode;
            canvas.worldCamera = previousCanvasCamera;
            canvas.planeDistance = previousPlaneDistance;
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(image);
        }
    }

    public static void RunMaze()
    {
        GameObject root = new GameObject("MazeSmokeTestRoot");
        try
        {
            GameManager game = root.AddComponent<GameManager>();
            GridManager grid = root.AddComponent<GridManager>();
            InventorySystem inventory = root.AddComponent<InventorySystem>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            MazeManager maze = root.AddComponent<MazeManager>();
            Drone drone = root.AddComponent<Drone>();

            game.gridManager = grid;
            game.inventory = inventory;
            game.unlocks = unlocks;
            game.mazeManager = maze;
            game.drone = drone;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            maze.Initialize(grid);
            inventory.Initialize();
            unlocks.Initialize();
            unlocks.RestoreLevel(UnlockType.Mazes, 1);
            grid.Initialize(4);
            drone.Initialize(grid);

            CreateReadyBush(grid, Vector2Int.zero);
            Require(maze.TryCreateMaze(Vector2Int.zero), "Maze did not start from a mature Bush.");
            Require(maze.IsActive, "Maze should be active after creation.");
            Require(ReachableCellCount(maze) == 16, "Perfect maze did not connect every tile.");
            Require(maze.GetEntityAt(maze.Treasure) == EntityType.Treasure,
                "Treasure entity was not exposed to the scripting API.");

            Vector2Int wrongTile = maze.Entry == maze.Treasure
                ? new Vector2Int(1, 0)
                : maze.Entry;
            Require(maze.TryHarvest(wrongTile, out List<ItemStack> missed),
                "Harvest should resolve an active maze attempt.");
            Require(missed == null && !maze.IsActive,
                "A non-treasure harvest must clear the maze without a reward.");

            CreateReadyBush(grid, Vector2Int.zero);
            Require(maze.TryCreateMaze(Vector2Int.zero), "Second maze did not start.");
            MazeSave saved = maze.CaptureSave();
            Require(saved != null && saved.walls.Count == 16, "Maze save omitted wall state.");

            maze.RestoreMaze(saved);
            Require(maze.IsActive && maze.Treasure ==
                new Vector2Int(saved.treasureX, saved.treasureY), "Maze restore changed its treasure.");
            Require(maze.TryHarvest(maze.Treasure, out List<ItemStack> reward),
                "Treasure harvest did not resolve the maze.");
            Require(reward != null && reward.Count == 1 && reward[0].item == ItemType.Gold && reward[0].amount == 16,
                "Treasure reward must equal world size squared Gold.");

            // A WeirdSubstance amount is now the requested maze side-length
            // budget. At Maze tier two, two items are needed per side, so
            // four items must create a 2x2 maze worth 8 Gold.
            unlocks.RestoreLevel(UnlockType.Mazes, 2);
            Vector2Int smallEntrance = new Vector2Int(3, 3);
            CreateReadyBush(grid, smallEntrance);
            Require(maze.TryGetMazeSize(4, out int smallSize) && smallSize == 2,
                "Maze tier two must require two WeirdSubstance per side length.");
            Require(maze.TryCreateMaze(smallEntrance, 4),
                "A valid partial-size maze did not start from the Bush.");
            Require(maze.Size == 2 && maze.IsInMaze(smallEntrance) && ReachableCellCount(maze) == 4,
                "A partial maze must retain its entrance and connect exactly its own cells.");
            Require(maze.GetEntityAt(maze.Entry) == EntityType.Hedge && maze.TreasureGold == 8,
                "Non-treasure maze cells must expose Hedge and tier two must double Gold.");

            Require(maze.TryGetNextTreasurePosition(out Vector2Int nextTreasure),
                "A reusable maze must expose its next treasure location.");
            drone.RestorePosition(maze.Treasure);
            var mazePrint = new List<string>();
            RunScript(new ScriptInterpreter(drone, mazePrint.Add),
                "next = measure()\nprint(next[0])\nprint(next[1])");
            Require(mazePrint.Count == 2 && mazePrint[0] == nextTreasure.x.ToString() &&
                    mazePrint[1] == nextTreasure.y.ToString(),
                "measure() on Treasure must expose its next [x, y] location to scripts.");
            Require(maze.TryReuseMaze(maze.Treasure, 4) && maze.Treasure == nextTreasure &&
                    maze.TreasureGold == 16 && maze.TreasureRelocations == 1,
                "Reusing a maze must move the chest and add one full maze reward.");

            MazeSave reusedSave = maze.CaptureSave();
            Require(reusedSave != null && reusedSave.originX == maze.Origin.x &&
                    reusedSave.treasureGold == 16 && reusedSave.treasureRelocations == 1,
                "A reused partial maze must save origin, escalating Gold, and relocation count.");
            maze.RestoreMaze(reusedSave);
            Require(maze.TreasureGold == 16 && maze.TreasureRelocations == 1,
                "Maze restore must retain the escalated reusable-treasure state.");
            Require(maze.TryHarvest(maze.Treasure, out List<ItemStack> reusedReward) &&
                    reusedReward != null && reusedReward[0].amount == 16,
                "A reused treasure must pay the accumulated Gold after save/load.");

            Debug.Log("[MazeSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    /// <summary>
    /// Guards the two fixed campaign mazes as authored lessons rather than
    /// relying on the randomized post-curriculum Sandbox maze.  Besides the
    /// curriculum data, this exercises the real movement notification path so
    /// an attempted move into a hedge cannot earn objective progress.
    /// </summary>
    public static void RunMazeCurriculum()
    {
        const int firstMazeLevelId = 7;
        const int secondMazeLevelId = 8;
        int[] expectedShortestPaths = { 12, 26 };

        Require(LevelData.All.Count == 9,
            $"The campaign must contain nine lessons after the two maze levels; found {LevelData.All.Count}.");

        for (int offset = 0; offset < expectedShortestPaths.Length; offset++)
        {
            int levelId = firstMazeLevelId + offset;
            LevelDef level = LevelData.Get(levelId);
            Require(level != null && level.id == levelId && level.sceneName == "GameScene",
                $"Maze lesson {levelId + 1} must be an appended campaign level using GameScene.");
            Require(level.mazeChallenge != null,
                $"Maze lesson {levelId + 1} is missing its fixed MazeChallengeDef.");

            MazeChallengeDef challenge = level.mazeChallenge;
            Require(challenge.size >= 2 && challenge.wallMasks != null &&
                    challenge.wallMasks.Length == challenge.size * challenge.size,
                $"Maze lesson {levelId + 1} wall data must exactly cover its square board.");
            Require(IsChallengeCell(challenge, challenge.entry) &&
                    IsChallengeCell(challenge, challenge.treasure) &&
                    challenge.entry != challenge.treasure,
                $"Maze lesson {levelId + 1} needs distinct in-bounds entry and treasure cells.");

            ValidateChallengeWalls(challenge, levelId);
            List<Direction> shortestPath = FindChallengeShortestPath(challenge,
                out int reachableCells);
            Require(reachableCells == challenge.size * challenge.size,
                $"Maze lesson {levelId + 1} has unreachable cells ({reachableCells}/{challenge.size * challenge.size}).");
            Require(shortestPath != null && shortestPath.Count == expectedShortestPaths[offset],
                $"Maze lesson {levelId + 1} shortest solution must be exactly " +
                $"{expectedShortestPaths[offset]} moves, found {shortestPath?.Count ?? -1}.");
            Require(shortestPath.Distinct().Count() == 4,
                $"Maze lesson {levelId + 1} solution must make the player use all four move directions.");

            Objective moveCount = level.objectives.Find(objective =>
                objective.type == ObjectiveType.MoveCount);
            Objective moveDirections = level.objectives.Find(objective =>
                objective.type == ObjectiveType.MoveDirections);
            Objective treasure = level.objectives.Find(objective =>
                objective.type == ObjectiveType.ReachMazeTreasure);
            Require(moveCount != null && Mathf.Approximately(moveCount.targetAmount,
                        expectedShortestPaths[offset]) &&
                    moveDirections != null && Mathf.Approximately(moveDirections.targetAmount, 4f) &&
                    treasure != null && Mathf.Approximately(treasure.targetAmount, 1f),
                $"Maze lesson {levelId + 1} must teach move count, all directions and reaching the treasure.");

            ProgramNode starter = new ScriptParser().Parse(
                new ScriptLexer().Tokenize(level.defaultCode));
            Require(starter.Stmts.Count > 0 && StarterContainsCall(level.defaultCode, "move"),
                $"Maze lesson {levelId + 1} starter script must contain a real move() call.");
            if (levelId == secondMazeLevelId)
                Require(StarterContainsCall(level.defaultCode, "can_move"),
                    "Maze lesson 9 starter script must contain a real can_move() call.");
        }

        GameObject root = new GameObject("MazeCurriculumSmokeTestRoot");
        try
        {
            GameManager game = root.AddComponent<GameManager>();
            GridManager grid = root.AddComponent<GridManager>();
            InventorySystem inventory = root.AddComponent<InventorySystem>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            Drone drone = root.AddComponent<Drone>();
            SoundManager sound = root.AddComponent<SoundManager>();
            LevelManager levelManager = root.AddComponent<LevelManager>();

            game.gridManager = grid;
            game.inventory = inventory;
            game.unlocks = unlocks;
            game.drone = drone;
            levelManager.gridManager = grid;
            levelManager.inventory = inventory;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            typeof(SoundManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(sound, null);
            typeof(LevelManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(levelManager, null);
            MazeManager maze = game.mazeManager;
            Require(maze != null, "GameManager did not provide a MazeManager for campaign lessons.");

            inventory.Initialize();
            unlocks.Initialize();
            grid.Initialize(LevelData.Get(secondMazeLevelId).mazeChallenge.size);
            drone.Initialize(grid);
            drone.actionDuration = 0f;
            game.droneManager.Initialize(drone, grid);
            maze.Initialize(grid);

            for (int offset = 0; offset < expectedShortestPaths.Length; offset++)
            {
                int levelId = firstMazeLevelId + offset;
                LevelDef level = LevelData.Get(levelId);
                MazeChallengeDef challenge = level.mazeChallenge;
                levelManager.LoadLevel(levelId);
                typeof(LevelManager).GetMethod("OnScriptCodeRun",
                        BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(levelManager, new object[] { level.defaultCode });
                Require(maze.IsActive && maze.IsCampaignChallenge &&
                        maze.Size == challenge.size && maze.Entry == challenge.entry &&
                        maze.Treasure == challenge.treasure,
                    $"Loading maze lesson {levelId + 1} must start its authored campaign challenge.");
                drone.RestorePosition(challenge.entry);

                Objective moveCount = level.objectives.Find(objective =>
                    objective.type == ObjectiveType.MoveCount);
                Objective moveDirections = level.objectives.Find(objective =>
                    objective.type == ObjectiveType.MoveDirections);
                Objective treasure = level.objectives.Find(objective =>
                    objective.type == ObjectiveType.ReachMazeTreasure);

                Direction blockedDirection = FindBlockedDirection(challenge, challenge.entry);
                Vector2Int beforeBlockedMove = drone.Position;
                Drain(drone.DoMove(blockedDirection));
                Require(drone.Position == beforeBlockedMove &&
                        Mathf.Approximately(moveCount.current, 0f) &&
                        Mathf.Approximately(moveDirections.current, 0f) &&
                        Mathf.Approximately(treasure.current, 0f),
                    $"A blocked move must not advance maze lesson {levelId + 1} objectives.");

                List<Direction> solution = FindChallengeShortestPath(challenge, out _);
                foreach (Direction direction in solution)
                    Drain(drone.DoMove(direction));

                Require(drone.Position == challenge.treasure && moveCount.completed &&
                        moveDirections.completed && treasure.completed && levelManager.IsComplete,
                    $"The exact authored solution must complete all maze lesson {levelId + 1} objectives.");

                // Re-run from a clean challenge using the actual authored
                // starter source. This catches a route typo or a pathfinding
                // loop that static wall validation alone cannot detect.
                levelManager.LoadLevel(levelId);
                typeof(LevelManager).GetMethod("OnScriptCodeRun",
                        BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(levelManager, new object[] { level.defaultCode });
                ProgramNode starter = new ScriptParser().Parse(
                    new ScriptLexer().Tokenize(level.defaultCode));
                DrainBounded(new ScriptInterpreter(drone).Execute(starter), 2048,
                    $"Maze lesson {levelId + 1} starter script did not terminate.");
                Require(drone.Position == challenge.treasure && levelManager.IsComplete,
                    $"Maze lesson {levelId + 1} starter script must solve its authored challenge.");
            }

            Debug.Log("[MazeCurriculumSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void RunCactusSorting()
    {
        GameObject root = new GameObject("CactusSortingSmokeTestRoot");
        try
        {
            GameManager game = root.AddComponent<GameManager>();
            GridManager grid = root.AddComponent<GridManager>();
            InventorySystem inventory = root.AddComponent<InventorySystem>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            Drone drone = root.AddComponent<Drone>();

            game.gridManager = grid;
            game.inventory = inventory;
            game.unlocks = unlocks;
            game.drone = drone;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            grid.Initialize(3);
            inventory.Initialize();
            unlocks.Initialize();
            unlocks.RestoreLevel(UnlockType.Cactus, 1);
            drone.Initialize(grid);
            drone.actionDuration = 0f;

            CreateReadyCactus(grid, new Vector2Int(0, 0), 2);
            CreateReadyCactus(grid, new Vector2Int(1, 0), 7);
            Require(drone.Measure() == 2f, "measure() did not return the current Cactus size.");
            Require(drone.Measure(Direction.East) == 7f, "measure(dir) did not inspect the adjacent Cactus.");
            Require(!drone.Measure(Direction.West).HasValue,
                "measure(dir) must return None at a non-wrapping farm edge.");

            var printed = new List<string>();
            RunScript(new ScriptInterpreter(drone, printed.Add),
                "print(measure(East))\nprint(measure(West))");
            Require(printed.Count == 2 && printed[0] == "7" && printed[1] == "None",
                "Script measure(dir) did not expose numeric and None results.");

            RunScript(new ScriptInterpreter(drone), "swap(East)");
            Require(((CactusPlant)grid.GetTile(0, 0).Plant).Size == 7 &&
                    ((CactusPlant)grid.GetTile(1, 0).Plant).Size == 2,
                "swap(dir) did not exchange adjacent plant objects.");
            Require(grid.GetTile(0, 0).Plant.X == 0 && grid.GetTile(1, 0).Plant.X == 1,
                "swap(dir) did not update the moved plant positions.");

            grid.Clear();
            for (int x = 0; x < 3; x++)
                for (int y = 0; y < 3; y++)
                    CreateReadyCactus(grid, new Vector2Int(x, y), x + y + 1);

            List<ItemStack> sortedReward = grid.HarvestAt(1, 1);
            Require(sortedReward != null && sortedReward.Count == 1 &&
                    sortedReward[0].item == ItemType.Cactus && sortedReward[0].amount == 81,
                "A 3x3 sorted Cactus field must yield 9 squared Cactus.");
            for (int x = 0; x < 3; x++)
                for (int y = 0; y < 3; y++)
                    Require(!grid.GetTile(x, y).HasPlant,
                        "Sorted Cactus chain-harvest did not clear the whole field.");

            grid.Clear();
            CreateReadyCactus(grid, new Vector2Int(0, 0), 9);
            CreateReadyCactus(grid, new Vector2Int(1, 0), 1);
            List<ItemStack> unsortedReward = grid.HarvestAt(0, 0);
            Require(unsortedReward != null && unsortedReward[0].amount == 1,
                "An unsorted Cactus must only harvest itself.");
            Require(grid.GetTile(1, 0).HasPlant,
                "Unsorted Cactus harvest incorrectly spread to its neighbour.");

            Debug.Log("[CactusSortingSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void RunPower()
    {
        GameObject root = new GameObject("PowerSmokeTestRoot");
        try
        {
            GameManager game = root.AddComponent<GameManager>();
            GridManager grid = root.AddComponent<GridManager>();
            InventorySystem inventory = root.AddComponent<InventorySystem>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            Drone drone = root.AddComponent<Drone>();

            game.gridManager = grid;
            game.inventory = inventory;
            game.unlocks = unlocks;
            game.drone = drone;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            grid.Initialize(3);
            inventory.Initialize();
            unlocks.Initialize();
            drone.Initialize(grid);
            drone.actionDuration = 0.2f;

            Require(!drone.IsPowerBoostActive && Mathf.Approximately(drone.CurrentActionDuration, 0.2f),
                "A Drone without Power must use its normal action duration.");

            inventory.Add(ItemType.Power, 1f);
            Require(drone.IsPowerBoostActive && Mathf.Approximately(drone.CurrentActionDuration, 0.1f),
                "Available Power must double the Drone speed before an action starts.");
            Require(drone.ActionsUntilPowerSpend == Drone.ActionsPerPower,
                "Fresh Power must last the configured number of actions.");

            RunScript(new ScriptInterpreter(drone),
                "for _ in range(29):\n    till()");
            Require(Mathf.Approximately(inventory.Get(ItemType.Power), 1f) &&
                    drone.ActionsUntilPowerSpend == 1,
                "Power was spent before its 30th timed action.");

            RunScript(new ScriptInterpreter(drone), "till()");
            Require(Mathf.Approximately(inventory.Get(ItemType.Power), 0f) &&
                    !drone.IsPowerBoostActive && Mathf.Approximately(drone.CurrentActionDuration, 0.2f),
                "The 30th accelerated action must spend exactly one Power and restore normal speed.");

            Debug.Log("[PowerSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void RunTradeContract()
    {
        GameObject root = new GameObject("TradeContractSmokeTestRoot");
        try
        {
            GameManager game = root.AddComponent<GameManager>();
            GridManager grid = root.AddComponent<GridManager>();
            InventorySystem inventory = root.AddComponent<InventorySystem>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            Drone drone = root.AddComponent<Drone>();

            game.gridManager = grid;
            game.inventory = inventory;
            game.unlocks = unlocks;
            game.drone = drone;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            grid.Initialize(3);
            inventory.Initialize();
            unlocks.Initialize();
            drone.Initialize(grid);

            inventory.Add(ItemType.Cactus, 49f);
            var printed = new List<string>();
            RunScript(new ScriptInterpreter(drone, printed.Add),
                "print(trade(Items.DroneCore))\nprint(num_items(Items.Cactus))\nprint(num_items(Items.DroneCore))");
            Require(printed.Count == 3 && printed[0] == "False" && printed[1] == "49" && printed[2] == "0",
                "An unaffordable trade must fail atomically without changing inventory.");

            inventory.Add(ItemType.Cactus, 1f);
            printed.Clear();
            RunScript(new ScriptInterpreter(drone, printed.Add),
                "print(trade(Items.DroneCore))\nprint(num_items(Items.Cactus))\nprint(num_items(Items.DroneCore))");
            Require(printed.Count == 3 && printed[0] == "True" && printed[1] == "0" && printed[2] == "1",
                "The DroneCore contract must exchange exactly fifty Cactus.");
            Require(Mathf.Approximately(game.TotalHarvestedResources, 0f),
                "A trade must not count as harvested farm output.");

            var lockedCosts = new List<string>();
            RunScript(new ScriptInterpreter(drone, lockedCosts.Add),
                "print(get_cost(Items.DroneCore))");
            Require(lockedCosts.Count == 1 && lockedCosts[0] == "None",
                "get_cost() must remain unavailable before Costs Research.");

            unlocks.RestoreLevel(UnlockType.Costs, 1);
            printed.Clear();
            RunScript(new ScriptInterpreter(drone, printed.Add),
                "core = get_cost(Items.DroneCore)\nfor item in core:\n    print(item)\n    print(core[item])\nseed = get_cost(Entities.Cactus)\nprint(seed[Items.Pumpkin])\nresearch = get_cost(Unlocks.Drones, 3)\nprint(research[Items.DroneCore])\nprint(research[Items.Gold])");
            Require(printed.Count == 5 && printed[0] == "Cactus" && printed[1] == "50" &&
                    printed[2] == "1" && printed[3] == "1" && printed[4] == "5",
                "get_cost() must expose item, seed, and explicit Research-level dictionaries.");

            List<ItemStack> droneLevelThree = game.tradeSystem.GetCost(UnlockType.Drones, 3);
            Require(droneLevelThree != null && droneLevelThree.Count == 2 &&
                    droneLevelThree[0].item == ItemType.DroneCore && droneLevelThree[0].amount == 1f &&
                    droneLevelThree[1].item == ItemType.Gold && droneLevelThree[1].amount == 5f,
                "Drone level three must require one DroneCore plus five Gold.");

            Debug.Log("[TradeContractSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void RunPumpkinMegafarm()
    {
        GameObject root = new GameObject("PumpkinMegafarmSmokeTestRoot");
        try
        {
            GameManager game = root.AddComponent<GameManager>();
            GridManager grid = root.AddComponent<GridManager>();
            InventorySystem inventory = root.AddComponent<InventorySystem>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            Drone drone = root.AddComponent<Drone>();

            game.gridManager = grid;
            game.inventory = inventory;
            game.unlocks = unlocks;
            game.drone = drone;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            grid.Initialize(6);
            inventory.Initialize();
            unlocks.Initialize();
            unlocks.RestoreLevel(UnlockType.Pumpkins, 1);
            drone.Initialize(grid);

            for (int x = 0; x < 3; x++)
                for (int y = 0; y < 3; y++)
                    CreateReadyPumpkin(grid, new Vector2Int(x, y));

            Require(drone.CanHarvest(), "A living mature Pumpkin must be harvestable.");
            List<ItemStack> cubicReward = grid.HarvestAt(1, 1);
            Require(cubicReward != null && cubicReward.Count == 1 &&
                    cubicReward[0].item == ItemType.Pumpkin && cubicReward[0].amount == 27,
                "A complete 3x3 Pumpkin farm must yield 3 cubed Pumpkins.");
            for (int x = 0; x < 3; x++)
                for (int y = 0; y < 3; y++)
                    Require(!grid.GetTile(x, y).HasPlant,
                        "A harvested Pumpkin mega-farm must clear its complete square.");

            grid.Clear();
            for (int x = 0; x < 6; x++)
                for (int y = 0; y < 6; y++)
                    CreateReadyPumpkin(grid, new Vector2Int(x, y));

            List<ItemStack> quadraticReward = grid.HarvestAt(3, 3);
            Require(quadraticReward != null && quadraticReward.Count == 1 &&
                    quadraticReward[0].item == ItemType.Pumpkin && quadraticReward[0].amount == 216,
                "A complete 6x6 Pumpkin farm must use the post-5x5 six-times-square yield.");

            grid.Clear();
            CreateReadyPumpkin(grid, Vector2Int.zero);
            PumpkinPlant dead = grid.GetTile(0, 0).Plant as PumpkinPlant;
            dead.RestoreDead(true);
            Require(!drone.CanHarvest() && grid.HarvestAt(0, 0) == null,
                "A dead Pumpkin must block a mega-farm without becoming a harvest reward.");
            Require(drone.GetEntityType() == EntityType.DeadPumpkin,
                "A dead Pumpkin must be visible as Entities.DeadPumpkin so scripts can repair it.");
            Require(grid.PlantAt(0, 0, EntityType.Pumpkin) &&
                    !(grid.GetTile(0, 0).Plant as PumpkinPlant).IsDead,
                "plant(Pumpkin) must repair a dead Pumpkin tile in place.");

            Debug.Log("[PumpkinMegafarmSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void RunSunflowerField()
    {
        GameObject root = new GameObject("SunflowerFieldSmokeTestRoot");
        try
        {
            GameManager game = root.AddComponent<GameManager>();
            GridManager grid = root.AddComponent<GridManager>();
            InventorySystem inventory = root.AddComponent<InventorySystem>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            Drone drone = root.AddComponent<Drone>();

            game.gridManager = grid;
            game.inventory = inventory;
            game.unlocks = unlocks;
            game.drone = drone;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            grid.Initialize(11);
            inventory.Initialize();
            unlocks.Initialize();
            unlocks.RestoreLevel(UnlockType.Sunflowers, 1);
            drone.Initialize(grid);

            CreateSunflower(grid, Vector2Int.zero, 12, false);
            Require(drone.Measure() == 12f && !drone.CanHarvest(),
                "Sunflower petals must be measurable before the flower matures.");

            grid.Clear();
            for (int x = 0; x < 11; x++)
                CreateSunflower(grid, new Vector2Int(x, 0), x == 10 ? 15 : 7, true);

            List<ItemStack> maxReward = grid.HarvestAt(10, 0);
            Require(maxReward != null && maxReward.Count == 1 &&
                    maxReward[0].item == ItemType.Power && maxReward[0].amount == 8,
                "The largest Petal Sunflower in a 10+ field must award 8 Power.");
            Require(grid.GetTile(0, 0).HasPlant && grid.GetTile(9, 0).HasPlant,
                "Harvesting a maximum Sunflower must not destroy the remaining field.");

            grid.Clear();
            for (int x = 0; x < 11; x++)
                CreateSunflower(grid, new Vector2Int(x, 0), x == 10 ? 15 : 7, true);

            List<ItemStack> smallerReward = grid.HarvestAt(0, 0);
            Require(smallerReward != null && smallerReward[0].amount == 1 &&
                    grid.IsSunflowerBonusSuppressed,
                "Harvesting a smaller Sunflower must award base Power and lock the next bonus.");
            List<ItemStack> lockedMaxReward = grid.HarvestAt(10, 0);
            Require(lockedMaxReward != null && lockedMaxReward[0].amount == 1 &&
                    !grid.IsSunflowerBonusSuppressed,
                "The field lockout must deny exactly the next maximum-Sunflower reward.");

            Debug.Log("[SunflowerFieldSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void RunSunflowerLessonEconomy()
    {
        GameObject root = new GameObject("SunflowerLessonEconomySmokeTestRoot");
        try
        {
            InventorySystem inventory = root.AddComponent<InventorySystem>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            LevelManager level = root.AddComponent<LevelManager>();
            inventory.Initialize();
            unlocks.Initialize();
            level.inventory = inventory;

            List<ItemStack> researchCost = unlocks.GetCost(UnlockType.Sunflowers, 1);
            Require(researchCost != null && researchCost.Count == 1 &&
                    researchCost[0].item == ItemType.Carrot &&
                    Mathf.Approximately(researchCost[0].amount, 20f),
                "Sunflower Research must leave 20 of Lesson 4's 40 Carrots as a seed reserve.");
            List<ItemStack> seedCost = CropCatalog.Get(EntityType.Sunflower).Cost;
            Require(seedCost != null && seedCost.Count == 1 &&
                    seedCost[0].item == ItemType.Carrot &&
                    Mathf.Approximately(seedCost[0].amount, 1f),
                "A save that already spent its Carrots must be able to sustain Sunflowers from one Carrot column.");

            level.LoadLevel(4);
            Objective powerGoal = level.CurrentLevel.objectives.Find(objective =>
                objective.type == ObjectiveType.Collect && objective.targetItem == ItemType.Power);
            Require(powerGoal != null && powerGoal.countPositiveGains,
                "Lesson 5 Power objective must count earned Power, not its auto-spent balance.");

            inventory.Add(ItemType.Power, 5f);
            inventory.Spend(ItemType.Power, 5f);
            inventory.Add(ItemType.Power, 7f);
            Require(powerGoal.completed && Mathf.Approximately(powerGoal.current, 12f),
                "Lesson 5 must complete after earning 12 Power even when boost actions spend it.");

            Debug.Log("[SunflowerLessonEconomySmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void RunPolyculture()
    {
        GameObject root = new GameObject("PolycultureSmokeTestRoot");
        try
        {
            GameManager game = root.AddComponent<GameManager>();
            GridManager grid = root.AddComponent<GridManager>();
            InventorySystem inventory = root.AddComponent<InventorySystem>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            Drone drone = root.AddComponent<Drone>();
            SaveSystem save = root.AddComponent<SaveSystem>();

            game.gridManager = grid;
            game.inventory = inventory;
            game.unlocks = unlocks;
            game.drone = drone;
            game.saveSystem = save;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            grid.Initialize(7);
            inventory.Initialize();
            unlocks.Initialize();
            drone.Initialize(grid);

            grid.PlantAt(0, 0, EntityType.Bush);
            GenericPlant bush = grid.GetTile(0, 0).Plant as GenericPlant;
            bush.RestoreCompanion(EntityType.Tree, 6, 0, grid.WorldSize);
            Require(bush.CompanionEntity == EntityType.Tree &&
                    bush.CompanionPosition == new Vector2Int(6, 0),
                "A companion one wrapped move across the farm edge must be valid.");
            bush.RestoreCompanion(EntityType.Carrot, 3, 0, grid.WorldSize);
            bush.ElapsedTime = bush.MaxGrowTime;
            grid.TillToSoil(3, 0);
            Require(grid.PlantAt(3, 0, EntityType.Carrot),
                "Could not plant the requested companion crop.");

            var printed = new List<string>();
            RunScript(new ScriptInterpreter(drone, printed.Add), "print(get_companion())");
            Require(printed.Count == 1 && printed[0] == "None",
                "get_companion() must remain hidden until Polyculture is researched.");

            List<ItemStack> luckyBeforeResearch = grid.HarvestAt(0, 0);
            Require(luckyBeforeResearch != null && luckyBeforeResearch[0].item == ItemType.Wood &&
                    luckyBeforeResearch[0].amount == 5,
                "A matching companion must grant the documented lucky 5x yield before Research.");

            Require(grid.PlantAt(0, 0, EntityType.Bush), "Could not replant the source Bush.");
            bush = grid.GetTile(0, 0).Plant as GenericPlant;
            bush.RestoreCompanion(EntityType.Carrot, 3, 0, grid.WorldSize);
            bush.ElapsedTime = bush.MaxGrowTime;
            unlocks.RestoreLevel(UnlockType.Polyculture, 1);

            printed.Clear();
            RunScript(new ScriptInterpreter(drone, printed.Add),
                "companion = get_companion()\nprint(companion[0])\nprint(companion[1])\nprint(companion[2])");
            Require(printed.Count == 3 && printed[0] == "Carrot" &&
                    printed[1] == "3" && printed[2] == "0",
                "get_companion() must expose [entity, x, y] for the current crop.");

            List<ItemStack> researchedYield = grid.HarvestAt(0, 0);
            Require(researchedYield != null && researchedYield[0].amount == 10,
                "The first Polyculture tier must raise a matching yield to 10x.");

            grid.PlantAt(0, 0, EntityType.Bush);
            bush = grid.GetTile(0, 0).Plant as GenericPlant;
            bush.RestoreCompanion(EntityType.Tree, 2, 0, grid.WorldSize);
            bush.ElapsedTime = bush.MaxGrowTime;

            MethodInfo collect = typeof(SaveSystem).GetMethod("CollectSaveData",
                BindingFlags.Instance | BindingFlags.NonPublic);
            GameSaveData captured = (GameSaveData)collect.Invoke(save, null);
            Require(captured.version == 9, "Polyculture state must write the current save schema.");
            TileSave sourceSave = captured.tiles.Find(t => t.x == 0 && t.y == 0);
            Require(sourceSave != null && sourceSave.companionEntityType == (int)EntityType.Tree &&
                    sourceSave.companionX == 2 && sourceSave.companionY == 0,
                "The source crop's companion request was omitted from the save.");

            grid.Clear();
            MethodInfo apply = typeof(SaveSystem).GetMethod("ApplySaveData",
                BindingFlags.Instance | BindingFlags.NonPublic);
            apply.Invoke(save, new object[] { captured });
            GenericPlant restored = grid.GetTile(0, 0).Plant as GenericPlant;
            Require(restored != null && restored.CompanionEntity == EntityType.Tree &&
                    restored.CompanionPosition == new Vector2Int(2, 0),
                "Save/load must preserve a plant's Polyculture request exactly.");

            Debug.Log("[PolycultureSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void RunDinosaurHat()
    {
        GameObject root = new GameObject("DinosaurHatSmokeTestRoot");
        try
        {
            GameManager game = root.AddComponent<GameManager>();
            GridManager grid = root.AddComponent<GridManager>();
            InventorySystem inventory = root.AddComponent<InventorySystem>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            Drone drone = root.AddComponent<Drone>();
            DinosaurManager dinosaur = root.AddComponent<DinosaurManager>();
            SaveSystem save = root.AddComponent<SaveSystem>();

            game.gridManager = grid;
            game.inventory = inventory;
            game.unlocks = unlocks;
            game.drone = drone;
            game.dinosaurManager = dinosaur;
            game.saveSystem = save;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            grid.Initialize(4);
            inventory.Initialize();
            unlocks.Initialize();
            dinosaur.Initialize(grid, inventory);
            drone.Initialize(grid);
            drone.actionDuration = 0f;
            unlocks.RestoreLevel(UnlockType.Dinosaurs, 1);
            inventory.Add(ItemType.Pumpkin, 3f);

            Drain(drone.DoChangeHat(HatType.DinosaurHat));
            Require(dinosaur.IsEquipped && dinosaur.HasApple && dinosaur.TailLength == 0 &&
                    drone.GetEntityType() == EntityType.Apple && inventory.Get(ItemType.Pumpkin) == 2f,
                "DinosaurHat must spend one Pumpkin and place the first Apple beneath the Drone.");
            Require(dinosaur.TryGetNextApplePosition(out Vector2Int nextApple),
                "A measurable Apple must expose a valid next spawn tile.");

            var printed = new List<string>();
            RunScript(new ScriptInterpreter(drone, printed.Add),
                "next = measure()\nprint(next[0])\nprint(next[1])");
            Require(printed.Count == 2 && printed[0] == nextApple.x.ToString() &&
                    printed[1] == nextApple.y.ToString(),
                "measure() on an Apple must expose its next [x, y] location to scripts.");

            Drain(drone.DoMove(Direction.East));
            Require(dinosaur.TailLength == 1 && dinosaur.HasApple &&
                    inventory.Get(ItemType.Pumpkin) == 1f && dinosaur.GetMoveDuration(1f) < 2f,
                "Leaving an Apple must grow the tail, buy the next Apple, and reduce heavy-hat move time.");
            Require(drone.CanMove(Direction.West),
                "The tail segment that exits this move must remain legal to enter.");

            MethodInfo collect = typeof(SaveSystem).GetMethod("CollectSaveData",
                BindingFlags.Instance | BindingFlags.NonPublic);
            GameSaveData captured = (GameSaveData)collect.Invoke(save, null);
            Require(captured.version == 9 && captured.dinosaur != null &&
                    captured.dinosaur.tail.Count == 1 && captured.dinosaur.hasApple,
                "Save schema v9 must persist Dinosaur Hat, tail, and Apple state.");

            grid.Clear();
            MethodInfo apply = typeof(SaveSystem).GetMethod("ApplySaveData",
                BindingFlags.Instance | BindingFlags.NonPublic);
            apply.Invoke(save, new object[] { captured });
            Require(dinosaur.IsEquipped && dinosaur.TailLength == 1 && dinosaur.HasApple,
                "Save/load must restore the active Dinosaur Hat state exactly.");

            Drain(drone.DoChangeHat(HatType.None));
            Require(!dinosaur.IsEquipped && Mathf.Approximately(inventory.Get(ItemType.Bone), 1f),
                "Unequipping DinosaurHat must convert a length-one tail into one Bone.");

            Debug.Log("[DinosaurHatSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void RunLearningObjectives()
    {
        GameObject root = new GameObject("LearningObjectiveSmokeTestRoot");
        try
        {
            LevelManager level = root.AddComponent<LevelManager>();
            level.LoadLevel(3);

            MethodInfo inspectCode = typeof(LevelManager).GetMethod("OnScriptCodeRun",
                BindingFlags.Instance | BindingFlags.NonPublic);
            inspectCode.Invoke(level, new object[] {
                "# def pretend():\n" +
                "def farm():\n" +
                "    hay = 1\n" +
                "    if hay == 1:\n" +
                "        wood += 1"
            });

            Objective assignmentObjective = level.CurrentLevel.objectives.Find(
                objective => objective.type == ObjectiveType.VariableAssignments);
            Require(assignmentObjective != null && assignmentObjective.completed &&
                    Mathf.Approximately(assignmentObjective.current, 2f),
                "Level 3 must count only real nested AST assignments, not comment text.");

            level.LoadLevel(3);
            inspectCode.Invoke(level, new object[] { "def broken(" });
            assignmentObjective = level.CurrentLevel.objectives.Find(
                objective => objective.type == ObjectiveType.VariableAssignments);
            Require(assignmentObjective != null && !assignmentObjective.completed &&
                    Mathf.Approximately(assignmentObjective.current, 0f),
                "Invalid code must not advance a learning objective.");

            level.LoadLevel(5);
            inspectCode.Invoke(level, new object[] {
                "# measure() in a comment is not an API call\n" +
                "petals = measure()\n" +
                "if measure(North) != None:\n" +
                "    size = measure()"
            });
            Objective measureObjective = level.CurrentLevel.objectives.Find(
                objective => objective.type == ObjectiveType.ScriptFunctionCalls &&
                    objective.targetFunction == "measure");
            Require(measureObjective != null && measureObjective.completed &&
                    Mathf.Approximately(measureObjective.current, 1f),
                "Level 5 must accept a real parsed measure() call, not comment text.");

            level.LoadLevel(5);
            inspectCode.Invoke(level, new object[] { "measure(" });
            measureObjective = level.CurrentLevel.objectives.Find(
                objective => objective.type == ObjectiveType.ScriptFunctionCalls &&
                    objective.targetFunction == "measure");
            Require(measureObjective != null && !measureObjective.completed &&
                    Mathf.Approximately(measureObjective.current, 0f),
                "Invalid source must not complete the Level 5 measure() objective.");

            Debug.Log("[LearningObjectiveSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void RunResearchObjectives()
    {
        GameObject root = new GameObject("ResearchObjectiveSmokeTestRoot");
        try
        {
            GameManager game = root.AddComponent<GameManager>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            game.unlocks = unlocks;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            unlocks.Initialize();

            LevelManager level = root.AddComponent<LevelManager>();
            level.LoadLevel(2);
            unlocks.RestoreLevel(UnlockType.Trees, 1);
            Objective treeGoal = level.CurrentLevel.objectives.Find(
                objective => objective.type == ObjectiveType.ResearchUnlock);
            Require(treeGoal != null && treeGoal.completed && Mathf.Approximately(treeGoal.current, 1f),
                "Level 2 must complete its Trees Research objective when the unlock is restored or purchased.");

            level.LoadLevel(3);
            unlocks.RestoreLevel(UnlockType.Carrots, 1);
            Objective carrotGoal = level.CurrentLevel.objectives.Find(
                objective => objective.type == ObjectiveType.ResearchUnlock);
            Require(carrotGoal != null && carrotGoal.completed && Mathf.Approximately(carrotGoal.current, 1f),
                "Level 3 must react to the Carrots Research objective before crop collection begins.");

            level.LoadLevel(4);
            unlocks.RestoreLevel(UnlockType.Sunflowers, 1);
            Objective sunflowerGoal = level.CurrentLevel.objectives.Find(
                objective => objective.type == ObjectiveType.ResearchUnlock &&
                    objective.targetUnlock == UnlockType.Sunflowers);
            Require(sunflowerGoal != null && sunflowerGoal.completed,
                "Level 4 must make Sunflowers Research an explicit prerequisite.");

            level.LoadLevel(5);
            unlocks.RestoreLevel(UnlockType.Pumpkins, 1);
            unlocks.RestoreLevel(UnlockType.Cactus, 1);
            Objective pumpkinGoal = level.CurrentLevel.objectives.Find(
                objective => objective.type == ObjectiveType.ResearchUnlock &&
                    objective.targetUnlock == UnlockType.Pumpkins);
            Objective cactusGoal = level.CurrentLevel.objectives.Find(
                objective => objective.type == ObjectiveType.ResearchUnlock &&
                    objective.targetUnlock == UnlockType.Cactus);
            Require(pumpkinGoal != null && pumpkinGoal.completed && cactusGoal != null && cactusGoal.completed,
                "Level 5 must react to both Pumpkin and Cactus Research prerequisites.");

            Debug.Log("[ResearchObjectiveSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void RunLevel3SustainableFarm()
    {
        GameObject root = new GameObject("Level3SustainableFarmSmokeTestRoot");
        try
        {
            GameManager game = root.AddComponent<GameManager>();
            GridManager grid = root.AddComponent<GridManager>();
            InventorySystem inventory = root.AddComponent<InventorySystem>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            Drone drone = root.AddComponent<Drone>();
            SoundManager sound = root.AddComponent<SoundManager>();

            game.gridManager = grid;
            game.inventory = inventory;
            game.unlocks = unlocks;
            game.drone = drone;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            typeof(SoundManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(sound, null);
            grid.Initialize(4);
            inventory.Initialize();
            unlocks.Initialize();
            unlocks.RestoreLevel(UnlockType.Carrots, 1);
            inventory.Add(ItemType.Hay, 100f);
            inventory.Add(ItemType.Wood, 100f);
            drone.Initialize(grid);
            drone.actionDuration = 0f;

            ProgramNode program = new ScriptParser().Parse(new ScriptLexer().Tokenize(LevelData.Get(3).defaultCode));
            IEnumerator run = new ScriptInterpreter(drone).Execute(program);
            Advance(run, 52, "Level 3 default code did not till, plant, and move across every tile.");

            for (int x = 0; x < 4; x++)
            {
                for (int y = 0; y < 4; y++)
                {
                    EntityType expected = x == 0 ? EntityType.Bush
                        : x == 1 ? EntityType.Grass
                        : EntityType.Carrot;
                    GridTile tile = grid.GetTile(x, y);
                    Require(tile.EntityType == expected,
                        "Level 3 must reserve Bush, Grass, and Carrot columns for a sustainable farm.");
                    tile.Plant.ElapsedTime = tile.Plant.MaxGrowTime;
                }
            }

            Advance(run, 36, "Level 3 default code did not harvest and move across the mature farm.");
            Require(inventory.Get(ItemType.Carrot) >= 8f && inventory.Get(ItemType.Wood) > 90f,
                "Level 3 must produce Carrots while replenishing Wood through its Bush column.");

            Debug.Log("[Level3SustainableFarmSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void RunAdvancedCurriculumFarm()
    {
        GameObject root = new GameObject("AdvancedCurriculumFarmSmokeTestRoot");
        try
        {
            GameManager game = root.AddComponent<GameManager>();
            GridManager grid = root.AddComponent<GridManager>();
            InventorySystem inventory = root.AddComponent<InventorySystem>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            Drone drone = root.AddComponent<Drone>();
            SoundManager sound = root.AddComponent<SoundManager>();

            game.gridManager = grid;
            game.inventory = inventory;
            game.unlocks = unlocks;
            game.drone = drone;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            typeof(SoundManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(sound, null);
            grid.Initialize(4);
            inventory.Initialize();
            unlocks.Initialize();
            unlocks.RestoreLevel(UnlockType.Carrots, 1);
            unlocks.RestoreLevel(UnlockType.Sunflowers, 1);
            inventory.Add(ItemType.Hay, 100f);
            inventory.Add(ItemType.Wood, 100f);
            inventory.Add(ItemType.Carrot, 100f);
            drone.Initialize(grid);
            drone.actionDuration = 0f;

            ProgramNode level4Program = new ScriptParser().Parse(
                new ScriptLexer().Tokenize(LevelData.Get(4).defaultCode));
            Require(level4Program.Stmts.Count == 3 && level4Program.Stmts[2] is WhileNode level4Loop &&
                    level4Loop.Cond is BoolNode level4Condition && level4Condition.Value,
                "Level 4 default code must retain its two helper functions and while True farm loop " +
                $"(parsed {level4Program.Stmts.Count} top-level statements: " +
                string.Join(", ", level4Program.Stmts.ConvertAll(statement => statement.GetType().Name)) + ").");
            IEnumerator level4Run = new ScriptInterpreter(drone).Execute(level4Program);
            Advance(level4Run, 52, "Level 4 default code did not scan its whole 4x4 farm.");
            for (int x = 0; x < 4; x++)
            {
                for (int y = 0; y < 4; y++)
                {
                    EntityType expected = x == 0 ? EntityType.Bush : x == 1 ? EntityType.Grass
                        : x == 2 ? EntityType.Carrot : EntityType.Sunflower;
                    Require(grid.GetTile(x, y).EntityType == expected,
                        "Level 4 must reserve one sustainable column for each polymorphic crop.");
                }
            }

            grid.Initialize(5);
            drone.RestorePosition(Vector2Int.zero);
            unlocks.RestoreLevel(UnlockType.Pumpkins, 1);
            unlocks.RestoreLevel(UnlockType.Cactus, 1);
            inventory.Add(ItemType.Hay, 100f);
            inventory.Add(ItemType.Wood, 100f);
            inventory.Add(ItemType.Carrot, 100f);
            inventory.Add(ItemType.Pumpkin, 5f);

            IEnumerator level5Run = new ScriptInterpreter(drone).Execute(
                new ScriptParser().Parse(new ScriptLexer().Tokenize(LevelData.Get(5).defaultCode)));
            Advance(level5Run, 80, "Level 5 default code did not scan its whole 5x5 farm.");
            for (int x = 0; x < 5; x++)
            {
                for (int y = 0; y < 5; y++)
                {
                    EntityType expected = x == 0 ? EntityType.Bush : x == 1 ? EntityType.Grass
                        : x == 2 ? EntityType.Carrot : x == 3 ? EntityType.Sunflower : EntityType.Cactus;
                    Require(grid.GetTile(x, y).EntityType == expected,
                        "Level 5 must retain its resource columns while creating the Cactus column.");
                }
            }

            for (int y = 0; y < 5; y++)
            {
                CactusPlant cactus = grid.GetTile(4, y).Plant as CactusPlant;
                cactus.RestoreSize(y);
                cactus.ElapsedTime = cactus.MaxGrowTime;
            }
            drone.RestorePosition(new Vector2Int(4, 0));
            Advance(level5Run, 1, "Level 5 did not reach the sorted Cactus harvest action.");
            Require(inventory.Get(ItemType.Cactus) >= 25f,
                "A sorted Level 5 Cactus column must harvest as one five-squared chain.");

            Debug.Log("[AdvancedCurriculumFarmSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    public static void RunCodeReference()
    {
        GameObject canvasRoot = new GameObject("CodeReferenceSmokeCanvas", typeof(Canvas));
        GameObject gameRoot = new GameObject("CodeReferenceSmokeGame");
        try
        {
            GameManager game = gameRoot.AddComponent<GameManager>();
            UnlockSystem unlocks = gameRoot.AddComponent<UnlockSystem>();
            game.unlocks = unlocks;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            unlocks.Initialize();

            GameObject uiRoot = new GameObject("CodeReferenceSmokeUI", typeof(RectTransform));
            uiRoot.transform.SetParent(canvasRoot.transform, false);
            GameUI ui = uiRoot.AddComponent<GameUI>();
            typeof(GameUI).GetField("_isSandbox", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(ui, false);
            typeof(GameUI).GetMethod("BuildCodeReferencePanel", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(ui, null);
            typeof(GameUI).GetMethod("TrySubscribeReferenceUnlocks", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(ui, null);

            TMPro.TMP_Text reference = (TMPro.TMP_Text)typeof(GameUI).GetField("_codeReferenceText",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ui);
            Require(reference.text.Contains("CODE QUICK REFERENCE") &&
                    reference.text.Contains("Buy Research to reveal"),
                "Code reference must show the beginner API and hide locked advanced commands.");

            unlocks.RestoreLevel(UnlockType.Dinosaurs, 1);
            Require(reference.text.Contains("change_hat(Hats.DinosaurHat)"),
                "Code reference must reveal the Dinosaur Hat command after restored Research updates the UI.");

            Debug.Log("[CodeReferenceSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(canvasRoot);
            UnityEngine.Object.DestroyImmediate(gameRoot);
        }
    }

    public static void RunCampaignUi()
    {
        GameObject canvasRoot = new GameObject("CampaignUiSmokeCanvas", typeof(Canvas));
        GameObject gameRoot = new GameObject("CampaignUiSmokeGame");
        try
        {
            GameManager game = gameRoot.AddComponent<GameManager>();
            InventorySystem inventory = gameRoot.AddComponent<InventorySystem>();
            UnlockSystem unlocks = gameRoot.AddComponent<UnlockSystem>();
            game.inventory = inventory;
            game.unlocks = unlocks;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            inventory.Initialize();
            unlocks.Initialize();

            LevelManager level = gameRoot.AddComponent<LevelManager>();
            typeof(LevelManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(level, null);
            level.LoadLevel(2);

            GameObject objectiveRoot = new GameObject("CampaignUiSmokeObjectives", typeof(RectTransform));
            objectiveRoot.transform.SetParent(canvasRoot.transform, false);
            ObjectiveUI objectives = objectiveRoot.AddComponent<ObjectiveUI>();
            objectives.levelManager = level;
            typeof(ObjectiveUI).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(objectives, null);

            GameObject objectivePanel = (GameObject)typeof(ObjectiveUI).GetField("_panel",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(objectives);
            TMPro.TMP_Text lessonHint = (TMPro.TMP_Text)typeof(ObjectiveUI).GetField("_lessonHintText",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(objectives);
            Require(!objectivePanel.activeSelf && lessonHint.text.Contains("Trees") &&
                    objectivePanel.GetComponent<UnityEngine.UI.ContentSizeFitter>() == null &&
                    objectivePanel.GetComponentInChildren<UnityEngine.UI.ScrollRect>(true) != null,
                "Campaign objectives must preserve the bottom-right collapsed start state, retain their lesson hint, " +
                "and scroll instead of growing past the screen.");

            GameObject researchRoot = new GameObject("CampaignUiSmokeResearch", typeof(RectTransform));
            researchRoot.transform.SetParent(canvasRoot.transform, false);
            ResearchUI research = researchRoot.AddComponent<ResearchUI>();
            research.inventory = inventory;
            research.unlocks = unlocks;
            typeof(ResearchUI).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(research, null);
            typeof(ResearchUI).GetMethod("Toggle", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(research, null);

            TMPro.TMP_Text guide = (TMPro.TMP_Text)typeof(ResearchUI).GetField("_lessonGuide",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(research);
            IList rows = (IList)typeof(ResearchUI).GetField("_rows",
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(research);
            Require(guide.text.Contains("Trees") && rows.Count == 5,
                "Campaign Research must highlight the required Trees unlock and hide Sandbox-only upgrades.");

            Debug.Log("[CampaignUiSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(canvasRoot);
            UnityEngine.Object.DestroyImmediate(gameRoot);
        }
    }

    public static void RunGameplayVerticalSlice()
    {
        string[] gameplayScenes =
        {
            "Assets/Scenes/GameScene.unity",
            "Assets/Scenes/Tutorial.unity",
            "Assets/Scenes/Sandbox.unity"
        };
        foreach (string scenePath in gameplayScenes)
            VerifyCompactGameplayEditorScene(scenePath);

        EditorSceneManager.OpenScene("Assets/Scenes/GameScene.unity", OpenSceneMode.Single);
        GameUI ui = UnityEngine.Object.FindAnyObjectByType<GameUI>();
        Require(ui != null && ui.codeInput != null && ui.logText != null &&
                ui.runButton != null && ui.stopButton != null && ui.inventoryText != null,
            "GameScene must retain every serialized gameplay UI reference.");

        typeof(GameUI).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(ui, null);

        Transform verticalSlice = ui.transform.Find("GameplayVerticalSlice");
        Transform workspace = verticalSlice != null ? verticalSlice.Find("ScriptWorkspace") : null;
        Transform chips = verticalSlice != null ? verticalSlice.Find("ResourceChipStrip") : null;
        Transform editorHeader = workspace != null ? workspace.Find("EditorHeader") : null;
        Transform output = workspace != null ? workspace.Find("IntegratedOutput") : null;
        Transform reference = verticalSlice != null ? verticalSlice.Find("CodeReferencePanel") : null;
        Transform toolbar = verticalSlice != null ? verticalSlice.Find("GameplayTopRightTools") : null;
        Transform addCodeTool = toolbar != null ? toolbar.Find("AddCodeTool") : null;
        Transform referenceTool = toolbar != null ? toolbar.Find("CodeReferenceTool") : null;
        Require(verticalSlice != null && workspace != null && chips != null &&
                editorHeader != null && output != null &&
                reference != null && toolbar != null && addCodeTool != null && referenceTool != null,
            "Phase 2 must serialize the editor header, integrated output, resource chips and top-right tools.");
        Require(!reference.IsChildOf(workspace) &&
                reference.GetComponentInChildren<CodeWindowDragHandle>(true) != null,
            "Code Reference must be an independent draggable window, not an editor overlay.");
        Require(ui.codeInput.transform.IsChildOf(workspace) &&
                ui.logText.transform.IsChildOf(workspace) &&
                ui.runButton.transform.IsChildOf(workspace) &&
                ui.stopButton.transform.IsChildOf(workspace),
            "Code input, output log and script controls must share one integrated workspace.");
        Require(!ui.inventoryText.gameObject.activeSelf &&
                chips.childCount == Enum.GetValues(typeof(ItemType)).Length,
            "Legacy inventory text must be replaced by one resource chip per item type.");
        RectTransform workspaceRect = workspace.GetComponent<RectTransform>();
        Require(workspaceRect.anchorMin == new Vector2(0f, 1f) &&
                workspaceRect.anchorMax == workspaceRect.anchorMin &&
                Mathf.Approximately(workspaceRect.sizeDelta.x, 520f) &&
                Mathf.Approximately(workspaceRect.sizeDelta.y, 400f),
            "The primary editor must use the readable 520x400 floating layout below Resources.");
        TMP_InputField primaryName = editorHeader.Find("ScriptNameInput")?
            .GetComponent<TMP_InputField>();
        Require(primaryName != null && primaryName.lineType == TMP_InputField.LineType.SingleLine &&
                primaryName.characterLimit == 24 && ui.codeInput.textComponent.fontSize <= 13.01f,
            "The primary editor must expose a compact, editable single-line script name.");
        Transform windowAccent = workspace.Find("WindowAccent");
        Image workspaceImage = workspace.GetComponent<Image>();
        Image headerImage = editorHeader.GetComponent<Image>();
        Image codeImage = ui.codeInput.targetGraphic as Image;
        Image nameImage = primaryName.targetGraphic as Image;
        Image outputImage = output.GetComponent<Image>();
        Image outputDivider = output.Find("OutputDivider")?.GetComponent<Image>();
        TMP_Text outputHeader = output.Find("OutputHeader")?.GetComponent<TMP_Text>();
        Image runImage = ui.runButton.targetGraphic as Image;
        Image stopImage = ui.stopButton.targetGraphic as Image;
        TMP_Text runLabel = ui.runButton.GetComponentInChildren<TMP_Text>(true);
        TMP_Text stopLabel = ui.stopButton.GetComponentInChildren<TMP_Text>(true);
        CodeSyntaxHighlighter primarySyntax = ui.codeInput.GetComponent<CodeSyntaxHighlighter>();
        Require(workspaceImage != null && workspaceImage.color == UITheme.CodeWindowBody &&
                headerImage != null && headerImage.color == UITheme.CodeWindowHeader &&
                windowAccent != null &&
                windowAccent.GetComponent<Image>().color == UITheme.CodeWindowControl &&
                codeImage != null && codeImage.color == UITheme.CodeWindowBody &&
                ui.codeInput.textComponent.color == UITheme.CodeWindowTitle &&
                ui.codeInput.caretColor == UITheme.CodeWindowTitle &&
                primarySyntax != null && primarySyntax.TextComponent == ui.codeInput.textComponent &&
                !ui.codeInput.richText && !ui.codeInput.textComponent.richText &&
                nameImage != null && nameImage.color == UITheme.CodeWindowHeader &&
                primaryName.textComponent.color == UITheme.CodeWindowTitle &&
                outputImage != null && outputImage.color == UITheme.CodeWindowBody &&
                outputDivider != null && outputDivider.color == UITheme.CodeWindowControl &&
                outputHeader != null && outputHeader.color == UITheme.CodeWindowCode &&
                runImage != null && runImage.color == UITheme.CodeWindowControl &&
                stopImage != null && stopImage.color == UITheme.CodeWindowControl &&
                runLabel != null && runLabel.text == ">" &&
                stopLabel != null && stopLabel.text == "||" &&
                ui.runButton.transform.parent == editorHeader &&
                ui.stopButton.transform.parent == editorHeader,
            "The primary editor must use the dedicated charcoal/olive reference palette and compact header controls.");
        const string syntaxSample =
            "def farm():\n    if True:\n        while_count = \"for if while def\"\n" +
            "        # for if\n        for tile in range(3):\n            move(North)";
        ui.codeInput.SetTextWithoutNotify(syntaxSample);
        primarySyntax.RefreshImmediate();
        CodeSyntaxHighlighter.SyntaxStyle[] syntaxStyles = CodeSyntaxHighlighter.Classify(syntaxSample);
        int defIndex = syntaxSample.IndexOf("def ", StringComparison.Ordinal);
        int farmIndex = syntaxSample.IndexOf("farm", StringComparison.Ordinal);
        int ifIndex = syntaxSample.IndexOf("if True", StringComparison.Ordinal);
        int trueIndex = syntaxSample.IndexOf("True", StringComparison.Ordinal);
        int whileNameIndex = syntaxSample.IndexOf("while_count", StringComparison.Ordinal);
        int stringKeywordIndex = syntaxSample.IndexOf("for if while def", StringComparison.Ordinal);
        int commentKeywordIndex = syntaxSample.IndexOf("# for if", StringComparison.Ordinal) + 2;
        int loopForIndex = syntaxSample.IndexOf("for tile", StringComparison.Ordinal);
        Require(ui.codeInput.text == syntaxSample && !ui.codeInput.text.Contains("<color") &&
                syntaxStyles[defIndex] == CodeSyntaxHighlighter.SyntaxStyle.Keyword &&
                syntaxStyles[ifIndex] == CodeSyntaxHighlighter.SyntaxStyle.Keyword &&
                syntaxStyles[trueIndex] == CodeSyntaxHighlighter.SyntaxStyle.Keyword &&
                syntaxStyles[loopForIndex] == CodeSyntaxHighlighter.SyntaxStyle.Keyword &&
                syntaxStyles[farmIndex] == CodeSyntaxHighlighter.SyntaxStyle.Plain &&
                syntaxStyles[whileNameIndex] == CodeSyntaxHighlighter.SyntaxStyle.Plain &&
                syntaxStyles[stringKeywordIndex] == CodeSyntaxHighlighter.SyntaxStyle.Plain &&
                syntaxStyles[commentKeywordIndex] == CodeSyntaxHighlighter.SyntaxStyle.Comment &&
                RenderedCodeColorAt(ui.codeInput.textComponent, defIndex)
                    .Equals((Color32)UITheme.CodeWindowCode) &&
                RenderedCodeColorAt(ui.codeInput.textComponent, farmIndex)
                    .Equals((Color32)UITheme.CodeWindowTitle) &&
                RenderedCodeColorAt(ui.codeInput.textComponent, stringKeywordIndex)
                    .Equals((Color32)UITheme.CodeWindowTitle) &&
                RenderedCodeColorAt(ui.codeInput.textComponent, commentKeywordIndex)
                    .Equals((Color32)UITheme.CodeWindowTitle),
            "Syntax highlighting must colour only exact language keywords yellow while keeping all other source white and untouched.");
        Require(runImage.color != UITheme.DroneCyan && codeImage.color != UITheme.Editor &&
                headerImage.color != UITheme.Surface,
            "The code editor must not fall back to the old navy/cyan gameplay palette.");
        Button addToolButton = addCodeTool.GetComponent<Button>();
        Button referenceToolButton = referenceTool.GetComponent<Button>();
        TMP_Text addToolLabel = addCodeTool.GetComponentInChildren<TMP_Text>(true);
        TMP_Text referenceToolLabel = referenceTool.GetComponentInChildren<TMP_Text>(true);
        Require((addToolButton.targetGraphic as Image)?.color == UITheme.CodeWindowControl &&
                (referenceToolButton.targetGraphic as Image)?.color == UITheme.CodeWindowControl &&
                addToolLabel != null && addToolLabel.color == UITheme.CodeWindowTitle &&
                addToolLabel.fontSize >= 17.9f && referenceToolLabel != null &&
                referenceToolLabel.color == UITheme.CodeWindowTitle &&
                referenceToolLabel.fontSize >= 17.9f,
            "The top-right code tools must use readable olive/ivory glyphs like the reference UI.");

        ObjectiveUI objectiveUi = UnityEngine.Object.FindAnyObjectByType<ObjectiveUI>();
        Require(objectiveUi != null, "GameScene must retain its ObjectiveUI controller.");
        DefaultExecutionOrder levelOrder = (DefaultExecutionOrder)Attribute.GetCustomAttribute(
            typeof(LevelManager), typeof(DefaultExecutionOrder));
        DefaultExecutionOrder objectiveOrder = (DefaultExecutionOrder)Attribute.GetCustomAttribute(
            typeof(ObjectiveUI), typeof(DefaultExecutionOrder));
        Require(levelOrder != null && objectiveOrder != null && objectiveOrder.order > levelOrder.order,
            "ObjectiveUI must initialize after LevelManager so the panel receives the selected level data.");
        BindingFlags objectiveFlags = BindingFlags.Instance | BindingFlags.NonPublic;
        CollapsiblePanelToggle objectiveToggle = (CollapsiblePanelToggle)typeof(ObjectiveUI)
            .GetField("_panelToggle", objectiveFlags).GetValue(objectiveUi);
        GameObject objectivePanel = (GameObject)typeof(ObjectiveUI)
            .GetField("_panel", objectiveFlags).GetValue(objectiveUi);
        Require(objectiveToggle != null && objectivePanel != null,
            "The authored Objective tab must retain its target panel reference.");
        typeof(CollapsiblePanelToggle).GetMethod("OnEnable", objectiveFlags)
            .Invoke(objectiveToggle, null);
        Button objectiveButton = objectiveToggle.GetComponent<Button>();
        TMP_Text objectiveLabel = objectiveToggle.GetComponentInChildren<TMP_Text>(true);
        Require(objectiveButton != null && !objectivePanel.activeSelf,
            "Objectives must start collapsed with an interactable tab.");
        objectiveButton.onClick.Invoke();
        Require(objectivePanel.activeSelf && objectiveToggle.IsExpanded &&
                objectiveLabel != null && objectiveLabel.text.Contains("▾"),
            "Clicking OBJECTIVES must open the panel and update its label.");
        objectiveButton.onClick.Invoke();
        Require(!objectivePanel.activeSelf && !objectiveToggle.IsExpanded,
            "Clicking OBJECTIVES again must close the panel.");

        Transform completionCard = objectiveUi != null
            ? objectiveUi.transform.Find("CompleteOverlay/Card")
            : null;
        Transform successBlock = completionCard != null ? completionCard.Find("SuccessBlock") : null;
        Transform recoveredLog = completionCard != null ? completionCard.Find("RecoveredLog") : null;
        Transform completionActions = completionCard != null ? completionCard.Find("BtnRow") : null;
        Require(successBlock != null && recoveredLog != null && completionActions != null &&
                successBlock.GetComponentInChildren<TMP_Text>(true).text.Contains("LESSON COMPLETE") &&
                recoveredLog.GetComponentInChildren<TMP_Text>(true).text.Contains("RECOVERED LOG") &&
                completionActions.GetComponentsInChildren<Button>(true).Length == 3,
            "Phase 4 must keep Success, Recovered Log and navigation as three explicit authored sections.");
        Require(successBlock.GetComponent<Image>().color.g > successBlock.GetComponent<Image>().color.r &&
                recoveredLog.GetComponent<Outline>().effectColor.r >
                recoveredLog.GetComponent<Outline>().effectColor.b,
            "Phase 4 success and lore blocks must retain distinct green and amber treatments.");

        BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(ObjectiveUI).GetMethod("WireOverlayButtons", privateInstance)
            .Invoke(objectiveUi, null);
        LevelDef completedLevel = LevelData.Get(0);
        typeof(ObjectiveUI).GetMethod("OnLevelComplete", privateInstance)
            .Invoke(objectiveUi, new object[] { completedLevel });
        TMP_Text recoveredText = recoveredLog.Find("RecoveredLogText")?.GetComponent<TMP_Text>();
        Require(objectiveUi.transform.Find("CompleteOverlay").gameObject.activeSelf &&
                recoveredLog.gameObject.activeSelf && recoveredText != null &&
                recoveredText.text == completedLevel.storyLog,
            "Phase 4 must present the existing story log without changing completion data.");
        objectiveUi.transform.Find("CompleteOverlay").gameObject.SetActive(false);

        typeof(GameUI).GetMethod("CreateCodeWindow", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(ui, null);
        Transform secondWindow = verticalSlice.Find("ScriptWindow_02");
        TMP_InputField secondName = secondWindow?.Find("EditorHeader/ScriptNameInput")?
            .GetComponent<TMP_InputField>();
        TMP_InputField secondCode = secondWindow?.Find("CodeInput_02")?
            .GetComponent<TMP_InputField>();
        RectTransform secondRect = secondWindow as RectTransform;
        Require(secondWindow != null && secondName != null && secondCode != null &&
                secondName.lineType == TMP_InputField.LineType.SingleLine &&
                secondName.characterLimit == 24 && secondCode.textComponent.fontSize <= 13.01f &&
                Mathf.Approximately(secondRect.sizeDelta.x, 440f) &&
                Mathf.Approximately(secondRect.sizeDelta.y, 260f) &&
                secondWindow.GetComponentInChildren<CodeWindowDragHandle>(true) != null,
            "The gameplay editor must create a compact independent draggable code window.");
        Transform secondHeader = secondWindow.Find("EditorHeader");
        Button secondRun = secondHeader?.Find("HeaderButton_>")?.GetComponent<Button>();
        Button secondMinimize = secondHeader?.Find("HeaderButton_-")?.GetComponent<Button>();
        Button secondClose = secondHeader?.Find("HeaderButton_X")?.GetComponent<Button>();
        CodeSyntaxHighlighter secondSyntax = secondCode.GetComponent<CodeSyntaxHighlighter>();
        Require(secondWindow.GetComponent<Image>().color == UITheme.CodeWindowBody &&
                secondHeader != null &&
                secondHeader.GetComponent<Image>().color == UITheme.CodeWindowHeader &&
                (secondCode.targetGraphic as Image)?.color == UITheme.CodeWindowBody &&
                secondCode.textComponent.color == UITheme.CodeWindowTitle &&
                secondCode.caretColor == UITheme.CodeWindowTitle &&
                secondSyntax != null && secondSyntax.TextComponent == secondCode.textComponent &&
                !secondCode.richText && !secondCode.textComponent.richText &&
                (secondName.targetGraphic as Image)?.color == UITheme.CodeWindowHeader &&
                secondName.textComponent.color == UITheme.CodeWindowTitle &&
                secondRun != null &&
                (secondRun.targetGraphic as Image)?.color == UITheme.CodeWindowControl &&
                secondMinimize != null &&
                (secondMinimize.targetGraphic as Image)?.color == UITheme.CodeWindowControl &&
                secondClose != null &&
                (secondClose.targetGraphic as Image)?.color == UITheme.CodeWindowControl &&
                secondHeader.Find("HeaderButton_+") == null,
            "Secondary editors must share the same olive/charcoal frame without the obsolete local add button.");

        BindingFlags documentFlags = BindingFlags.Instance | BindingFlags.NonPublic;
        IList documents = (IList)typeof(GameUI).GetField("_codeWindows", documentFlags).GetValue(ui);
        object primaryDocument = documents[0];
        object secondDocument = documents[1];
        CodeWindowDragHandle secondDrag = secondHeader.GetComponent<CodeWindowDragHandle>();
        RectTransform primaryRect = workspace as RectTransform;
        typeof(GameUI).GetMethod("ActivateCodeWindow", documentFlags)
            .Invoke(ui, new[] { primaryDocument });
        Require(primaryRect.GetSiblingIndex() > secondRect.GetSiblingIndex(),
            "Selecting a code window must bring it above the other editor windows.");

        EventSystem eventSystem = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
        PointerEventData pointer = new PointerEventData(eventSystem)
        {
            delta = new Vector2(36f, -24f)
        };
        Vector2 positionBeforeDrag = secondRect.anchoredPosition;
        secondDrag.OnPointerDown(pointer);
        secondDrag.OnDrag(pointer);
        object activeAfterPointer = typeof(GameUI).GetField("_activeCodeWindow", documentFlags)
            .GetValue(ui);
        Require(ReferenceEquals(activeAfterPointer, secondDocument) &&
                secondRect.GetSiblingIndex() > primaryRect.GetSiblingIndex() &&
                Vector2.Distance(positionBeforeDrag, secondRect.anchoredPosition) > 1f,
            "Pointer focus and drag must move the selected code window and bring it to the front.");

        secondName.onEndEdit.Invoke("Carrot Farm");
        Require(secondName.text == "Carrot Farm",
            "A learner must be able to name a script directly in its header.");
        const string preservedSecondaryCode = "move(North)\nmove(East)";
        secondCode.SetTextWithoutNotify(preservedSecondaryCode);
        Button minimize = secondWindow.Find("EditorHeader/HeaderButton_-")?.GetComponent<Button>();
        Require(minimize != null, "Secondary code window is missing its compact minimize control.");
        minimize.onClick.Invoke();
        Transform restoreTab = verticalSlice.Find("CodeWindowDock/Dock_SCRIPT_02");
        Require(!secondWindow.gameObject.activeSelf && restoreTab != null &&
                restoreTab.GetComponentInChildren<TMP_Text>(true).text == "Carrot Farm",
            "A minimized script tab must retain the learner-defined name.");
        restoreTab.GetComponent<Button>().onClick.Invoke();
        Require(secondWindow.gameObject.activeSelf && secondCode.text == preservedSecondaryCode,
            "The named script must restore from its dock tab without losing its code.");

        secondName.onEndEdit.Invoke("   \n\t  ");
        Require(secondName.text == "untitled 02",
            "An empty script name must fall back to a readable stable name.");
        secondName.onEndEdit.Invoke("main");
        Require(secondName.text == "main (2)",
            "Duplicate script names must receive a clear case-insensitive suffix.");

        typeof(GameUI).GetField("_runningCodeWindow", documentFlags).SetValue(ui, secondDocument);
        typeof(GameUI).GetField("_activeCodeWindow", documentFlags).SetValue(ui, documents[0]);
        typeof(GameUI).GetMethod("OnFinished", documentFlags).Invoke(ui, null);
        TMP_Text secondStatus = secondWindow.Find("EditorHeader")
            .GetComponentsInChildren<TMP_Text>(true)
            .FirstOrDefault(text => text.text == "COMPLETE");
        Require(secondStatus != null,
            "Execution completion must stay attached to the script that actually ran after focus changes.");

        typeof(GameUI).GetMethod("CreateCodeWindow", documentFlags).Invoke(ui, null);
        Transform thirdWindow = verticalSlice.Find("ScriptWindow_03");
        Button thirdClose = thirdWindow?.Find("EditorHeader/HeaderButton_X")?.GetComponent<Button>();
        Require(thirdWindow != null && thirdClose != null && documents.Count == 3,
            "The global add tool must create another fully interactive code window.");
        thirdClose.onClick.Invoke();
        Require(verticalSlice.Find("ScriptWindow_03") == null && documents.Count == 2,
            "Closing a secondary code window must remove only that window and its document.");

        Debug.Log("[GameplayVerticalSliceSmokeTest] Passed.");
    }

    private static void VerifyCompactGameplayEditorScene(string scenePath)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        CanvasScaler scaler = UnityEngine.Object.FindAnyObjectByType<CanvasScaler>();
        GameUI ui = UnityEngine.Object.FindAnyObjectByType<GameUI>();
        Transform workspace = ui != null
            ? ui.transform.Find("GameplayVerticalSlice/ScriptWorkspace")
            : null;
        RectTransform workspaceRect = workspace as RectTransform;
        TMP_InputField scriptName = workspace != null
            ? workspace.Find("EditorHeader/ScriptNameInput")?.GetComponent<TMP_InputField>()
            : null;
        Transform sceneHeader = workspace != null ? workspace.Find("EditorHeader") : null;
        Transform sceneOutput = workspace != null ? workspace.Find("IntegratedOutput") : null;
        Transform sceneAccent = workspace != null ? workspace.Find("WindowAccent") : null;

        Require(scaler != null && scaler.referenceResolution == new Vector2(1920f, 1080f) &&
                Mathf.Approximately(scaler.matchWidthOrHeight, 0.5f),
            $"{scenePath} must use the shared 1920x1080 gameplay UI scale.");
        Require(workspaceRect != null && workspaceRect.sizeDelta == new Vector2(520f, 400f) &&
                scriptName != null && scriptName.lineType == TMP_InputField.LineType.SingleLine,
            $"{scenePath} must serialize the compact editor and editable script title.");
        Require(workspace.GetComponent<Image>().color == UITheme.CodeWindowBody &&
                sceneHeader != null &&
                sceneHeader.GetComponent<Image>().color == UITheme.CodeWindowHeader &&
                sceneAccent != null &&
                sceneAccent.GetComponent<Image>().color == UITheme.CodeWindowControl &&
                (ui.codeInput.targetGraphic as Image)?.color == UITheme.CodeWindowBody &&
                ui.codeInput.textComponent.color == UITheme.CodeWindowTitle &&
                ui.codeInput.caretColor == UITheme.CodeWindowTitle &&
                ui.codeInput.GetComponent<CodeSyntaxHighlighter>() != null &&
                !ui.codeInput.richText && !ui.codeInput.textComponent.richText &&
                (scriptName.targetGraphic as Image)?.color == UITheme.CodeWindowHeader &&
                sceneOutput != null &&
                sceneOutput.GetComponent<Image>().color == UITheme.CodeWindowBody &&
                ui.runButton.transform.parent == sceneHeader &&
                ui.stopButton.transform.parent == sceneHeader,
            $"{scenePath} must serialize the dedicated reference code-window palette and header controls.");

        MainMenu pauseController = UnityEngine.Object.FindObjectsByType<MainMenu>(
                FindObjectsInactive.Include)
            .FirstOrDefault(controller => controller.pausePanel != null);
        RectTransform pauseRoot = pauseController != null
            ? pauseController.pausePanel.GetComponent<RectTransform>()
            : null;
        Transform pauseShell = pauseRoot != null ? pauseRoot.Find("PauseShell") : null;
        Image pauseOverlay = pauseRoot != null ? pauseRoot.GetComponent<Image>() : null;
        Require(pauseRoot != null && pauseRoot.anchorMin == Vector2.zero &&
                pauseRoot.anchorMax == Vector2.one && pauseRoot.offsetMin == Vector2.zero &&
                pauseRoot.offsetMax == Vector2.zero && pauseRoot.localScale == Vector3.one &&
                pauseShell != null && pauseRoot.Cast<Transform>().Count(child =>
                    child.name == "PauseShell") == 1 && pauseOverlay != null &&
                pauseOverlay.sprite == null && pauseOverlay.type == Image.Type.Simple,
            $"{scenePath} pause menu must use one full-screen dimmer and one full-size PauseShell.");
    }

    public static void RunLevelSelectUi()
    {
        bool hadHighestLevel = PlayerPrefs.HasKey("HighestLevel");
        int previousHighestLevel = PlayerPrefs.GetInt("HighestLevel", 0);
        try
        {
            const int expectedNodeCount = 9;
            Require(LevelData.All.Count == expectedNodeCount,
                $"The authored journey expects {expectedNodeCount} curriculum levels, " +
                $"but LevelData exposes {LevelData.All.Count}.");
            PlayerPrefs.SetInt("HighestLevel", 3);

            EditorSceneManager.OpenScene("Assets/Scenes/LevelSelect.unity", OpenSceneMode.Single);
            LevelSelectUI ui = UnityEngine.Object.FindAnyObjectByType<LevelSelectUI>();
            Require(ui != null, "LevelSelect scene is missing LevelSelectUI.");

            Transform shell = ui.transform.Find("LevelSelectShell");
            Require(shell != null && shell.Find("AppHeader") != null &&
                    shell.Find("MainFrame/JourneyStage") != null &&
                    shell.Find("AppFooter") != null,
                "Level Select must serialize its header, journey stage and footer into the scene.");

            Transform stage = shell.Find("MainFrame/JourneyStage");
            Transform routeViewport = stage.Find("RouteViewport");
            Transform detailPanel = stage.Find("LevelDetailPanel");
            Transform path = routeViewport != null ? routeViewport.Find("JourneyPath") : null;
            LevelSelectPathGraphic pathGraphic = path != null
                ? path.GetComponent<LevelSelectPathGraphic>()
                : null;
            Require(routeViewport != null && detailPanel != null && pathGraphic != null,
                "Level Select must serialize its route viewport, journey path and shared detail panel.");
            Require(pathGraphic.PointCount == expectedNodeCount,
                $"Journey path must contain {expectedNodeCount} authored points, " +
                $"found {pathGraphic.PointCount}.");

            LevelSelectCardView[] beforeStart = shell.GetComponentsInChildren<LevelSelectCardView>(true);
            Require(beforeStart.Length == expectedNodeCount,
                $"Expected {expectedNodeCount} authored mission nodes, found {beforeStart.Length}.");
            for (int i = 0; i < expectedNodeCount; i++)
                Require(routeViewport.Find($"MissionNode_{i + 1:00}") != null,
                    $"Journey route is missing authored MissionNode_{i + 1:00}.");
            HashSet<LevelSelectCardView> beforeStartNodes = beforeStart.ToHashSet();

            MethodInfo start = typeof(LevelSelectUI).GetMethod("Start",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Require(start != null, "LevelSelectUI.Start is missing.");
            start.Invoke(ui, null);
            LevelSelectCardView[] cards = shell.GetComponentsInChildren<LevelSelectCardView>(true)
                .OrderBy(card => card.levelId).ToArray();
            Require(ui.transform.Find("LevelSelectShell") == shell &&
                    cards.Length == beforeStart.Length &&
                    beforeStartNodes.SetEquals(cards),
                "LevelSelectUI.Start must bind the authored journey without replacing or duplicating nodes.");

            for (int i = 0; i < cards.Length; i++)
            {
                LevelSelectCardView card = cards[i];
                bool shouldBeCompleted = i < 3;
                bool shouldBeCurrent = i == 3;
                bool shouldBeUnlocked = i <= 3;
                Require(card.levelId == i && card.nodeButton != null &&
                        card.nodeButton.interactable == shouldBeUnlocked &&
                        card.isUnlocked == shouldBeUnlocked &&
                        card.isCurrent == shouldBeCurrent &&
                        card.isCompleted == shouldBeCompleted,
                    $"Mission {i + 1} progression state is incorrect at HighestLevel=3.");
                Require(card.lockIcon != null && card.checkIcon != null &&
                        card.currentMarker != null &&
                        card.lockIcon.activeSelf == !shouldBeUnlocked &&
                        card.checkIcon.activeSelf == shouldBeCompleted &&
                        card.currentMarker.activeSelf == shouldBeCurrent,
                    $"Mission {i + 1} progression badges do not match its journey state.");
            }

            Require(!AnySiblingRectsOverlap(cards.Select(card =>
                        card.GetComponent<RectTransform>()).ToArray()),
                "Authored mission nodes overlap along the Level Select journey.");
            Require(!RectsOverlapInParent(routeViewport.GetComponent<RectTransform>(),
                        detailPanel.GetComponent<RectTransform>()),
                "The journey route overlaps its shared level detail panel.");

            const int lockedPreviewId = 4;
            cards[lockedPreviewId].OnPointerEnter(null);
            TMP_Text detailTitle = detailPanel.Find("DetailTitle")?.GetComponent<TMP_Text>();
            TMP_Text detailState = detailPanel.Find("DetailState/StateText")?.GetComponent<TMP_Text>();
            TMP_Text detailAccess = detailPanel.Find("DetailAccessText")?.GetComponent<TMP_Text>();
            Button detailAction = detailPanel.Find("DetailAction")?.GetComponent<Button>();
            TMP_Text detailActionText = detailAction != null
                ? detailAction.GetComponentInChildren<TMP_Text>(true)
                : null;
            Require(detailTitle != null && detailState != null && detailAccess != null &&
                    detailAction != null && detailActionText != null,
                "The shared Level Select detail panel is missing preview references.");
            Require(detailTitle.text == LevelData.Get(lockedPreviewId).title &&
                    detailState.text == "BỊ KHÓA" &&
                    detailAccess.text.Contains("Hoàn thành") &&
                    !detailAction.interactable && detailActionText.text == "LOCKED",
                "Previewing a locked journey node must update title, state, access copy and action.");

            cards[lockedPreviewId].OnPointerExit(null);
            Require(detailTitle.text == LevelData.Get(3).title && detailState.text == "SẴN SÀNG",
                "Pointer exit must return the shared detail panel to the current mission.");

            Debug.Log("[LevelSelectUiSmokeTest] Passed.");
        }
        finally
        {
            if (hadHighestLevel) PlayerPrefs.SetInt("HighestLevel", previousHighestLevel);
            else PlayerPrefs.DeleteKey("HighestLevel");
            PlayerPrefs.Save();
        }
    }

    public static void RunSceneUiIntent()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Book.unity", OpenSceneMode.Single);
        Button previous = GameObject.Find("PreviousButton")?.GetComponent<Button>();
        Button next = GameObject.Find("NextButton")?.GetComponent<Button>();
        Require(previous != null && next != null,
            "Book scene is missing its original pagination buttons.");
        Image previousImage = previous.targetGraphic as Image;
        Image nextImage = next.targetGraphic as Image;
        Require(previousImage != null && nextImage != null &&
                Mathf.Approximately(previousImage.color.a, 0f) &&
                Mathf.Approximately(nextImage.color.a, 0f),
            "Book pagination hit areas must stay visually transparent in the authored scene.");
        Require(previous.transition == Selectable.Transition.None &&
                next.transition == Selectable.Transition.None,
            "Book pagination buttons must not use ColorTint because it restores an opaque alpha at runtime.");

        ChristinaCreatesGames.Typography.Book.BookContents book =
            UnityEngine.Object.FindAnyObjectByType<ChristinaCreatesGames.Typography.Book.BookContents>();
        Require(book != null, "Book scene is missing BookContents.");
        typeof(ChristinaCreatesGames.Typography.Book.BookContents)
            .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(book, null);
        Require(Mathf.Approximately(previousImage.color.a, 0f) &&
                Mathf.Approximately(nextImage.color.a, 0f),
            "BookContents.Awake must not recolor the transparent pagination hit areas.");

        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        MainMenu mainMenu = UnityEngine.Object.FindAnyObjectByType<MainMenu>();
        Canvas mainCanvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        Require(mainMenu != null && mainCanvas != null,
            "Main Menu scene is missing its controller or Canvas.");
        Button[] menuButtons = mainCanvas.GetComponentsInChildren<Button>(true);
        Vector2[] originalSizes = menuButtons.Select(button =>
            button.GetComponent<RectTransform>().sizeDelta).ToArray();
        Color[] originalColors = menuButtons.Select(button =>
            (button.targetGraphic as Image)?.color ?? Color.clear).ToArray();
        typeof(MainMenu).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(mainMenu, null);
        for (int i = 0; i < menuButtons.Length; i++)
        {
            Color current = (menuButtons[i].targetGraphic as Image)?.color ?? Color.clear;
            Require(menuButtons[i].GetComponent<RectTransform>().sizeDelta == originalSizes[i] &&
                    current == originalColors[i],
                "MainMenu.Start must preserve the scene-authored button layout and colors.");
        }

        EditorSceneManager.OpenScene("Assets/Scenes/LevelSelect.unity", OpenSceneMode.Single);
        LevelSelectUI levelSelect = UnityEngine.Object.FindAnyObjectByType<LevelSelectUI>();
        Require(levelSelect != null, "Level Select scene is missing LevelSelectUI.");
        MethodInfo levelSelectStart = typeof(LevelSelectUI).GetMethod("Start",
            BindingFlags.Instance | BindingFlags.NonPublic);
        Require(levelSelectStart != null, "LevelSelectUI.Start is missing.");
        levelSelectStart.Invoke(levelSelect, null);
        Transform sandbox = levelSelect.transform.Find(
            "LevelSelectShell/AppHeader/HeaderContent/SandboxButton");
        Require(sandbox != null, "Level Select header is missing its Sandbox button.");
        string sandboxCopy = string.Join(" ", sandbox.GetComponentsInChildren<TMP_Text>(true)
            .Select(text => text.text)).ToUpperInvariant();
        Require(sandboxCopy.Contains("SANDBOX") &&
                (sandboxCopy.Contains("OPEN") || sandboxCopy.Contains("LOCKED")) &&
                !sandboxCopy.Contains("EDITOR") && !sandboxCopy.Contains("LAB"),
            "The player-facing Sandbox button must expose its state without Editor/Lab naming.");

        Debug.Log("[SceneUiIntentSmokeTest] Passed.");
    }

    /// <summary>
    /// Campaign-only scene and script health check.  Keeps the verification
    /// aligned with the nine learning levels instead of the Sandbox extras.
    /// </summary>
    public static void RunCurriculumHealth()
    {
        foreach (LevelDef level in LevelData.All)
        {
            Require(!string.IsNullOrWhiteSpace(level.defaultCode),
                $"Bài {level.id + 1} is missing its starter script.");

            ProgramNode program = new ScriptParser().Parse(
                new ScriptLexer().Tokenize(level.defaultCode));
            Require(program.Stmts.Count > 0,
                $"Bài {level.id + 1} starter script parses to no statements.");
            if (level.id >= 1)
                Require(program.Stmts.Exists(statement => statement is WhileNode),
                    $"Bài {level.id + 1} starter script is missing its farm loop.");
        }

        EditorSceneManager.OpenScene("Assets/Scenes/GameScene.unity", OpenSceneMode.Single);
        LevelManager levelManager = UnityEngine.Object.FindAnyObjectByType<LevelManager>();
        GameManager gameManager = UnityEngine.Object.FindAnyObjectByType<GameManager>();
        GameUI gameUi = UnityEngine.Object.FindAnyObjectByType<GameUI>();
        ObjectiveUI objectiveUi = UnityEngine.Object.FindAnyObjectByType<ObjectiveUI>();
        ResearchUI researchUi = UnityEngine.Object.FindAnyObjectByType<ResearchUI>();
        Require(levelManager != null && levelManager.scriptingEngine != null &&
                levelManager.inventory != null && levelManager.gridManager != null,
            "GameScene is missing a LevelManager campaign reference.");
        Require(gameManager != null && gameManager.scriptingEngine != null &&
                gameManager.inventory != null && gameManager.unlocks != null,
            "GameScene is missing a GameManager campaign reference.");
        Require(gameUi != null && gameUi.codeInput != null && gameUi.runButton != null &&
                gameUi.stopButton != null && gameUi.logText != null && gameUi.inventoryText != null,
            "GameScene code editor is missing a visible UI reference.");
        Require(objectiveUi != null && objectiveUi.levelManager == levelManager,
            "GameScene lesson panel is not connected to LevelManager.");
        Require(researchUi != null && researchUi.inventory != null && researchUi.unlocks != null,
            "GameScene Research panel is missing an inventory or unlock reference.");

        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial.unity", OpenSceneMode.Single);
        TutorialManager tutorial = UnityEngine.Object.FindAnyObjectByType<TutorialManager>();
        gameUi = UnityEngine.Object.FindAnyObjectByType<GameUI>();
        Require(tutorial != null && tutorial.scriptingEngine != null && tutorial.inventory != null,
            "Tutorial is missing a TutorialManager reference.");
        Require(gameUi != null && gameUi.codeInput != null && gameUi.runButton != null &&
                gameUi.stopButton != null && gameUi.logText != null,
            "Tutorial is missing a runnable code editor.");
        VerifyTutorialDoesNotCoverRunButton(tutorial, gameUi);

        EditorSceneManager.OpenScene("Assets/Scenes/LevelSelect.unity", OpenSceneMode.Single);
        Require(UnityEngine.Object.FindAnyObjectByType<LevelSelectUI>() != null,
            "LevelSelect is missing the curriculum UI.");

        Debug.Log("[CurriculumHealthSmokeTest] Passed.");
    }

    /// <summary>
    /// Guards the persistence invariants that make replaying Tutorial and old
    /// campaign lessons safe. This intentionally uses the real Tutorial scene
    /// for the isolation check, but never changes the player's stored save.
    /// </summary>
    public static void RunProgressionSafety()
    {
        const string mainSaveKey = "CodeFarm_Save_v1";
        bool hadMainSave = PlayerPrefs.HasKey(mainSaveKey);
        string mainSaveBefore = hadMainSave ? PlayerPrefs.GetString(mainSaveKey) : null;

        EditorSceneManager.OpenScene("Assets/Scenes/Tutorial.unity", OpenSceneMode.Single);
        SaveSystem tutorialSave = UnityEngine.Object.FindAnyObjectByType<SaveSystem>();
        Require(tutorialSave != null, "Tutorial is missing SaveSystem.");
        Require(!tutorialSave.HasSave(), "Tutorial must not expose the campaign save slot.");
        tutorialSave.Load();
        tutorialSave.Save();
        tutorialSave.DeleteSave();
        Require(PlayerPrefs.HasKey(mainSaveKey) == hadMainSave &&
                (!hadMainSave || PlayerPrefs.GetString(mainSaveKey) == mainSaveBefore),
            "Tutorial persistence calls changed the campaign save.");

        GameObject root = new GameObject("ProgressionSafetySmokeTestRoot");
        try
        {
            GridManager grid = root.AddComponent<GridManager>();
            grid.Initialize(5);
            grid.TillToSoil(4, 4);
            grid.Resize(3);
            Require(grid.WorldSize == 5 && grid.GetTile(4, 4) != null &&
                    grid.GetTile(4, 4).GroundType == GroundType.Soil,
                "Replaying a smaller lesson cropped persistent farm tiles.");
            grid.Resize(6);
            Require(grid.WorldSize == 6 && grid.GetTile(4, 4).GroundType == GroundType.Soil,
                "Growing the farm did not preserve existing tiles.");

            DefaultExecutionOrder gameOrder = (DefaultExecutionOrder)Attribute.GetCustomAttribute(
                typeof(GameManager), typeof(DefaultExecutionOrder));
            DefaultExecutionOrder saveOrder = (DefaultExecutionOrder)Attribute.GetCustomAttribute(
                typeof(SaveSystem), typeof(DefaultExecutionOrder));
            DefaultExecutionOrder levelOrder = (DefaultExecutionOrder)Attribute.GetCustomAttribute(
                typeof(LevelManager), typeof(DefaultExecutionOrder));
            Require(gameOrder != null && saveOrder != null && levelOrder != null &&
                    gameOrder.order < saveOrder.order && saveOrder.order < levelOrder.order,
                "GameManager, SaveSystem, and LevelManager execution order is not deterministic.");

            Drone drone = root.AddComponent<Drone>();
            drone.ApplySpeedUpgrade(0);
            Require(Mathf.Approximately(drone.actionDuration, 0.2f),
                "Speed level zero must retain the baseline duration.");
            drone.ApplySpeedUpgrade(1);
            Require(Mathf.Approximately(drone.actionDuration, 0.16f),
                "Speed level one must be 20 percent faster than baseline.");
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            Require(unlocks.GetCost(UnlockType.Speed, 6) != null &&
                    unlocks.GetCost(UnlockType.Speed, 7) == null,
                "Speed Research must have exactly six priced levels.");

            MethodInfo validate = typeof(SaveSystem).GetMethod("TryDeserializeAndValidate",
                BindingFlags.Static | BindingFlags.NonPublic);
            Require(validate != null, "Save validation entry point is missing.");

            GameSaveData current = new GameSaveData
            {
                version = 9,
                worldSize = 3,
                droneX = 0,
                droneY = 0,
            };
            Require(ValidateSaveJson(validate, JsonUtility.ToJson(current), out _),
                "Current save version did not validate.");

            current.droneX = 99;
            Require(!ValidateSaveJson(validate, JsonUtility.ToJson(current), out string legacyPositionReason) &&
                    legacyPositionReason.Contains("invalid legacy drone position"),
                "An empty drone list must still validate the legacy drone position.");
            current.droneX = 0;

            current.version = 0;
            Require(ValidateSaveJson(validate, JsonUtility.ToJson(current), out _),
                "A structurally valid legacy save should remain loadable.");

            current.version = 10;
            Require(!ValidateSaveJson(validate, JsonUtility.ToJson(current), out string futureReason) &&
                    futureReason.Contains("unsupported save version"),
                "A future save version must be rejected without applying it.");
            Require(!ValidateSaveJson(validate, "{ definitely-not-json", out _),
                "Corrupt JSON must be rejected before it reaches runtime state.");

            current.version = 9;
            current.invKeys.Add((int)ItemType.Hay);
            Require(!ValidateSaveJson(validate, JsonUtility.ToJson(current), out _),
                "Mismatched serialized key/value lists must be rejected.");

            Debug.Log("[ProgressionSafetySmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    /// <summary>Visual budget and growth-stage guard for the Level 5 slice.</summary>
    public static void RunLevel5VisualSlice()
    {
        GameObject root = new GameObject("Level5VisualSliceSmokeTestRoot");
        try
        {
            EntityType[] levelFiveCrops =
            {
                EntityType.Grass,
                EntityType.Bush,
                EntityType.Tree,
                EntityType.Carrot,
                EntityType.Sunflower,
                EntityType.Pumpkin,
                EntityType.Cactus,
            };
            PlantVisualCatalog catalog = Resources.Load<PlantVisualCatalog>("PlantVisualCatalog");
            Require(catalog != null, "PlantVisualCatalog must be authored before visual smoke tests.");

            foreach (EntityType crop in levelFiveCrops)
            {
                Require(catalog.TryGet(crop, out PlantVisualCatalog.Entry catalogEntry) &&
                        catalogEntry.prefab != null,
                    crop + " is missing its generated visual prefab.");
                Require(catalogEntry.prefab.GetComponentsInChildren<Camera>(true).Length == 0 &&
                        catalogEntry.prefab.GetComponentsInChildren<Light>(true).Length == 0 &&
                        catalogEntry.prefab.GetComponentsInChildren<AudioListener>(true).Length == 0,
                    crop + " generated prefab contains an imported camera, light or audio listener.");

                GameObject visual = PlantVisualizer.CreateVisual(crop, root.transform);
                Transform presentation = visual.transform.Find("AssetPresentation");
                Require(presentation != null, crop + " did not instantiate its authored 3D asset.");
                Require(visual.GetComponentsInChildren<Camera>(true).Length == 0 &&
                        visual.GetComponentsInChildren<Light>(true).Length == 0 &&
                        visual.GetComponentsInChildren<AudioListener>(true).Length == 0,
                    crop + " runtime visual created a camera, light or audio listener.");
                Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
                Require(renderers.Length > 0, crop + " has no visible renderer.");
                if (crop == EntityType.Grass)
                {
                    MeshFilter[] grassMeshes = presentation.GetComponentsInChildren<MeshFilter>(true);
                    Require(grassMeshes.Length == 3 &&
                            grassMeshes.All(filter => filter.sharedMesh != null) &&
                            grassMeshes.Sum(filter => filter.sharedMesh.vertexCount) >= 42 * 9,
                        "Grass must use 42 volumetric low-poly blades, not crossed image cards.");
                    Require(renderers.All(renderer => renderer.sharedMaterial.mainTexture == null),
                        "Volumetric Grass must not regress to billboard textures.");
                }
                if (crop == EntityType.Carrot)
                {
                    Require(presentation.childCount == 4,
                        "Carrot must preserve four dense imported-model clusters.");
                    Require(catalog.TryGet(EntityType.Carrot, out PlantVisualCatalog.Entry carrotEntry) &&
                            Mathf.Abs(Mathf.DeltaAngle(carrotEntry.rotationEuler.z, 90f)) < 0.1f &&
                            carrotEntry.groundSinkRatio >= 0.28f &&
                            carrotEntry.groundSinkRatio <= 0.34f &&
                            carrotEntry.useGridLayout && !carrotEntry.randomizeYaw,
                        "Carrot roots must point down, remain half-buried and use an aligned grid.");
                    Vector3[] carrotPositions = Enumerable.Range(0, presentation.childCount)
                        .Select(i => presentation.GetChild(i).position)
                        .ToArray();
                    Require(carrotPositions.Select(position => Mathf.RoundToInt(position.x * 100f))
                                .Distinct().Count() == 2 &&
                            carrotPositions.Select(position => Mathf.RoundToInt(position.z * 100f))
                                .Distinct().Count() == 2,
                        "Four Carrots must form a clean two-by-two layout.");
                    Bounds carrotBounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                        carrotBounds.Encapsulate(renderers[i].bounds);
                    float buriedRatio = (visual.transform.position.y - carrotBounds.min.y) /
                                        Mathf.Max(0.0001f, carrotBounds.size.y);
                    Require(buriedRatio >= 0.28f && buriedRatio <= 0.34f,
                        "Carrot placement no longer matches its authored ground-sink ratio.");
                }
                if (crop == EntityType.Tree)
                {
                    Transform[] denseLayers = presentation.GetComponentsInChildren<Transform>(true)
                        .Where(child => child.name.StartsWith("DenseFoliage_",
                            StringComparison.Ordinal))
                        .ToArray();
                    Transform[] fillLayers = presentation.GetComponentsInChildren<Transform>(true)
                        .Where(child => child.name.StartsWith("FillFoliage_",
                            StringComparison.Ordinal))
                        .ToArray();
                    Transform canopyCore = presentation.GetComponentsInChildren<Transform>(true)
                        .FirstOrDefault(child => child.name == "DenseCanopyCore");
                    Require(denseLayers.Length == 2 && fillLayers.Length == 2 &&
                            canopyCore != null && renderers.Length == 7,
                        "Tree must retain fill foliage and a solid green core across seven renderers.");
                    Renderer trunk = renderers.FirstOrDefault(renderer =>
                        renderer.name == "Cylinder.469");
                    Require(trunk == null,
                        "Tree trunk renderer must not protrude through the dense canopy.");
                }
                if (crop == EntityType.Pumpkin)
                {
                    Require(catalog.TryGet(EntityType.Pumpkin, out PlantVisualCatalog.Entry pumpkinEntry) &&
                            pumpkinEntry.rotationEuler.sqrMagnitude < 0.01f,
                        "Pumpkin must preserve the source model's already-upright green stem axis.");
                    Transform uprightStem = presentation.GetComponentsInChildren<Transform>(true)
                        .FirstOrDefault(child => child.name == "UprightGreenStem");
                    Require(uprightStem != null &&
                            Vector3.Dot(uprightStem.up, Vector3.up) > 0.98f &&
                            uprightStem.GetComponent<Renderer>()?.sharedMaterial != null &&
                            uprightStem.GetComponent<Renderer>().sharedMaterial.name
                                .Contains("Pumpkin_UprightGreenStem"),
                        "Pumpkin must expose a visible green stem pointing straight upward.");
                }
                if (crop == EntityType.Sunflower)
                {
                    Require(Mathf.Abs(Mathf.DeltaAngle(catalogEntry.rotationEuler.y, 180f)) < 0.1f &&
                            !catalogEntry.randomizeYaw,
                        "Sunflower heads must keep the authored 180-degree camera-facing yaw.");
                }
                if (crop == EntityType.Cactus)
                {
                    Require(renderers.Length <= 5,
                        "The pot-free imported Cactus must remain combined into at most five renderers.");
                    Require(!renderers.Any(renderer =>
                            renderer.name.Contains("Material_002") ||
                            renderer.name.Contains("Material_003")),
                        "The generated Cactus must not restore the flowerpot or its soil mesh.");
                }

                bool foundTexture = false;

                foreach (Renderer renderer in renderers)
                {
                    Require(renderer.sharedMaterial != null && AssetDatabase.Contains(renderer.sharedMaterial),
                        crop + " created a runtime-only material instead of using the generated material asset.");
                    Require(renderer.sharedMaterial.shader != null &&
                            !renderer.sharedMaterial.shader.name.Contains("InternalErrorShader"),
                        crop + " contains a missing or error-shader material.");
                    Mesh mesh = renderer is SkinnedMeshRenderer skinned
                        ? skinned.sharedMesh
                        : renderer.GetComponent<MeshFilter>()?.sharedMesh;
                    Require(mesh != null && mesh.vertexCount > 0 && mesh.bounds.size.sqrMagnitude > 0f,
                        crop + " contains a renderer without valid mesh geometry.");
                    if (renderer.sharedMaterial.mainTexture != null)
                        Require(AssetDatabase.Contains(renderer.sharedMaterial.mainTexture),
                            crop + " references a missing or runtime-only texture.");
                    foundTexture |= renderer.sharedMaterial.mainTexture != null;
                }
                if (crop == EntityType.Bush || crop == EntityType.Carrot ||
                    crop == EntityType.Sunflower)
                    Require(foundTexture, crop + " lost its imported texture assignment.");

                PlantBase plant = PlantFactory.Create(crop);
                Require(plant != null, crop + " has no PlantFactory definition.");
                plant.ElapsedTime = 0f;
                PlantVisualizer.UpdateVisual(visual, plant);
                Vector3 seedling = visual.transform.localScale;
                plant.ElapsedTime = plant.MaxGrowTime * 0.5f;
                PlantVisualizer.UpdateVisual(visual, plant);
                Vector3 growing = visual.transform.localScale;
                plant.ElapsedTime = plant.MaxGrowTime;
                PlantVisualizer.UpdateVisual(visual, plant);
                Vector3 mature = visual.transform.localScale;
                Require(seedling.x < growing.x && growing.x < mature.x &&
                        seedling.y < growing.y && growing.y < mature.y,
                    crop + " does not expose three ordered growth silhouettes.");

                Renderer[] matureRenderers = visual.GetComponentsInChildren<Renderer>(true);
                Bounds visualBounds = matureRenderers[0].bounds;
                for (int i = 1; i < matureRenderers.Length; i++)
                    visualBounds.Encapsulate(matureRenderers[i].bounds);
                Require(visualBounds.size.x > 0.92f && visualBounds.size.z > 0.92f,
                    crop + " must remain larger than one tile so it reads from the gameplay camera.");
            }

            Debug.Log("[Level5VisualSliceSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    /// <summary>
    /// Every authored scene owns exactly one camera. Plant visuals are checked
    /// separately above so a model cannot multiply cameras at runtime.
    /// </summary>
    public static void RunCameraHealth()
    {
        string[] scenePaths = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .ToArray();
        Require(scenePaths.Length > 0, "Build Settings contains no enabled scenes.");

        foreach (string scenePath in scenePaths)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            string sceneYaml = File.ReadAllText(scenePath);
            Require(!sceneYaml.Contains("--- !u!115 "),
                $"{scenePath} contains a scene-local MonoScript. Every MonoBehaviour must live " +
                "in a matching .cs asset so it survives player builds.");

            foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObject sceneObject = child.gameObject;
                    int missingCount = GameObjectUtility
                        .GetMonoBehavioursWithMissingScriptCount(sceneObject);
                    Require(missingCount == 0,
                        $"{scenePath}/{sceneObject.name} contains {missingCount} missing script(s).");

                    foreach (MonoBehaviour behaviour in sceneObject.GetComponents<MonoBehaviour>())
                    {
                        if (behaviour == null) continue;
                        MonoScript script = MonoScript.FromMonoBehaviour(behaviour);
                        string scriptPath = script != null ? AssetDatabase.GetAssetPath(script) : string.Empty;
                        Require(!string.IsNullOrEmpty(scriptPath) &&
                                scriptPath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase),
                            $"{scenePath}/{sceneObject.name} has non-asset MonoBehaviour " +
                            $"{behaviour.GetType().Name} ({scriptPath}).");
                    }
                }
            }

            Camera[] cameras = UnityEngine.Object.FindObjectsByType<Camera>(
                FindObjectsInactive.Include);
            Require(cameras.Length == 1,
                $"{scenePath} must contain exactly one authored camera; found {cameras.Length}: " +
                string.Join(", ", cameras.Select(camera => camera.name)));
            Require(cameras[0].CompareTag("MainCamera") && cameras[0].enabled &&
                    cameras[0].gameObject.activeInHierarchy,
                $"{scenePath} camera must be active, enabled and retain the MainCamera tag.");

            AudioListener[] listeners = UnityEngine.Object.FindObjectsByType<AudioListener>(
                FindObjectsInactive.Include);
            Require(listeners.Length == 1 && listeners[0].enabled &&
                    listeners[0].gameObject.activeInHierarchy,
                $"{scenePath} must contain exactly one active AudioListener; found {listeners.Length}.");

            Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(
                FindObjectsInactive.Include);
            Require(lights.Length == 1 && lights[0].enabled &&
                    lights[0].gameObject.activeInHierarchy,
                $"{scenePath} must contain exactly one active authored Light; found {lights.Length}.");

            if (scenePath.EndsWith("GameScene.unity", StringComparison.OrdinalIgnoreCase) ||
                scenePath.EndsWith("Sandbox.unity", StringComparison.OrdinalIgnoreCase))
            {
                GridManager grid = UnityEngine.Object.FindAnyObjectByType<GridManager>();
                Require(grid != null, scenePath + " is missing GridManager for camera framing.");
                float previousAspect = cameras[0].aspect;
                cameras[0].aspect = 16f / 9f;
                try
                {
                    for (int size = 3; size <= 6; size++)
                    {
                        grid.Initialize(size);
                        VerifyFarmFraming(cameras[0], grid, size, scenePath);
                    }
                }
                finally
                {
                    cameras[0].aspect = previousAspect;
                }
            }
        }

        Debug.Log("[CameraHealthSmokeTest] Passed.");
    }

    public static void RunExecutionTrace()
    {
        GameObject root = new GameObject("ExecutionTraceSmokeTestRoot");
        try
        {
            Drone drone = root.AddComponent<Drone>();
            ScriptingEngine engine = root.AddComponent<ScriptingEngine>();
            typeof(ScriptingEngine).GetField("drone", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(engine, drone);

            var tracedLines = new List<int>();
            engine.OnLineExecuting += line => tracedLines.Add(line);
            IEnumerator run = (IEnumerator)typeof(ScriptingEngine).GetMethod("RunCoroutine",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(engine, new object[] {
                    "steps = 1\nif steps:\n    print(steps)\nprint(steps)"
                });
            Drain(run);

            int[] expectedLines = { 1, 2, 3, 4 };
            Require(tracedLines.Count == expectedLines.Length &&
                    tracedLines.SequenceEqual(expectedLines),
                "A primary Drone run must emit each statement when execution starts, once and in source order. " +
                "Actual trace: " + string.Join(", ", tracedLines));
            Debug.Log("[ExecutionTraceSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void VerifyTutorialDoesNotCoverRunButton(TutorialManager tutorial, GameUI gameUi)
    {
        Transform presentation = tutorial.transform.Find("TutorialPresentation");
        Require(presentation != null,
            "Phase 3 Tutorial presentation must be authored in the Tutorial scene before Play.");

        BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        typeof(TutorialManager).GetMethod("PrepareRoot", flags).Invoke(tutorial, null);
        typeof(TutorialManager).GetMethod("EnsureAuthoredHierarchy", flags).Invoke(tutorial, null);
        typeof(TutorialManager).GetMethod("BindAuthoredHierarchy", flags).Invoke(tutorial, null);
        typeof(TutorialManager).GetMethod("WireControls", flags).Invoke(tutorial, null);
        typeof(TutorialManager).GetMethod("SetupTutorialToggle", flags)
            .Invoke(tutorial, new object[] { true });
        typeof(TutorialManager).GetMethod("DefineSteps", flags).Invoke(tutorial, null);
        typeof(TutorialManager).GetMethod("ShowStep", flags).Invoke(tutorial, new object[] { 2 });

        Require(tutorial.transform.Find("TutorialPresentation") == presentation &&
                tutorial.transform.Cast<Transform>().Count(child =>
                    child.name == "TutorialPresentation") == 1,
            "Tutorial binding must reuse the authored hierarchy without duplicating it.");

        GameObject bubble = presentation.Find("TutorialCard").gameObject;
        TMP_Text counter = presentation.GetComponentsInChildren<TMP_Text>(true)
            .First(text => text.gameObject.name == "StepCounter");
        TMP_Text title = presentation.GetComponentsInChildren<TMP_Text>(true)
            .First(text => text.gameObject.name == "StepTitle");
        TMP_Text body = presentation.GetComponentsInChildren<TMP_Text>(true)
            .First(text => text.gameObject.name == "StepBody");
        Transform hintPanel = presentation.Find("TutorialCard/HintPanel");
        RectTransform focusFrame = presentation.Find("TutorialFocusFrame") as RectTransform;
        Button next = presentation.Find("TutorialCard/NextButton").GetComponent<Button>();
        Button skip = presentation.Find("TutorialCard/SkipButton").GetComponent<Button>();
        Require(counter.text == "03 / 08" && !string.IsNullOrWhiteSpace(title.text) &&
                body.fontStyle == FontStyles.Normal && hintPanel.gameObject.activeSelf &&
                next.targetGraphic.GetComponent<Image>().color == UITheme.DroneCyan &&
                !next.interactable &&
                skip.GetComponentInChildren<TMP_Text>(true).color == UITheme.TextSecondary,
            "Phase 3 must show a step counter, title, regular body, amber hint and clear primary/secondary actions.");
        Require(focusFrame != null && focusFrame.gameObject.activeSelf &&
                WorldRectsOverlap(focusFrame, gameUi.runButton.GetComponent<RectTransform>()),
            "Tutorial step 03 must visibly focus the RUN control it explains.");

        MethodInfo showStep = typeof(TutorialManager).GetMethod("ShowStep", flags);
        showStep.Invoke(tutorial, new object[] { 5 });
        RectTransform resources = gameUi.transform.Find(
            "GameplayVerticalSlice/ResourceChipStrip") as RectTransform;
        Require(counter.text == "06 / 08" && !next.interactable &&
                hintPanel.gameObject.activeSelf && WorldRectsOverlap(focusFrame, resources),
            "Tutorial resource mission must focus the authored Resource Chips and remain condition-gated.");

        showStep.Invoke(tutorial, new object[] { 6 });
        RectTransform output = gameUi.transform.Find(
            "GameplayVerticalSlice/ScriptWorkspace/IntegratedOutput") as RectTransform;
        Require(counter.text == "07 / 08" && next.interactable &&
                !hintPanel.gameObject.activeSelf && WorldRectsOverlap(focusFrame, output),
            "Tutorial debugging step must focus the integrated Output section.");

        showStep.Invoke(tutorial, new object[] { 7 });
        Require(counter.text == "08 / 08" && !focusFrame.gameObject.activeSelf,
            "Tutorial final step must clear contextual focus and retain all eight steps.");
        showStep.Invoke(tutorial, new object[] { 2 });

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(bubble.GetComponent<RectTransform>());
        Canvas.ForceUpdateCanvases();

        RectTransform bubbleRect = bubble.GetComponent<RectTransform>();
        RectTransform runRect = gameUi.runButton.GetComponent<RectTransform>();
        Require(!WorldRectsOverlap(bubbleRect, runRect),
            "Tutorial bubble must not cover the RUN button or intercept its clicks.");
    }

    public static void RunWaterAndFertilizer()
    {
        GameObject root = new GameObject("WaterAndFertilizerSmokeTestRoot");
        try
        {
            GameManager game = root.AddComponent<GameManager>();
            GridManager grid = root.AddComponent<GridManager>();
            InventorySystem inventory = root.AddComponent<InventorySystem>();
            UnlockSystem unlocks = root.AddComponent<UnlockSystem>();
            Drone drone = root.AddComponent<Drone>();
            SaveSystem save = root.AddComponent<SaveSystem>();

            game.gridManager = grid;
            game.inventory = inventory;
            game.unlocks = unlocks;
            game.drone = drone;
            game.saveSystem = save;
            typeof(GameManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(game, null);
            grid.Initialize(3);
            inventory.Initialize();
            unlocks.Initialize();
            drone.Initialize(grid);

            game.AdvanceResourceSupplies(GameManager.ResourceSupplyInterval);
            Require(Mathf.Approximately(inventory.Get(ItemType.Water), 0f) &&
                    Mathf.Approximately(inventory.Get(ItemType.Fertilizer), 0f),
                "Locked resource upgrades must not deliver Water or Fertilizer.");

            unlocks.RestoreLevel(UnlockType.Watering, 1);
            unlocks.RestoreLevel(UnlockType.Fertilizer, 1);
            game.AdvanceResourceSupplies(GameManager.ResourceSupplyInterval);
            Require(Mathf.Approximately(inventory.Get(ItemType.Water), 1f) &&
                    Mathf.Approximately(inventory.Get(ItemType.Fertilizer), 1f),
                "Level-one resource Research must deliver one tank every ten seconds.");

            unlocks.RestoreLevel(UnlockType.Watering, 2);
            unlocks.RestoreLevel(UnlockType.Fertilizer, 2);
            game.AdvanceResourceSupplies(GameManager.ResourceSupplyInterval);
            Require(Mathf.Approximately(inventory.Get(ItemType.Water), 3f) &&
                    Mathf.Approximately(inventory.Get(ItemType.Fertilizer), 3f),
                "The next resource level must double its timed tank delivery.");

            GridTile tile = grid.GetTile(0, 0);
            Drain(drone.DoUseItem(ItemType.Water));
            Require(Mathf.Approximately(tile.WaterLevel, 0.25f),
                "One Water tank must add exactly 0.25 water to any ground type.");
            tile.AddWater(0.75f);
            tile.TickWater(1f);
            Require(Mathf.Abs(tile.WaterLevel - 0.99f) < 0.0001f,
                "Water must dry by one percent of its current level per second.");

            grid.Clear();
            grid.TillToSoil(0, 0);
            Require(grid.PlantAt(0, 0, EntityType.Carrot),
                "Could not plant a Carrot for the fertilizer test.");
            tile = grid.GetTile(0, 0);
            tile.AddWater(0.5f);
            Drain(drone.DoUseItem(ItemType.Fertilizer));
            Require(tile.Plant.IsFertilized && Mathf.Approximately(tile.Plant.ElapsedTime, 6f) &&
                    Mathf.Approximately(tile.WaterLevel, 0.5f),
                "Fertilizer must apply two seconds at the 3x water rate without drying the tile.");

            MethodInfo collect = typeof(SaveSystem).GetMethod("CollectSaveData",
                BindingFlags.Instance | BindingFlags.NonPublic);
            GameSaveData captured = (GameSaveData)collect.Invoke(save, null);
            TileSave fertilizerSave = captured.tiles.Find(t => t.x == 0 && t.y == 0);
            Require(captured.version == 9 && fertilizerSave != null && fertilizerSave.fertilized,
                "The current save schema must preserve the fertilizer conversion flag.");

            grid.Clear();
            MethodInfo apply = typeof(SaveSystem).GetMethod("ApplySaveData",
                BindingFlags.Instance | BindingFlags.NonPublic);
            apply.Invoke(save, new object[] { captured });
            PlantBase restored = grid.GetTile(0, 0).Plant;
            Require(restored != null && restored.IsFertilized,
                "Save/load must restore a fertilized crop before it is harvested.");

            List<ItemStack> conversion = grid.HarvestAt(0, 0);
            float carrot = 0f;
            float weird = 0f;
            foreach (ItemStack drop in conversion)
            {
                if (drop.item == ItemType.Carrot) carrot += drop.amount;
                if (drop.item == ItemType.WeirdSubstance) weird += drop.amount;
            }
            Require(Mathf.Approximately(carrot, 0.5f) && Mathf.Approximately(weird, 0.5f),
                "A fertilized plant must convert half of its primary yield to WeirdSubstance.");

            Debug.Log("[WaterAndFertilizerSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    private static void CreateReadyBush(GridManager grid, Vector2Int position)
    {
        grid.Clear();
        Require(grid.PlantAt(position.x, position.y, EntityType.Bush), "Could not plant a Bush for the maze test.");
        GridTile tile = grid.GetTile(position);
        tile.Plant.ElapsedTime = tile.Plant.MaxGrowTime;
    }

    private static void RestoreLessonResearch(int levelId, UnlockSystem unlocks)
    {
        if (levelId >= 2) unlocks.RestoreLevel(UnlockType.Trees, 1);
        if (levelId >= 3) unlocks.RestoreLevel(UnlockType.Carrots, 1);
        if (levelId >= 4) unlocks.RestoreLevel(UnlockType.Sunflowers, 1);
        if (levelId >= 5)
        {
            unlocks.RestoreLevel(UnlockType.Pumpkins, 1);
            unlocks.RestoreLevel(UnlockType.Cactus, 1);
        }
    }

    private static List<string> LoadPlaytestGuideScripts()
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string guidePath = Path.Combine(projectRoot, "docs",
            "PLAYTEST_9_LEVELS_AND_SANDBOX.md");
        Require(File.Exists(guidePath), "Missing copy-paste playtest guide: " + guidePath);

        var scripts = new List<string>();
        var current = new System.Text.StringBuilder();
        bool inCodeFarmBlock = false;
        string normalized = File.ReadAllText(guidePath).Replace("\r\n", "\n");
        foreach (string line in normalized.Split('\n'))
        {
            if (!inCodeFarmBlock && line.Trim() == "```codefarm")
            {
                inCodeFarmBlock = true;
                current.Clear();
                continue;
            }

            if (inCodeFarmBlock && line.Trim() == "```")
            {
                string source = current.ToString().TrimEnd('\n');
                Require(!string.IsNullOrWhiteSpace(source),
                    "Playtest guide contains an empty codefarm block.");
                ProgramNode parsed = new ScriptParser().Parse(
                    new ScriptLexer().Tokenize(source));
                Require(parsed.Stmts.Count > 0,
                    $"Playtest guide block {scripts.Count + 1} parsed to no statements.");
                scripts.Add(source);
                inCodeFarmBlock = false;
                continue;
            }

            if (inCodeFarmBlock) current.AppendLine(line);
        }

        Require(!inCodeFarmBlock, "Playtest guide contains an unclosed codefarm block.");
        return scripts;
    }

    /// <summary>
    /// Provides only resources learned in earlier lessons.  Target resources
    /// for the active lesson stay at zero so its own script must earn them.
    /// </summary>
    private static void SeedLessonPrerequisites(int levelId, InventorySystem inventory)
    {
        switch (levelId)
        {
            case 3:
                inventory.Add(ItemType.Hay, 500f);
                inventory.Add(ItemType.Wood, 500f);
                break;
            case 4:
                inventory.Add(ItemType.Hay, 500f);
                inventory.Add(ItemType.Wood, 500f);
                inventory.Add(ItemType.Carrot, 500f);
                break;
            case 5:
                inventory.Add(ItemType.Hay, 500f);
                inventory.Add(ItemType.Wood, 500f);
                inventory.Add(ItemType.Carrot, 500f);
                inventory.Add(ItemType.Pumpkin, 500f);
                break;
            case 6:
                // Wood, Carrot, Pumpkin and Cactus deliberately start at zero:
                // the OOP farm must bootstrap all five harvested crop types.
                inventory.Add(ItemType.Hay, 500f);
                break;
        }
    }

    private static void MatureEveryPlant(GridManager grid)
    {
        if (grid == null) return;
        for (int x = 0; x < grid.WorldSize; x++)
        {
            for (int y = 0; y < grid.WorldSize; y++)
            {
                PlantBase plant = grid.GetTile(x, y)?.Plant;
                if (plant == null) continue;
                if (plant is PumpkinPlant pumpkin && pumpkin.IsDead)
                    pumpkin.RestoreDead(false);
                plant.ElapsedTime = plant.MaxGrowTime;
            }
        }
    }

    private static void CreateReadyCactus(GridManager grid, Vector2Int position, int size)
    {
        grid.TillToSoil(position.x, position.y);
        Require(grid.PlantAt(position.x, position.y, EntityType.Cactus),
            "Could not plant a Cactus for the sorting test.");
        CactusPlant cactus = grid.GetTile(position).Plant as CactusPlant;
        cactus.RestoreSize(size);
        cactus.ElapsedTime = cactus.MaxGrowTime;
    }

    private static void CreateReadyPumpkin(GridManager grid, Vector2Int position)
    {
        grid.TillToSoil(position.x, position.y);
        Require(grid.PlantAt(position.x, position.y, EntityType.Pumpkin),
            "Could not plant a Pumpkin for the mega-farm test.");
        GridTile tile = grid.GetTile(position);
        tile.Plant.ElapsedTime = tile.Plant.MaxGrowTime;
    }

    private static void CreateSunflower(GridManager grid, Vector2Int position, int petals, bool mature)
    {
        grid.TillToSoil(position.x, position.y);
        Require(grid.PlantAt(position.x, position.y, EntityType.Sunflower),
            "Could not plant a Sunflower for the field test.");
        SunflowerPlant sunflower = grid.GetTile(position).Plant as SunflowerPlant;
        sunflower.RestorePetals(petals);
        if (mature) sunflower.ElapsedTime = sunflower.MaxGrowTime;
    }

    private static bool WorldRectsOverlap(RectTransform first, RectTransform second)
    {
        var firstCorners = new Vector3[4];
        var secondCorners = new Vector3[4];
        first.GetWorldCorners(firstCorners);
        second.GetWorldCorners(secondCorners);

        return firstCorners[0].x < secondCorners[2].x &&
               firstCorners[2].x > secondCorners[0].x &&
               firstCorners[0].y < secondCorners[2].y &&
               firstCorners[2].y > secondCorners[0].y;
    }

    private static void VerifyFarmFraming(Camera camera, GridManager grid, int size,
        string scenePath)
    {
        int[] coordinates = { 0, size - 1 };
        foreach (int x in coordinates)
        {
            foreach (int y in coordinates)
            {
                Transform tile = grid.transform.Find($"T_{x}_{y}");
                Renderer renderer = tile != null ? tile.GetComponent<Renderer>() : null;
                Require(renderer != null,
                    $"{scenePath} size {size} is missing corner tile T_{x}_{y}.");
                Bounds bounds = renderer.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 world = new Vector3(
                        (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                        (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                        (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                    Vector3 viewport = camera.WorldToViewportPoint(world);
                    Require(viewport.z > 0f && viewport.x >= 0.01f && viewport.x <= 0.99f &&
                            viewport.y >= 0.01f && viewport.y <= 0.99f,
                        $"{scenePath} camera clips farm size {size} at tile ({x},{y}); " +
                        $"viewport={viewport}.");
                }
            }
        }
    }

    private static bool AnySiblingRectsOverlap(RectTransform[] rects)
    {
        Canvas.ForceUpdateCanvases();
        for (int i = 0; i < rects.Length; i++)
        {
            for (int j = i + 1; j < rects.Length; j++)
            {
                if (RectsOverlapInParent(rects[i], rects[j])) return true;
            }
        }
        return false;
    }

    private static bool RectsOverlapInParent(RectTransform first, RectTransform second)
    {
        Transform parent = first.parent;
        if (parent == null || second.parent != parent)
            return WorldRectsOverlap(first, second);

        Bounds firstBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, first);
        Bounds secondBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(parent, second);
        return firstBounds.min.x < secondBounds.max.x && firstBounds.max.x > secondBounds.min.x &&
               firstBounds.min.y < secondBounds.max.y && firstBounds.max.y > secondBounds.min.y;
    }

    private static void RunScript(ScriptInterpreter interpreter, string source)
    {
        ProgramNode program = new ScriptParser().Parse(new ScriptLexer().Tokenize(source));
        Drain(interpreter.Execute(program));
    }

    private static bool ValidateSaveJson(MethodInfo validator, string json, out string reason)
    {
        object[] args = { json, null, null };
        bool valid = (bool)validator.Invoke(null, args);
        reason = args[2] as string;
        return valid;
    }

    private static void Drain(IEnumerator routine)
    {
        while (routine.MoveNext()) { }
    }

    private static void DrainBounded(IEnumerator routine, int maxYields, string failure)
    {
        int yields = 0;
        while (routine.MoveNext())
        {
            yields++;
            Require(yields <= maxYields,
                $"{failure} (exceeded {maxYields} coroutine yields).");
        }
    }

    private static void Advance(IEnumerator routine, int yields, string failure)
    {
        for (int i = 0; i < yields; i++)
            Require(routine.MoveNext(), $"{failure} (stopped after {i}/{yields} action yields).");
    }

    private static bool StarterContainsCall(string source, string functionName)
    {
        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(functionName))
            return false;

        string token = functionName + "(";
        foreach (string line in source.Split('\n'))
        {
            string code = line.TrimStart();
            if (!code.StartsWith("#", StringComparison.Ordinal) &&
                code.Contains(token))
                return true;
        }
        return false;
    }

    private static void ValidateChallengeWalls(MazeChallengeDef challenge, int levelId)
    {
        Direction[] directions =
            { Direction.North, Direction.East, Direction.South, Direction.West };
        for (int y = 0; y < challenge.size; y++)
        {
            for (int x = 0; x < challenge.size; x++)
            {
                Vector2Int cell = new Vector2Int(x, y);
                int walls = challenge.wallMasks[y * challenge.size + x];
                Require((walls & ~15) == 0,
                    $"Maze lesson {levelId + 1} cell {cell} contains an unknown wall bit.");

                foreach (Direction direction in directions)
                {
                    Vector2Int neighbor = cell + Offset(direction);
                    bool hasWall = (walls & ChallengeWall(direction)) != 0;
                    if (!IsChallengeCell(challenge, neighbor))
                    {
                        Require(hasWall,
                            $"Maze lesson {levelId + 1} has an open outer boundary at {cell} {direction}.");
                        continue;
                    }

                    int neighborWalls = challenge.wallMasks[
                        neighbor.y * challenge.size + neighbor.x];
                    bool neighborHasWall =
                        (neighborWalls & ChallengeWall(OppositeDirection(direction))) != 0;
                    Require(hasWall == neighborHasWall,
                        $"Maze lesson {levelId + 1} has a one-sided wall between {cell} and {neighbor}.");
                }
            }
        }
    }

    private static List<Direction> FindChallengeShortestPath(MazeChallengeDef challenge,
        out int reachableCells)
    {
        Direction[] directions =
            { Direction.North, Direction.East, Direction.South, Direction.West };
        var queue = new Queue<Vector2Int>();
        var visited = new HashSet<Vector2Int>();
        var previous = new Dictionary<Vector2Int, Vector2Int>();
        var previousDirection = new Dictionary<Vector2Int, Direction>();
        queue.Enqueue(challenge.entry);
        visited.Add(challenge.entry);

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            foreach (Direction direction in directions)
            {
                if (!ChallengeCanMove(challenge, current, direction)) continue;
                Vector2Int next = current + Offset(direction);
                if (!visited.Add(next)) continue;
                previous[next] = current;
                previousDirection[next] = direction;
                queue.Enqueue(next);
            }
        }

        reachableCells = visited.Count;
        if (!visited.Contains(challenge.treasure)) return null;

        var reversed = new List<Direction>();
        Vector2Int cursor = challenge.treasure;
        while (cursor != challenge.entry)
        {
            reversed.Add(previousDirection[cursor]);
            cursor = previous[cursor];
        }
        reversed.Reverse();
        return reversed;
    }

    private static Direction FindBlockedDirection(MazeChallengeDef challenge, Vector2Int cell)
    {
        Direction[] directions =
            { Direction.North, Direction.East, Direction.South, Direction.West };
        foreach (Direction direction in directions)
            if (!ChallengeCanMove(challenge, cell, direction)) return direction;

        throw new InvalidOperationException(
            "[MazeSmokeTest] A campaign maze entry needs at least one blocked direction for failure coverage.");
    }

    private static bool ChallengeCanMove(MazeChallengeDef challenge, Vector2Int from,
        Direction direction)
    {
        if (!IsChallengeCell(challenge, from)) return false;
        Vector2Int target = from + Offset(direction);
        if (!IsChallengeCell(challenge, target)) return false;
        int walls = challenge.wallMasks[from.y * challenge.size + from.x];
        return (walls & ChallengeWall(direction)) == 0;
    }

    private static bool IsChallengeCell(MazeChallengeDef challenge, Vector2Int cell) =>
        challenge != null && cell.x >= 0 && cell.x < challenge.size &&
        cell.y >= 0 && cell.y < challenge.size;

    private static int ChallengeWall(Direction direction)
    {
        switch (direction)
        {
            case Direction.North: return 1;
            case Direction.East: return 2;
            case Direction.South: return 4;
            default: return 8;
        }
    }

    private static Direction OppositeDirection(Direction direction)
    {
        switch (direction)
        {
            case Direction.North: return Direction.South;
            case Direction.East: return Direction.West;
            case Direction.South: return Direction.North;
            default: return Direction.East;
        }
    }

    private static int ReachableCellCount(MazeManager maze)
    {
        var visited = new HashSet<Vector2Int>();
        var queue = new Queue<Vector2Int>();
        queue.Enqueue(maze.Entry);
        visited.Add(maze.Entry);
        Direction[] directions = { Direction.North, Direction.East, Direction.South, Direction.West };

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            foreach (Direction direction in directions)
            {
                if (!maze.CanMove(current, direction)) continue;
                Vector2Int next = current + Offset(direction);
                if (!maze.IsInMaze(next) || !visited.Add(next)) continue;
                queue.Enqueue(next);
            }
        }
        return visited.Count;
    }

    private static Vector2Int Offset(Direction direction)
    {
        switch (direction)
        {
            case Direction.North: return Vector2Int.up;
            case Direction.East: return Vector2Int.right;
            case Direction.South: return Vector2Int.down;
            default: return Vector2Int.left;
        }
    }

    private static Color32 RenderedCodeColorAt(TMP_Text text, int sourceIndex)
    {
        text.ForceMeshUpdate();
        TMP_TextInfo info = text.textInfo;
        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo character = info.characterInfo[i];
            if (!character.isVisible || character.index != sourceIndex) continue;
            Color32[] colours = info.meshInfo[character.materialReferenceIndex].colors32;
            return colours[character.vertexIndex];
        }

        throw new InvalidOperationException(
            $"[MazeSmokeTest] No rendered code character exists at source index {sourceIndex}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("[MazeSmokeTest] " + message);
    }
}
