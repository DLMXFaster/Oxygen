using BepInEx.Configuration;
using UnityEngine;

namespace Oxygen
{
    public enum HudCorner
    {
        TopLeft = 0,
        TopRight = 1,
        BottomLeft = 2,
        BottomRight = 3
    }

    /// <summary>
    /// All Oxygen configuration entries. HUD entries, frame pacing and physics entries are read live
    /// by their owners; most optimization switches are applied at startup (restart the game after
    /// changing those).
    /// </summary>
    internal static class OxygenConfig
    {
        // ------------------------------------------------------------------ HUD
        public static ConfigEntry<bool> ShowFps;
        public static ConfigEntry<KeyboardShortcut> ToggleKey;
        public static ConfigEntry<HudCorner> Corner;
        public static ConfigEntry<int> FontSize;
        public static ConfigEntry<bool> ShowFrameTime;
        public static ConfigEntry<bool> ShowOnePercentLow;
        public static ConfigEntry<bool> ShowDetails;
        public static ConfigEntry<float> RefreshInterval;
        public static ConfigEntry<int> Margin;

        // ----------------------------------------------------------- Optimization
        public static ConfigEntry<bool> CacheResources;
        public static ConfigEntry<bool> CacheRunSettings;
        public static ConfigEntry<bool> CacheUnits;
        public static ConfigEntry<bool> CacheUiRaycasts;
        public static ConfigEntry<float> InvButtonThrottle;
        public static ConfigEntry<bool> FastMoodles;
        public static ConfigEntry<bool> FastHeldItemHud;
        public static ConfigEntry<bool> FastTimescaleHud;
        public static ConfigEntry<bool> OptimizeLinecast;
        public static ConfigEntry<bool> OptimizeVisionMask;
        public static ConfigEntry<bool> OptimizeLineOfSight;
        public static ConfigEntry<int> LineOfSightRays;
        public static ConfigEntry<int> LineOfSightInterval;
        public static ConfigEntry<bool> PoolAudio;
        public static ConfigEntry<int> MaxPooledAudio;
        public static ConfigEntry<bool> CacheSoundClips;
        public static ConfigEntry<bool> DeduplicateMaterialFloats;
        public static ConfigEntry<bool> FastTooltip;
        public static ConfigEntry<bool> FastDepthHud;
        public static ConfigEntry<bool> FastCursor;

        // ------------------------------------------------ Runtime / render / physics
        public static ConfigEntry<int> VSyncOverride;
        public static ConfigEntry<int> TargetFrameRate;
        public static ConfigEntry<float> MaxDeltaTime;
        public static ConfigEntry<float> PhysicsFixedTimestep;
        public static ConfigEntry<int> PhysicsVelocityIterations;
        public static ConfigEntry<int> PhysicsPositionIterations;
        public static ConfigEntry<float> UrpRenderScale;
        public static ConfigEntry<bool> ApplySafeQualityTweaks;
        public static ConfigEntry<bool> DisableMsaa;
        public static ConfigEntry<bool> DisableShadows;

        public static void Bind(ConfigFile config)
        {
            // -------------------------------------------------------------- HUD
            ShowFps = config.Bind("1.HUD", "ShowFps", true,
                "显示屏幕上的 FPS 计数器。 / Show the on-screen FPS counter.");
            ToggleKey = config.Bind("1.HUD", "ToggleKey", new KeyboardShortcut(KeyCode.F8),
                "显示/隐藏 FPS 计数器的按键。 / Key that toggles the FPS counter.");
            Corner = config.Bind("1.HUD", "Corner", HudCorner.TopRight,
                "FPS 计数器停靠的屏幕角落。 / Screen corner used by the FPS counter.");
            FontSize = config.Bind("1.HUD", "FontSize", 16,
                "FPS 计数器字号。 / Font size of the FPS counter.");
            ShowFrameTime = config.Bind("1.HUD", "ShowFrameTime", true,
                "显示平均帧时间（毫秒）。 / Show average frame time in milliseconds.");
            ShowOnePercentLow = config.Bind("1.HUD", "ShowOnePercentLow", true,
                "显示最近一段时间的 1% Low FPS。 / Show 1% low FPS over the recent sample window.");
            ShowDetails = config.Bind("1.HUD", "ShowDetails", false,
                "显示 GC 次数、托管内存和物品数量。 / Show GC collections, managed memory and item count.");
            RefreshInterval = config.Bind("1.HUD", "RefreshInterval", 0.25f,
                "FPS 数字刷新间隔（秒），0.1 - 1.0。 / How often the FPS text is refreshed, in seconds.");
            Margin = config.Bind("1.HUD", "Margin", 10,
                "FPS 计数器距离屏幕边缘的像素数。 / Pixel margin between the FPS box and the screen edge.");

            // ------------------------------------------------------- Optimization
            CacheResources = config.Bind("2.Optimization", "CacheResources", true,
                "缓存 Resources.Load 结果（弱引用），避免每次加载都走 Unity 原生查找。可显著加快世界生成和物品生成。重启生效。 / Cache all UnityEngine.Resources.Load results (weak references). Speeds up world and item generation. Restart required.");
            CacheRunSettings = config.Bind("2.Optimization", "CacheRunSettings", true,
                "缓存本局运行设置查询结果（GetRunSettingFloat/Bool/Int）。重启生效。 / Cache per-run setting lookups. Restart required.");
            CacheUnits = config.Bind("2.Optimization", "CacheUnits", true,
                "缓存单位换算设置，避免界面每帧重复遍历设置列表。重启生效。 / Cache the unit-conversion setting instead of searching the settings list every frame. Restart required.");
            CacheUiRaycasts = config.Bind("2.Optimization", "CacheUiRaycasts", true,
                "每帧只做一次 UI 射线检测，并复用 PointerEventData/List（原版每帧会做多次并产生垃圾）。重启生效。 / Raycast the UI once per frame and reuse PointerEventData/List. Restart required.");
            InvButtonThrottle = config.Bind("2.Optimization", "InvButtonUpdateInterval", 0.1f,
                "背包物品图标/提示文本的最短刷新间隔（秒）。0 = 关闭此项优化。悬停/拖拽时按此间隔刷新，非交互格子最长每 0.5 秒刷新一次。原版每帧都会重建完整物品提示。重启生效。 / Minimum interval in seconds for rebuilding inventory button graphics/tooltips. 0 disables. Hovered/dragged slots use this; idle slots refresh at most every 0.5 s. Restart required.");
            FastMoodles = config.Bind("2.Optimization", "FastMoodleUpdates", true,
                "用缓存的 Image/RectTransform 引用更新状态图标，减少每帧 GetComponent。重启生效。 / Update moodle icons with cached Image/RectTransform references. Restart required.");
            FastHeldItemHud = config.Bind("2.Optimization", "FastHeldItemHud", true,
                "缓存手持物品 HUD 的文本、图标和 SpriteRenderer，只在内容变化时更新 TMP 文本。重启生效。 / Cache the held-item HUD and only touch the TMP text when it changes. Restart required.");
            FastTimescaleHud = config.Bind("2.Optimization", "FastTimescaleHud", true,
                "只在倍速值变化时更新倍速文字和图标颜色，避免每帧分配字符串。重启生效。 / Update the timescale text/icons only when the value changes. Restart required.");
            OptimizeLinecast = config.Bind("2.Optimization", "OptimizeLinecast", true,
                "重写 WorldGeneration.Linecast：复用常量表、去掉循环内重复的开方/数组分配。这是视野、AI 和射线检测的热点。重启生效。 / Rewrite WorldGeneration.Linecast to remove per-step sqrt and allocations. Restart required.");
            OptimizeVisionMask = config.Bind("2.Optimization", "OptimizeVisionMask", true,
                "重写 VisionMask.UpdateMask：复用顶点/UV/索引 List，避免每帧分配。重启生效。 / Rewrite VisionMask.UpdateMask to reuse vertex/UV/index lists. Restart required.");
            OptimizeLineOfSight = config.Bind("2.Optimization", "OptimizeLineOfSight", true,
                "重写 PlayerCamera.HandleLineOfSight：复用射线结果 List，并可按下方配置减少/降低射线更新频率。重启生效。 / Rewrite PlayerCamera.HandleLineOfSight to reuse the point list and optionally reduce ray count/frequency. Restart required.");
            LineOfSightRays = config.Bind("2.Optimization", "LineOfSightRays", 256,
                "视野遮罩射线数量上限。0 = 完全使用游戏内设置；>0 时取 游戏设置 与 本值 的较小值，因此不会比游戏设置更费。建议 128 - 384。 / Visibility ray cap. 0 = use the game setting; otherwise min(game setting, this value). Lower is cheaper and coarser.");
            LineOfSightInterval = config.Bind("2.Optimization", "LineOfSightInterval", 1,
                "每 N 帧更新一次视野遮罩。1 = 每帧更新；2 = 每两帧更新（约 30Hz），更省 CPU。 / Update the visibility mask every N frames. 1 = every frame.");
            PoolAudio = config.Bind("2.Optimization", "PoolAudio", true,
                "复用 AudioSource/GameObject 播放音效，避免每次音效都 Instantiate + Destroy。重启生效。 / Reuse AudioSource GameObjects for sound effects. Restart required.");
            MaxPooledAudio = config.Bind("2.Optimization", "MaxPooledAudio", 64,
                "音效对象池上限。 / Maximum number of pooled AudioSource objects.");
            CacheSoundClips = config.Bind("2.Optimization", "CacheSoundClips", true,
                "缓存 Sound.Play(string) 的音频片段查找，避免重复拼接字符串和加载。重启生效。 / Cache audio clips used by Sound.Play(string). Restart required.");
            DeduplicateMaterialFloats = config.Bind("2.Optimization", "DeduplicateMaterialFloats", true,
                "跳过值未变化的 Material.SetFloat 调用。游戏每帧给肢体和屏幕后处理材质写入大量未变化的浮点属性，这项可减少引擎调用。重启生效。 / Skip Material.SetFloat calls whose value did not change. Restart required.");
            FastTooltip = config.Bind("2.Optimization", "FastTooltip", true,
                "只在提示文本或分辨率变化时重新计算 TMP 提示框尺寸，避免悬停 UI 时每帧触发文本布局。重启生效。 / Only recompute TMP tooltip preferred sizes when the text or resolution changes. Restart required.");
            FastDepthHud = config.Bind("2.Optimization", "FastDepthHud", true,
                "深度 HUD 缓存 TMP 引用，并把深度字符串的格式化刷新降到 10Hz；深度线位置仍每帧更新。重启生效。 / Cache depth HUD text references and refresh the formatted depth string at 10Hz while positions stay per-frame. Restart required.");
            FastCursor = config.Bind("2.Optimization", "FastCursor", true,
                "只在光标贴图变化（或窗口重新获得焦点/分辨率变化）时调用 Cursor.SetCursor，原版每帧都会调用。重启生效。 / Only call Cursor.SetCursor when the cursor texture changes (or focus/resolution changes). Restart required.");

            // ------------------------------------------ Runtime / render / physics
            VSyncOverride = config.Bind("3.Performance", "VSync", -1,
                "垂直同步覆盖：-1 = 保持游戏设置，0 = 关闭，1 = 开启。Oxygen 会持续保持该覆盖值。 / VSync override: -1 = keep game setting, 0 = off, 1 = on.");
            TargetFrameRate = config.Bind("3.Performance", "TargetFrameRate", -1,
                "帧率上限覆盖：-1 = 保持游戏设置，0 = 不限制，其他正整数 = 指定上限。 / Frame-rate cap override: -1 = keep game setting, 0 = unlimited, >0 = cap.");
            MaxDeltaTime = config.Bind("3.Performance", "MaxDeltaTime", 0.1f,
                "Time.maximumDeltaTime 上限，用于避免掉帧后物理补帧造成的卡顿雪崩。0 = 不改动（游戏默认 0.5）。建议 0.05 - 0.15。 / Clamp maximumDeltaTime to avoid post-hitch physics catch-up. 0 = keep game value.");
            PhysicsFixedTimestep = config.Bind("3.Performance", "PhysicsFixedTimestep", 0.025f,
                "物理 FixedUpdate 步长。0 = 保持游戏设置（通常 0.02）。0.025 = 40Hz，比原版少 20% 物理帧。极慢动作时游戏需要的 0.05 不会被覆盖。 / Physics timestep. 0 = keep game value (normally 0.02). 0.025 = 40Hz.");
            PhysicsVelocityIterations = config.Bind("3.Performance", "PhysicsVelocityIterations", 6,
                "Physics2D 速度迭代次数。0 = 保持游戏设置（默认 8）。适当降低可节省物理 CPU，过高会降低布娃娃稳定性。 / Physics2D velocity iterations. 0 = keep game value (8).");
            PhysicsPositionIterations = config.Bind("3.Performance", "PhysicsPositionIterations", 2,
                "Physics2D 位置迭代次数。0 = 保持游戏设置（默认 3）。 / Physics2D position iterations. 0 = keep game value (3).");
            UrpRenderScale = config.Bind("3.Performance", "UrpRenderScale", 0.5f,
                "URP 渲染分辨率倍率（0.5 - 1.0）。默认 0.5（50%）；0 = 保持游戏设置。降低它会明显提升 GPU 瓶颈下的帧率，但像素画面会变软。 / URP render scale (0.5 - 1.0). Default is 0.5 (50%); 0 = keep game value. Lowering it can help GPU-bound systems but softens pixel art.");
            ApplySafeQualityTweaks = config.Bind("3.Performance", "SafeQualityTweaks", true,
                "关闭 2D 游戏无用的高开销渲染特性（各向异性过滤、实时反射探针、软粒子等）。 / Disable mostly-useless expensive rendering features for a 2D game.");
            DisableMsaa = config.Bind("3.Performance", "DisableMsaa", true,
                "关闭 MSAA/抗锯齿（像素画通常不需要）。 / Disable MSAA/anti-aliasing.");
            DisableShadows = config.Bind("3.Performance", "DisableShadows", true,
                "关闭 3D 主光/附加光阴影（2D 游戏不使用）。 / Disable 3D main/additional light shadows.");
        }
    }
}
