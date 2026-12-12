using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace LFLibrary
{
    public sealed class UIFactory : IDisposable
    {
        // Pale crystal palette: cool ink over translucent white-blue glass.
        public readonly Color TextColor = new Color(.075f, .09f, .12f);
        public readonly Color Muted = new Color(.29f, .36f, .46f);
        public Color Accent { get; private set; }
        public readonly Color Surface = new Color(.98f, .99f, 1f, .95f);
        public readonly Color Background = new Color(.91f, .94f, .99f, 1f);
        public readonly Color ContentSurface = new Color(.98f, .99f, 1f, .30f);
        public readonly Color Stroke = new Color(.49f, .61f, .80f, .45f);
        public Font Font;
        private Font iconFont;
        private Sprite rounded;
        private Texture2D roundedTexture;
        private bool ownsFont;
        private readonly List<Font> descriptionFonts = new List<Font>();
        private readonly HashSet<string> triedDescriptionFonts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Font gameFont;

        public UIFactory(Font fallback, Color accent)
        {
            Accent = accent;
            gameFont = fallback;
            try
            {
                Font = UnityEngine.Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI", "Arial" }, 36);
                ownsFont = Font != null;
            }
            catch { Font = fallback; }
            // Icon font failure must not discard the successfully created CJK text font.
            try { iconFont = UnityEngine.Font.CreateDynamicFontFromOSFont(new[] { "Segoe Fluent Icons", "Segoe MDL2 Assets" }, 20); }
            catch { iconFont = null; }
            if (!Font) Font = fallback;
            if (!Font) Font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // Rounded-rect SDF with a 1px anti-aliased edge. The previous ramp spread the
            // alpha across the whole corner, so it read as a blurry square, not a round one.
            const int size = 64;
            const float radius = 10f;
            roundedTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            float half = size * .5f;
            float inner = half - radius;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + .5f - half) - inner);
                    float dy = Mathf.Max(0f, Mathf.Abs(y + .5f - half) - inner);
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    pixels[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(radius - distance + .5f));
                }
            roundedTexture.SetPixels(pixels);
            roundedTexture.Apply(false, true);
            rounded = Sprite.Create(roundedTexture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0,
                SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12));
        }

        public void SetAccent(Color color) { Accent = color; }

        public void SetDescriptionText(Text label, string text)
        {
            // Select by actual glyph coverage, independently of the interface language.
            // Keep fonts alive across selections; never destroy a borrowed game font.
            text = text ?? "";
            var characters = new HashSet<char>();
            foreach (char c in text)
                if (!char.IsWhiteSpace(c) && !char.IsControl(c) && !char.IsSurrogate(c)) characters.Add(c);
            Font best = Font;
            int coverage = GlyphCoverage(best, characters);
            foreach (var font in descriptionFonts)
            {
                int score = GlyphCoverage(font, characters);
                if (score > coverage) { best = font; coverage = score; }
            }
            if (coverage < characters.Count && gameFont)
            {
                int score = GlyphCoverage(gameFont, characters);
                if (score > coverage) { best = gameFont; coverage = score; }
            }
            if (coverage < characters.Count)
            {
                string[] families = { "Microsoft YaHei UI", "Microsoft YaHei", "SimSun", "Microsoft JhengHei", "Yu Gothic", "Meiryo", "Malgun Gothic", "Noto Sans CJK SC" };
                foreach (string family in families)
                {
                    if (!triedDescriptionFonts.Add(family)) continue;
                    Font candidate = null;
                    try { candidate = UnityEngine.Font.CreateDynamicFontFromOSFont(family, label.fontSize); }
                    catch { }
                    if (!candidate) continue;
                    descriptionFonts.Add(candidate);
                    int score = GlyphCoverage(candidate, characters);
                    if (score > coverage) { best = candidate; coverage = score; }
                    if (coverage == characters.Count) break;
                }
            }
            label.font = best;
            label.supportRichText = false;
            label.text = text;
            if (best && best.dynamic) best.RequestCharactersInTexture(text, label.fontSize, label.fontStyle);
            label.SetAllDirty();
        }

        private static int GlyphCoverage(Font font, HashSet<char> characters)
        {
            if (!font) return 0;
            int count = 0;
            foreach (char c in characters) if (font.HasCharacter(c)) count++;
            return count;
        }

        public Scrollbar VerticalScrollbar(Transform parent)
        {
            var track = GlassPanel("Scrollbar", parent, new Color(.87f, .92f, .97f, .65f), 2f);
            var bar = track.gameObject.AddComponent<Scrollbar>();
            track.gameObject.AddComponent<ThemeRole>().Kind = ThemeRole.Scrollbar;
            var handle = GlassPanel("Handle", bar.transform, Color.white, 2f);
            Stretch(handle.rectTransform);
            bar.handleRect = handle.rectTransform; bar.targetGraphic = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            track.rectTransform.anchorMin = new Vector2(1, 0); track.rectTransform.anchorMax = Vector2.one;
            track.rectTransform.pivot = Vector2.one;
            track.rectTransform.offsetMin = new Vector2(-8, 0); track.rectTransform.offsetMax = Vector2.zero;
            ApplyRole(track.GetComponent<ThemeRole>());
            return bar;
        }

        public void ApplyTheme(Transform root)
        {
            foreach (var role in root.GetComponentsInChildren<ThemeRole>(true))
                ApplyRole(role);
            foreach (var line in root.GetComponentsInChildren<InputFocusLine>(true)) line.SetAccent(Accent);
        }

        public void ApplyRole(ThemeRole role)
        {
            var graphic = role.GetComponent<Graphic>();
            var selectable = role.GetComponent<Selectable>();
            if (selectable && selectable.targetGraphic) selectable.targetGraphic.color = Color.white;
            if (role.Kind == ThemeRole.Accent && graphic) graphic.color = Accent;
            else if (role.Kind == ThemeRole.Surface && graphic) graphic.color = ContentSurface;
            else if (role.Kind == ThemeRole.PrimaryButton && selectable)
            {
                SetStates(selectable, new Color(Accent.r, Accent.g, Accent.b, .90f),
                    Color.Lerp(Accent, Color.white, .18f), Color.Lerp(Accent, Color.black, .24f));
                var label = selectable.GetComponentInChildren<Text>(true);
                if (label) label.color = Accent.r * .299f + Accent.g * .587f + Accent.b * .114f > .58f
                    ? new Color(.04f, .05f, .06f) : Color.white;
            }
            else if (role.Kind == ThemeRole.Scrollbar && selectable)
                SetStates(selectable, Color.Lerp(Surface, Accent, .68f), Color.Lerp(Accent, Color.white, .18f), Accent);
            else if (role.Kind == ThemeRole.Input && selectable)
            {
                SetStates(selectable, new Color(.98f, .99f, 1f, .72f), Color.Lerp(Surface, Accent, .12f),
                    new Color(.78f, .84f, .94f, .80f));
                var input = selectable as InputField;
                if (input) input.selectionColor = new Color(Accent.r, Accent.g, Accent.b, .38f);
            }
            else if (role.Kind == ThemeRole.Card && selectable)
            {
                var paper = new Color(.97f, .985f, 1f, .82f);
                SetStates(selectable, role.Selected ? Color.Lerp(Color.white, Accent, .19f) : paper,
                    Color.Lerp(Color.white, Accent, .11f), Color.Lerp(Color.white, Accent, .26f));
            }
            else if (selectable && (role.Kind == ThemeRole.Button || role.Kind == ThemeRole.Navigation))
                SetStates(selectable, role.Selected ? Color.Lerp(Surface, Accent, .20f) : Surface,
                    Color.Lerp(Surface, Accent, .16f), Color.Lerp(Surface, Accent, .32f));
        }

        public RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            return rt;
        }
        public static void Place(RectTransform rt, float x, float y, float w, float h)
        { rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h); }
        public static void Stretch(RectTransform rt, float left = 0, float top = 0, float right = 0, float bottom = 0)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
        }

        public Image Panel(string name, Transform parent, Color color, bool corners = true)
        {
            var rt = Rect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            if (name == "Indicator" || name == "SelectionIndicator" || name == "Underline")
                image.gameObject.AddComponent<ThemeRole>().Kind = ThemeRole.Accent;
            else if (name == "Detail" || name == "ContentBackground" || name == "TrackPreviewPanel" || name == "SettingsCard")
                image.gameObject.AddComponent<ThemeRole>().Kind = ThemeRole.Surface;
            if (corners) { image.sprite = rounded; image.type = Image.Type.Sliced; }
            return image;
        }
        public Text Label(string text, Transform parent, int size = 16, Color? color = null)
        {
            var rt = Rect("Text", parent);
            var label = rt.gameObject.AddComponent<Text>();
            label.font = Font; label.fontSize = size; label.color = color ?? TextColor;
            label.resizeTextForBestFit = false;
            label.material = null;
            label.text = text; label.supportRichText = false;
            label.alignment = TextAnchor.MiddleLeft;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            return label;
        }
        internal ChamferedGraphic GlassPanel(string name, Transform parent, Color tint, float cut)
        {
            var graphic = Rect(name, parent).gameObject.AddComponent<ChamferedGraphic>();
            graphic.CornerCut = cut;
            graphic.color = tint;
            return graphic;
        }

        internal ChamferedGraphic ArrowPanel(string name, Transform parent)
        {
            var graphic = Rect(name, parent).gameObject.AddComponent<ChamferedGraphic>();
            graphic.ArrowTip = true;
            return graphic;
        }

        internal Button GlassButton(string text, Transform parent, UnityAction click, bool accent = false)
        {
            return FinishButton(text, GlassPanel(text, parent, Color.white, 9f), click, accent);
        }

        internal Button ReferenceAction(string text, Transform parent, UnityAction click, bool primary)
        {
            var face = Rect(text, parent).gameObject.AddComponent<ChamferedGraphic>();
            var button = face.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            button.onClick.AddListener(click);
            Color normal = primary ? new Color(1, 1, 1, .98f) : new Color(.94f, .96f, .99f, .96f);
            SetStates(button, normal, new Color(.93f, .98f, 1f), new Color(.79f, .87f, .96f));
            var colors = button.colors;
            colors.disabledColor = new Color(.85f, .86f, .89f, .55f);
            button.colors = colors;
            var label = Label(text, face.transform, 32, new Color(.06f, .07f, .08f));
            label.alignment = TextAnchor.MiddleCenter;
            label.fontStyle = FontStyle.Bold;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 15;
            label.resizeTextMaxSize = 32;
            Stretch(label.rectTransform, 35, 5, 35, 5);
            return button;
        }

        public Button Button(string text, Transform parent, UnityAction click, bool accent = false)
        {
            var image = Panel(text, parent, Color.white);
            Outline(image);
            return FinishButton(text, image, click, accent);
        }

        private Button FinishButton(string text, Graphic graphic, UnityAction click, bool accent)
        {
            var button = graphic.gameObject.AddComponent<Button>();
            var role = graphic.gameObject.AddComponent<ThemeRole>();
            role.Kind = accent ? ThemeRole.PrimaryButton : ThemeRole.Button;
            button.targetGraphic = graphic;
            button.onClick.AddListener(click);
            var label = Label(text, graphic.transform, 14);
            label.alignment = TextAnchor.MiddleCenter;
            Stretch(label.rectTransform, 7, 3, 7, 3);
            ApplyRole(role);
            return button;
        }
        internal InputField GlassInput(string placeholder, Transform parent, UnityAction<string> changed)
        {
            return FinishInput(placeholder, GlassPanel("Input", parent, Color.white, 11f), changed, true);
        }

        public InputField Input(string placeholder, Transform parent, UnityAction<string> changed)
        {
            var image = Panel("Input", parent, Color.white);
            Outline(image);
            return FinishInput(placeholder, image, changed, false);
        }

        private InputField FinishInput(string placeholder, Graphic surface, UnityAction<string> changed, bool glass)
        {
            var field = surface.gameObject.AddComponent<InputField>();
            var role = surface.gameObject.AddComponent<ThemeRole>();
            role.Kind = ThemeRole.Input;
            field.targetGraphic = surface;
            Color idle = glass ? new Color(.51f, .62f, .77f, .46f) : new Color(.58f, .58f, .58f);
            var underline = Panel("Underline", surface.transform, idle, false);
            underline.raycastTarget = false;
            underline.rectTransform.anchorMin = Vector2.zero; underline.rectTransform.anchorMax = new Vector2(1, 0);
            underline.rectTransform.pivot = Vector2.zero;
            float inset = glass ? 16 : 2;
            underline.rectTransform.offsetMin = new Vector2(inset, glass ? 2 : 0);
            var focus = surface.gameObject.AddComponent<InputFocusLine>();
            focus.Field = field; focus.Line = underline; focus.IdleColor = idle;
            focus.SetAccent(Accent);
            var text = Label("", surface.transform, 16);
            Stretch(text.rectTransform, 15, 4, 15, 4);
            field.textComponent = text;
            var prompt = Label(placeholder, surface.transform, 15, Muted);
            Stretch(prompt.rectTransform, 15, 4, 15, 4);
            field.placeholder = prompt;
            field.characterLimit = 160;
            field.onValueChanged.AddListener(changed);
            ApplyRole(role);
            return field;
        }
        public static void SetStates(Selectable selectable, Color normal, Color hover, Color pressed)
        {
            var colors = selectable.colors;
            colors.normalColor = normal; colors.highlightedColor = hover; colors.pressedColor = pressed;
            colors.selectedColor = hover; colors.disabledColor = new Color(.22f, .23f, .24f, .62f);
            colors.colorMultiplier = 1; colors.fadeDuration = .10f;
            selectable.colors = colors;
        }
        public void Outline(Image image)
        {
            var outline = image.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, .16f);
            outline.effectDistance = new Vector2(1f, -1f);
            outline.useGraphicAlpha = false;
        }
        public Text Icon(string glyph, Transform parent, int size = 18)
        {
            var label = Label(glyph, parent, size);
            if (iconFont) label.font = iconFont;
            label.alignment = TextAnchor.MiddleCenter;
            return label;
        }
        // Category filters are text-only: the procedurally drawn icons read as noise and
        // the label alone is clearer at this size.
        public Button TextNavigationItem(string text, Transform parent, UnityAction click)
        {
            var image = GlassPanel(text, parent, Color.white, 9f);
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            image.gameObject.AddComponent<ThemeRole>().Kind = ThemeRole.Navigation;
            SetStates(button, Surface, new Color(.88f, .93f, 1f, .94f), new Color(.77f, .84f, .95f, .98f));
            button.onClick.AddListener(click);
            var indicator = Panel("Indicator", button.transform, Accent);
            Place(indicator.rectTransform, 5, 9, 2, 20); indicator.raycastTarget = false; indicator.gameObject.SetActive(false);
            var label = Label(text, button.transform, 14);
            label.alignment = TextAnchor.MiddleCenter;
            Stretch(label.rectTransform, 8, 3, 8, 3);
            return button;
        }

        // A swatch keeps its own colour; ThemeRole would repaint it on every theme change.
        public Button ColorSwatch(string hex, Transform parent, UnityAction click)
        {
            Color color;
            ColorUtility.TryParseHtmlString(hex, out color);
            var image = GlassPanel("Swatch", parent, Color.white, 7f);
            var outline = image.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = Color.clear;
            outline.effectDistance = new Vector2(1f, -1f);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            if (click != null) button.onClick.AddListener(click);
            SetStates(button, color, Color.Lerp(color, Color.white, .22f), Color.Lerp(color, Color.black, .22f));
            return button;
        }


        public void SelectNavigation(Button button, bool selected)
        {
            var role = button.GetComponent<ThemeRole>();
            role.Selected = selected;
            ApplyRole(role);
            button.transform.Find("Indicator").gameObject.SetActive(selected);
        }
        public void Dispose()
        {
            foreach (var font in descriptionFonts) if (font) UnityEngine.Object.Destroy(font);
            descriptionFonts.Clear(); triedDescriptionFonts.Clear();
            if (rounded) UnityEngine.Object.Destroy(rounded);
            if (roundedTexture) UnityEngine.Object.Destroy(roundedTexture);
            if (ownsFont && Font) UnityEngine.Object.Destroy(Font);
            if (iconFont) UnityEngine.Object.Destroy(iconFont);
        }
    }

    public sealed class InputFocusLine : MonoBehaviour
    {
        public InputField Field;
        public Image Line;
        public Color Accent, IdleColor;
        private bool focused;
        public void SetAccent(Color color)
        {
            Accent = color;
            Refresh();
        }
        private void Refresh()
        {
            if (!Field || !Line) return;
            focused = Field.isFocused;
            Line.color = focused ? Accent : IdleColor;
            Vector2 start = Line.rectTransform.offsetMin;
            Line.rectTransform.offsetMax = new Vector2(-start.x, start.y + (focused ? 2 : 1));
        }
        private void Update()
        {
            if (!Field || !Line || focused == Field.isFocused) return;
            Refresh();
        }
    }

    public sealed class ThemeRole : MonoBehaviour
    {
        public const int Button = 1, PrimaryButton = 2, Navigation = 3, Input = 4,
            Accent = 5, Surface = 6, Card = 7, Scrollbar = 8;
        public int Kind;
        public bool Selected;
    }
}
