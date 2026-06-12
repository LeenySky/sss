using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

namespace Skynet
{
    public static class ToolTipManager
    {
        private static GameObject _tooltipPanel;
        private static Text _tooltipText;
        private static Image _tooltipBackground;
        private static Canvas _tooltipCanvas;
        private static RectTransform _tooltipRect;
        private static CanvasGroup _tooltipCanvasGroup;
        private static List<ToolTipTrigger> _activeTriggers;
        private static MVRScript _owner;
        private static bool _initialized;
        private static Sprite _roundedSprite;

        private const float Scale = 0.7f;
        private static readonly Color BgColor = new Color(0.835f, 0.835f, 0.835f, 0.97f);
        private static readonly Color TextColor = new Color(0.05f, 0.05f, 0.05f, 1f);
        private static readonly Color BorderColor = new Color(0.608f, 0.494f, 0.667f, 1f);
        private const int FontSize = 22;
        private const float MaxWidth = 400f;
        private const float Padding = 10f;
        private const float OffsetX = 15f;
        private const float OffsetY = -15f;
        private const float FadeSpeed = 8f;
        private static float _showDelay = 0.35f;
        private const int CornerRadius = 6;
        private const int BorderPx = 2;
        private static bool _enabled = true;
        private static JSONStorableBool _enabledStorable;

        private static float _hoverTimer;
        private static float _currentAlpha;
        private static bool _isShowing;
        private static string _currentText;
        private static bool _isCrossfading;
        private static string _pendingText;
        private static ToolTipTrigger _currentTrigger;
        private static ToolTipTrigger _pendingTrigger;

        public static void Init(MVRScript owner)
        {
            _owner = owner;
            if (_activeTriggers == null)
                _activeTriggers = new List<ToolTipTrigger>();
            _activeTriggers.Clear();
            _initialized = true;
            _isCrossfading = false;
            _enabled = true;
            _enabledStorable = null;
            _currentTrigger = null;
            _pendingTrigger = null;
            CreateTooltipPanel();
        }

        public static void Destroy()
        {
            if (_activeTriggers != null)
            {
                for (int i = 0; i < _activeTriggers.Count; i++)
                {
                    if (_activeTriggers[i] != null)
                        Object.Destroy(_activeTriggers[i]);
                }
                _activeTriggers.Clear();
            }
            if (_tooltipPanel != null)
            {
                Object.Destroy(_tooltipPanel);
                _tooltipPanel = null;
            }
            if (_tooltipCanvas != null)
            {
                Object.Destroy(_tooltipCanvas.gameObject);
                _tooltipCanvas = null;
            }
            if (_roundedSprite != null)
            {
                if (_roundedSprite.texture != null)
                    Object.Destroy(_roundedSprite.texture);
                Object.Destroy(_roundedSprite);
                _roundedSprite = null;
            }
            _initialized = false;
            _isShowing = false;
            _isCrossfading = false;
            _currentAlpha = 0f;
            _enabled = true;
            _enabledStorable = null;
            _currentTrigger = null;
            _pendingTrigger = null;
            _owner = null;
        }

        public static void AddTooltip(UIDynamic uiElement, string tooltipText)
        {
            if (!_initialized || uiElement == null) return;
            AddTrigger(uiElement.transform, tooltipText);
        }

        public static void AddTooltip(UIDynamicButton button, string tooltipText)
        {
            if (!_initialized || button == null) return;
            AddTrigger(button.transform, tooltipText);
        }

        public static void AddTooltip(UIDynamicSlider slider, string tooltipText)
        {
            if (!_initialized || slider == null) return;
            AddTrigger(slider.transform, tooltipText);
        }

        public static void AddTooltip(UIDynamicToggle toggle, string tooltipText)
        {
            if (!_initialized || toggle == null) return;
            AddTrigger(toggle.transform, tooltipText);
        }

        public static void AddTooltip(UIDynamicPopup popup, string tooltipText)
        {
            if (!_initialized || popup == null) return;
            AddTrigger(popup.transform, tooltipText);
        }

        public static void AddTooltip(UIDynamicTextField textfield, string tooltipText)
        {
            if (!_initialized || textfield == null) return;
            AddTrigger(textfield.transform, tooltipText);
        }

        public static void AddTooltip(UIDynamicColorPicker colorPicker, string tooltipText)
        {
            if (!_initialized || colorPicker == null) return;
            AddTrigger(colorPicker.transform, tooltipText);
        }

        public static void AddTooltip(Transform target, string tooltipText)
        {
            if (!_initialized || target == null) return;
            AddTrigger(target, tooltipText);
        }

        public static void CreateToggle(MVRScript plugin, bool rightSide = false)
        {
            if (plugin == null) return;
            JSONStorableBool enabledStorable = GetEnabledStorable(plugin);
            if (enabledStorable == null)
                return;
            plugin.CreateToggle(enabledStorable, rightSide);
        }

        public static JSONStorableBool GetEnabledStorable(MVRScript plugin)
        {
            if (plugin == null)
                return null;

            if (_enabledStorable == null)
            {
                _enabledStorable = new JSONStorableBool("Show Tooltips", true, OnEnabledChanged);
                _enabledStorable.storeType = JSONStorableParam.StoreType.Full;
                plugin.RegisterBool(_enabledStorable);
            }

            return _enabledStorable;
        }

        public static void SetEnabled(bool enabled)
        {
            _enabled = enabled;
            if (!_enabled)
                HideTooltip();
            if (_enabledStorable != null && _enabledStorable.val != enabled)
                _enabledStorable.valNoCallback = enabled;
        }

        public static void SetShowDelay(float seconds)
        {
            _showDelay = Mathf.Max(0f, seconds);
        }

        private static void OnEnabledChanged(bool val)
        {
            _enabled = val;
            if (!_enabled)
                HideTooltip();
        }

        public static void Suspend()
        {
            if (!_initialized) return;
            HideTooltip();
            if (_tooltipPanel != null)
                _tooltipPanel.SetActive(false);
            if (_tooltipCanvas != null)
            {
                ToolTipUpdater updater = _tooltipCanvas.GetComponent<ToolTipUpdater>();
                if (updater != null) updater.enabled = false;
            }
        }

        public static void Resume()
        {
            if (!_initialized) return;
            if (_tooltipCanvas != null)
            {
                ToolTipUpdater updater = _tooltipCanvas.GetComponent<ToolTipUpdater>();
                if (updater != null) updater.enabled = true;
            }
        }

        public static void RemoveAllTooltips()
        {
            if (_activeTriggers == null) return;
            for (int i = 0; i < _activeTriggers.Count; i++)
            {
                if (_activeTriggers[i] != null)
                    Object.Destroy(_activeTriggers[i]);
            }
            _activeTriggers.Clear();
            HideTooltip();
        }

        internal static void ShowTooltip(ToolTipTrigger trigger, string text)
        {
            if (!_enabled) return;
            _currentTrigger = trigger;

            if (_currentText == text && _isShowing && !_isCrossfading)
                return;

            if (_currentAlpha > 0.01f && _currentText != text)
            {
                _isCrossfading = true;
                _pendingText = text;
                _pendingTrigger = trigger;
                _isShowing = false;
                _hoverTimer = 0f;
                return;
            }

            _currentText = text;
            _isShowing = true;
            _isCrossfading = false;
            _hoverTimer = 0f;
            _pendingTrigger = null;
        }

        internal static void HideTooltip()
        {
            HideTooltip(null);
        }

        internal static void HideTooltip(ToolTipTrigger trigger)
        {
            if (trigger != null && trigger != _currentTrigger)
                return;

            _currentTrigger = null;
            _pendingTrigger = null;
            _isShowing = false;
            _isCrossfading = false;
            _hoverTimer = 0f;
        }

        internal static void UpdateTooltipPosition()
        {
            if (_tooltipPanel == null || _tooltipCanvas == null) return;

            float dt = Time.unscaledDeltaTime;

            if (_isCrossfading)
            {
                _currentAlpha = Mathf.MoveTowards(_currentAlpha, 0f, dt * FadeSpeed * 2f);
                if (_currentAlpha <= 0.01f)
                {
                    _currentText = _pendingText;
                    _isCrossfading = false;
                    _currentAlpha = 0f;
                    _hoverTimer = 0f;
                    _isShowing = true;
                    _currentTrigger = _pendingTrigger;
                    _pendingTrigger = null;
                    if (_tooltipText != null)
                        _tooltipText.text = _currentText;
                }
            }
            else if (_isShowing)
            {
                _hoverTimer += dt;
                if (_hoverTimer >= _showDelay)
                    _currentAlpha = Mathf.MoveTowards(_currentAlpha, 1f, dt * FadeSpeed);
            }
            else
            {
                _currentAlpha = Mathf.MoveTowards(_currentAlpha, 0f, dt * FadeSpeed * 2f);
            }

            if (_tooltipCanvasGroup != null)
                _tooltipCanvasGroup.alpha = _currentAlpha;

            bool visible = _currentAlpha > 0.01f;
            if (_tooltipPanel.activeSelf != visible)
                _tooltipPanel.SetActive(visible);

            if (!visible) return;

            if (_tooltipText != null && _tooltipText.text != _currentText)
                _tooltipText.text = _currentText;

            Vector3 mousePos = Input.mousePosition;
            float panelWidth = _tooltipRect.rect.width * Scale;
            float panelHeight = _tooltipRect.rect.height * Scale;

            float x = mousePos.x + OffsetX;
            float y = mousePos.y + OffsetY;

            if (x + panelWidth > Screen.width)
                x = mousePos.x - OffsetX - panelWidth;
            if (y - panelHeight < 0)
                y = mousePos.y - OffsetY;
            if (x < 0)
                x = 0;
            if (y > Screen.height)
                y = Screen.height;

            _tooltipRect.position = new Vector3(x, y, 0f);
        }

        private static Sprite CreateRoundedRectSprite(int width, int height, int radius, Color fill, Color border, int borderPx)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.ARGB32, false);
            tex.filterMode = FilterMode.Bilinear;
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color[] pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

            for (int py = 0; py < height; py++)
            {
                for (int px = 0; px < width; px++)
                {
                    float dx = 0f;
                    float dy = 0f;
                    bool inCorner = false;

                    if (px < radius && py < radius) { dx = radius - px - 0.5f; dy = radius - py - 0.5f; inCorner = true; }
                    else if (px >= width - radius && py < radius) { dx = px - (width - radius) + 0.5f; dy = radius - py - 0.5f; inCorner = true; }
                    else if (px < radius && py >= height - radius) { dx = radius - px - 0.5f; dy = py - (height - radius) + 0.5f; inCorner = true; }
                    else if (px >= width - radius && py >= height - radius) { dx = px - (width - radius) + 0.5f; dy = py - (height - radius) + 0.5f; inCorner = true; }

                    if (inCorner)
                    {
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        if (dist > radius) continue;
                        if (dist > radius - 1f)
                        {
                            float a = radius - dist;
                            pixels[py * width + px] = new Color(border.r, border.g, border.b, border.a * a);
                        }
                        else if (dist > radius - borderPx)
                            pixels[py * width + px] = border;
                        else
                            pixels[py * width + px] = fill;
                    }
                    else
                    {
                        bool isBorder = px < borderPx || px >= width - borderPx || py < borderPx || py >= height - borderPx;
                        pixels[py * width + px] = isBorder ? border : fill;
                    }
                }
            }
            tex.SetPixels(pixels);
            tex.Apply(false, false);

            Vector4 sliceBorder = new Vector4(radius, radius, radius, radius);
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, sliceBorder);
        }

        private static void CreateTooltipPanel()
        {
            if (_tooltipCanvas == null)
            {
                var canvasGO = new GameObject("SkynetTooltipCanvas");
                _tooltipCanvas = canvasGO.AddComponent<Canvas>();
                _tooltipCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _tooltipCanvas.sortingOrder = 10000;
                canvasGO.AddComponent<CanvasScaler>();
                canvasGO.AddComponent<GraphicRaycaster>().enabled = false;
                canvasGO.AddComponent<ToolTipUpdater>();
            }

            if (_tooltipPanel == null)
            {
                int spriteSize = CornerRadius * 3 + 2;
                _roundedSprite = CreateRoundedRectSprite(spriteSize, spriteSize, CornerRadius, BgColor, BorderColor, BorderPx);

                _tooltipPanel = new GameObject("TooltipPanel");
                _tooltipPanel.transform.SetParent(_tooltipCanvas.transform, false);

                _tooltipRect = _tooltipPanel.AddComponent<RectTransform>();
                _tooltipRect.pivot = new Vector2(0f, 1f);
                _tooltipRect.localScale = new Vector3(Scale, Scale, 1f);

                _tooltipCanvasGroup = _tooltipPanel.AddComponent<CanvasGroup>();
                _tooltipCanvasGroup.alpha = 0f;
                _tooltipCanvasGroup.blocksRaycasts = false;
                _tooltipCanvasGroup.interactable = false;

                _tooltipBackground = _tooltipPanel.AddComponent<Image>();
                _tooltipBackground.sprite = _roundedSprite;
                _tooltipBackground.type = Image.Type.Sliced;
                _tooltipBackground.color = Color.white;

                int pad = Mathf.RoundToInt(Padding);
                var hlg = _tooltipPanel.AddComponent<HorizontalLayoutGroup>();
                hlg.padding = new RectOffset(pad + BorderPx, pad + BorderPx, pad + BorderPx, pad + BorderPx);
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                var csf = _tooltipPanel.AddComponent<ContentSizeFitter>();
                csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                var textGO = new GameObject("TooltipText");
                textGO.transform.SetParent(_tooltipPanel.transform, false);

                _tooltipText = textGO.AddComponent<Text>();
                _tooltipText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                _tooltipText.fontSize = FontSize;
                _tooltipText.color = TextColor;
                _tooltipText.alignment = TextAnchor.UpperLeft;
                _tooltipText.horizontalOverflow = HorizontalWrapMode.Wrap;
                _tooltipText.verticalOverflow = VerticalWrapMode.Overflow;
                _tooltipText.raycastTarget = false;
                _tooltipText.text = "";

                var textLE = textGO.AddComponent<LayoutElement>();
                textLE.preferredWidth = MaxWidth;

                _tooltipPanel.SetActive(false);
            }
        }

        private static void AddTrigger(Transform target, string text)
        {
            Graphic graphic = target.GetComponent<Graphic>();
            if (graphic == null)
            {
                Image img = target.gameObject.AddComponent<Image>();
                img.color = new Color(0f, 0f, 0f, 0f);
                img.raycastTarget = true;
            }
            else
            {
                graphic.raycastTarget = true;
            }

            ToolTipTrigger trigger = target.gameObject.GetComponent<ToolTipTrigger>();
            if (trigger == null)
                trigger = target.gameObject.AddComponent<ToolTipTrigger>();
            trigger.tooltipText = text;

            if (!_activeTriggers.Contains(trigger))
                _activeTriggers.Add(trigger);
        }
    }

    public class ToolTipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public string tooltipText;

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!string.IsNullOrEmpty(tooltipText))
                ToolTipManager.ShowTooltip(this, tooltipText);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            ToolTipManager.HideTooltip(this);
        }

        private void OnDisable()
        {
            ToolTipManager.HideTooltip(this);
        }

        private void OnDestroy()
        {
            ToolTipManager.HideTooltip(this);
        }
    }

    public class ToolTipUpdater : MonoBehaviour
    {
        private void Update()
        {
            ToolTipManager.UpdateTooltipPosition();
        }
    }
}
