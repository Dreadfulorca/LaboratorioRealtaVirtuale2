// Gestisce la selezione delle modalita di guida e notifica il resto del sistema via event bus.

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Purosangue
{
    public class PanelModeController : MonoBehaviour
    {
        [SerializeField] bool autoBindMissingButtons = true;
        [SerializeField] bool updateButtonLabelsAtRuntime = false;
        [SerializeField] int defaultModeIndex = 2;

        [Header("Ferrari Purosangue buttons")]
        [SerializeField] ModeButton btnIce;
        [SerializeField] ModeButton btnWet;
        [SerializeField] ModeButton btnComfort;
        [SerializeField] ModeButton btnSport;
        [SerializeField] ModeButton btnEscOff;

        [Header("Ferrari Purosangue mode assets")]
        [SerializeField] TerrainModeSO iceMode;
        [SerializeField] TerrainModeSO wetMode;
        [SerializeField] TerrainModeSO comfortMode;
        [SerializeField] TerrainModeSO sportMode;
        [SerializeField] TerrainModeSO escOffMode;

        readonly List<ModeButton> _buttons = new();
        readonly List<TerrainModeSO> _modes = new();

        IThemeService _themeSvc;
        IBroadcaster _bus;
        int _currentIndex;

        void Awake()
        {
            Locator.TryResolve(out _bus);
            AutoBindButtons();
            EnsureIconSprites();
            BuildModes();
            ConfigureButtons();
        }

        void OnEnable()
        {
            Locator.TryResolve(out _themeSvc);
            if (_themeSvc != null)
            {
                _themeSvc.Changed += OnThemeChanged;
                _themeSvc.OnThemeChanged += OnThemeChanged;
            }

            ApplyVisuals();
            BroadcastCurrent();
        }

        void OnDisable()
        {
            if (_themeSvc != null)
            {
                _themeSvc.Changed -= OnThemeChanged;
                _themeSvc.OnThemeChanged -= OnThemeChanged;
            }
        }

        void OnThemeChanged(ThemeSO _) => ApplyVisuals();

        public void OnClickIce() => SetMode(0);
        public void OnClickWet() => SetMode(1);
        public void OnClickComfort() => SetMode(2);
        public void OnClickSport() => SetMode(3);
        public void OnClickEscOff() => SetMode(4);

        public void SetMode(int index)
        {
            if (index < 0 || index >= _modes.Count) return;
            _currentIndex = index;
            ApplyVisuals();
            BroadcastCurrent();
        }

        void BroadcastCurrent()
        {
            if (_bus == null) Locator.TryResolve(out _bus);
            if (_bus != null && _currentIndex >= 0 && _currentIndex < _modes.Count)
                _bus.Broadcast(new TerrainModeChanged(_modes[_currentIndex]));
        }

        void ApplyVisuals()
        {
            for (int i = 0; i < _buttons.Count; i++)
                if (_buttons[i]) _buttons[i].SetOn(i == _currentIndex);
        }

        void Update()
        {
        #if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return;
            if (_modes.Count > 0 && kb.f1Key.wasPressedThisFrame) SetMode(0);
            if (_modes.Count > 1 && kb.f2Key.wasPressedThisFrame) SetMode(1);
            if (_modes.Count > 2 && kb.f3Key.wasPressedThisFrame) SetMode(2);
            if (_modes.Count > 3 && kb.f4Key.wasPressedThisFrame) SetMode(3);
            if (_modes.Count > 4 && kb.f5Key.wasPressedThisFrame) SetMode(4);
        #else
            if (_modes.Count > 0 && Input.GetKeyDown(KeyCode.F1)) SetMode(0);
            if (_modes.Count > 1 && Input.GetKeyDown(KeyCode.F2)) SetMode(1);
            if (_modes.Count > 2 && Input.GetKeyDown(KeyCode.F3)) SetMode(2);
            if (_modes.Count > 3 && Input.GetKeyDown(KeyCode.F4)) SetMode(3);
            if (_modes.Count > 4 && Input.GetKeyDown(KeyCode.F5)) SetMode(4);
        #endif
        }

        void BuildModes()
        {
            _buttons.Clear();
            _modes.Clear();

            AddMode(btnIce, iceMode);
            AddMode(btnWet, wetMode);
            AddMode(btnComfort, comfortMode);
            AddMode(btnSport, sportMode);
            AddMode(btnEscOff, escOffMode);
            _currentIndex = Mathf.Clamp(defaultModeIndex, 0, Mathf.Max(0, _modes.Count - 1));
        }

        void AddMode(ModeButton button, TerrainModeSO mode)
        {
            if (!button || !mode) return;
            _buttons.Add(button);
            _modes.Add(mode);
        }

        void ConfigureButtons()
        {
            for (int i = 0; i < _buttons.Count && i < _modes.Count; i++)
            {
                int index = i;
                var button = _buttons[i];
                if (!button) continue;

                if (updateButtonLabelsAtRuntime)
                {
                    SetTextByName(button.transform, "LabelMode", _modes[i].modeName);
                    SetTextByName(button.transform, "HintRight", "F" + (i + 1));
                }

                var uiButton = button.GetComponent<Button>() ?? button.GetComponentInChildren<Button>(true);
                if (uiButton)
                {
                    uiButton.onClick.RemoveAllListeners();
                    uiButton.onClick.AddListener(() => SetMode(index));
                }
            }
        }

        void AutoBindButtons()
        {
            if (!autoBindMissingButtons) return;

            if (!btnIce) btnIce = FindButton("Content/BtnModeIce", "BtnModeIce");
            if (!btnWet) btnWet = FindButton("Content/BtnModeWet", "BtnModeWet");
            if (!btnComfort) btnComfort = FindButton("Content/BtnModeComfort", "BtnModeComfort");
            if (!btnSport) btnSport = FindButton("Content/BtnModeSport", "BtnModeSport");
            if (!btnEscOff) btnEscOff = FindButton("Content/BtnModeEscOff", "BtnModeEscOff");
        }

        ModeButton FindButton(string childPath, string fallbackName)
        {
            var t = transform.Find(childPath) ?? transform.Find(fallbackName);
            if (!t) return null;
            return t.GetComponent<ModeButton>();
        }

        void EnsureIconSprites()
        {
            EnsureButtonIconSprite(btnIce, "UI/Icons/SnowIcon");
            EnsureButtonIconSprite(btnWet, "UI/Icons/WetIcon");
            EnsureButtonIconSprite(btnComfort, "UI/Icons/ComfortIcon");
            EnsureButtonIconSprite(btnSport, "UI/Icons/SportIcon");
            EnsureButtonIconSprite(btnEscOff, "UI/Icons/EscOffIcon");
        }

        static void EnsureButtonIconSprite(ModeButton button, string resourcePath)
        {
            if (!button) return;

            var sprite = Resources.Load<Sprite>(resourcePath);
            if (!sprite) return;

            foreach (var image in button.GetComponentsInChildren<Image>(true))
            {
                if (!image.name.StartsWith("Icon", System.StringComparison.OrdinalIgnoreCase)) continue;
                image.sprite = sprite;
                image.type = Image.Type.Simple;
                image.preserveAspect = true;
                image.raycastTarget = false;
                image.enabled = true;
                return;
            }
        }

        static void SetTextByName(Transform root, string objectName, string value)
        {
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.name == objectName)
                {
                    text.text = value;
                    return;
                }
            }
        }
    }
}
