using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Oxygen
{
    /// <summary>
    /// FPS overlay. Primary path is a dedicated ScreenSpaceOverlay Canvas with a very high sorting
    /// order (works regardless of IMGUI/Input System quirks and stays above the game's own UI).
    /// An IMGUI implementation is kept as a fallback if a TMP font cannot be resolved.
    /// </summary>
    public sealed class OxygenHud : MonoBehaviour
    {
        private const int RingSize = 600;

        private readonly float[] frameTimes = new float[RingSize];
        private readonly float[] sortBuffer = new float[RingSize];
        private readonly StringBuilder builder = new StringBuilder(160);

        private int ringHead;
        private int ringCount;
        private float ringSum;
        private float windowTime;
        private int windowFrames;
        private float nextRefresh;

        private float currentFps;
        private float averageFps;
        private float onePercentLowFps;
        private float averageFrameMs;
        private int gcCollections;
        private long managedMemoryMb;
        private int itemCount;

        private bool visible;
        private bool lastShowFpsConfig;
        private string label = "FPS --";
        private bool labelDirty = true;
        private bool loggedFirstUpdate;

        // Canvas HUD (primary)
        private Canvas canvas;
        private GameObject canvasRoot;
        private RectTransform canvasPanel;
        private TextMeshProUGUI canvasText;
        private bool canvasVisible;
        private bool canvasErrorLogged;
        private float nextCanvasAttempt;
        private HudCorner layoutCorner = (HudCorner)(-1);
        private int layoutMargin = -1;
        private int layoutFontSize = -1;
        private bool layoutShowFrameTime;
        private bool layoutShowDetails;

        // IMGUI fallback
        private GUIStyle style;
        private int styleFontSize = -1;
        private GUIContent content;
        private Vector2 contentSize;
        private Texture2D background;

        private void Awake()
        {
            lastShowFpsConfig = OxygenConfig.ShowFps != null && OxygenConfig.ShowFps.Value;
            visible = lastShowFpsConfig;
            content = new GUIContent(label);

            background = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            background.hideFlags = HideFlags.HideAndDontSave;
            background.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.62f));
            background.Apply();
            background.filterMode = FilterMode.Point;
            background.wrapMode = TextureWrapMode.Clamp;

            TryBuildCanvasHud();
        }

        private void OnDestroy()
        {
            if (background != null)
            {
                Destroy(background);
                background = null;
            }
            if (canvasRoot != null)
            {
                Destroy(canvasRoot);
                canvasRoot = null;
            }
        }

        private static int ClampedFontSize()
        {
            int fontSize = OxygenConfig.FontSize != null ? OxygenConfig.FontSize.Value : 16;
            if (fontSize < 8) fontSize = 8;
            if (fontSize > 72) fontSize = 72;
            return fontSize;
        }

        private static int CurrentMargin()
        {
            int margin = OxygenConfig.Margin != null ? OxygenConfig.Margin.Value : 10;
            if (margin < 0) margin = 0;
            return margin;
        }

        private static HudCorner CurrentCorner()
        {
            return OxygenConfig.Corner != null ? OxygenConfig.Corner.Value : HudCorner.TopRight;
        }

        private static TMP_FontAsset ResolveFont()
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            if (font != null) return font;

            PlayerCamera camera = PlayerCamera.main;
            if (camera != null && camera.holdingText != null)
            {
                font = camera.holdingText.font;
                if (font != null) return font;
            }

            TextMeshProUGUI[] texts = Resources.FindObjectsOfTypeAll<TextMeshProUGUI>();
            if (texts != null)
            {
                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i] != null && texts[i].font != null)
                        return texts[i].font;
                }
            }
            return null;
        }

        private void TryBuildCanvasHud()
        {
            if (canvasRoot != null) return;
            if (Time.unscaledTime < nextCanvasAttempt) return;
            nextCanvasAttempt = Time.unscaledTime + 0.5f;

            GameObject root = null;
            try
            {
                TMP_FontAsset font = ResolveFont();
                if (font == null) return;

                root = new GameObject("Oxygen_HudCanvas", typeof(RectTransform));
                DontDestroyOnLoad(root);

                Canvas newCanvas = root.AddComponent<Canvas>();
                newCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                newCanvas.sortingOrder = 32760;
                newCanvas.pixelPerfect = false;

                CanvasScaler scaler = root.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 1f;

                var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
                panel.transform.SetParent(root.transform, false);
                RectTransform panelRect = panel.GetComponent<RectTransform>();
                Image panelImage = panel.GetComponent<Image>();
                panelImage.color = new Color(0f, 0f, 0f, 0.62f);
                panelImage.raycastTarget = false;

                var textObject = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                textObject.transform.SetParent(panel.transform, false);
                TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
                text.font = font;
                text.fontSize = ClampedFontSize();
                text.alignment = TextAlignmentOptions.TopLeft;
                text.enableWordWrapping = false;
                text.overflowMode = TextOverflowModes.Overflow;
                text.raycastTarget = false;
                text.color = Color.white;

                RectTransform textRect = text.rectTransform;
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = new Vector2(8f, 5f);
                textRect.offsetMax = new Vector2(-8f, -5f);

                canvas = newCanvas;
                canvasRoot = root;
                canvasPanel = panelRect;
                canvasText = text;
                canvasVisible = visible;

                layoutCorner = (HudCorner)(-1);
                layoutMargin = -1;
                layoutFontSize = -1;
                ApplyCanvasLayout();
                root.SetActive(visible);
                ApplyCanvasText();

                if (Plugin.Log != null)
                    Plugin.Log.LogInfo("[Oxygen] HUD canvas created (sortingOrder 32760, font='" + font.name + "').");
            }
            catch (Exception e)
            {
                if (root != null) Destroy(root);
                canvas = null;
                canvasRoot = null;
                canvasPanel = null;
                canvasText = null;
                if (!canvasErrorLogged)
                {
                    canvasErrorLogged = true;
                    if (Plugin.Log != null)
                        Plugin.Log.LogWarning("[Oxygen] Canvas HUD creation failed, will retry: " + e.Message);
                }
            }
        }

        private void ApplyCanvasLayout()
        {
            if (canvasPanel == null) return;

            int fontSize = ClampedFontSize();
            int margin = CurrentMargin();
            HudCorner corner = CurrentCorner();
            bool showFrameTime = OxygenConfig.ShowFrameTime != null && OxygenConfig.ShowFrameTime.Value;
            bool showDetails = OxygenConfig.ShowDetails != null && OxygenConfig.ShowDetails.Value;

            if (corner == layoutCorner && margin == layoutMargin && fontSize == layoutFontSize &&
                showFrameTime == layoutShowFrameTime && showDetails == layoutShowDetails)
                return;

            layoutCorner = corner;
            layoutMargin = margin;
            layoutFontSize = fontSize;
            layoutShowFrameTime = showFrameTime;
            layoutShowDetails = showDetails;

            if (canvasText != null)
                canvasText.fontSize = fontSize;

            float anchorX = (corner == HudCorner.TopLeft || corner == HudCorner.BottomLeft) ? 0f : 1f;
            float anchorY = (corner == HudCorner.TopLeft || corner == HudCorner.TopRight) ? 1f : 0f;
            canvasPanel.anchorMin = new Vector2(anchorX, anchorY);
            canvasPanel.anchorMax = new Vector2(anchorX, anchorY);
            canvasPanel.pivot = new Vector2(anchorX, anchorY);
            canvasPanel.anchoredPosition = new Vector2(
                anchorX == 0f ? margin : -margin,
                anchorY == 0f ? margin : -margin);

            int lines = 1 + (showFrameTime ? 1 : 0) + (showDetails ? 1 : 0);
            float height = lines * Mathf.Ceil(fontSize * 1.45f) + 10f;
            float width = showDetails
                ? Mathf.Max(360f, fontSize * 23f)
                : Mathf.Max(300f, fontSize * 19f);
            canvasPanel.sizeDelta = new Vector2(width, height);
        }

        private Color FpsColor()
        {
            if (currentFps <= 0f) return new Color(0.85f, 0.85f, 0.85f, 1f);
            if (currentFps < 30f) return new Color(1f, 0.35f, 0.35f, 1f);
            if (currentFps < 50f) return new Color(1f, 0.85f, 0.35f, 1f);
            return Color.white;
        }

        private void ApplyCanvasText()
        {
            if (canvasText == null) return;
            canvasText.text = label;
            canvasText.color = FpsColor();
        }

        private void Update()
        {
            if (!loggedFirstUpdate)
            {
                loggedFirstUpdate = true;
                if (Plugin.Log != null)
                    Plugin.Log.LogInfo("[Oxygen] HUD update loop started.");
            }

            // The Oxygen settings tab writes ShowFps directly. Sync when the config value actually
            // changes, while still allowing F8 to temporarily toggle visibility without touching the config.
            if (OxygenConfig.ShowFps != null && OxygenConfig.ShowFps.Value != lastShowFpsConfig)
            {
                lastShowFpsConfig = OxygenConfig.ShowFps.Value;
                visible = lastShowFpsConfig;
            }

            if (OxygenConfig.ToggleKey != null && OxygenConfig.ToggleKey.Value.IsDown())
            {
                visible = !visible;
                if (Plugin.Log != null)
                    Plugin.Log.LogInfo("[Oxygen] HUD toggled: " + (visible ? "visible" : "hidden") + ".");
            }

            if (canvasRoot == null)
                TryBuildCanvasHud();

            if (canvasRoot != null)
            {
                if (canvasVisible != visible)
                {
                    canvasVisible = visible;
                    canvasRoot.SetActive(visible);
                }
                ApplyCanvasLayout();
            }

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) dt = 0.0001f;

            // Short window for the displayed FPS and frame time.
            windowTime += dt;
            windowFrames++;

            // Rolling window for average / 1% low.
            if (ringCount < RingSize)
            {
                ringCount++;
            }
            else
            {
                ringSum -= frameTimes[ringHead];
            }
            frameTimes[ringHead] = dt;
            ringSum += dt;
            ringHead++;
            if (ringHead >= RingSize) ringHead = 0;

            float interval = OxygenConfig.RefreshInterval != null ? OxygenConfig.RefreshInterval.Value : 0.25f;
            if (interval < 0.05f) interval = 0.05f;
            if (interval > 2f) interval = 2f;

            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + interval;

                currentFps = windowFrames > 0 ? windowFrames / windowTime : 0f;
                averageFrameMs = windowFrames > 0 ? (windowTime * 1000f) / windowFrames : 0f;
                windowTime = 0f;
                windowFrames = 0;

                averageFps = ringSum > 0f ? ringCount / ringSum : 0f;
                onePercentLowFps = ComputeOnePercentLow();

                gcCollections = GC.CollectionCount(0);
                managedMemoryMb = GC.GetTotalMemory(false) / (1024L * 1024L);
                itemCount = Item.allItems != null ? Item.allItems.Count : 0;

                BuildLabel();
                labelDirty = true;
            }

            if (labelDirty && canvasText != null)
            {
                ApplyCanvasText();
                labelDirty = false;
            }
        }

        private float ComputeOnePercentLow()
        {
            if (ringCount <= 0 || ringSum <= 0f) return 0f;

            Array.Copy(frameTimes, sortBuffer, ringCount);
            Array.Sort(sortBuffer, 0, ringCount);

            int worstCount = ringCount / 100;
            if (worstCount < 1) worstCount = 1;
            if (worstCount > ringCount) worstCount = ringCount;

            float sum = 0f;
            for (int i = ringCount - worstCount; i < ringCount; i++)
                sum += sortBuffer[i];

            return sum > 0f ? worstCount / sum : 0f;
        }

        private void BuildLabel()
        {
            builder.Length = 0;
            builder.Append("FPS ");
            builder.Append(Mathf.RoundToInt(currentFps));
            builder.Append("  |  AVG ");
            builder.Append(Mathf.RoundToInt(averageFps));

            if (OxygenConfig.ShowOnePercentLow != null && OxygenConfig.ShowOnePercentLow.Value)
            {
                builder.Append("  |  1% LOW ");
                builder.Append(Mathf.RoundToInt(onePercentLowFps));
            }

            if (OxygenConfig.ShowFrameTime != null && OxygenConfig.ShowFrameTime.Value)
            {
                builder.Append('\n');
                builder.Append("FRAME ");
                builder.Append(averageFrameMs.ToString("0.0"));
                builder.Append(" ms");
            }

            if (OxygenConfig.ShowDetails != null && OxygenConfig.ShowDetails.Value)
            {
                builder.Append('\n');
                builder.Append("GC ");
                builder.Append(gcCollections);
                builder.Append("  |  MEM ");
                builder.Append(managedMemoryMb);
                builder.Append(" MB  |  ITEMS ");
                builder.Append(itemCount);
            }

            label = builder.ToString();
        }

        private void EnsureGuiStyle()
        {
            int fontSize = ClampedFontSize();
            if (style != null && styleFontSize == fontSize) return;

            styleFontSize = fontSize;
            style = new GUIStyle(GUI.skin.label);
            style.fontSize = fontSize;
            style.alignment = TextAnchor.UpperLeft;
            style.wordWrap = false;
            style.richText = false;
            style.padding = new RectOffset(0, 0, 0, 0);
            style.margin = new RectOffset(0, 0, 0, 0);
            style.clipping = TextClipping.Overflow;
            labelDirty = true;
        }

        private void OnGUI()
        {
            // The Canvas HUD is the primary implementation; IMGUI is only a fallback.
            if (canvasRoot != null) return;
            if (!visible) return;
            if (Event.current == null || Event.current.type != EventType.Repaint) return;

            EnsureGuiStyle();

            if (labelDirty)
            {
                content.text = label;
                contentSize = style.CalcSize(content);
                labelDirty = false;
            }

            int margin = CurrentMargin();

            float width = contentSize.x + 16f;
            float height = contentSize.y + 10f;
            if (width < 120f) width = 120f;
            if (height < 28f) height = 28f;

            HudCorner corner = CurrentCorner();
            float x;
            float y;
            switch (corner)
            {
                case HudCorner.TopLeft:
                    x = margin;
                    y = margin;
                    break;
                case HudCorner.BottomLeft:
                    x = margin;
                    y = Screen.height - height - margin;
                    break;
                case HudCorner.BottomRight:
                    x = Screen.width - width - margin;
                    y = Screen.height - height - margin;
                    break;
                default:
                    x = Screen.width - width - margin;
                    y = margin;
                    break;
            }

            if (x < 0f) x = 0f;
            if (y < 0f) y = 0f;

            var box = new Rect(x, y, width, height);

            Color oldColor = GUI.color;
            int oldDepth = GUI.depth;

            GUI.depth = -1000;
            GUI.color = Color.white;
            if (background != null)
                GUI.DrawTexture(box, background, ScaleMode.StretchToFill, true);

            style.normal.textColor = FpsColor();
            GUI.Label(new Rect(x + 8f, y + 5f, width - 16f, height - 10f), content, style);

            GUI.depth = oldDepth;
            GUI.color = oldColor;
        }
    }
}
