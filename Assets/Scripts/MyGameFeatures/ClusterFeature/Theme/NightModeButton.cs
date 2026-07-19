//Gestisce il bottone Day/Night per la UI,aggiornando testo e icona in base al tema corrente.

using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Purosangue
{
    public class NightModeButton : MonoBehaviour
    {
        [Header("Refs")]
        [SerializeField] private TMP_Text labelState;
        [SerializeField] private Image iconState;
        [SerializeField] private Sprite sunIcon;
        [SerializeField] private Sprite moonIcon;

        [Header("Texts")]
        [SerializeField] private string dayText = "DAY";
        [SerializeField] private string nightText = "NIGHT";

        [Header("Colors")]
        [SerializeField] private Color labelDayColor = new Color32(245,245,240,255);
        [SerializeField] private Color iconDayColor = new Color32(212,0,0,255);
        [SerializeField] private Color nightColor = new Color32(160,220,255,255);

        [Header("Icon Alignment")]
        [SerializeField] private float iconTextGap = 4f;
        [SerializeField] private Vector2 dayIconVisualOffset = Vector2.zero;
        [SerializeField] private Vector2 nightIconVisualOffset = Vector2.zero;

        [Header("Hotkey")]
        [SerializeField] private bool useHotkey = true;
        [SerializeField] private KeyCode hotkey = KeyCode.F6;

        private IThemeService _theme;
        private bool _isNight = false;
        private RectTransform _iconRect;
        private Vector2 _iconBasePosition;

        void Awake()
        {
            // F1-F5 are reserved for Purosangue drive modes.
            if (hotkey == KeyCode.F4)
                hotkey = KeyCode.F6;

            if (!iconState) iconState = GetComponentInChildren<Image>(true);
            if (!sunIcon) sunIcon = Resources.Load<Sprite>("UI/Icons/SunIcon");
            if (!moonIcon) moonIcon = Resources.Load<Sprite>("UI/Icons/MoonIcon");

            _iconRect = iconState ? iconState.rectTransform : null;
            if (_iconRect) _iconBasePosition = _iconRect.anchoredPosition;
        }

        //Risolve il ThemeService registrandosi all'evento Changed e allinea testo e icona allo stato attuale
        void OnEnable()
        {
            Locator.TryResolve(out _theme);
            if (_theme != null) _theme.Changed += OnThemeChanged;
            SyncVisuals();
        }

        //Deregistra l'evento per evitare listener duplicati quando l'oggetto viene disabilitato
        void OnDisable()
        {
            if (_theme != null) _theme.Changed -= OnThemeChanged;
        }

        //Gestisce,se abilitata,l'hotkey per fare toggle del night mode
        void Update()
        {
            if (!useHotkey) return;
            if (Input.GetKeyDown(hotkey)) Toggle();
        }

        //Toggle pubblico,se esiste il ThemeService concreto usa il suo Toggle(),altrimenti gestisce uno stato locale
        public void Toggle()
        {
            var concrete = _theme as ThemeService;
            if (concrete != null) { concrete.Toggle(); return; }
            _isNight = !_isNight;
            SyncVisuals();
        }

        //Forza lo stato night o day dall'esterno e aggiorna l'aspetto
        public void SetIsNight(bool value)
        {
            _isNight = value;
            SyncVisuals();
        }

        //Callback del ThemeService che deduce se è night dal nome del ThemeSO e aggiorna la UI
        void OnThemeChanged(ThemeSO theme)
        {
            _isNight = theme && theme.name.IndexOf("night", StringComparison.OrdinalIgnoreCase) >= 0;
            SyncVisuals();
        }

        //Applica a testo e icona sprite o colori corretti in base a _isNight
        void SyncVisuals()
        {
            if (labelState != null)
            {
                labelState.text = _isNight ? nightText : dayText;
                labelState.color = _isNight ? nightColor : labelDayColor;
                labelState.ForceMeshUpdate();
            }

            if (iconState != null)
            {
                iconState.enabled = true;
                iconState.sprite = _isNight ? moonIcon : sunIcon;
                iconState.color = _isNight ? nightColor : iconDayColor;
                iconState.type = Image.Type.Simple;
                iconState.preserveAspect = true;
                iconState.raycastTarget = false;

                if (_iconRect != null)
                    AlignIconToLabel(_isNight);
            }
        }

        void AlignIconToLabel(bool isNight)
        {
            if (_iconRect == null || labelState == null) return;

            var labelRect = labelState.rectTransform;
            float textWidth = Mathf.Max(1f, labelState.preferredWidth);
            float iconWidth = Mathf.Max(1f, _iconRect.rect.width);
            float labelTextLeft = labelRect.anchoredPosition.x - (textWidth * 0.5f);

            _iconRect.anchorMin = labelRect.anchorMin;
            _iconRect.anchorMax = labelRect.anchorMax;
            _iconRect.pivot = new Vector2(0.5f, 0.5f);

            _iconRect.anchoredPosition = new Vector2(
                labelTextLeft - iconTextGap - (iconWidth * 0.5f),
                labelRect.anchoredPosition.y
            ) + (isNight ? nightIconVisualOffset : dayIconVisualOffset);
        }
    }
}
