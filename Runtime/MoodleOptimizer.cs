using UnityEngine;
using UnityEngine.UI;

namespace Oxygen
{
    /// <summary>
    /// Replacement update loop for Moodle. Caches the Image and RectTransform references that the
    /// vanilla Update looked up with GetComponent three times per frame.
    /// </summary>
    public sealed class MoodleOptimizer : MonoBehaviour
    {
        internal Moodle owner;

        private Image image;
        private Image insideImage;
        private RectTransform rect;

        private void Awake()
        {
            rect = GetComponent<RectTransform>();
            image = GetComponent<Image>();
            if (transform.childCount > 0)
                insideImage = transform.GetChild(0).GetComponent<Image>();
        }

        private void Update()
        {
            if (owner == null) return;

            if (owner.isSide)
            {
                bool show = MoodleManager.showSideMoodles;
                if (image != null) image.enabled = show;
                if (insideImage != null) insideImage.enabled = show;
                if (owner.flash != null) owner.flash.enabled = show;
            }

            owner.unTransparentTime -= Time.deltaTime;
            if (owner.unTransparentTime < 0f) owner.unTransparentTime = 0f;

            if (owner.doWarningFlash && owner.flash != null)
            {
                owner.flash.color = new Color(1f, 1f, 1f, Mathf.PingPong(Time.unscaledTime * 2.5f, 1f));
            }

            if (rect != null)
            {
                float targetY = owner.doWarningFlash ? Mathf.Sin(Time.unscaledTime * 6f) * 4f : 0f;
                Vector2 pos = rect.anchoredPosition;
                pos.y = Mathf.Lerp(pos.y, targetY, Time.unscaledDeltaTime * 12f);
                rect.anchoredPosition = pos;
                rect.localScale = Vector2.Lerp(rect.localScale, Vector2.one, Time.unscaledDeltaTime * 12f);
            }

            PlayerCamera cam = PlayerCamera.main;
            if (cam == null) return;

            float alpha = (cam.blackAmount < PlayerCamera.GetUnconsciousBlack() ? 1f : 0f) -
                          owner.unTransparentTime * 2f;
            if (image != null) image.color = new Color(1f, 1f, 1f, alpha);
            if (insideImage != null) insideImage.color = new Color(1f, 1f, 1f, 1f - owner.unTransparentTime * 2f);
        }
    }
}
