using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.UI;
using TMPro;

public class FeatureHost : MonoBehaviour
{
    Transform _uiRoot; //Radice della UI
    Canvas _canvas; //Canvas attivo su cui inserire i pannelli

    //Parametri di layout e margini per posizionare i pannelli nell'UI
    [Header("Margins / Layout")]
    [SerializeField] float edgeMargin = 40f;
    [SerializeField] float mainVOffset = 40f;
    [SerializeField] float mainTowardsCenterX = 160f;
    [SerializeField] float inclinoTowardsCenterX = 180f;
    [SerializeField] float inclinoBottomMarginY = 110f;
    [SerializeField] float arrowTopMarginY = 38f;
    [SerializeField] float gmeterSize = 300f;

    [Header("Ferrari badge")]
    [SerializeField] Vector2 ferrariBadgeSize = new Vector2(220f, 250f);
    [SerializeField] float ferrariBadgeOffsetRightFromGear = 74f;
    [SerializeField] float ferrariBadgeNudgeRight = 100f;
    [SerializeField] float ferrariBadgeNudgeDown = -20f;

    //Posizioni standard per ancorare i pannelli
    public enum Dock { TopLeft, TopRight, BottomLeft, BottomRight, TopCenter, BottomCenter, CenterLeft, CenterRight, Center }

    readonly List<GameObject> _spawned = new(); //Traccia istanze Addressables per poi rilasciarle
    readonly List<GameObject> _runtimeSpawned = new();

    //Avvio dove si istanziano tutti i pannelli UI via Addressables e li posiziona sul Canvas UIRoot
    public async Task BootAsync(Transform uiRoot)
    {
        _uiRoot = uiRoot;
        _canvas = _uiRoot.GetComponentInChildren<Canvas>(true);
        if (!_canvas) return;

        EnsureBrandLogoClock();

        //Pannelli SpeedPanel,RpmPanel
        await AddPanelDockedAsync("SpeedPanel", Dock.CenterLeft, null, new Vector2(edgeMargin + mainTowardsCenterX, mainVOffset));
        await AddPanelDockedAsync("RpmPanel",   Dock.CenterRight, null, new Vector2(edgeMargin + mainTowardsCenterX,  mainVOffset));

        //Pannello GMeterPanel
        var gmeter = await AddPanelDockedAsync("GMeterPanel", Dock.Center, new Vector2(gmeterSize, gmeterSize), new Vector2(0f, mainVOffset));
        if (gmeter) FixGMeterLabels(gmeter); //Aggiusta etichette TMP
        //Pannello PitchPanel
        var pitch = await AddPanelDockedAsync("PitchPanel", Dock.BottomRight, null, new Vector2(edgeMargin + inclinoTowardsCenterX, inclinoBottomMarginY));
        if (pitch) EnsurePitchTicks(pitch);

        //Pannello ArrowGear
        var gear = await AddPanelDockedAsync("ArrowGear", Dock.TopCenter, null, new Vector2(0f, arrowTopMarginY));
        if (gear) gear.SetAsLastSibling();   //in cima allo z-order

        //Badge Ferrari vicino a Gear con calcolo offset/clamp sui bordi
        SpawnFerrariBadgeNearGear(gear);

        //Pannello PanelMode al centro verticale
        var mode = await AddPanelWithPrefabLayoutAsync("PanelMode");
        if (mode) mode.SetSiblingIndex(Mathf.Max(0, _canvas.transform.childCount - 2)); //dietro allâ€™ultimo
        EnsureEscOffAlert();
        EnsureTractionLossAlert();
    }

    //Installa l'alert runtime per la modalita ESC OFF sopra agli altri elementi UI.
    void EnsureEscOffAlert()
    {
        if (!_canvas) return;
        var alert = _canvas.GetComponent<Purosangue.EscOffAlertController>();
        if (!alert) alert = _canvas.gameObject.AddComponent<Purosangue.EscOffAlertController>();
        alert.EnsureUi(_canvas.transform as RectTransform);
    }

    void EnsureTractionLossAlert()
    {
        if (!_canvas) return;
        var alert = _canvas.GetComponent<Purosangue.TractionLossAlertController>();
        if (!alert) alert = _canvas.gameObject.AddComponent<Purosangue.TractionLossAlertController>();
        alert.EnsureUi(_canvas.transform as RectTransform);
    }

    //Ridisegna i tick del PitchPanel sopra agli altri elementi UI: evita che +20/+30 vengano mascherati in Game view.
    void EnsurePitchTicks(RectTransform pitch)
    {
        var ticks = pitch.GetComponent<Purosangue.PitchTickOverlay>();
        if (!ticks) ticks = pitch.gameObject.AddComponent<Purosangue.PitchTickOverlay>();
        ticks.EnsureUi();
    }

    //Trasforma BrandLogo in un orologio usando lo stesso slot sfondo dello SpeedPanel.
    void EnsureBrandLogoClock()
    {
        if (!_uiRoot) return;

        var brandLogo2 = FindChildRecursive(_uiRoot, "BrandLogo2");
        if (brandLogo2) Destroy(brandLogo2.gameObject);

        var brand = FindChildRecursive(_uiRoot, "BrandLogo") as RectTransform;
        if (!brand) return;
        brand.anchoredPosition = new Vector2(465f, -143f);

        var clock = brand.GetComponent<Purosangue.BrandClockController>();
        if (!clock) clock = brand.gameObject.AddComponent<Purosangue.BrandClockController>();
        clock.EnsureUi();
    }

    static Transform FindChildRecursive(Transform root, string childName)
    {
        if (!root) return null;
        if (root.name == childName) return root;

        for (int i = 0; i < root.childCount; i++)
        {
            var found = FindChildRecursive(root.GetChild(i), childName);
            if (found) return found;
        }

        return null;
    }

    //Istanzia un pannello Addressables e docka sul Canvas secondo la posizioe richiesta
    public async Task<RectTransform> AddPanelDockedAsync(string address, Dock dock, Vector2? size, Vector2 margin)
    {
        //Creazione dell'istanza del prefab
        var go = await Addressables.InstantiateAsync(address).Task;
        if (!go) return null;

        _spawned.Add(go);  //Tiene traccia per il teardown

        //Viene assicurata la presenza del RectTrasform e parentata al canvas
        var rt = go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
        if (_canvas) go.transform.SetParent(_canvas.transform, false);
        rt.localScale = Vector3.one;
        rt.anchoredPosition3D = Vector3.zero;

        //Controllo per verificare se una size Ã¨>0,viene applicata
        if (size.HasValue && size.Value.x > 0f && size.Value.y > 0f)
            rt.sizeDelta = size.Value;

        //Imposta anchor/pivot/pos in base al dock scelto e i margini
        switch (dock)
        {
            case Dock.TopLeft: SetAnchors(rt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(+margin.x, -margin.y)); break;
            case Dock.TopRight: SetAnchors(rt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-margin.x, -margin.y)); break;
            case Dock.BottomLeft: SetAnchors(rt, new Vector2(0, 0), new Vector2(0, 0), new Vector2(+margin.x, +margin.y)); break;
            case Dock.BottomRight: SetAnchors(rt, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-margin.x, +margin.y)); break;
            case Dock.TopCenter: SetAnchors(rt, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -margin.y)); break;
            case Dock.BottomCenter: SetAnchors(rt, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, +margin.y)); break;
            case Dock.CenterLeft: SetAnchors(rt, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(+margin.x, margin.y)); break;
            case Dock.CenterRight: SetAnchors(rt, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-margin.x, margin.y)); break;
            case Dock.Center: SetAnchors(rt, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(margin.x, margin.y)); break;
        }


        //Se esiste un RectMask ma la size Ã¨ nulla compare l'avviso
        var mask = go.GetComponent<RectMask2D>();
        if (mask && (rt.sizeDelta.x <= 1f || rt.sizeDelta.y <= 1f))
            Debug.LogWarning("[FeatureHost] RectMask2D:verifica size e anchors");

        return rt;
    }

    //Istanzia un pannello mantenendo il RectTransform salvato nel prefab.
    public async Task<RectTransform> AddPanelWithPrefabLayoutAsync(string address)
    {
        var go = await Addressables.InstantiateAsync(address).Task;
        if (!go) return null;

        _spawned.Add(go);

        var rt = go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
        var anchorMin = rt.anchorMin;
        var anchorMax = rt.anchorMax;
        var pivot = rt.pivot;
        var anchoredPosition = rt.anchoredPosition;
        var sizeDelta = rt.sizeDelta;

        if (_canvas) go.transform.SetParent(_canvas.transform, false);

        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = anchoredPosition;
        rt.sizeDelta = sizeDelta;
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.one;

        return rt;
    }

    //Impostazioni rapide di anchor/pivot/pos/trasformazioni
    static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max, Vector2 anchored)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot     = max;
        rt.anchoredPosition = anchored;
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.one;
    }

    //Ritocca allineamento e posizioni delle label del G-Meter
    void FixGMeterLabels(RectTransform gmeter)
    {
        TMP_Text xTxt = null, yTxt = null, title = null;
        //Cerca TMP figli identifica quelli pertinenti in base al testo
        foreach (var t in gmeter.GetComponentsInChildren<TMP_Text>(true))
        {
            var s = t.text?.ToUpperInvariant() ?? "";
            if (s.Contains("G-METER") || s.Contains("GMETER")) title = t;
            else if (s.Contains("X") && s.Contains("G")) xTxt = t;
            else if (s.Contains("Y") && s.Contains("G")) yTxt = t;
        }
        //Titolo centrato in basso rispetto al g-meter
        if (title)
        {
            var rt = title.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.0f);
            rt.pivot = new Vector2(0.5f, 0.0f);
            rt.anchoredPosition = new Vector2(0f, -26f);
        }
        //Etichetta X centrata al 25% larghezza
        if (xTxt)
        {
            var rt = xTxt.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.25f, 0.0f);
            rt.pivot = new Vector2(0.5f, 0.0f);
            rt.anchoredPosition = new Vector2(0f, -44f);
            xTxt.alignment = TextAlignmentOptions.Center;
        }
        //Etichetta Y centrata al 75% larghezza
        if (yTxt)
        {
            var rt = yTxt.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.75f, 0.0f);
            rt.pivot     = new Vector2(0.5f, 0.0f);
            rt.anchoredPosition = new Vector2(0f, -44f);
            yTxt.alignment = TextAlignmentOptions.Center;
        }
    }


    void SpawnFerrariBadgeNearGear(RectTransform gear)
    {
        if (!_canvas) return;

        var badgeGo = new GameObject("FerrariBadge", typeof(RectTransform), typeof(Image), typeof(Purosangue.FerrariBadgeController));
        badgeGo.transform.SetParent(_canvas.transform, false);
        _runtimeSpawned.Add(badgeGo);

        var badge = badgeGo.GetComponent<RectTransform>();
        badge.anchorMin = badge.anchorMax = new Vector2(0.5f, 1f);
        badge.pivot = new Vector2(0.5f, 1f);
        badge.sizeDelta = ferrariBadgeSize;
        badge.anchoredPosition = new Vector2(0f, -arrowTopMarginY);
        badge.localRotation = Quaternion.identity;
        badge.localScale = Vector3.one;

        badgeGo.GetComponent<Purosangue.FerrariBadgeController>().EnsureUi();

        var parent = badge.parent as RectTransform;
        if (gear != null && parent != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(parent);

            float gearWidth = gear.rect.width > 0 ? gear.rect.width : gear.sizeDelta.x;
            float badgeWidth = badge.rect.width > 0 ? badge.rect.width : badge.sizeDelta.x;
            float badgeHeight = badge.rect.height > 0 ? badge.rect.height : badge.sizeDelta.y;

            badge.anchorMin = badge.anchorMax = new Vector2(0.5f, 1f);
            badge.pivot = new Vector2(0.5f, 1f);

            float dx = (gearWidth * 0.5f) + ferrariBadgeOffsetRightFromGear + (badgeWidth * 0.5f);

            Vector2 target = new Vector2(
                gear.anchoredPosition.x + dx + ferrariBadgeNudgeRight,
                gear.anchoredPosition.y - ferrariBadgeNudgeDown
            );

            var canvasRT = _canvas.transform as RectTransform;
            if (canvasRT)
            {
                float halfW = canvasRT.rect.width * 0.5f;
                float halfH = canvasRT.rect.height * 0.5f;

                float maxX = +halfW - edgeMargin - (badgeWidth * 0.5f);
                float minX = -halfW + edgeMargin + (badgeWidth * 0.5f);
                float maxY = +halfH - edgeMargin;
                float minY = -halfH + edgeMargin + (badgeHeight * 0.5f);

                target.x = Mathf.Clamp(target.x, minX, maxX);
                target.y = Mathf.Clamp(target.y, minY, maxY);
            }

            badge.anchoredPosition = target;
        }
        else
        {
            SetAnchors(badge, new Vector2(1, 1), new Vector2(1, 1),
                       new Vector2(-edgeMargin, -arrowTopMarginY - ferrariBadgeNudgeDown));
        }

        badge.SetAsLastSibling();
    }

    //Tutte le istanze Addressables create da questo host vengono rilasciate in maniera pulita
    public void Teardown()
    {
        for (int i = _spawned.Count - 1; i >= 0; --i)
        {
            var go = _spawned[i];
            if (go) Addressables.ReleaseInstance(go);
        }
        _spawned.Clear();

        for (int i = _runtimeSpawned.Count - 1; i >= 0; --i)
        {
            var go = _runtimeSpawned[i];
            if (go) Destroy(go);
        }
        _runtimeSpawned.Clear();
    }
}

namespace Purosangue
{
    [DisallowMultipleComponent]
    public class PitchTickOverlay : MonoBehaviour
    {
        const string OverlayName = "RuntimePitchTicks";

        static readonly float[] TickX = { -45f, -30f, -15f, 0f, 15f, 30f, 45f };
        static readonly float[] TickY = { 58.2f, 62f, 65.5f, 61f, 65.5f, 62f, 58.2f };
        static readonly Vector2 MinorTickSize = new Vector2(2f, 14f);
        static readonly Vector2 CenterTickSize = new Vector2(3f, 20f);

        RectTransform _overlay;

        void Awake() => EnsureUi();
        void OnEnable() => EnsureUi();
        void OnDestroy()
        {
            if (_overlay) Destroy(_overlay.gameObject);
        }

        void LateUpdate()
        {
            FollowPitchPanel();
        }

        public void EnsureUi()
        {
            var root = transform as RectTransform;
            if (!root) return;

            var prefabTicks = transform.Find("Ticks");
            if (prefabTicks) prefabTicks.gameObject.SetActive(false);

            var oldChildOverlay = transform.Find(OverlayName);
            if (oldChildOverlay) oldChildOverlay.gameObject.SetActive(false);

            var parent = root.parent as RectTransform;
            if (!parent) return;

            _overlay = parent.Find(OverlayName) as RectTransform;
            if (!_overlay)
            {
                var overlayGo = new GameObject(OverlayName, typeof(RectTransform));
                overlayGo.transform.SetParent(parent, false);
                _overlay = overlayGo.GetComponent<RectTransform>();
            }

            FollowPitchPanel();

            for (int i = 0; i < TickX.Length; i++)
                EnsureTick(i);
        }

        void FollowPitchPanel()
        {
            var root = transform as RectTransform;
            if (!_overlay || !root) return;

            _overlay.anchorMin = root.anchorMin;
            _overlay.anchorMax = root.anchorMax;
            _overlay.pivot = root.pivot;
            _overlay.anchoredPosition = root.anchoredPosition;
            _overlay.sizeDelta = root.rect.size.sqrMagnitude > 1f ? root.rect.size : root.sizeDelta;
            _overlay.localRotation = root.localRotation;
            _overlay.localScale = root.localScale;
            _overlay.SetAsLastSibling();
        }

        void EnsureTick(int index)
        {
            var childName = $"PitchTick{index}";
            var tick = _overlay.Find(childName) as RectTransform;
            if (!tick)
            {
                var tickGo = new GameObject(childName, typeof(RectTransform), typeof(Image));
                tickGo.transform.SetParent(_overlay, false);
                tick = tickGo.GetComponent<RectTransform>();
            }

            tick.anchorMin = tick.anchorMax = new Vector2(0.5f, 0.5f);
            tick.pivot = new Vector2(0.5f, 0f);
            tick.anchoredPosition = new Vector2(TickX[index], TickY[index]);
            tick.sizeDelta = index == 3 ? CenterTickSize : MinorTickSize;
            tick.localRotation = Quaternion.identity;
            tick.localScale = Vector3.one;

            var image = tick.GetComponent<Image>();
            image.color = Color.white;
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            image.maskable = false;
            image.enabled = true;
        }
    }

    [DisallowMultipleComponent]
    public class FerrariBadgeController : MonoBehaviour
    {
        [SerializeField] string logoResourcePath = "UI/Icons/FerrariLogo";

        bool _built;

        public void EnsureUi()
        {
            if (_built) return;
            _built = true;

            var root = transform as RectTransform;
            if (!root) return;

            var bg = GetComponent<Image>() ?? gameObject.AddComponent<Image>();
            bg.color = new Color(0.02f, 0.02f, 0.025f, 0.92f);
            bg.raycastTarget = false;

            var sprite = LoadLogoSprite();
            if (sprite)
            {
                var logoGo = new GameObject("FerrariLogo", typeof(RectTransform), typeof(Image));
                logoGo.transform.SetParent(transform, false);
                var logoRt = logoGo.GetComponent<RectTransform>();
                logoRt.anchorMin = Vector2.zero;
                logoRt.anchorMax = Vector2.one;
                logoRt.offsetMin = Vector2.zero;
                logoRt.offsetMax = Vector2.zero;

                var logo = logoGo.GetComponent<Image>();
                logo.sprite = sprite;
                logo.preserveAspect = true;
                logo.raycastTarget = false;
                return;
            }

            var shieldGo = new GameObject("FallbackShield", typeof(RectTransform), typeof(FerrariShieldGraphic));
            shieldGo.transform.SetParent(transform, false);
            var shieldRt = shieldGo.GetComponent<RectTransform>();
            shieldRt.anchorMin = new Vector2(0.12f, 0.26f);
            shieldRt.anchorMax = new Vector2(0.88f, 0.98f);
            shieldRt.offsetMin = Vector2.zero;
            shieldRt.offsetMax = Vector2.zero;
            shieldGo.GetComponent<FerrariShieldGraphic>().raycastTarget = false;

            var initials = CreateText(transform, "FerrariInitials", "S F", 30f, Color.black, FontStyles.Bold);
            var initialsRt = initials.rectTransform;
            initialsRt.anchorMin = new Vector2(0.28f, 0.32f);
            initialsRt.anchorMax = new Vector2(0.72f, 0.46f);
            initialsRt.offsetMin = Vector2.zero;
            initialsRt.offsetMax = Vector2.zero;

            var brand = CreateText(transform, "FerrariText", "Ferrari", 34f, Color.white, FontStyles.Bold);
            var brandRt = brand.rectTransform;
            brandRt.anchorMin = new Vector2(0f, 0.03f);
            brandRt.anchorMax = new Vector2(1f, 0.23f);
            brandRt.offsetMin = Vector2.zero;
            brandRt.offsetMax = Vector2.zero;
        }

        Sprite LoadLogoSprite()
        {
            var sprite = Resources.Load<Sprite>(logoResourcePath);
            if (sprite) return sprite;

            var texture = Resources.Load<Texture2D>(logoResourcePath);
            if (!texture) return null;

            return Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
        }

        static TMP_Text CreateText(Transform parent, string name, string value, float size, Color color, FontStyles style)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }
    }

    public class FerrariShieldGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var rect = GetPixelAdjustedRect();

            AddPolygon(vh, Shield(rect, 0f), Color.black);
            AddPolygon(vh, Shield(rect, 0.055f), new Color(1f, 0.9f, 0.06f, 1f));

            AddRect(vh, RectN(rect, 0.16f, 0.86f, 0.84f, 0.97f), Color.black);
            AddRect(vh, RectN(rect, 0.18f, 0.935f, 0.82f, 0.965f), new Color(0f, 0.55f, 0.28f, 1f));
            AddRect(vh, RectN(rect, 0.18f, 0.905f, 0.82f, 0.935f), Color.white);
            AddRect(vh, RectN(rect, 0.18f, 0.875f, 0.82f, 0.905f), new Color(0.831f, 0f, 0f, 1f));
        }

        static Vector2[] Shield(Rect r, float inset)
        {
            float l = Mathf.Lerp(r.xMin, r.xMax, 0.11f + inset);
            float rr = Mathf.Lerp(r.xMin, r.xMax, 0.89f - inset);
            float top = Mathf.Lerp(r.yMin, r.yMax, 0.98f - inset);
            float shoulder = Mathf.Lerp(r.yMin, r.yMax, 0.72f - inset * 0.35f);
            float lower = Mathf.Lerp(r.yMin, r.yMax, 0.22f + inset);
            float bottom = Mathf.Lerp(r.yMin, r.yMax, 0.02f + inset);
            float cx = r.center.x;

            return new[]
            {
                new Vector2(l, top),
                new Vector2(rr, top),
                new Vector2(Mathf.Lerp(r.xMin, r.xMax, 0.92f - inset), shoulder),
                new Vector2(Mathf.Lerp(r.xMin, r.xMax, 0.78f - inset), lower),
                new Vector2(cx, bottom),
                new Vector2(Mathf.Lerp(r.xMin, r.xMax, 0.22f + inset), lower),
                new Vector2(Mathf.Lerp(r.xMin, r.xMax, 0.08f + inset), shoulder),
            };
        }

        static Rect RectN(Rect r, float x0, float y0, float x1, float y1)
        {
            return Rect.MinMaxRect(
                Mathf.Lerp(r.xMin, r.xMax, x0),
                Mathf.Lerp(r.yMin, r.yMax, y0),
                Mathf.Lerp(r.xMin, r.xMax, x1),
                Mathf.Lerp(r.yMin, r.yMax, y1));
        }

        static void AddPolygon(VertexHelper vh, Vector2[] points, Color color)
        {
            int start = vh.currentVertCount;
            for (int i = 0; i < points.Length; i++)
                vh.AddVert(points[i], color, Vector2.zero);

            for (int i = 1; i < points.Length - 1; i++)
                vh.AddTriangle(start, start + i, start + i + 1);
        }

        static void AddRect(VertexHelper vh, Rect r, Color color)
        {
            int start = vh.currentVertCount;
            vh.AddVert(new Vector2(r.xMin, r.yMin), color, Vector2.zero);
            vh.AddVert(new Vector2(r.xMin, r.yMax), color, Vector2.zero);
            vh.AddVert(new Vector2(r.xMax, r.yMax), color, Vector2.zero);
            vh.AddVert(new Vector2(r.xMax, r.yMin), color, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }

    [DisallowMultipleComponent]
    public class BrandClockController : MonoBehaviour
    {
        [SerializeField] string timeFormat = "HH:mm";
        [SerializeField] ThemeApplier.Slot backgroundSlot = ThemeApplier.Slot.GaugeBackground;
        [SerializeField] ThemeApplier.Slot textSlot = ThemeApplier.Slot.PrimaryText;
        [SerializeField] TMP_Text clockText;

        Image _background;
        ThemeApplier _backgroundTheme;
        ThemeApplier _textTheme;
        float _nextUpdate;

        void Awake() => EnsureUi();

        void OnEnable()
        {
            EnsureUi();
            UpdateClock(force: true);
        }

        void Update()
        {
            if (Time.unscaledTime < _nextUpdate) return;
            UpdateClock(force: true);
        }

        public void EnsureUi()
        {
            var root = transform as RectTransform;
            if (!root) return;

            _background = GetComponent<Image>();
            if (!_background) _background = gameObject.AddComponent<Image>();
            _background.raycastTarget = false;

            _backgroundTheme = GetComponent<ThemeApplier>();
            if (!_backgroundTheme) _backgroundTheme = gameObject.AddComponent<ThemeApplier>();
            _backgroundTheme.ColorSlot = backgroundSlot;
            _backgroundTheme.imageTarget = _background;
            _backgroundTheme.tmpTextTarget = null;
            _backgroundTheme.genericGraphic = null;
            ApplyTheme(_backgroundTheme);

            clockText = clockText ? clockText : transform.Find("ClockText")?.GetComponent<TMP_Text>();
            if (!clockText)
            {
                var textGo = new GameObject("ClockText", typeof(RectTransform));
                textGo.transform.SetParent(transform, false);
                clockText = textGo.AddComponent<TextMeshProUGUI>();
            }

            var textRt = clockText.rectTransform;
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;

            clockText.alignment = TextAlignmentOptions.Center;
            clockText.fontSize = 70f;
            clockText.fontStyle = FontStyles.Bold;
            clockText.textWrappingMode = TextWrappingModes.NoWrap;
            clockText.raycastTarget = false;

            _textTheme = clockText.GetComponent<ThemeApplier>();
            if (!_textTheme) _textTheme = clockText.gameObject.AddComponent<ThemeApplier>();
            _textTheme.ColorSlot = textSlot;
            _textTheme.imageTarget = null;
            _textTheme.tmpTextTarget = clockText;
            _textTheme.genericGraphic = null;
            ApplyTheme(_textTheme);

            UpdateClock(force: true);
        }

        void UpdateClock(bool force)
        {
            if (!clockText) return;
            clockText.text = System.DateTime.Now.ToString(timeFormat);
            _nextUpdate = Time.unscaledTime + 1f;
        }

        static void ApplyTheme(ThemeApplier applier)
        {
            if (!applier) return;
            if (Locator.TryResolve<IThemeService>(out var theme) && theme.Current)
                applier.Apply(theme.Current);
        }
    }

    [DisallowMultipleComponent]
    public class EscOffAlertController : MonoBehaviour
    {
        [Header("Content")]
        [SerializeField] string title = "ESC OFF";
        [SerializeField] string message = "Controlli elettronici del veicolo disattivati. Guidare con attenzione.";

        [Header("Timing")]
        [SerializeField] float fadeInSeconds = 0.18f;
        [SerializeField] float visibleSeconds = 3.5f;
        [SerializeField] float fadeOutSeconds = 0.85f;

        [Header("Layout")]
        [SerializeField] Vector2 size = new Vector2(980f, 140f);
        [SerializeField] Vector2 anchoredPosition = new Vector2(0f, -205f);

        CanvasGroup _group;
        RectTransform _panel;
        IBroadcaster _bus;
        bool _subscribed;
        Coroutine _fadeCo;

        void Awake()
        {
            EnsureUi(GetComponent<Canvas>()?.transform as RectTransform);
            TrySubscribe();
        }

        void OnEnable() => TrySubscribe();

        void OnDisable()
        {
            if (_bus != null && _subscribed)
            {
                _bus.Remove<TerrainModeChanged>(OnModeChanged);
                _subscribed = false;
            }
        }

        void Update()
        {
            if (!_subscribed) TrySubscribe();
        }

        public void EnsureUi(RectTransform parent)
        {
            if (_panel != null) return;

            parent ??= GetComponent<Canvas>()?.transform as RectTransform;
            if (!parent) return;

            var panelGo = new GameObject("EscOffAlert", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            panelGo.transform.SetParent(parent, false);
            _panel = panelGo.GetComponent<RectTransform>();
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 1f);
            _panel.pivot = new Vector2(0.5f, 1f);
            _panel.sizeDelta = size;
            _panel.anchoredPosition = anchoredPosition;
            _panel.SetAsLastSibling();

            _group = panelGo.GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;

            var bg = panelGo.GetComponent<Image>();
            bg.color = new Color(0.02f, 0.02f, 0.025f, 0.95f);
            bg.raycastTarget = false;

            var accentGo = new GameObject("AccentBar", typeof(RectTransform), typeof(Image));
            accentGo.transform.SetParent(panelGo.transform, false);
            var accentRt = accentGo.GetComponent<RectTransform>();
            accentRt.anchorMin = new Vector2(0f, 0f);
            accentRt.anchorMax = new Vector2(0f, 1f);
            accentRt.pivot = new Vector2(0f, 0.5f);
            accentRt.sizeDelta = new Vector2(12f, 0f);
            accentRt.anchoredPosition = Vector2.zero;

            var accent = accentGo.GetComponent<Image>();
            accent.color = new Color(0.831f, 0f, 0f, 1f);
            accent.raycastTarget = false;

            var titleText = CreateText(panelGo.transform, "Title", title, 42f, FontStyles.Bold, TextAlignmentOptions.Left);
            var titleRt = titleText.rectTransform;
            titleRt.anchorMin = new Vector2(0f, 0.52f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.offsetMin = new Vector2(44f, 0f);
            titleRt.offsetMax = new Vector2(-32f, -14f);
            titleText.color = Color.white;

            var messageText = CreateText(panelGo.transform, "Message", message, 26f, FontStyles.Normal, TextAlignmentOptions.Left);
            var messageRt = messageText.rectTransform;
            messageRt.anchorMin = new Vector2(0f, 0f);
            messageRt.anchorMax = new Vector2(1f, 0.55f);
            messageRt.offsetMin = new Vector2(44f, 16f);
            messageRt.offsetMax = new Vector2(-32f, 0f);
            messageText.color = new Color(0.94f, 0.94f, 0.90f, 1f);

            panelGo.SetActive(false);
        }

        TMP_Text CreateText(Transform parent, string name, string value, float fontSize, FontStyles style, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.raycastTarget = false;
            return text;
        }

        void TrySubscribe()
        {
            if (_bus == null) Locator.TryResolve(out _bus);
            if (_bus == null || _subscribed) return;

            _bus.Add<TerrainModeChanged>(OnModeChanged);
            _subscribed = true;
        }

        void OnModeChanged(TerrainModeChanged e)
        {
            if (!IsEscOffMode(e.mode)) return;
            Show();
        }

        bool IsEscOffMode(TerrainModeSO mode)
        {
            if (!mode) return false;
            if (!mode.escEnabled) return true;
            return !string.IsNullOrEmpty(mode.modeName)
                && mode.modeName.IndexOf("ESC OFF", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        void Show()
        {
            EnsureUi(GetComponent<Canvas>()?.transform as RectTransform);
            if (_panel == null || _group == null) return;

            _panel.SetAsLastSibling();
            if (_fadeCo != null) StopCoroutine(_fadeCo);
            _fadeCo = StartCoroutine(FadeRoutine());
        }

        System.Collections.IEnumerator FadeRoutine()
        {
            _panel.gameObject.SetActive(true);
            yield return FadeTo(1f, fadeInSeconds);
            yield return new WaitForSecondsRealtime(Mathf.Max(0f, visibleSeconds));
            yield return FadeTo(0f, fadeOutSeconds);
            _panel.gameObject.SetActive(false);
        }

        System.Collections.IEnumerator FadeTo(float target, float seconds)
        {
            float start = _group.alpha;
            if (seconds <= 0f)
            {
                _group.alpha = target;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / seconds);
                _group.alpha = Mathf.Lerp(start, target, t);
                yield return null;
            }
            _group.alpha = target;
        }
    }

    [DisallowMultipleComponent]
    public class TractionLossAlertController : MonoBehaviour
    {
        [SerializeField] float visibleSeconds = 2.2f;
        [SerializeField] float cooldownSeconds = 1.5f;
        [SerializeField] Vector2 size = new Vector2(700f, 108f);
        [SerializeField] Vector2 anchoredPosition = new Vector2(0f, -350f);

        RectTransform _panel;
        CanvasGroup _group;
        Image _background;
        Image _accent;
        IBroadcaster _bus;
        Coroutine _routine;
        bool _subscribed;
        bool _lossActive;
        float _intensity;
        float _nextAllowedTime;

        void Awake()
        {
            EnsureUi(GetComponent<Canvas>()?.transform as RectTransform);
            TrySubscribe();
        }

        void OnEnable() => TrySubscribe();

        void OnDisable()
        {
            if (_bus != null && _subscribed)
            {
                _bus.Remove<OnTractionLossChanged>(OnTractionLoss);
                _subscribed = false;
            }
        }

        void Update()
        {
            if (!_subscribed) TrySubscribe();
            if (!_panel || !_panel.gameObject.activeSelf) return;

            float pulse = 0.72f + Mathf.PingPong(Time.unscaledTime * 2.8f, 0.28f);
            float strength = Mathf.Lerp(0.45f, 1f, _intensity);
            _background.color = new Color(0.10f, 0.025f, 0.015f, pulse * 0.96f);
            _accent.color = Color.Lerp(
                new Color(1f, 0.62f, 0f, 1f),
                new Color(0.9f, 0.02f, 0.01f, 1f),
                strength);
        }

        public void EnsureUi(RectTransform parent)
        {
            if (_panel) return;

            parent ??= GetComponent<Canvas>()?.transform as RectTransform;
            if (!parent) return;

            var panelGo = new GameObject("TractionLossAlert", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            panelGo.transform.SetParent(parent, false);
            _panel = panelGo.GetComponent<RectTransform>();
            _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 1f);
            _panel.pivot = new Vector2(0.5f, 1f);
            _panel.sizeDelta = size;
            _panel.anchoredPosition = anchoredPosition;
            _panel.SetAsLastSibling();

            _group = panelGo.GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;

            _background = panelGo.GetComponent<Image>();
            _background.raycastTarget = false;

            var accentGo = new GameObject("AccentBar", typeof(RectTransform), typeof(Image));
            accentGo.transform.SetParent(panelGo.transform, false);
            var accentRt = accentGo.GetComponent<RectTransform>();
            accentRt.anchorMin = new Vector2(0f, 0f);
            accentRt.anchorMax = new Vector2(0f, 1f);
            accentRt.pivot = new Vector2(0f, 0.5f);
            accentRt.sizeDelta = new Vector2(12f, 0f);
            accentRt.anchoredPosition = Vector2.zero;
            _accent = accentGo.GetComponent<Image>();
            _accent.raycastTarget = false;

            var title = CreateText(panelGo.transform, "Title", "TRACTION LOSS", 34f, FontStyles.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 0.48f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.offsetMin = new Vector2(38f, 0f);
            title.rectTransform.offsetMax = new Vector2(-24f, -10f);

            var message = CreateText(panelGo.transform, "Message", "Perdita di aderenza. Ridurre l'acceleratore.", 22f, FontStyles.Normal);
            message.rectTransform.anchorMin = new Vector2(0f, 0f);
            message.rectTransform.anchorMax = new Vector2(1f, 0.52f);
            message.rectTransform.offsetMin = new Vector2(38f, 12f);
            message.rectTransform.offsetMax = new Vector2(-24f, 0f);
            message.color = new Color(0.96f, 0.93f, 0.86f, 1f);

            panelGo.SetActive(false);
        }

        TextMeshProUGUI CreateText(Transform parent, string objectName, string value, float fontSize, FontStyles style)
        {
            var go = new GameObject(objectName, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = TextAlignmentOptions.Left;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        void TrySubscribe()
        {
            if (_bus == null) Locator.TryResolve(out _bus);
            if (_bus == null || _subscribed) return;

            _bus.Add<OnTractionLossChanged>(OnTractionLoss);
            _subscribed = true;
        }

        void OnTractionLoss(OnTractionLossChanged e)
        {
            _intensity = e.intensity;
            bool started = e.active && !_lossActive;
            _lossActive = e.active;

            if (started && Time.unscaledTime >= _nextAllowedTime)
                Show();
        }

        void Show()
        {
            EnsureUi(GetComponent<Canvas>()?.transform as RectTransform);
            if (!_panel || !_group) return;

            _nextAllowedTime = Time.unscaledTime + cooldownSeconds;
            _panel.SetAsLastSibling();
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(ShowRoutine());
        }

        System.Collections.IEnumerator ShowRoutine()
        {
            _panel.gameObject.SetActive(true);
            _group.alpha = 1f;
            yield return new WaitForSecondsRealtime(Mathf.Max(0.1f, visibleSeconds));

            float elapsed = 0f;
            const float fadeSeconds = 0.45f;
            while (elapsed < fadeSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                _group.alpha = 1f - Mathf.Clamp01(elapsed / fadeSeconds);
                yield return null;
            }

            _group.alpha = 0f;
            _panel.gameObject.SetActive(false);
            _routine = null;
        }
    }
}
