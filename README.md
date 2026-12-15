# Köstebek Avı 🔨

A 3D whack-a-mole game built with **Unity 6 (URP)**. Swing the mallet with your mouse and score **30 points in 45 seconds**!

The whole game is generated from code: garden, holes, moles, mallet, UI and sound. No model, texture or audio files are used.

## How to play

| Control | What it does |
|---|---|
| **Move the mouse** | Aim the mallet |
| **Left click** | Swing the mallet / start the game / play again |
| **ESC** | Pause / resume |
| **R** (while paused) | Restart |

- A normal mole is worth **1 point**.
- A **golden mole** is worth **3 points**, but it hides faster.
- The longer the run goes, the faster moles pop up and the sooner they duck back down.
- Reach the target score before time runs out and you win. Otherwise it's "SÜRE BİTTİ!" (time's up).

## Running it

1. Install **Unity 6000.3.30f1** (or a compatible Unity 6 version) through Unity Hub.
2. Clone the repo and open it from Unity Hub with **Add → Add project from disk**.
3. Open `Assets/Scenes/SampleScene.unity` and press **▶ Play**.

The game sets itself up automatically when `SampleScene` opens, so there's nothing to place in the scene.

## Features

- 🎯 Mallet that follows the mouse, with a marker on the ground showing where it will land
- 🐹 Moles built from primitives, with idle, pop-up, squash and dizzy-star animations
- 💥 Hit feel: screen shake, hit-stop, debris and floating "+1" text
- 🔊 All sounds synthesized at runtime (whack, squeak, chime, countdown tick, win/lose)
- 🖥️ Title, HUD, pause and game-over screens (uGUI)
- 🎨 Every color comes from one palette (`Palette.cs`)

## Project layout

```
Assets/Scripts/WhackAMole/
├── WhackGame.cs     # Game state (Ready/Running/Paused/Won/Lost), spawning, scoring, camera
├── Hammer.cs        # Mallet that follows the mouse, swing animation
├── Mole.cs          # Mole model, pop-up/duck/hit states
├── Hud.cs           # All UI screens
├── SynthAudio.cs    # Code-generated sound effects
├── WorldBuilder.cs  # Garden, fence, trees, holes, lighting
├── Debris.cs        # Debris/confetti effects
├── Ease.cs          # Easing curves and tween helper
└── Palette.cs       # Color palette
```

## Tuning

In Play mode, select the `WhackGame` object in the Hierarchy and change these in the Inspector:

- `targetScore`, `runSeconds`: target score and time
- `spawnIntervalStart / End`: how often moles pop up
- `upTimeStart / End`: how long moles stay up
- `goldenChance`, `goldenPoints`: golden mole chance and points
- `hitShake`, `hitStop`: hit feel

> Inspector changes reset when you leave Play mode. To make them permanent, edit the default values at the top of `WhackGame.cs`.

## Requirements

- Unity 6000.3.x
- Universal Render Pipeline (URP)
- Input System package
