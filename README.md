# My Project Cat

**A Unity game combining forest exploration, third-person shooting, and tavern management.**

Explore a fantasy forest, fight enemies, collect rewards, and visit a tavern where you can serve drinks, complete orders, manage your coins, and progress through the game.

---

## Overview

My Project Cat brings two gameplay experiences together in one connected world:

- **Forest Exploration:** Explore an environment filled with vegetation, terrain, and interactive locations.
- **Shooter Gameplay:** Play as the original shooter cat, fight enemies, and earn rewards.
- **Tavern Management:** Enter the tavern to manage drinks, fulfill customer orders, and earn coins and XP.
- **Persistent Progress:** Keep your coins and progress when moving between scenes.

## Features

- Connected forest and tavern environments.
- Third-person character movement and shooting.
- Enemy encounters, timers, and chest rewards.
- Interactive tavern entrance and exit.
- Drink preparation and serving system.
- Customer orders and management HUD.
- In-game store and coin system.
- XP and progression system.
- Persistent inventory and progress across scene transitions.

## Game Scenes

### 1. Forest World — Default Scene

The main exploration environment and starting point of the game.

- Large forest environment with terrain and vegetation.
- Original shooter cat character.
- Weapon and shooting mechanics.
- Enemy encounters and reward chests.
- Tavern entrance connecting to the Bar scene.

**Scene:** `Assets/Salma/Scenes/Cats Mafia.unity`

### 2. Bar / Tavern

A management mini-game inside the tavern.

- Black Mafia cat character.
- Drinks and serving mechanics.
- Customer orders.
- Store and HUD systems.
- Coins and XP management.
- Exit door returning to the forest.

**Scene:** `Assets/Scenes/Bar.unity`

### 3. Main Scene

The original flat map is preserved as an additional scene. It is not the default starting location.

**Scene:** `Assets/Scenes/Main.unity`

## Scene Flow

```text
              Game Start
                  |
                  v
          Forest World
                  |
                  v
           Tavern Door
                  |
                  v
             Bar Scene
                  |
                  v
             Exit Door
                  |
                  v
          Forest World
```

Coins and inventory progress are preserved when transitioning between the forest and tavern.

## Technical Improvements

The merge also includes several fixes and restorations:

- Set the forest scene as the default build scene.
- Updated the tavern return-scene fallback to `Cats Mafia`.
- Fixed null-reference handling in `VegetationBendControl`.
- Restored the original shooter cat model, materials, animations, and Animator controller.
- Reconnected `GunPoser`, pistol prefab, and `FightZone` references.
- Kept the Black Mafia cat exclusive to the Bar scene.
- Preserved the original Main scene and existing tavern features.

## Getting Started

### Requirements

- Unity Editor compatible with the project's Unity version.
- Git (optional, for cloning the repository).

### Installation

1. Clone the repository:

   ```bash
   git clone https://github.com/spender5/cat-mafia.git
   ```

2. Open **Unity Hub**.
3. Select **Add Project from Disk**.
4. Choose the cloned project folder.
5. Open the project in Unity.
6. Open **Build Profiles / Scene List** and verify that `Cats Mafia` is the first enabled scene.
7. Press **Play** to start exploring.

## Progress Persistence

The game stores inventory and progression data locally:

```text
~/.config/unity3d/DefaultCompany/My project/inventory.json
```

This allows coins and inventory progress to remain available across scene transitions and game sessions.

## Project Structure

```text
Assets/
├── Salma/
│   ├── Scenes/
│   │   └── Cats Mafia.unity
│   └── Idyllic Fantasy Nature/
├── Scenes/
│   ├── Bar.unity
│   └── Main.unity
├── Scripts/
└── ...
Packages/
ProjectSettings/
```

## Development Status

The merged project has been checked for:

- Forest default scene configuration.
- Original shooter character restoration.
- Shooting and weapon references.
- Tavern scene transitions.
- Inventory and coin persistence.
- Vegetation null-reference handling.
- Unity compilation with zero reported errors at the time of verification.

Some gameplay behavior should still be tested in the Unity Editor after opening the project.

---

**Built with Unity.**
