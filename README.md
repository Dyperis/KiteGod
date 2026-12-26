# KiteGod

A top-down kiting game: keep your distance, stop to shoot, move again. Clear three stages of ghosts using walls, rivers, bushes and power boosts.

Made with Godot 4.8 and C#. This is a remake of [Kiting Practise](https://github.com/Dyperis/Kiting-Practise), a Java game, with the same rules, maps and art.

## Run it

You need the .NET build of [Godot 4.8](https://godotengine.org/download) and the .NET SDK (10 or newer). On a Mac:

```bash
brew install --cask godot-mono
```

Open the folder in Godot and press Play, or run it from a terminal:

```bash
godot-mono --headless --path . --import
```

```bash
dotnet build KiteGod.csproj
```

```bash
godot-mono --path .
```

## Test it

```bash
dotnet test tests/KiteGod.Tests.csproj
```

The tests cover the game rules only, so no window opens.

## Controls

| Key | What it does |
|:---|:---|
| Enter | Start, or start over after winning or losing |
| WASD, or click in MOUSE mode | Move |
| Space (WASD mode) / A (MOUSE mode) | Shoot the enemy under the cursor. You must stand still. |
| 1, 2, 3 | Use a held boost |
| Esc | Pause |
| R | Retry the stage after losing |
| N | Skip to the next stage |
| F | Toggle the maximized window |

The buttons at the bottom switch between WASD and MOUSE mode.

## Code map

| Where | What it owns |
|:---|:---|
| `src/Core/Game.cs` | Every rule: stages, movement, hiding, combat, boosts |
| `src/Core/` (the rest) | Entities that hold their own state, maps, hitboxes and pathfinding. Nothing here uses Godot. |
| `src/View/GameView.cs` | The game loop, keys and clicks |
| `src/View/WorldView.cs`, `MapView.cs` | Drawing on the map |
| `src/View/ScreenView.cs` | HUD, title, banners and pause menu |
| `tests/` | Tests written from the design rules |

House rules: `Game` owns the rules and the views only draw. Loops are indexed `for` loops. Tests are never weakened to pass. No AI-generated art.

## Art credits

| Pictures | Source | License |
|:---|:---|:---|
| Player, ghosts, arrow, ice ball, boost icons | Drawn by [Dyperis](https://github.com/Dyperis) in Piskel | All rights with the author |
| Ground, wall, bush | [Tiny Town](https://kenney.nl/assets/tiny-town) by Kenney, scaled to 32 px | CC0 |
| Water | One frame of Animated Water Top View Tileset (Starter Pack) v3 by [Zro Dfects](https://zrodfects.itch.io), scaled to 32 px | Free to use and modify with credit. The pack itself may not be redistributed. |
