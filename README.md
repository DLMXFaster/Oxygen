# Oxygen

Render optimization mod for **Casualties: Unknown** (BepInEx 5, .NET Framework 4.8).
<img width="1920" height="704" alt="24e6ff5a-a628-49a1-ae2f-22638695b283" src="https://github.com/user-attachments/assets/8a339b13-e550-409d-bc65-b7e95a9696a0" />

Built DLL: `bin\Release\Oxygen.dll` — **v1.0.1**

Focus areas: FPS overlay, frame pacing and physics tuning, visibility/vision CPU work, UI allocation reduction, audio pooling, resource caching, and rendering quality options.

> zh-CN : 我的Nexus Mod账号不知道为什么突然被Banned了，我觉得可能是我在AboutMe填写了我的邮箱账号导致的，目前正在申诉 <

> EN : My Nexus Mod account was suddenly banned for some reason. I think it might be because I filled in my email address in the About Me section. I am currently appealing.

## Features

### FPS overlay

- Current FPS, average FPS, 1% low FPS, average frame time (ms), optional GC/memory/item details.
- Default toggle key: **F8**.
- Dedicated ScreenSpaceOverlay Canvas (sortingOrder 32760) with a small IMGUI fallback if no TMP font is available.
- HUD display/detail switches are live.

### Visibility / vision CPU

- Rewrites `WorldGeneration.Linecast` with the same result, no per-call table allocations, no per-step sqrt.
- Reuses vertex/UV/index lists in `VisionMask.UpdateMask`.
- Reuses the point list in `PlayerCamera.HandleLineOfSight` and caps rays (default 256, never higher than the in-game setting), plus an optional update interval.

### UI / GC

- One UI raycast per frame per pointer position, reusing `PointerEventData` and `List<RaycastResult>`.
- Inventory button graphics/tooltips rebuilt at most every 0.1 s unless item/hover/drag state changes.
- Cached moodle images/rects, held-item HUD, timescale HUD, and depth HUD text references.
- Tooltip TMP layout rebuilt only when text or resolution changes; depth strings refresh at 10 Hz.
- Skips `Material.SetFloat` calls when values are unchanged.

### Data / audio

- Weak cache for all `Resources.Load` calls, including generic overloads.
- Cached run settings, unit-conversion setting, and `Sound.Play(string)` clip lookups.
- Pooled `AudioSource` GameObjects instead of creating/destroying one per sound.

### Frame pacing / physics / rendering

- VSync and frame-rate cap overrides, plus a `maximumDeltaTime` clamp.
- Physics fixed timestep and Physics2D solver iteration settings.
- URP render scale (config default **50% / 0.5**; `0` keeps the game's value), MSAA off, 3D shadows off, anisotropic filtering/soft particles/realtime probes off.
- Frame pacing and physics settings are read live. Rendering-quality switches are read at startup and marked **(Restart)** in the UI.

## Settings tab

Open the game's Settings menu. Oxygen adds an **Oxygen** tab using settings category **41**.

The tab contains:

- FPS HUD, Show Frame Time, Show 1% Low, Show HUD Details (live)
- VSync, Frame Limit, Max Frame Delta (live)
- Physics Timestep, Physics Velocity Iterations, Physics Position Iterations (live)
- Render Scale (Restart), Safe Quality Tweaks (Restart), Disable MSAA (Restart), Disable Shadows (Restart)
- Resource Cache (Restart), UI Raycast Cache (Restart), Optimize Linecast (Restart), Optimize Vision Mask (Restart), Optimize Line of Sight (Restart), Audio Pool (Restart), Material Dedupe (Restart)

Hovering a setting row, its toggle, or its dropdown shows a tooltip containing a **Low / Mid / High** performance-impact tier and a description of what the setting changes. The rating is a rough guide to how much the setting can affect frame rate, frame stability, or visual/physics behavior.

`(Restart)` options write the config entry, but their Harmony patches/rendering values are initialized at startup. Restart the game to apply them.

F8 toggles the HUD temporarily without changing the config value.

Selecting a `Game Setting` / `Game Default` pause option stops Oxygen from overriding that value. Restart if you need to fully restore the game's own value after previously overriding it.

Advanced options not shown in the tab remain in the config file: run-setting and unit caches, inventory throttle interval, fast moodle/held-item/timescale/tooltip/depth/cursor updates, ray cap/update interval, audio pool size/clip cache, and line of sight ray count.

## Config

Generated at `BepInEx/config/oxygen.performance.cfg`.

- HUD: `1.HUD`
- Optimization modules: `2.Optimization`
- Performance/physics: `3.Performance` (`UrpRenderScale` defaults to `0.5`)

## Notes

- Most optimization switches are read at startup; restart after editing those.
- **Multiplayer:** optional physics timing/solver overrides change local ragdoll simulation slightly. If ragdoll jitter/desync occurs, set `PhysicsFixedTimestep = 0.02`, `PhysicsVelocityIterations = 0`, and `PhysicsPositionIterations = 0`.
- Validated against the 2026-12-18 Steam build at compile time and patch-target level; in-game runtime verification is still required.
- At startup, Oxygen logs applied/failed Harmony patch groups and settings tab status to the BepInEx log (`[Oxygen] ...`).
