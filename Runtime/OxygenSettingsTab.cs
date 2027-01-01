using System;
using System.Collections;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Oxygen
{
    internal static class OxygenSettingsTab
    {
        private const int TabCategory = 41;

        private enum Impact
        {
            Low,
            Mid,
            High
        }

        private static Button _tab;

        private static readonly int[] VsyncValues = { -1, 0, 1 };
        private static readonly string[] VsyncLabels = { "Game Setting", "Off", "On" };

        private static readonly int[] FrameLimitValues = { -1, 0, 30, 60, 90, 120, 144, 240 };
        private static readonly string[] FrameLimitLabels = { "Game Setting", "Unlimited", "30", "60", "90", "120", "144", "240" };

        private static readonly float[] MaxDeltaValues = { 0f, 0.05f, 0.10f, 0.15f, 0.20f };
        private static readonly string[] MaxDeltaLabels = { "Game Default", "0.05 s", "0.10 s", "0.15 s", "0.20 s" };

        private static readonly float[] PhysicsStepValues = { 0f, 0.0167f, 0.02f, 0.025f, 0.0333f };
        private static readonly string[] PhysicsStepLabels = { "Game Default", "60 Hz (0.0167)", "50 Hz (0.02)", "40 Hz (0.025)", "30 Hz (0.0333)" };

        private static readonly int[] VelocityIterationValues = { 0, 4, 6, 8, 10 };
        private static readonly string[] VelocityIterationLabels = { "Game Default", "4", "6", "8", "10" };

        private static readonly int[] PositionIterationValues = { 0, 2, 3, 4 };
        private static readonly string[] PositionIterationLabels = { "Game Default", "2", "3", "4" };

        private static readonly float[] RenderScaleValues = { 0f, 0.5f, 0.75f, 0.9f, 1.0f };
        private static readonly string[] RenderScaleLabels = { "Game Setting", "50%", "75%", "90%", "100%" };

        internal static void Apply(Harmony harmony)
        {
            harmony.PatchAll(typeof(StartPatch));
            harmony.PatchAll(typeof(SelectPatch));
        }

        [HarmonyPatch(typeof(SettingsMenu), "Start")]
        private static class StartPatch
        {
            [HarmonyPostfix]
            [HarmonyPriority(0)]
            private static void Postfix(SettingsMenu __instance)
            {
                try
                {
                    EnsureTab(__instance);
                }
                catch (Exception e)
                {
                    Plugin.Log?.LogWarning("[Oxygen] Settings tab creation failed: " + e.Message);
                }
            }
        }

        [HarmonyPatch(typeof(SettingsMenu), nameof(SettingsMenu.SelectTab), new Type[] { typeof(Setting.SettingCategory) })]
        private static class SelectPatch
        {
            [HarmonyPostfix]
            private static void Postfix(SettingsMenu __instance, Setting.SettingCategory category)
            {
                try
                {
                    if (_tab == null)
                        return;

                    Image image = _tab.GetComponent<Image>();
                    bool active = (int)category == TabCategory;
                    if (image != null && __instance.buttonOpen != null && __instance.buttonClosed != null)
                        image.sprite = active ? __instance.buttonOpen : __instance.buttonClosed;

                    if (active)
                        Build(__instance);
                }
                catch (Exception e)
                {
                    Plugin.Log?.LogWarning("[Oxygen] Settings tab build failed: " + e.Message);
                }
            }
        }

        private static void EnsureTab(SettingsMenu menu)
        {
            if (menu == null || menu.buttons == null || menu.buttons.Count == 0)
            {
                Plugin.Log?.LogWarning("[Oxygen] Settings tab skipped: settings buttons were empty.");
                return;
            }

            if (_tab != null)
                return;

            for (int i = 0; i < menu.buttons.Count; i++)
            {
                Button existing = menu.buttons[i];
                if (existing != null && existing.name == "OxygenTab")
                {
                    _tab = existing;
                    return;
                }
            }

            Button template = menu.buttons[0];
            if (template == null)
                return;

            Button tab = Object.Instantiate<Button>(template, template.transform.parent, false);
            tab.name = "OxygenTab";
            tab.gameObject.SetActive(true);
            NameTab(tab);
            tab.onClick = new Button.ButtonClickedEvent();
            menu.buttons.Add(tab);
            tab.onClick.AddListener(delegate
            {
                if (SettingsMenu.instance != null)
                    SettingsMenu.instance.SelectTab((Setting.SettingCategory)TabCategory);
            });
            _tab = tab;

            menu.StartCoroutine(ReflowNext(menu));
            Plugin.Log?.LogInfo("[Oxygen] Settings tab added, buttons=" + menu.buttons.Count + ".");
        }

        private static IEnumerator ReflowNext(SettingsMenu menu)
        {
            yield return null;
            if (menu == null || _tab == null || menu.buttons == null)
                yield break;

            NameTab(_tab);
            Reflow(menu);
        }

        private static void NameTab(Button tab)
        {
            if (tab == null)
                return;

            UILocalizer[] localizers = tab.GetComponentsInChildren<UILocalizer>(true);
            for (int i = 0; i < localizers.Length; i++)
            {
                if (localizers[i] != null)
                    Object.DestroyImmediate(localizers[i]);
            }

            TMP_Text[] labels = tab.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] != null)
                    labels[i].text = "Oxygen";
            }
        }

        private static void Reflow(SettingsMenu menu)
        {
            if (menu.buttons == null)
                return;

            List<Button> buttons = menu.buttons;
            int count = buttons.Count;
            if (count < 2)
                return;

            RectTransform[] rects = new RectTransform[count];
            float left = float.PositiveInfinity;
            float right = float.NegativeInfinity;
            float y = 0f;
            float height = 0f;

            for (int i = 0; i < count; i++)
            {
                if (buttons[i] == null)
                    continue;

                RectTransform rect = buttons[i].GetComponent<RectTransform>();
                if (rect == null)
                    continue;

                rects[i] = rect;
                float rectLeft = rect.anchoredPosition.x - rect.sizeDelta.x * 0.5f;
                float rectRight = rect.anchoredPosition.x + rect.sizeDelta.x * 0.5f;
                if (rectLeft < left) left = rectLeft;
                if (rectRight > right) right = rectRight;
                y = rect.anchoredPosition.y;
                height = rect.sizeDelta.y;
            }

            if (float.IsInfinity(left) || float.IsInfinity(right))
                return;

            float slot = (right - left) / count;
            float width = Mathf.Max(8f, slot - 3f);

            if (rects[count - 1] != null)
                Place(rects[count - 1], left + slot * 0.5f, y, width, height);
            for (int j = 0; j < count - 1; j++)
            {
                if (rects[j] != null)
                    Place(rects[j], left + slot * (j + 1.5f), y, width, height);
            }
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void Build(SettingsMenu menu)
        {
            if (menu.content == null)
                return;

            IList list = AccessTools.Field(typeof(SettingsMenu), "spawnedSettings")?.GetValue(menu) as IList;
            float y = 0f;

            // HUD (live).
            AddBoolRow(menu, list, ref y, "FPS HUD", OxygenConfig.ShowFps,
                "Show the FPS/frame-time overlay. F8 still toggles it temporarily.", Impact.Low);
            AddBoolRow(menu, list, ref y, "Show Frame Time", OxygenConfig.ShowFrameTime,
                "Show the average frame time in milliseconds.", Impact.Low);
            AddBoolRow(menu, list, ref y, "Show 1% Low", OxygenConfig.ShowOnePercentLow,
                "Show 1% low FPS over the recent sample window.", Impact.Low);
            AddBoolRow(menu, list, ref y, "Show HUD Details", OxygenConfig.ShowDetails,
                "Show GC collections, managed memory and item count.", Impact.Low);

            // Frame pacing (live).
            AddIntDropdownRow(menu, list, ref y, "VSync", VsyncLabels, VsyncValues, OxygenConfig.VSyncOverride,
                "VSync override. Game Setting stops Oxygen overriding; if you had set Off/On, restart to fully restore the game's value.", Impact.Mid);
            AddIntDropdownRow(menu, list, ref y, "Frame Limit", FrameLimitLabels, FrameLimitValues, OxygenConfig.TargetFrameRate,
                "Frame-rate cap override. Game Setting stops Oxygen overriding; restart to fully restore the game's value if you changed it. Unlimited removes the cap when VSync allows it.", Impact.Mid);
            AddFloatDropdownRow(menu, list, ref y, "Max Frame Delta", MaxDeltaLabels, MaxDeltaValues, OxygenConfig.MaxDeltaTime,
                "Clamp maximumDeltaTime to avoid post-hitch catch-up. Game Default stops Oxygen overriding; restart to fully restore the game value if you changed it.", Impact.Mid);

            // Physics (live).
            AddFloatDropdownRow(menu, list, ref y, "Physics Timestep", PhysicsStepLabels, PhysicsStepValues, OxygenConfig.PhysicsFixedTimestep,
                "FixedUpdate timestep. Game Default stops Oxygen overriding; restart to fully restore the game value if you changed it. The game's extreme slow-motion 0.05 is preserved.", Impact.High);
            AddIntDropdownRow(menu, list, ref y, "Physics Velocity Iterations", VelocityIterationLabels, VelocityIterationValues, OxygenConfig.PhysicsVelocityIterations,
                "Physics2D velocity solver iterations. Lower is cheaper but less stable for ragdolls. Game Default stops Oxygen overriding; restart to restore the game value if you changed it.", Impact.Mid);
            AddIntDropdownRow(menu, list, ref y, "Physics Position Iterations", PositionIterationLabels, PositionIterationValues, OxygenConfig.PhysicsPositionIterations,
                "Physics2D position solver iterations. Game Default stops Oxygen overriding; restart to restore the game value if you changed it.", Impact.Low);

            // Rendering (restart).
            AddFloatDropdownRow(menu, list, ref y, "Render Scale (Restart)", RenderScaleLabels, RenderScaleValues, OxygenConfig.UrpRenderScale,
                "URP render resolution scale. The config default is 50% (0.5); Game Setting keeps the game value. Requires a restart.", Impact.High);
            AddBoolRow(menu, list, ref y, "Safe Quality Tweaks (Restart)", OxygenConfig.ApplySafeQualityTweaks,
                "Disable high-cost rendering features that a 2D game does not need. Requires a restart.", Impact.Mid);
            AddBoolRow(menu, list, ref y, "Disable MSAA (Restart)", OxygenConfig.DisableMsaa,
                "Disable MSAA/anti-aliasing. Requires a restart.", Impact.Mid);
            AddBoolRow(menu, list, ref y, "Disable Shadows (Restart)", OxygenConfig.DisableShadows,
                "Disable 3D shadow rendering. Requires a restart.", Impact.Mid);

            // Optimization modules (restart: patches are applied at startup).
            AddBoolRow(menu, list, ref y, "Resource Cache (Restart)", OxygenConfig.CacheResources,
                "Cache Resources.Load results. Requires a restart.", Impact.Mid);
            AddBoolRow(menu, list, ref y, "UI Raycast Cache (Restart)", OxygenConfig.CacheUiRaycasts,
                "Raycast the UI once per frame and reuse PointerEventData/List objects. Requires a restart.", Impact.Mid);
            AddBoolRow(menu, list, ref y, "Optimize Linecast (Restart)", OxygenConfig.OptimizeLinecast,
                "Rewrite WorldGeneration.Linecast to remove per-step sqrt and allocations. Requires a restart.", Impact.High);
            AddBoolRow(menu, list, ref y, "Optimize Vision Mask (Restart)", OxygenConfig.OptimizeVisionMask,
                "Reuse VisionMask mesh buffers. Requires a restart.", Impact.Mid);
            AddBoolRow(menu, list, ref y, "Optimize Line of Sight (Restart)", OxygenConfig.OptimizeLineOfSight,
                "Reuse the player visibility point list and cap visibility rays. Requires a restart.", Impact.High);
            AddBoolRow(menu, list, ref y, "Audio Pool (Restart)", OxygenConfig.PoolAudio,
                "Reuse AudioSource objects for sound effects. Requires a restart.", Impact.Mid);
            AddBoolRow(menu, list, ref y, "Material Dedupe (Restart)", OxygenConfig.DeduplicateMaterialFloats,
                "Skip Material.SetFloat calls that write unchanged values. Requires a restart.", Impact.Mid);

            menu.content.sizeDelta = new Vector2(menu.content.sizeDelta.x, y);
        }

        private static void AddBoolRow(SettingsMenu menu, IList list, ref float y, string label, ConfigEntry<bool> entry, string tip, Impact impact)
        {
            if (entry == null)
                return;

            GameObject row = Utils.Create("Special/GameSettingBool", menu.content);
            if (row == null)
                return;

            Toggle toggle = row.transform.GetChild(1).GetComponent<Toggle>();
            if (toggle == null)
                return;

            toggle.SetIsOnWithoutNotify(entry.Value);
            toggle.onValueChanged.AddListener(delegate (bool value)
            {
                entry.Value = value;
            });

            TextMeshProUGUI labelText = row.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
            labelText.text = label;
            AddTooltips(row, label, tip, impact);
            PlaceRow(row, ref y);
            list?.Add(row);
        }

        private static void AddIntDropdownRow(SettingsMenu menu, IList list, ref float y, string label, string[] optionLabels, int[] optionValues, ConfigEntry<int> entry, string tip, Impact impact)
        {
            if (entry == null || optionLabels == null || optionValues == null || optionLabels.Length != optionValues.Length)
                return;

            TMP_Dropdown dropdown = CreateDropdownRow(menu, list, ref y, label, tip, optionLabels, impact);
            if (dropdown == null)
                return;

            int index = 0;
            for (int i = 0; i < optionValues.Length; i++)
            {
                if (optionValues[i] == entry.Value)
                {
                    index = i;
                    break;
                }
            }

            dropdown.SetValueWithoutNotify(index);
            dropdown.onValueChanged.AddListener(delegate (int value)
            {
                if (value >= 0 && value < optionValues.Length)
                    entry.Value = optionValues[value];
            });
        }

        private static void AddFloatDropdownRow(SettingsMenu menu, IList list, ref float y, string label, string[] optionLabels, float[] optionValues, ConfigEntry<float> entry, string tip, Impact impact)
        {
            if (entry == null || optionLabels == null || optionValues == null || optionLabels.Length != optionValues.Length)
                return;

            TMP_Dropdown dropdown = CreateDropdownRow(menu, list, ref y, label, tip, optionLabels, impact);
            if (dropdown == null)
                return;

            int index = 0;
            for (int i = 0; i < optionValues.Length; i++)
            {
                if (Math.Abs(optionValues[i] - entry.Value) < 0.0001f)
                {
                    index = i;
                    break;
                }
            }

            dropdown.SetValueWithoutNotify(index);
            dropdown.onValueChanged.AddListener(delegate (int value)
            {
                if (value >= 0 && value < optionValues.Length)
                    entry.Value = optionValues[value];
            });
        }

        private static TMP_Dropdown CreateDropdownRow(SettingsMenu menu, IList list, ref float y, string label, string tip, string[] optionLabels, Impact impact)
        {
            GameObject row = Utils.Create("Special/GameSettingDropdown", menu.content);
            if (row == null)
                return null;

            TMP_Dropdown dropdown = row.transform.GetChild(1).GetComponent<TMP_Dropdown>();
            if (dropdown == null)
            {
                Object.Destroy(row);
                return null;
            }

            dropdown.ClearOptions();
            List<TMP_Dropdown.OptionData> options = new List<TMP_Dropdown.OptionData>(optionLabels.Length);
            for (int i = 0; i < optionLabels.Length; i++)
                options.Add(new TMP_Dropdown.OptionData(optionLabels[i]));
            dropdown.AddOptions(options);

            TextMeshProUGUI labelText = row.transform.GetChild(0).GetComponent<TextMeshProUGUI>();
            labelText.text = label;
            AddTooltips(row, label, tip, impact);
            PlaceRow(row, ref y);
            list?.Add(row);
            return dropdown;
        }

        private static void AddTooltips(GameObject root, string title, string tip, Impact impact)
        {
            if (root == null || string.IsNullOrEmpty(tip))
                return;

            string description = "Impact: " + impact + "\n" + tip;
            Graphic[] graphics = root.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic graphic = graphics[i];
                if (graphic == null)
                    continue;

                UITooltip tooltip = graphic.GetComponent<UITooltip>();
                if (tooltip == null)
                    tooltip = graphic.gameObject.AddComponent<UITooltip>();
                tooltip.skipLocale = true;
                tooltip.tipName = title;
                tooltip.tipDesc = description;
            }
        }

        private static void PlaceRow(GameObject row, ref float y)
        {
            RectTransform rect = row.GetComponent<RectTransform>();
            rect.anchoredPosition = new Vector2(0f, -y - rect.sizeDelta.y * 0.5f);
            y += rect.sizeDelta.y;
        }
    }
}
