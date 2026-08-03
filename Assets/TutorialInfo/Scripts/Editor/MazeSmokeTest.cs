// Editor-only smoke test invoked with:
// Unity.exe -batchmode -quit -projectPath <project> -executeMethod CodeFarmEditorSmokeTests.RunMaze
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CodeFarmEditorSmokeTests
{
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
                "Campaign objectives must start compact, retain their lesson hint, and scroll instead of growing past the screen.");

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

    /// <summary>
    /// Campaign-only scene and script health check.  Keeps the verification
    /// aligned with the seven learning levels instead of the Sandbox extras.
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

        EditorSceneManager.OpenScene("Assets/Scenes/LevelSelect.unity", OpenSceneMode.Single);
        Require(UnityEngine.Object.FindAnyObjectByType<LevelSelectUI>() != null,
            "LevelSelect is missing the curriculum UI.");

        Debug.Log("[CurriculumHealthSmokeTest] Passed.");
    }

    public static void RunExecutionTrace()
    {
        GameObject root = new GameObject("ExecutionTraceSmokeTestRoot");
        try
        {
            GridManager grid = root.AddComponent<GridManager>();
            Drone drone = root.AddComponent<Drone>();
            ScriptingEngine engine = root.AddComponent<ScriptingEngine>();
            grid.Initialize(3);
            drone.Initialize(grid);
            drone.actionDuration = 0f;
            typeof(ScriptingEngine).GetField("drone", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(engine, drone);

            var tracedLines = new List<int>();
            engine.OnLineExecuting += line => tracedLines.Add(line);
            IEnumerator run = (IEnumerator)typeof(ScriptingEngine).GetMethod("RunCoroutine",
                BindingFlags.Instance | BindingFlags.NonPublic).Invoke(engine, new object[] {
                    "move(North)\nmove(East)"
                });
            Drain(run);

            Require(tracedLines.Count >= 2 && tracedLines[0] == 1 && tracedLines.Contains(2),
                "A primary Drone run must emit its executed source lines for the code trace.");
            Debug.Log("[ExecutionTraceSmokeTest] Passed.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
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

    private static void RunScript(ScriptInterpreter interpreter, string source)
    {
        ProgramNode program = new ScriptParser().Parse(new ScriptLexer().Tokenize(source));
        Drain(interpreter.Execute(program));
    }

    private static void Drain(IEnumerator routine)
    {
        while (routine.MoveNext()) { }
    }

    private static void Advance(IEnumerator routine, int yields, string failure)
    {
        for (int i = 0; i < yields; i++)
            Require(routine.MoveNext(), $"{failure} (stopped after {i}/{yields} action yields).");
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

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("[MazeSmokeTest] " + message);
    }
}
