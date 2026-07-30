# 🌱 CodeFarm

A 2D farming game developed in **Unity (C#)**, focusing on gameplay programming, system architecture, and reusable game mechanics. The project includes farming interactions, inventory management, player progression, and a modular skill system.

## 🎮 Features

- Grid-based farming system
  - Till soil
  - Plant seeds
  - Water crops
  - Harvest mature crops
- Inventory system
- Crop growth system
- Player progression and leveling
- Unlockable skill tree
- Interactive world objects
- Modular gameplay systems
- Save-friendly data structure

---

## 🛠 Technologies

- Unity
- C#
- Unity Input System
- Scriptable Objects
- Animator
- Tilemap
- Git

---

## 🏗 Architecture

The project is built around reusable gameplay systems instead of tightly coupled scripts.

### Finite State Machine (FSM)

Player behaviors are separated into different states.

Examples:

- Idle
- Move
- Use Tool
- Plant
- Water
- Harvest

This keeps player logic organized and makes adding new actions easier.

---

### Grid Farming System

The farming system is tile-based.

Each tile stores its own state such as:

- Empty
- Tilled
- Watered
- Seeded
- Crop Growing
- Harvestable

The player interacts with tiles through tools and items.

---

### Inventory System

Supports:

- Tools
- Seeds
- Harvested crops

Items are data-driven using Scriptable Objects for easy expansion.

---

### Skill System

Players can unlock gameplay upgrades through a skill tree.

The system is designed so new skills can be added with minimal code changes.

---

### Event-Driven Design

Gameplay systems communicate using C# events/delegates instead of direct references where appropriate.

Examples include:

- UI updates
- Inventory changes
- Skill unlocks
- Gameplay events

This reduces coupling between systems.

---

## 📁 Project Structure

```
Assets
│
├── Animation
├── Audio
├── Materials
├── Prefabs
├── Resources
├── Scenes
├── ScriptableObjects
├── Scripts
│   ├── Character
│   ├── Inventory
│   ├── SkillTree
│   ├── Farming
│   ├── UI
│   ├── Managers
│   └── Utilities
├── Sprites
└── Tilemaps
```

---

## 📷 Screenshots

> Add gameplay screenshots here.

Example:

- Main Gameplay
- Farming
- Inventory
- Skill Tree

---

## 🚀 Future Improvements

- NPC interaction
- Animal farming
- Crafting system
- Save/Load improvements
- Weather system
- Seasonal events

---

## 👨‍💻 Author

Nguyen Cong Bang

Gameplay Programming Student

GitHub:
https://github.com/Towie1206
