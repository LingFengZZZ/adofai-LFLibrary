using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LFLibrary
{
    public sealed class LibraryUI : MonoBehaviour
    {
        private scnCLS scene;
        private UIFactory ui;
        private GameObject root, launcher, settingsRoot;
        private GameObject languageDropdown;
        private Text languageArrow;
        private Text settingsTitle, themeLabel, themeHint;
        private Text summaryTitleText;
        private Button applyThemeButton, doneButton;
        private Toggle iconColorToggle;
        private Text iconColorLabel, iconColorHint, iconColorState;
        private readonly List<Button> languageItems = new List<Button>();
        private CanvasGroup rootGroup;
        private RectTransform shell, stage, mainPanel, content, viewport, filterCard;
        private GameObject filterRoot;
        private Button filterButton;
        private Text filterCloseLabel, filterClearLabel;
        private ScrollRect scroll, descriptionScroll, summaryCredits;
        private RectTransform creditContent;
        private RectTransform descriptionViewport;
        private string descriptionKey, descriptionValue;
        private InputField search, tags, themeInput;
        private Text count, status, description, descriptionHeading, favoriteText, layoutText, sortText, settingsStatus;
        private Text libraryTitle, heroLevelTitle, selectedMapper, selectedArtist, heroSource;
        private Graphic seizurePanel;
        private Button play, favorite, folderButton, languageButton, settingsButton, refreshButton, quitButton, originalButton;
        private ChartIcon detailIcon;
        private RawImage selectedSongPreview;
        private RawImage iconOffPreview, iconOnPreview;
        private Text iconOffCaption, iconOnCaption;
        private Texture2D iconOffTexture, iconOnTexture, crystalTexture;
        private Text seizureText, languageLabel, modalStats, summaryCloseLabel;
        private RectTransform summaryCard, previewSlot, settingsCard, themeOptions, languageOptions;
        private Button summaryButton;
        private GameObject summaryRoot;
        private ColorTrackIcons trackIcons;
        private readonly DescriptionCache descriptions = new DescriptionCache();
        private PreviewImageCache previews;
        private Coroutine capture;
        private readonly List<Card> pool = new List<Card>();
        private readonly CarouselMotion carousel = new CarouselMotion();
        private readonly ReferenceCard[] referenceCards = new ReferenceCard[ReferenceLayout.SlotCount + 1];
        private CarouselTrack carouselTrack;
        private bool CarouselMoving { get { return !Main.Settings.Grid && carousel.Moving; } }
        private readonly List<Button> navigationItems = new List<Button>();
        private List<LevelRecord> all = new List<LevelRecord>(), filtered = new List<LevelRecord>();
        private LevelRecord selected;
        private LibrarySource source;
        private bool dirty = true, queryDirty = true, userClosed, wasLibrary, wasBusy, settingTags;
        private int knownCount = -1, columns, firstVisible = -1, lastVisible = -1;
        private float nextPoll, queryAt, lastWidth, lastHeight, stride;
        private string folderFilter;
        private GameObject ownedEventSystem;
        private RangeSlider difficultyRange;
        private Text difficultyValue, launchButtonText;
        private RawImage wallpaperImage;
        private Texture2D wallpaperTexture, wallpaperBlur;
        private Rect wallpaperUv = new Rect(0, 0, 1, 1);
        private readonly List<RawImage> glassBlurs = new List<RawImage>();
        private readonly List<RectTransform> glassTargets = new List<RectTransform>();
        private Text backgroundButtonText;
        private GameObject themeDropdown;
        private Graphic themeColorPreview;
        private Text themeColorText, themeArrow;
        private readonly List<Button> themeSwatches = new List<Button>();
        private Graphic pickerPreview;
        private Text pickerHexText, pickerBrightnessLabel;
        private Button pickerApplyButton;
        private ColorWheelControl colorWheel;
        private Texture2D colorWheelTexture;
        private ColorChannelSlider channelR, channelG, channelB, channelV;
        private Text channelRValue, channelGValue, channelBValue, channelVValue;
        private float pickerHue, pickerSaturation, pickerValue = 1f;
        private bool updatingPicker;
        private static readonly string[] ThemeColors =
        {
            "#61B7E8", "#4DD6A3", "#9B8CFF", "#E6AE62", "#4FC3F7", "#7986CB",
            "#BA68C8", "#F06292", "#E57373", "#FFB74D", "#AED581", "#90A4AE",
            "#FF8A65", "#FFD54F", "#81C784", "#4DB6AC", "#64B5F6", "#9575CD",
            "#F48FB1", "#A1887F", "#DCE775", "#4DD0E1", "#FF7043", "#C0CA33",
            "#7E57C2", "#26A69A", "#EF5350", "#FFA726", "#66BB6A", "#29B6F6"
        };
        public bool IsOpen { get; private set; }
        public int InputCooldownFrame { get; private set; }

        public void Initialize(scnCLS value)
        {
            scene = value;
            ui = new UIFactory(scene.portalName ? scene.portalName.font : null, Settings.ParseThemeColor(Main.Settings.ThemeHex));
            trackIcons = new ColorTrackIcons(scene);
            previews = new PreviewImageCache();
            StatsTracker.Begin(null);
            crystalTexture = LoadEmbeddedTexture("LFLibrary.crystal-stage.jpg", true);
            Build();
            ApplyWallpaper();
            root.SetActive(false); launcher.SetActive(false);
            if (!EventSystem.current)
                ownedEventSystem = new GameObject("LFLibrary.EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private GameObject MakeCanvas(string name, int order)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            // Must be a ROOT canvas: the scnCLS object may live below a world-space
            // Canvas/scaled transform. A child canvas ignores its own CanvasScaler.
            // Owned by LibraryUI and destroyed on scene exit; never DontDestroyOnLoad.
            go.SetActive(false);
            go.transform.SetParent(null, false);
            go.transform.localScale = Vector3.one;
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10000;
            canvas.overrideSorting = true;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1440, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 100;
            scaler.dynamicPixelsPerUnit = 3;
            go.GetComponent<Canvas>().pixelPerfect = true;
            return go;
        }

        private void Build()
        {
            root = MakeCanvas("LFLibrary.UI", 200);
            rootGroup = root.AddComponent<CanvasGroup>(); rootGroup.alpha = 1;
            // Full-screen replacement surface. The original scene remains alive underneath
            // for the original-interface escape path, but is not visible while this is open.
            var border = ui.Panel("WindowBorder", root.transform, ui.Background, false);
            shell = border.rectTransform;
            shell.anchorMin = Vector2.zero;
            shell.anchorMax = Vector2.one;
            shell.pivot = new Vector2(.5f, .5f);
            shell.offsetMin = Vector2.zero;
            shell.offsetMax = Vector2.zero;
            // The crystal image is confined to the hero pane; list stays bright and readable.
            wallpaperImage = ui.Rect("Wallpaper", shell).gameObject.AddComponent<RawImage>();
            wallpaperImage.raycastTarget = false;
            UIFactory.Stretch(wallpaperImage.rectTransform);
            wallpaperImage.color = Color.clear;
            stage = ui.Rect("ReferenceStage", shell);
            var art = ui.Rect("CrystalIllustration", stage).gameObject.AddComponent<RawImage>();
            art.texture = crystalTexture;
            art.color = crystalTexture ? Color.white : Color.clear;
            art.raycastTarget = false;
            UIFactory.Stretch(art.rectTransform);

            mainPanel = ui.Rect("LevelSelection", stage);
            var track = ui.Rect("ReferenceCards", mainPanel);
            carouselTrack = track.gameObject.AddComponent<CarouselTrack>();
            carouselTrack.color = Color.clear;
            carouselTrack.canvasRenderer.cullTransparentMesh = false;
            carouselTrack.Wheel = ScrollCarousel;
            for (int i = 0; i < referenceCards.Length; i++)
                referenceCards[i] = new ReferenceCard(ui, track, AimCarousel, PlayReferenceCard);
            BuildGrid();

            status = ui.Label("", stage, 18, ui.Muted);
            filterButton = ui.GlassButton(Localization.Text(Main.Settings.Language, "filters"), stage, OpenFilters);
            settingsButton = CreateToolButton("Settings", false, OpenSettings);
            refreshButton = CreateToolButton("Refresh", true, RefreshLibrary);
            play = ui.ReferenceAction(Localization.Text(Main.Settings.Language, "referencePlay"), stage, Play, true);
            summaryButton = ui.ReferenceAction(Localization.Text(Main.Settings.Language, "summaryButton"), stage, OpenSummary, false);
            seizurePanel = ui.GlassPanel("SeizureWarningPanel", stage, new Color(.56f, .10f, .10f, .98f), 7f);
            seizurePanel.raycastTarget = false;
            seizureText = ui.Label(Localization.Text(Main.Settings.Language, "seizureWarning"), seizurePanel.transform, 20, Color.white);
            seizureText.fontStyle = FontStyle.Bold; seizureText.alignment = TextAnchor.MiddleCenter;
            UIFactory.Stretch(seizureText.rectTransform, 9, 2, 9, 2);
            seizurePanel.gameObject.SetActive(false);

            BuildFilters();
            BuildSummaryPanel();
            BuildSettingsPanel();
            launcher = MakeCanvas("LFLibrary.Launcher", 201);
            var launch = ui.GlassButton(Localization.Text(Main.Settings.Language, "launcherOpen"), launcher.transform, Toggle, true);
            launchButtonText = launch.GetComponentInChildren<Text>();
            var rt = (RectTransform)launch.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 1);
            rt.anchoredPosition = new Vector2(-22, -22); rt.sizeDelta = new Vector2(250, 44);
            columns = 1; stride = 206;
            UpdateDetail();
            foreach (var selectable in root.GetComponentsInChildren<Selectable>(true))
                selectable.navigation = new Navigation { mode = Navigation.Mode.None };
            RefreshTheme();
        }

        private void BuildFilters()
        {
            int language = Main.Settings.Language;
            filterRoot = BuildOverlay("FilterOverlay", CloseFilters);
            filterCard = ui.GlassPanel("FilterCard", filterRoot.transform, new Color(.98f, .99f, 1f, .97f), 24f).rectTransform;
            libraryTitle = ui.Label(Localization.Text(language, "library"), filterCard, 26);
            libraryTitle.fontStyle = FontStyle.Bold;
            count = ui.Label(Localization.Text(language, "loadingIndex"), filterCard, 13, ui.Muted);
            UIFactory.Place(libraryTitle.rectTransform, 26, 20, 666, 42);
            UIFactory.Place(count.rectTransform, 26, 62, 666, 28);
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                var item = ui.TextNavigationItem(Localization.Source(language, (LibrarySource)i), filterCard, () =>
                { source = (LibrarySource)index; folderFilter = null; QueryNow(); });
                UIFactory.Place((RectTransform)item.transform, 26 + 170 * i, 102, 158, 38);
                navigationItems.Add(item);
            }
            search = ui.GlassInput(Localization.Text(language, "search"), filterCard, _ =>
            { queryDirty = true; queryAt = Time.unscaledTime + .18f; });
            search.onEndEdit.AddListener(_ => { if (queryDirty) QueryNow(); });
            var clear = ui.GlassButton(Localization.Text(language, "clear"), filterCard, () => { search.text = ""; QueryNow(); });
            filterClearLabel = clear.GetComponentInChildren<Text>();
            var layout = ui.GlassButton(Localization.Text(language, Main.Settings.Grid ? "grid" : "carousel"), filterCard, () =>
            { Main.Settings.Grid = !Main.Settings.Grid; Layout(); QueryNow(); Save(); });
            layoutText = layout.GetComponentInChildren<Text>();
            var sort = ui.GlassButton(Localization.Text(language, "sortTitle"), filterCard, () =>
            { Main.Settings.Sort = (Main.Settings.Sort + 1) % 5; QueryNow(); Save(); });
            sortText = sort.GetComponentInChildren<Text>();
            difficultyRange = ui.Rect("DifficultyRange", filterCard).gameObject.AddComponent<RangeSlider>();
            difficultyRange.Initialize(ui, Main.Settings.DifficultyMin, Main.Settings.DifficultyMax, OnDifficultyChanged, OnDifficultyCommitted);
            difficultyValue = ui.Label("", filterCard, 14, ui.Muted);
            difficultyValue.alignment = TextAnchor.MiddleRight;
            originalButton = ui.GlassButton(Localization.Text(language, "original"), filterCard, Close);
            quitButton = ui.GlassButton(Localization.Text(language, "backCustom"), filterCard, () => { Close(); scene.QuitPortal(); });
            var done = ui.GlassButton(Localization.Text(language, "done"), filterCard, CloseFilters, true);
            filterCloseLabel = done.GetComponentInChildren<Text>();
            UIFactory.Place((RectTransform)search.transform, 26, 154, 558, 42);
            UIFactory.Place((RectTransform)clear.transform, 596, 154, 96, 42);
            UIFactory.Place((RectTransform)layout.transform, 26, 210, 166, 38);
            UIFactory.Place((RectTransform)sort.transform, 202, 210, 225, 38);
            UIFactory.Place((RectTransform)difficultyRange.transform, 33, 277, 450, 20);
            UIFactory.Place(difficultyValue.rectTransform, 500, 270, 192, 34);
            UIFactory.Place((RectTransform)originalButton.transform, 26, 336, 150, 40);
            UIFactory.Place((RectTransform)quitButton.transform, 188, 336, 220, 40);
            UIFactory.Place((RectTransform)done.transform, 542, 336, 150, 40);
            filterRoot.SetActive(false);
        }

        private GameObject BuildOverlay(string name, UnityEngine.Events.UnityAction close)
        {
            var overlay = ui.Panel(name, shell, new Color(.11f, .16f, .25f, .30f), false);
            UIFactory.Stretch(overlay.rectTransform);
            var backdrop = ui.Panel("Dismiss", overlay.transform, Color.clear, false);
            UIFactory.Stretch(backdrop.rectTransform);
            var dismiss = backdrop.gameObject.AddComponent<Button>();
            dismiss.targetGraphic = backdrop;
            dismiss.transition = Selectable.Transition.None;
            dismiss.navigation = new Navigation { mode = Navigation.Mode.None };
            dismiss.onClick.AddListener(close);
            return overlay.gameObject;
        }

        private void OpenFilters()
        {
            filterRoot.SetActive(true);
            filterRoot.transform.SetAsLastSibling();
        }

        private void CloseFilters()
        {
            if (!filterRoot || !filterRoot.activeSelf) return;
            if (search.isFocused) search.DeactivateInputField();
            if (queryDirty) QueryNow();
            filterRoot.SetActive(false);
        }

        private void BuildGrid()
        {
            scroll = ui.Rect("Scroll", mainPanel).gameObject.AddComponent<ScrollRect>();
            viewport = ui.Rect("Viewport", scroll.transform);
            UIFactory.Stretch(viewport); viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>(); hit.color = Color.clear;
            content = ui.Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0, 1);
            scroll.content = content; scroll.viewport = viewport; scroll.horizontal = false;
            scroll.vertical = true; scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 96; scroll.inertia = true; scroll.decelerationRate = .08f;
            scroll.onValueChanged.AddListener(_ => RefreshVisible());
            scroll.verticalScrollbar = ui.VerticalScrollbar(scroll.transform);
        }

        private Button CreateToolButton(string name, bool refresh, UnityEngine.Events.UnityAction click)
        {
            var button = ui.GlassButton("", stage, click);
            button.name = name;
            var graphic = ui.Rect("Icon", button.transform).gameObject.AddComponent<LibraryActionIcon>();
            graphic.Refresh = refresh;
            graphic.color = ui.TextColor;
            graphic.raycastTarget = false;
            UIFactory.Stretch(graphic.rectTransform);
            return button;
        }

        private void BuildSettingsPanel()
        {
            settingsRoot = BuildOverlay("SettingsOverlay", CloseSettings);
            var card = ui.GlassPanel("SettingsCard", settingsRoot.transform, new Color(.98f, .99f, 1f, .89f), 26f);
            AddGlass(card.rectTransform, card.color, 26f);
            settingsCard = card.rectTransform;
            foreach (float y in new[] { 74f, 264f, 626f })
            {
                var rule = ui.Panel("Separator", settingsCard, ui.Stroke, false);
                rule.raycastTarget = false;
                UIFactory.Place(rule.rectTransform, 28, y, 704, 1);
            }
            settingsTitle = ui.Label(Localization.Text(Main.Settings.Language, "settings"), card.transform, 24); settingsTitle.fontStyle = FontStyle.Bold;
            UIFactory.Place(settingsTitle.rectTransform, 28, 22, 680, 40);
            themeLabel = ui.Label(Localization.Text(Main.Settings.Language, "theme"), card.transform, 14, ui.Muted);
            UIFactory.Place(themeLabel.rectTransform, 34, 91, 328, 28);
            themeInput = ui.GlassInput(Localization.Text(Main.Settings.Language, "themeHexHint"), card.transform, _ => { });
            themeInput.text = Main.Settings.ThemeHex;
            UIFactory.Place(themeInput.GetComponent<RectTransform>(), 34, 127, 214, 40);
            applyThemeButton = ui.GlassButton(Localization.Text(Main.Settings.Language, "applyTheme"), card.transform, ApplyTheme, true);
            UIFactory.Place((RectTransform)applyThemeButton.transform, 260, 127, 116, 40);
            languageLabel = ui.Label(Localization.Text(Main.Settings.Language, "language"), card.transform, 14, ui.Muted);
            UIFactory.Place(languageLabel.rectTransform, 408, 91, 296, 28);
            languageButton = ui.GlassButton(Localization.LanguageName(Main.Settings.Language), card.transform, ToggleLanguageDropdown);
            UIFactory.Place((RectTransform)languageButton.transform, 408, 127, 294, 40);
            var languageText = languageButton.GetComponentInChildren<Text>();
            languageText.alignment = TextAnchor.MiddleLeft;
            UIFactory.Stretch(languageText.rectTransform, 14, 3, 38, 3);
            languageArrow = ui.Label("▾", languageButton.transform, 16);
            UIFactory.Place(languageArrow.rectTransform, 258, 4, 24, 32);
            iconColorLabel = ui.Label(Localization.Text(Main.Settings.Language, "iconColors"), card.transform, 14);
            UIFactory.Place(iconColorLabel.rectTransform, 34, 285, 318, 32);
            var switchSurface = ui.GlassPanel("IconColorSwitch", card.transform, Color.white, 8f);
            UIFactory.Place(switchSurface.rectTransform, 570, 286, 48, 28);
            iconColorToggle = switchSurface.gameObject.AddComponent<Toggle>();
            iconColorToggle.navigation = new Navigation { mode = Navigation.Mode.None };
            iconColorToggle.targetGraphic = switchSurface;
            switchSurface.gameObject.AddComponent<ThemeRole>().Kind = ThemeRole.Button;
            var checkedSurface = ui.GlassPanel("Checked", switchSurface.transform, ui.Accent, 5f);
            checkedSurface.gameObject.AddComponent<ThemeRole>().Kind = ThemeRole.Accent;
            checkedSurface.raycastTarget = false;
            UIFactory.Stretch(checkedSurface.rectTransform, 5, 5, 5, 5);
            iconColorToggle.graphic = checkedSurface;
            iconColorToggle.isOn = Main.Settings.IconColors;
            iconColorToggle.onValueChanged.AddListener(value =>
            {
                Main.Settings.IconColors = value;
                Save();
                RefreshIconColorLabel();
                RefreshIconTextures();
            });
            iconColorState = ui.Label("", card.transform, 14, ui.Muted);
            UIFactory.Place(iconColorState.rectTransform, 632, 286, 70, 28);
            iconColorHint = ui.Label(Localization.Text(Main.Settings.Language, "iconColorsHint"), card.transform, 12, ui.Muted);
            UIFactory.Place(iconColorHint.rectTransform, 34, 326, 668, 42);
            RefreshIconColorLabel();
            // Side-by-side comparison of the icon colour toggle; both shots are embedded.
            iconOffTexture = LoadEmbeddedTexture("LFLibrary.icon-off.png");
            iconOnTexture = LoadEmbeddedTexture("LFLibrary.icon-on.png");
            iconOffPreview = ui.Rect("IconColorOff", card.transform).gameObject.AddComponent<RawImage>();
            iconOffPreview.texture = iconOffTexture;
            iconOffPreview.color = iconOffTexture ? Color.white : Color.clear;
            iconOffPreview.raycastTarget = false;
            UIFactory.Place(iconOffPreview.rectTransform, 82, 376, 246, 216);
            iconOffCaption = ui.Label(Localization.Text(Main.Settings.Language, "off"), card.transform, 12, ui.Muted);
            iconOffCaption.alignment = TextAnchor.MiddleCenter;
            UIFactory.Place(iconOffCaption.rectTransform, 46, 596, 318, 24);
            iconOnPreview = ui.Rect("IconColorOn", card.transform).gameObject.AddComponent<RawImage>();
            iconOnPreview.texture = iconOnTexture;
            iconOnPreview.color = iconOnTexture ? Color.white : Color.clear;
            iconOnPreview.raycastTarget = false;
            UIFactory.Place(iconOnPreview.rectTransform, 431, 376, 248, 216);
            iconOnCaption = ui.Label(Localization.Text(Main.Settings.Language, "on"), card.transform, 12, ui.Muted);
            iconOnCaption.alignment = TextAnchor.MiddleCenter;
            UIFactory.Place(iconOnCaption.rectTransform, 396, 596, 318, 24);
            // The palette lives in a dropdown: it shows the current colour and keeps the
            // card compact while still offering the full set.
            var themeColorButton = ui.GlassButton("", card.transform, ToggleThemeDropdown);
            UIFactory.Place((RectTransform)themeColorButton.transform, 34, 180, 342, 40);
            themeColorPreview = ui.GlassPanel("ThemePreview", themeColorButton.transform, Color.white, 6f);
            UIFactory.Place(themeColorPreview.rectTransform, 14, 7, 24, 24);
            themeColorPreview.raycastTarget = false;
            themeColorText = ui.Label("", themeColorButton.transform, 15);
            UIFactory.Place(themeColorText.rectTransform, 48, 4, 248, 32);
            themeArrow = ui.Label("▾", themeColorButton.transform, 16);
            UIFactory.Place(themeArrow.rectTransform, 309, 4, 22, 32);
            BuildThemeDropdown();
            var backgroundButton = ui.GlassButton("", card.transform, CycleWallpaper);
            UIFactory.Place((RectTransform)backgroundButton.transform, 408, 180, 294, 40);
            backgroundButtonText = backgroundButton.GetComponentInChildren<Text>();
            RefreshBackgroundLabel();
            doneButton = ui.GlassButton(Localization.Text(Main.Settings.Language, "done"), card.transform, CloseSettings, true);
            themeHint = ui.Label(Localization.Text(Main.Settings.Language, "themeHint"), card.transform, 12, ui.Muted);
            UIFactory.Place(themeHint.rectTransform, 34, 227, 668, 28);
            settingsStatus = ui.Label("", card.transform, 12, ui.Muted);
            UIFactory.Place(settingsStatus.rectTransform, 34, 643, 480, 42);
            UIFactory.Place((RectTransform)doneButton.transform, 548, 646, 154, 42);
            settingsRoot.SetActive(false);
        }

        private void OpenSettings()
        {
            settingsRoot.SetActive(true);
            settingsRoot.transform.SetAsLastSibling();
            UpdateGlass();
            themeInput.text = Main.Settings.ThemeHex;
            RefreshLocalizedUi();
        }

        private void CloseSettings() { CloseThemeDropdown("settings"); CloseLanguageDropdown(); if (settingsRoot) settingsRoot.SetActive(false); }

        private void OnDifficultyChanged(int min, int max)
        {
            Main.Settings.DifficultyMin = min;
            Main.Settings.DifficultyMax = max;
            RefreshDifficultyLabel();
            queryDirty = true;
            queryAt = Time.unscaledTime + .18f;
        }

        private void OnDifficultyCommitted() { Save(); }

        private void RefreshDifficultyLabel()
        {
            if (!difficultyValue) return;
            difficultyValue.text = Main.Settings.DifficultyMin <= 0 && Main.Settings.DifficultyMax >= RangeSlider.Maximum
                ? Localization.Text(Main.Settings.Language, "difficultyAll")
                : string.Format(Localization.Text(Main.Settings.Language, "difficultyRange"),
                    Main.Settings.DifficultyMin, Main.Settings.DifficultyMax);
        }

        private void BuildSummaryPanel()
        {
            int language = Main.Settings.Language;
            summaryRoot = BuildOverlay("SummaryOverlay", CloseSummary);
            summaryCard = ui.GlassPanel("SummaryCard", summaryRoot.transform, new Color(.98f, .99f, 1f, .98f), 26f).rectTransform;
            summaryTitleText = ui.Label(Localization.Text(language, "summary"), summaryCard, 24);
            summaryTitleText.fontStyle = FontStyle.Bold;
            UIFactory.Place(summaryTitleText.rectTransform, 28, 18, 704, 42);
            var detailHeader = ui.ArrowPanel("ChartHeader", summaryCard);
            detailHeader.raycastTarget = false;
            UIFactory.Place(detailHeader.rectTransform, 70, 62, 501, 108);
            detailIcon = new ChartIcon(ui, summaryCard);
            detailIcon.Place(28, 62, 106);
            summaryCredits = ui.Rect("ChartCredits", summaryCard).gameObject.AddComponent<ScrollRect>();
            UIFactory.Place((RectTransform)summaryCredits.transform, 147, 65, 374, 78);
            var creditViewport = ui.Rect("Viewport", summaryCredits.transform);
            UIFactory.Stretch(creditViewport, 0, 0, 12, 0);
            creditViewport.gameObject.AddComponent<RectMask2D>();
            var creditHit = creditViewport.gameObject.AddComponent<Image>();
            creditHit.color = Color.clear;
            creditHit.canvasRenderer.cullTransparentMesh = false;
            creditContent = ui.Rect("Credits", creditViewport);
            creditContent.anchorMax = Vector2.one;
            summaryCredits.viewport = creditViewport;
            summaryCredits.content = creditContent;
            summaryCredits.horizontal = false;
            summaryCredits.movementType = ScrollRect.MovementType.Clamped;
            summaryCredits.scrollSensitivity = 42;
            summaryCredits.verticalScrollbar = ui.VerticalScrollbar(summaryCredits.transform);
            summaryCredits.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            heroLevelTitle = ui.Label("", creditContent, 21);
            heroLevelTitle.fontStyle = FontStyle.Bold;
            selectedMapper = ui.Label("", creditContent, 15, ui.Muted);
            selectedArtist = ui.Label("", creditContent, 15, ui.Muted);
            heroSource = ui.Label("", summaryCard, 13, ui.Muted);
            UIFactory.Place(heroSource.rectTransform, 147, 144, 374, 20);
            previewSlot = ui.Rect("PreviewSlot", summaryCard);
            UIFactory.Place(previewSlot, 578, 61, 150, 88);
            selectedSongPreview = ui.Rect("SelectedSongPreview", previewSlot).gameObject.AddComponent<RawImage>();
            selectedSongPreview.raycastTarget = false;
            selectedSongPreview.color = Color.clear;
            modalStats = ui.Label("", summaryCard, 14, ui.Muted);
            UIFactory.Place(modalStats.rectTransform, 28, 178, 704, 50);
            descriptionHeading = ui.Label(Localization.Text(language, "description"), summaryCard, 15);
            descriptionHeading.fontStyle = FontStyle.Bold;
            UIFactory.Place(descriptionHeading.rectTransform, 28, 232, 704, 28);
            descriptionScroll = ui.Rect("DescriptionScroll", summaryCard).gameObject.AddComponent<ScrollRect>();
            UIFactory.Place((RectTransform)descriptionScroll.transform, 28, 267, 704, 284);
            descriptionViewport = ui.Rect("Viewport", descriptionScroll.transform);
            UIFactory.Stretch(descriptionViewport, 0, 0, 12, 0);
            descriptionViewport.gameObject.AddComponent<RectMask2D>();
            descriptionViewport.gameObject.AddComponent<Image>().color = Color.clear;
            description = ui.Label("", descriptionViewport, 16, ui.Muted);
            description.alignment = TextAnchor.UpperLeft;
            description.verticalOverflow = VerticalWrapMode.Overflow;
            description.rectTransform.anchorMin = new Vector2(0, 1);
            description.rectTransform.anchorMax = new Vector2(1, 1);
            descriptionScroll.viewport = descriptionViewport;
            descriptionScroll.content = description.rectTransform;
            descriptionScroll.horizontal = false;
            descriptionScroll.movementType = ScrollRect.MovementType.Clamped;
            descriptionScroll.scrollSensitivity = 64;
            descriptionScroll.verticalScrollbar = ui.VerticalScrollbar(descriptionScroll.transform);
            tags = ui.GlassInput(Localization.Text(language, "tags"), summaryCard, _ => { });
            UIFactory.Place((RectTransform)tags.transform, 28, 569, 704, 38);
            tags.onEndEdit.AddListener(value =>
            {
                if (settingTags || selected == null) return;
                Main.UserData.Get(selected.Key).Tags = value.Trim();
                Save(); QueryNow(true);
            });
            favorite = ui.GlassButton(Localization.Text(language, "favorite"), summaryCard, ToggleFavorite);
            favoriteText = favorite.GetComponentInChildren<Text>();
            UIFactory.Place((RectTransform)favorite.transform, 28, 626, 206, 42);
            folderButton = ui.GlassButton(Localization.Text(language, "openFolder"), summaryCard, OpenFolder);
            UIFactory.Place((RectTransform)folderButton.transform, 246, 626, 220, 42);
            var close = ui.GlassButton(Localization.Text(language, "close"), summaryCard, CloseSummary, true);
            summaryCloseLabel = close.GetComponentInChildren<Text>();
            UIFactory.Place((RectTransform)close.transform, 582, 626, 150, 42);
            summaryRoot.SetActive(false);
        }

        private void OpenSummary()
        {
            if (selected == null || CarouselMoving) return;
            summaryRoot.SetActive(true);
            summaryRoot.transform.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();
            ResizeSummaryCredits();
            summaryCredits.StopMovement();
            summaryCredits.verticalNormalizedPosition = 1f;
            LayoutPreviewImage();
            descriptionKey = null;
            UpdateDescription();
            UpdateSummaryStats();
        }

        private void CloseSummary()
        {
            if (!summaryRoot || !summaryRoot.activeSelf) return;
            if (tags.isFocused) tags.DeactivateInputField();
            summaryRoot.SetActive(false);
        }

        private void UpdateSummaryStats()
        {
            if (selected == null) return;
            int language = Main.Settings.Language;
            var pref = Main.UserData.Get(selected.Key);
            string dash = Localization.Text(language, "modNotRecorded");
            bool recorded = pref.ClearCount > 0 || pref.DeathCount > 0;
            modalStats.text = Localization.Text(language, "statsPlaysGame") + ": " + StatsTracker.GameAttempts(selected)
                + "    ·    " + Localization.Text(language, "statsClearsMod") + ": " + (recorded ? pref.ClearCount.ToString() : dash)
                + "    ·    " + Localization.Text(language, "statsDeathsMod") + ": " + (recorded ? pref.DeathCount.ToString() : dash)
                + "\n" + Localization.Text(language, "statsMinDeaths") + ": " + StatsTracker.GameMinDeaths(selected)
                + "    ·    " + Localization.Text(language, "statsBestAccMod") + ": " + (pref.BestAccuracy > 0f ? LevelStats.FormatAccuracy(pref.BestAccuracy) : dash)
                + "    ·    " + Localization.Text(language, "statsBestJudgeMod") + ": " + (pref.BestJudgement > 0 ? Localization.Text(language, LevelStats.JudgeKey(pref.BestJudgement)) : dash);
        }

        private static Texture2D LoadEmbeddedTexture(string resourceName, bool readable = false)
        {
            try
            {
                using (var stream = typeof(Main).Assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream == null) return null;
                    var bytes = new byte[stream.Length];
                    int read = 0;
                    while (read < bytes.Length)
                    {
                        int chunk = stream.Read(bytes, read, bytes.Length - read);
                        if (chunk <= 0) break;
                        read += chunk;
                    }
                    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!ImageConversion.LoadImage(texture, bytes, !readable))
                    {
                        UnityEngine.Object.Destroy(texture);
                        return null;
                    }
                    texture.wrapMode = TextureWrapMode.Clamp;
                    return texture;
                }
            }
            catch (Exception e)
            {
                if (Main.Entry != null) Main.Entry.Logger.Warning("图片加载失败：" + resourceName + " / " + e.Message);
                return null;
            }
        }

        // Keep the wallpaper sample inside the same polygon as the translucent face.
        private void AddGlass(RectTransform target, Color tintColor, float cut)
        {
            var mask = target.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;
            var blurObject = new GameObject("GlassBlur", typeof(RectTransform), typeof(RawImage));
            blurObject.transform.SetParent(target, false);
            var blurRect = (RectTransform)blurObject.transform;
            UIFactory.Stretch(blurRect, 1, 1, 1, 1);
            var blur = blurObject.GetComponent<RawImage>();
            blur.texture = wallpaperBlur;
            blur.color = wallpaperBlur ? new Color(1f, 1f, 1f, .20f) : Color.clear;
            blur.raycastTarget = false;
            blurObject.transform.SetAsFirstSibling();
            glassBlurs.Add(blur);
            glassTargets.Add(target);
            var tint = ui.GlassPanel("GlassTint", target, tintColor, cut);
            tint.raycastTarget = false;
            UIFactory.Stretch(tint.rectTransform);
            tint.transform.SetSiblingIndex(1);
        }

        // Each glass layer samples exactly the wallpaper region behind its panel, so the
        // blurred copy lines up with the sharp background instead of drifting.
        private void UpdateGlass()
        {
            if (!root || glassBlurs.Count == 0) return;
            float screenWidth = Mathf.Max(1f, Screen.width), screenHeight = Mathf.Max(1f, Screen.height);
            for (int i = 0; i < glassBlurs.Count; i++)
            {
                var blur = glassBlurs[i];
                var target = i < glassTargets.Count ? glassTargets[i] : null;
                if (!blur || !target) continue;
                var corners = new Vector3[4];
                target.GetWorldCorners(corners);
                Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
                Vector2 topRight = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
                float u = wallpaperUv.x + (bottomLeft.x / screenWidth) * wallpaperUv.width;
                float v = wallpaperUv.y + (bottomLeft.y / screenHeight) * wallpaperUv.height;
                float uw = ((topRight.x - bottomLeft.x) / screenWidth) * wallpaperUv.width;
                float vh = ((topRight.y - bottomLeft.y) / screenHeight) * wallpaperUv.height;
                blur.uvRect = new Rect(u, v, uw, vh);
            }
        }

        private void ApplyWallpaper()
        {
            int index = Mathf.Clamp(Main.Settings.Wallpaper, 0, 2);
            ReleaseWallpaper();
            if (index != 2)
            {
                wallpaperTexture = LoadEmbeddedTexture(index == 0 ? "LFLibrary.wallpaper-mountain.png" : "LFLibrary.wallpaper-abstract.png", true);
                if (wallpaperTexture) wallpaperBlur = BuildBlur(wallpaperTexture, 192);
            }
            wallpaperImage.texture = wallpaperTexture;
            wallpaperImage.color = wallpaperTexture ? new Color(1f, 1f, 1f, .12f) : Color.clear;
            ApplyWallpaperUv();
            for (int i = 0; i < glassBlurs.Count; i++)
            {
                var blur = glassBlurs[i];
                if (!blur) continue;
                blur.texture = wallpaperBlur;
                blur.color = wallpaperBlur ? new Color(1f, 1f, 1f, .20f) : Color.clear;
            }
            RefreshBackgroundLabel();
            UpdateGlass();
        }

        // Cover fit: keep the wallpaper aspect and crop the overflowing axis.
        private void ApplyWallpaperUv()
        {
            wallpaperUv = new Rect(0, 0, 1, 1);
            if (!wallpaperImage || !wallpaperTexture) return;
            float screenAspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            float imageAspect = wallpaperTexture.width / (float)Mathf.Max(1, wallpaperTexture.height);
            if (imageAspect > screenAspect)
            {
                float width = screenAspect / imageAspect;
                wallpaperUv = new Rect((1f - width) * .5f, 0, width, 1);
            }
            else
            {
                float height = imageAspect / screenAspect;
                wallpaperUv = new Rect(0, (1f - height) * .5f, 1, height);
            }
            wallpaperImage.uvRect = wallpaperUv;
        }

        private void ReleaseWallpaper()
        {
            if (wallpaperTexture) UnityEngine.Object.Destroy(wallpaperTexture);
            wallpaperTexture = null;
            if (wallpaperBlur) { UnityEngine.Object.Destroy(wallpaperBlur); wallpaperBlur = null; }
        }

        private void RefreshBackgroundLabel()
        {
            if (!backgroundButtonText) return;
            string name;
            switch (Mathf.Clamp(Main.Settings.Wallpaper, 0, 2))
            {
                case 1: name = Localization.Text(Main.Settings.Language, "wpAbstract"); break;
                case 2: name = Localization.Text(Main.Settings.Language, "wpSolid"); break;
                default: name = Localization.Text(Main.Settings.Language, "wpMountain"); break;
            }
            backgroundButtonText.text = Localization.Text(Main.Settings.Language, "backgroundLabel") + " · " + name;
        }

        private void CycleWallpaper()
        {
            Main.Settings.Wallpaper = (Mathf.Clamp(Main.Settings.Wallpaper, 0, 2) + 1) % 3;
            Save();
            ApplyWallpaper();
        }

        // One-time CPU blur: block downsampling, then two separable box passes. A 96px wide
        // result stretched to the screen reads as smooth frosted glass.
        private static Texture2D BuildBlur(Texture2D source, int targetWidth)
        {
            int width = Mathf.Clamp(targetWidth, 8, source.width);
            int height = Mathf.Max(1, Mathf.RoundToInt(width * (source.height / (float)source.width)));
            Color32[] pixels = source.GetPixels32();
            Color32[] small = new Color32[width * height];
            int blockX = Mathf.Max(1, source.width / width);
            int blockY = Mathf.Max(1, source.height / height);
            for (int y = 0; y < height; y++)
            {
                int y0 = y * blockY;
                for (int x = 0; x < width; x++)
                {
                    int x0 = x * blockX;
                    int r = 0, g = 0, b = 0, a = 0, n = 0;
                    for (int dy = 0; dy < blockY && y0 + dy < source.height; dy++)
                    {
                        for (int dx = 0; dx < blockX && x0 + dx < source.width; dx++)
                        {
                            Color32 c = pixels[(y0 + dy) * source.width + x0 + dx];
                            r += c.r; g += c.g; b += c.b; a += c.a; n++;
                        }
                    }
                    if (n == 0) n = 1;
                    small[y * width + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(a / n));
                }
            }
            small = BoxBlur(small, width, height, 2);
            small = BoxBlur(small, width, height, 2);
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.SetPixels32(small);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.Apply(false, false);
            return texture;
        }

        private static Color32[] BoxBlur(Color32[] source, int width, int height, int radius)
        {
            var horizontal = new Color32[source.Length];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0, n = 0;
                    for (int k = -radius; k <= radius; k++)
                    {
                        Color32 c = source[y * width + Mathf.Clamp(x + k, 0, width - 1)];
                        r += c.r; g += c.g; b += c.b; a += c.a; n++;
                    }
                    horizontal[y * width + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(a / n));
                }
            }
            var result = new Color32[source.Length];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0, n = 0;
                    for (int k = -radius; k <= radius; k++)
                    {
                        Color32 c = horizontal[Mathf.Clamp(y + k, 0, height - 1) * width + x];
                        r += c.r; g += c.g; b += c.b; a += c.a; n++;
                    }
                    result[y * width + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(a / n));
                }
            }
            return result;
        }

        private void RefreshIconColorLabel()
        {
            iconColorState.text = Localization.Text(Main.Settings.Language, Main.Settings.IconColors ? "on" : "off");
        }


        private void ApplyTheme()
        {
            Color color;
            if (!ColorUtility.TryParseHtmlString(themeInput.text.Trim(), out color))
            { settingsStatus.text = Localization.Text(Main.Settings.Language, "settingsError"); return; }
            Main.Settings.ThemeHex = "#" + ColorUtility.ToHtmlStringRGB(color);
            Save();
            ui.SetAccent(color);
            RefreshTheme();
            RefreshThemePreview();
            settingsStatus.text = Localization.Text(Main.Settings.Language, "themeApplied");
        }

        private void BuildThemeDropdown()
        {
            // Backdrop and panel are siblings: the panel is drawn after the backdrop, so a
            // click inside it can never fall through to the dismiss button behind it.
            var holder = new GameObject("ThemeDropdown", typeof(RectTransform));
            var holderRect = (RectTransform)holder.transform;
            holderRect.SetParent(settingsRoot.transform, false);
            holderRect.anchorMin = Vector2.zero;
            holderRect.anchorMax = Vector2.one;
            holderRect.offsetMin = Vector2.zero;
            holderRect.offsetMax = Vector2.zero;
            themeDropdown = holder;
            var backdrop = ui.Panel("Backdrop", themeDropdown.transform, Color.clear, false);
            UIFactory.Stretch(backdrop.rectTransform);
            var dismiss = backdrop.gameObject.AddComponent<Button>();
            dismiss.targetGraphic = backdrop;
            dismiss.transition = Selectable.Transition.None;
            dismiss.navigation = new Navigation { mode = Navigation.Mode.None };
            dismiss.onClick.AddListener(delegate { CloseThemeDropdown("backdrop"); });
            var panel = ui.GlassPanel("ThemeOptions", themeDropdown.transform, new Color(.98f, .99f, 1f, .97f), 10f);
            themeOptions = panel.rectTransform;
            BuildColorWheel(panel.transform);
            var wheelSeparator = ui.Panel("WheelSeparator", panel.transform, ui.Stroke, false);
            UIFactory.Place(wheelSeparator.rectTransform, 12, 148, 316, 1);
            for (int i = 0; i < ThemeColors.Length; i++)
            {
                int index = i;
                var swatch = ui.ColorSwatch(ThemeColors[i], panel.transform, () => SelectThemeColor(ThemeColors[index]));
                UIFactory.Place((RectTransform)swatch.transform, 12 + (i % 6) * 54, 158 + (i / 6) * 36, 46, 30);
                themeSwatches.Add(swatch);
            }
            var channelSeparator = ui.Panel("ChannelSeparator", panel.transform, ui.Stroke, false);
            UIFactory.Place(channelSeparator.rectTransform, 12, 344, 316, 1);
            var rLabel = ui.Label("R", panel.transform, 11, ui.Muted);
            UIFactory.Place(rLabel.rectTransform, 12, 344, 18, 26);
            var gLabel = ui.Label("G", panel.transform, 11, ui.Muted);
            UIFactory.Place(gLabel.rectTransform, 12, 374, 18, 26);
            var bLabel = ui.Label("B", panel.transform, 11, ui.Muted);
            UIFactory.Place(bLabel.rectTransform, 12, 404, 18, 26);
            channelR = BuildChannel(panel.transform, "R", new Color(1f, .36f, .36f), 352, 34, 232, 56,
                out channelRValue, delegate(float v) { SetPickerChannel(0, v); });
            channelG = BuildChannel(panel.transform, "G", new Color(.42f, .92f, .45f), 382, 34, 232, 56,
                out channelGValue, delegate(float v) { SetPickerChannel(1, v); });
            channelB = BuildChannel(panel.transform, "B", new Color(.35f, .62f, 1f), 412, 34, 232, 56,
                out channelBValue, delegate(float v) { SetPickerChannel(2, v); });
            themeDropdown.SetActive(false);
        }

        private void ToggleThemeDropdown()
        {
            if (!themeDropdown) return;
            if (themeDropdown.activeSelf) { CloseThemeDropdown("toggle"); return; }
            CloseLanguageDropdown();
            RefreshThemeSelection();
            SyncPickerFromTheme();
            themeDropdown.SetActive(true);
            themeDropdown.transform.SetAsLastSibling();
            themeArrow.text = "▴";
        }

        private void CloseThemeDropdown() { CloseThemeDropdown("direct"); }

        private void CloseThemeDropdown(string reason)
        {
            // Log who closed the popup; without this a stray backdrop click looks identical
            // to a normal dismissal in the player log.
            if (themeDropdown && themeDropdown.activeSelf && Main.Entry != null)
                Main.Entry.Logger.Log("关闭主题下拉：" + reason);
            if (themeDropdown) themeDropdown.SetActive(false);
            if (themeArrow) themeArrow.text = "▾";
        }

        private void SelectThemeColor(string hex)
        {
            themeInput.text = hex;
            if (Main.Entry != null) Main.Entry.Logger.Log("应用预设色：" + hex);
            ApplyTheme();
            // A preset is a starting point, not a dismissal: keep the picker open.
            SyncPickerFromTheme();
            RefreshThemeSelection();
        }

        private void RefreshThemeSelection()
        {
            string current = Main.Settings.ThemeHex ?? "";
            for (int i = 0; i < themeSwatches.Count && i < ThemeColors.Length; i++)
            {
                var outline = themeSwatches[i].GetComponent<Outline>();
                if (!outline) continue;
                outline.effectColor = string.Equals(ThemeColors[i], current, StringComparison.OrdinalIgnoreCase)
                    ? Color.white : Color.clear;
            }
        }

        private void RefreshThemePreview()
        {
            if (!themeColorPreview) return;
            themeColorPreview.color = Settings.ParseThemeColor(Main.Settings.ThemeHex);
            themeColorText.text = (Main.Settings.ThemeHex ?? "").ToUpperInvariant();
        }

        // Colour wheel: hue by angle, saturation by distance; brightness stays on its own
        // slider, so the wheel keeps a bright, readable ramp.
        private void BuildColorWheel(Transform panel)
        {
            var wheelRoot = ui.Rect("ColorWheel", panel);
            wheelRoot.anchorMin = wheelRoot.anchorMax = new Vector2(0, 1);
            wheelRoot.pivot = new Vector2(.5f, .5f);
            wheelRoot.sizeDelta = new Vector2(128, 128);
            wheelRoot.anchoredPosition = new Vector2(76, -76);
            colorWheelTexture = BuildWheelTexture(128);
            var image = wheelRoot.gameObject.AddComponent<RawImage>();
            image.texture = colorWheelTexture;
            image.color = colorWheelTexture ? Color.white : Color.clear;
            image.raycastTarget = true;
            var handle = ui.Panel("WheelHandle", wheelRoot, Color.white);
            handle.rectTransform.anchorMin = handle.rectTransform.anchorMax = new Vector2(.5f, .5f);
            handle.rectTransform.pivot = new Vector2(.5f, .5f);
            handle.rectTransform.sizeDelta = new Vector2(10, 10);
            handle.raycastTarget = false;
            colorWheel = wheelRoot.gameObject.AddComponent<ColorWheelControl>();
            colorWheel.Initialize(wheelRoot, handle.rectTransform,
                delegate(float h, float s) { pickerHue = h; pickerSaturation = s; RefreshChannelSliders(); OnPickerChanged(); });
            pickerPreview = ui.GlassPanel("PickerPreview", panel, Color.white, 5f);
            pickerPreview.raycastTarget = false;
            UIFactory.Place(pickerPreview.rectTransform, 152, 12, 32, 32);
            pickerHexText = ui.Label("", panel, 13);
            UIFactory.Place(pickerHexText.rectTransform, 190, 12, 138, 32);
            pickerBrightnessLabel = ui.Label(Localization.Text(Main.Settings.Language, "brightnessShort"), panel, 11, ui.Muted);
            UIFactory.Place(pickerBrightnessLabel.rectTransform, 152, 46, 18, 26);
            channelV = BuildChannel(panel, Localization.Text(Main.Settings.Language, "brightnessShort"),
                new Color(.85f, .85f, .85f), 54, 174, 110, 38, out channelVValue,
                delegate(float v) { pickerValue = Mathf.Clamp01(v); RefreshChannelSliders(); OnPickerChanged(); });
            pickerApplyButton = ui.GlassButton(Localization.Text(Main.Settings.Language, "applyTheme"), panel, ApplyPickerColor, true);
            UIFactory.Place((RectTransform)pickerApplyButton.transform, 152, 84, 176, 34);
        }

        private ColorChannelSlider BuildChannel(Transform panel, string name, Color tint, float y,
            float trackX, float trackWidth, float valueWidth, out Text valueLabel, Action<float> onChanged)
        {
            var track = ui.GlassPanel(name, panel, new Color(.74f, .81f, .90f), 3f);
            UIFactory.Place(track.rectTransform, trackX, y, trackWidth, 10);
            valueLabel = ui.Label("", panel, 11, ui.Muted);
            valueLabel.alignment = TextAnchor.MiddleRight;
            UIFactory.Place(valueLabel.rectTransform, trackX + trackWidth + 4, y - 8, valueWidth, 26);
            var slider = track.gameObject.AddComponent<ColorChannelSlider>();
            slider.Initialize(ui, tint, onChanged);
            return slider;
        }

        private void SyncPickerFromTheme()
        {
            Color color = Settings.ParseThemeColor(Main.Settings.ThemeHex);
            float h, s, v;
            Color.RGBToHSV(color, out h, out s, out v);
            pickerHue = h; pickerSaturation = s; pickerValue = Mathf.Max(.02f, v);
            updatingPicker = true;
            colorWheel.SetValue(pickerHue, pickerSaturation);
            channelV.SetValue(pickerValue);
            RefreshChannelSliders();
            updatingPicker = false;
            OnPickerChanged();
        }

        // RGB sliders write back through HSV so the wheel and brightness stay in sync.
        private void SetPickerChannel(int channel, float value)
        {
            Color color = PickerColor();
            if (channel == 0) color.r = value;
            else if (channel == 1) color.g = value;
            else color.b = value;
            float h, s, v;
            Color.RGBToHSV(color, out h, out s, out v);
            if (v > .001f) { pickerHue = h; pickerSaturation = s; }
            pickerValue = v;
            updatingPicker = true;
            colorWheel.SetValue(pickerHue, pickerSaturation);
            channelV.SetValue(pickerValue);
            RefreshChannelSliders();
            updatingPicker = false;
            OnPickerChanged();
        }

        private void RefreshChannelSliders()
        {
            if (!channelR) return;
            Color color = PickerColor();
            channelR.SetValue(color.r);
            channelG.SetValue(color.g);
            channelB.SetValue(color.b);
        }

        private void OnPickerChanged()
        {
            if (updatingPicker || !channelRValue) return;
            Color color = PickerColor();
            channelRValue.text = Mathf.RoundToInt(color.r * 255f).ToString();
            channelGValue.text = Mathf.RoundToInt(color.g * 255f).ToString();
            channelBValue.text = Mathf.RoundToInt(color.b * 255f).ToString();
            channelVValue.text = Mathf.RoundToInt(pickerValue * 100f) + "%";
            RefreshPickerPreview();
        }

        private void RefreshPickerPreview()
        {
            if (!pickerPreview) return;
            Color color = PickerColor();
            pickerPreview.color = color;
            pickerHexText.text = "#" + ColorUtility.ToHtmlStringRGB(color);
        }

        private Color PickerColor()
        {
            return Color.HSVToRGB(pickerHue, pickerSaturation, Mathf.Clamp01(pickerValue));
        }

        private void ApplyPickerColor()
        {
            themeInput.text = "#" + ColorUtility.ToHtmlStringRGB(PickerColor());
            if (Main.Entry != null) Main.Entry.Logger.Log("应用调色盘：" + themeInput.text);
            ApplyTheme();
            // Keep the dropdown open so the colour can still be adjusted.
            RefreshThemeSelection();
        }

        private static Texture2D BuildWheelTexture(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            float radius = size * .5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + .5f) - radius, dy = (y + .5f) - radius;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    if (distance > radius) { pixels[y * size + x] = Color.clear; continue; }
                    float hue = Mathf.Repeat(Mathf.Atan2(dy, dx) / (Mathf.PI * 2f), 1f);
                    pixels[y * size + x] = Color.HSVToRGB(hue, Mathf.Clamp01(distance / radius), 1f);
                }
            }
            texture.SetPixels(pixels);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.Apply(false, true);
            return texture;
        }

        private void RefreshTheme()
        {
            ui.ApplyTheme(root.transform);
            if (launcher) ui.ApplyTheme(launcher.transform);
            foreach (var card in pool) card.ApplyThemeState();
            UpdateNavigationSelection();
        }

        private void ToggleLanguageDropdown()
        {
            if (languageDropdown && languageDropdown.activeSelf) { CloseLanguageDropdown(); return; }
            CloseThemeDropdown("language");
            if (!languageDropdown)
            {
                var blocker = ui.Panel("LanguageDropdown", settingsRoot.transform, Color.clear, false);
                languageDropdown = blocker.gameObject;
                UIFactory.Stretch(blocker.rectTransform);
                var dismiss = languageDropdown.AddComponent<Button>(); dismiss.targetGraphic = blocker;
                dismiss.transition = Selectable.Transition.None;
                dismiss.navigation = new Navigation { mode = Navigation.Mode.None };
                dismiss.onClick.AddListener(CloseLanguageDropdown);
                var panel = ui.GlassPanel("LanguageOptions", languageDropdown.transform, new Color(.98f, .99f, 1f, .97f), 10f);
                languageOptions = panel.rectTransform;
                for (int i = 0; i <= 4; i++)
                {
                    int choice = i;
                    var item = ui.GlassButton("", panel.transform, () => SelectLanguage(choice));
                    item.navigation = new Navigation { mode = Navigation.Mode.None };
                    item.GetComponentInChildren<Text>().alignment = TextAnchor.MiddleLeft;
                    UIFactory.Place((RectTransform)item.transform, 6, 6 + i * 36, 248, 34);
                    languageItems.Add(item);
                }
            }
            LayoutSettingsMenus();
            languageDropdown.SetActive(true);
            languageDropdown.transform.SetAsLastSibling();
            for (int i = 0; i < languageItems.Count; i++)
            {
                languageItems[i].GetComponentInChildren<Text>().text = (i == Main.Settings.Language ? "✓  " : "    ") + Localization.LanguageName(i);
                languageItems[i].GetComponent<ThemeRole>().Selected = i == Main.Settings.Language;
            }
            ui.ApplyTheme(languageDropdown.transform);
            languageArrow.text = "▴";
        }

        private void CloseLanguageDropdown()
        {
            if (languageDropdown) languageDropdown.SetActive(false);
            if (languageArrow) languageArrow.text = "▾";
        }

        private void SelectLanguage(int language)
        {
            Main.Settings.Language = language;
            Main.Settings.Save(Main.Entry);
            CloseLanguageDropdown();
            RefreshLocalizedUi();
        }

        private void RefreshLocalizedUi()
        {
            int language = Main.Settings.Language;
            libraryTitle.text = Localization.Text(language, "library");
            filterButton.GetComponentInChildren<Text>().text = Localization.Text(language, "filters");
            filterCloseLabel.text = Localization.Text(language, "done");
            filterClearLabel.text = Localization.Text(language, "clear");
            descriptionHeading.text = Localization.Text(language, "description");
            if (tags.placeholder) tags.placeholder.GetComponent<Text>().text = Localization.Text(language, "tags");
            languageLabel.text = Localization.Text(language, "language");
            settingsTitle.text = Localization.Text(language, "settings");
            themeLabel.text = Localization.Text(language, "theme");
            themeHint.text = Localization.Text(language, "themeHint");
            iconColorLabel.text = Localization.Text(language, "iconColors");
            iconColorHint.text = Localization.Text(language, "iconColorsHint");
            iconOffCaption.text = Localization.Text(language, "off");
            iconOnCaption.text = Localization.Text(language, "on");
            RefreshIconColorLabel();
            settingsStatus.text = "";
            applyThemeButton.GetComponentInChildren<Text>().text = Localization.Text(language, "applyTheme");
            doneButton.GetComponentInChildren<Text>().text = Localization.Text(language, "done");
            languageButton.GetComponentInChildren<Text>().text = Localization.LanguageName(language);
            quitButton.GetComponentInChildren<Text>().text = Localization.Text(language, "backCustom");
            originalButton.GetComponentInChildren<Text>().text = Localization.Text(language, "original");
            foreach (var item in navigationItems) item.GetComponentInChildren<Text>().text = Localization.Source(language, (LibrarySource)navigationItems.IndexOf(item));
            seizureText.text = Localization.Text(language, "seizureWarning");
            search.placeholder.GetComponent<Text>().text = Localization.Text(language, "search");
            favoriteText.text = selected != null && Main.UserData.Get(selected.Key).Favorite ? Localization.Text(language, "favorited") : Localization.Text(language, "favorite");
            folderButton.GetComponentInChildren<Text>().text = Localization.Text(language, "openFolder");
            if (launchButtonText) launchButtonText.text = Localization.Text(language, "launcherOpen");
            themeInput.placeholder.GetComponent<Text>().text = Localization.Text(language, "themeHexHint");
            pickerApplyButton.GetComponentInChildren<Text>().text = Localization.Text(language, "applyTheme");
            pickerBrightnessLabel.text = Localization.Text(language, "brightnessShort");
            RefreshBackgroundLabel();
            RefreshThemePreview();
            summaryButton.GetComponentInChildren<Text>().text = Localization.Text(language, "summaryButton");
            summaryTitleText.text = Localization.Text(language, "summary");
            summaryCloseLabel.text = Localization.Text(language, "close");
            queryDirty = true; QueryNow(); UpdateDetail();
        }

        private void Layout()
        {
            if (!root.activeInHierarchy) return;
            root.GetComponent<CanvasScaler>().SendMessage("Update", SendMessageOptions.DontRequireReceiver);
            Canvas.ForceUpdateCanvases();
            var rect = root.GetComponent<RectTransform>().rect;
            lastWidth = rect.width; lastHeight = rect.height;
            float w = rect.width, h = rect.height;
            float scale = ReferenceLayout.Scale(w, h);
            UIFactory.Place(stage, (w - ReferenceLayout.Width * scale) * .5f,
                (h - ReferenceLayout.Height * scale) * .5f, ReferenceLayout.Width, ReferenceLayout.Height);
            stage.localScale = new Vector3(scale, scale, 1f);

            UIFactory.Place(mainPanel, 0, 0, 1024, ReferenceLayout.Height);
            UIFactory.Place(carouselTrack.rectTransform, 0, 0, 1000, ReferenceLayout.Height);
            UIFactory.Place((RectTransform)scroll.transform, 72, 150, 810, 870);
            scroll.gameObject.SetActive(Main.Settings.Grid);
            carouselTrack.gameObject.SetActive(!Main.Settings.Grid);
            UIFactory.Place(status.rectTransform, 158, 1060, 700, 36);
            UIFactory.Place((RectTransform)filterButton.transform, 32, 22, 184, 48);
            UIFactory.Place((RectTransform)settingsButton.transform, 227, 22, 48, 48);
            UIFactory.Place((RectTransform)refreshButton.transform, 286, 22, 48, 48);
            UIFactory.Place((RectTransform)play.transform, 1398, 1023, 317, 73);
            UIFactory.Place((RectTransform)summaryButton.transform, 1745, 1023, 220, 73);
            UIFactory.Place(seizurePanel.rectTransform, 1398, 975, 567, 35);
            UIFactory.Place(filterCard, (w - 720) * .5f, (h - 402) * .5f, 720, 402);
            UIFactory.Place(summaryCard, (w - 760) * .5f, (h - 690) * .5f, 760, 690);
            UIFactory.Place(settingsCard, (w - 760) * .5f, (h - 712) * .5f, 760, 712);
            LayoutSettingsMenus();
            difficultyRange.SetValues(Main.Settings.DifficultyMin, Main.Settings.DifficultyMax);
            ApplyWallpaperUv();
            Canvas.ForceUpdateCanvases();
            if (summaryRoot.activeSelf) { ResizeSummaryCredits(); ResizeDescription(); LayoutPreviewImage(); }
            columns = 2;
            stride = 206;
            SetContentHeight(); firstVisible = -1; RefreshVisible();
            RefreshCarousel();
            UpdateGlass();
        }

        private void LayoutSettingsMenus()
        {
            Vector2 origin = settingsCard.anchoredPosition;
            UIFactory.Place(themeOptions, origin.x + 34, -origin.y + 225, 340, 440);
            if (languageOptions) UIFactory.Place(languageOptions, origin.x + 408, -origin.y + 172, 260, 191);
        }

        private void LayoutPreviewImage()
        {
            var texture = selectedSongPreview.texture;
            if (!texture) return;
            var box = previewSlot.rect;
            float scale = Mathf.Min(box.width / texture.width, box.height / texture.height);
            float width = texture.width * scale, height = texture.height * scale;
            UIFactory.Place(selectedSongPreview.rectTransform, (box.width - width) * .5f, (box.height - height) * .5f, width, height);
        }

        private void SetContentHeight()
        {
            int rows = (filtered.Count + columns - 1) / Math.Max(1, columns);
            content.sizeDelta = new Vector2(0, Mathf.Max(0, rows * stride));
        }

        private void Update()
        {
            if (!scene || root == null) return;
            try
            {
                bool library = GameBridge.IsLibrary(scene);
                bool busy = scene.refreshing || scene.initializing;
                if (library != wasLibrary)
                {
                    if (!library) { Close(); userClosed = false; }
                    else { dirty = true; userClosed = !Main.Settings.AutoOpen; }
                    wasLibrary = library;
                }
                if (!library) { launcher.SetActive(false); return; }
                if (Input.GetKeyDown(KeyCode.F8)) Toggle();
                if (!busy && dirty) RebuildIndex();
                if (busy) { wasBusy = true; if (IsOpen) status.text = Localization.Text(Main.Settings.Language, "refreshing"); }
                else if (wasBusy) { wasBusy = false; dirty = true; }
                if (!busy && !userClosed && !IsOpen) Open();
                launcher.SetActive(!IsOpen);
                if (!IsOpen) return;
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    if (themeDropdown && themeDropdown.activeSelf) CloseThemeDropdown("escape");
                    else if (languageDropdown && languageDropdown.activeSelf) CloseLanguageDropdown();
                    else if (summaryRoot && summaryRoot.activeSelf) CloseSummary();
                    else if (settingsRoot.activeSelf) CloseSettings();
                    else if (filterRoot.activeSelf) CloseFilters();
                    else Close();
                    return;
                }
                var canvasRect = root.GetComponent<RectTransform>().rect;
                if (Mathf.Abs(canvasRect.width - lastWidth) > 1 || Mathf.Abs(canvasRect.height - lastHeight) > 1) Layout();
                if (summaryRoot.activeSelf)
                {
                    previews.Tick();
                    trackIcons.Tick();
                    RefreshIconTextures();
                    RefreshSelectedPreview();
                    UpdateDescription();
                    return;
                }
                if (settingsRoot.activeSelf)
                {
                    trackIcons.Tick();
                    RefreshIconTextures();
                    return;
                }
                if (Input.GetKeyDown(KeyCode.F) && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)))
                {
                    OpenFilters();
                    search.ActivateInputField();
                }
                if (queryDirty && Time.unscaledTime >= queryAt) QueryNow();
                if (filterRoot.activeSelf) return;
                if (Time.unscaledTime >= nextPoll)
                {
                    nextPoll = Time.unscaledTime + .5f;
                    if (scene.loadedLevels.Count != knownCount) dirty = true;
                }
                previews.Tick();
                trackIcons.Tick();
                if (Main.Settings.Grid) RefreshVisible();
                else if (!busy) AdvanceCarousel();
                RefreshIconTextures();
                RefreshSelectedPreview();
                bool typing = search.isFocused || tags.isFocused;
                if (!busy && !typing)
                {
                    if (Input.GetKeyDown(KeyCode.DownArrow)) MoveSelection(1);
                    if (Input.GetKeyDown(KeyCode.UpArrow)) MoveSelection(-1);
                    if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Play();
                }
                play.interactable = selected != null && !busy && !CarouselMoving;
                summaryButton.interactable = selected != null && !busy && !CarouselMoving;
            }
            catch (Exception e)
            {
                Main.Entry.Logger.Error("谱面库出错，恢复原版：" + e);
                Close();
            }
        }

        public void MarkDirty() { dirty = true; }
        private void RefreshIconTextures()
        {
            if (Main.Settings.Grid)
                foreach (var card in pool) card.UpdateTexture(trackIcons);
            else
                foreach (var card in referenceCards) card.UpdateTexture(trackIcons);
            if (summaryRoot.activeSelf) detailIcon.UpdateTexture(trackIcons);
        }
        private void RebuildIndex()
        {
            var watch = Stopwatch.StartNew();
            all = GameBridge.Snapshot(scene); knownCount = scene.loadedLevels.Count;
            StatsTracker.Register(all);
            descriptions.Clear();
            trackIcons.ResetFailures();
            dirty = false;
            if (selected == null && !string.IsNullOrEmpty(Main.UserData.LastLevelKey))
                selected = all.FirstOrDefault(r => r.Key == Main.UserData.LastLevelKey);
            if (selected != null) selected = all.FirstOrDefault(r => r.Key == selected.Key);
            QueryNow(); UpdateDetail();
            Main.Entry.Logger.Log("索引 " + all.Count + " 条谱面，" + watch.ElapsedMilliseconds + " ms。");
        }

        private void QueryNow() { QueryNow(false); }

        // keepScroll is used when the filter itself did not change: favouriting a level
        // must not throw the player back to the top of a long library.
        private void QueryNow(bool keepScroll)
        {
            float previous = content.anchoredPosition.y;
            int previousSlot = keepScroll ? (int)Math.Round(carousel.Position) : 0;
            string focusKey = selected == null ? null : selected.Key;
            if (!Main.Settings.Grid && carousel.Moving && carousel.Target < filtered.Count)
                focusKey = filtered[carousel.Target].Key;
            queryDirty = false;
            IEnumerable<LevelRecord> records = all;
            if (folderFilter != null) records = records.Where(r => r.ParentFolder == folderFilter);
            filtered = LibraryModel.Query(records, search.text, source, (LibrarySort)Main.Settings.Sort,
                key => Main.UserData.Get(key).Favorite, key => Main.UserData.Get(key).Tags, key => Main.UserData.Get(key).LastPlayed,
                Main.Settings.DifficultyMin, Main.Settings.DifficultyMax);
            int language = Main.Settings.Language;
            count.text = Localization.Source(language, source) + " / " + filtered.Count + " " + Localization.Text(language, "resultWord") + " · " + Localization.Text(language, "totalWord") + " " + all.Count;
            layoutText.text = Localization.Text(language, Main.Settings.Grid ? "grid" : "carousel");
            sortText.text = Localization.Text(language, new[] { "sortTitle", "sortArtist", "sortAuthor", "sortDifficulty", "sortRecent" }[Main.Settings.Sort]);
            UpdateNavigationSelection();
            if (Main.Settings.Grid)
            {
                carousel.Reset(0, filtered.Count);
                SetContentHeight(); scroll.StopMovement();
                float limit = Mathf.Max(0, content.sizeDelta.y - viewport.rect.height);
                int selectedIndex = focusKey == null ? -1 : filtered.FindIndex(r => r.Key == focusKey);
                var next = filtered.Count == 0 ? null : filtered[Math.Max(0, selectedIndex)];
                if (summaryRoot.activeSelf && !object.ReferenceEquals(selected, next)) CloseSummary();
                selected = next;
                UpdateDetail();
                float selectedTop = selectedIndex < 0 ? 0f : (selectedIndex / columns) * stride;
                float desired = keepScroll ? previous : Mathf.Max(0, selectedTop - (viewport.rect.height - stride) * .5f);
                content.anchoredPosition = new Vector2(0, Mathf.Clamp(desired, 0, limit));
                firstVisible = -1; RefreshVisible();
            }
            else
            {
                int index = focusKey == null ? -1 : filtered.FindIndex(r => r.Key == focusKey);
                int initial = focusKey == null && string.IsNullOrWhiteSpace(search.text) && folderFilter == null && source == LibrarySource.All
                    ? Math.Min(1, filtered.Count - 1) : previousSlot;
                carousel.Reset(index < 0 ? initial : index, filtered.Count);
                var next = filtered.Count == 0 ? null : filtered[carousel.Target];
                if (summaryRoot.activeSelf && !object.ReferenceEquals(selected, next)) CloseSummary();
                selected = next;
                UpdateDetail();
                RefreshCarousel();
            }
            status.text = filtered.Count == 0 ? Localization.Text(language, "empty") : "";
            RefreshDifficultyLabel();
        }

        private void UpdateNavigationSelection()
        {
            for (int i = 0; i < navigationItems.Count; i++) ui.SelectNavigation(navigationItems[i], i == (int)source);
        }

        private void RefreshVisible()
        {
            if (viewport == null || columns <= 0 || !Main.Settings.Grid) return;
            int first, last;
            LibraryModel.VisibleRange(filtered.Count, columns, stride, content.anchoredPosition.y, viewport.rect.height, out first, out last);
            if (first == firstVisible && last == lastVisible && pool.Count >= last - first) return;
            firstVisible = first;
            lastVisible = last;
            int needed = last - first;
            float width = Mathf.Max(100, viewport.rect.width - 12);
            float cardWidth = (width - (columns - 1) * 14) / columns;
            while (pool.Count < needed)
            {
                var card = new Card(ui, content, Select, ToggleFavorite);
                pool.Add(card);
            }
            for (int i = 0; i < pool.Count; i++)
            {
                bool visible = i < needed;
                pool[i].Root.gameObject.SetActive(visible);
                if (!visible) continue;
                int index = first + i;
                var record = filtered[index];
                pool[i].Bind(record, Main.UserData.Get(record.Key).Favorite, selected != null && record.Key == selected.Key,
                    (index % columns) * (cardWidth + 14), (index / columns) * stride, cardWidth, stride - 12);
                pool[i].UpdateTexture(trackIcons);
            }
        }

        private void ScrollCarousel(float delta)
        {
            if (!IsOpen || Main.Settings.Grid || scene.refreshing || scene.initializing || settingsRoot.activeSelf || summaryRoot.activeSelf || filterRoot.activeSelf) return;
            carousel.Wheel(delta, filtered.Count);
        }

        private void AdvanceCarousel()
        {
            if (!carousel.Moving) return;
            carousel.Advance(Time.unscaledDeltaTime);
            if (!carousel.Moving && filtered.Count > 0 && !object.ReferenceEquals(selected, filtered[carousel.Target]))
                Select(filtered[carousel.Target]);
            RefreshCarousel();
        }

        private void AimCarousel(LevelRecord record)
        {
            if (scene.refreshing || scene.initializing) return;
            int index = filtered.FindIndex(r => r.Key == record.Key);
            if (index < 0) return;
            if (!carousel.Moving && carousel.Target == index) Select(record);
            else carousel.Aim(index, filtered.Count);
        }

        private void PlayReferenceCard(LevelRecord record)
        {
            if (Main.Settings.Grid || scene.refreshing || scene.initializing) return;
            int index = filtered.IndexOf(record);
            if (index < 0) return;
            carousel.Reset(index, filtered.Count);
            Select(record);
            RefreshCarousel();
            Play();
        }

        private void RefreshCarousel()
        {
            if (Main.Settings.Grid || !carouselTrack || !carouselTrack.gameObject.activeInHierarchy) return;
            float offset = ReferenceLayout.First(carousel.Position, filtered.Count);
            int first = (int)Math.Floor(offset);
            int last = Math.Min(filtered.Count - 1, (int)Math.Ceiling(offset) + ReferenceLayout.SlotCount - 1);
            int active = 0;
            for (int i = last; i >= first; i--)
            {
                int slot = i % referenceCards.Length;
                var card = referenceCards[slot];
                active |= 1 << slot;
                card.Place(filtered[i], i - offset, i == carousel.Target);
                card.Root.gameObject.SetActive(true);
                card.Root.SetAsLastSibling();
            }
            for (int slot = 0; slot < referenceCards.Length; slot++)
                if ((active & (1 << slot)) == 0) referenceCards[slot].Root.gameObject.SetActive(false);
            if (carousel.Target >= first && carousel.Target <= last)
                referenceCards[carousel.Target % referenceCards.Length].Root.SetAsLastSibling();
        }

        private void Select(LevelRecord record)
        {
            if (scene.refreshing || scene.initializing || record == null) return;
            if (!Main.Settings.Grid)
            {
                int index = filtered.FindIndex(r => r.Key == record.Key);
                if (index >= 0 && (carousel.Target != index || carousel.Moving))
                {
                    carousel.Aim(index, filtered.Count);
                    return;
                }
            }
            selected = record;
            try { GameBridge.Select(scene, record); }
            catch (Exception e) { status.text = e.Message; Main.Entry.Logger.Warning(e.Message); }
            UpdateDetail(); firstVisible = -1; RefreshVisible();
        }

        private void MoveSelection(int direction)
        {
            if (filtered.Count == 0) return;
            if (!Main.Settings.Grid)
            {
                carousel.Aim(carousel.Target + direction, filtered.Count);
                return;
            }
            int index = selected == null ? -1 : filtered.FindIndex(r => r.Key == selected.Key);
            index = Mathf.Clamp(index + direction, 0, filtered.Count - 1);
            Select(filtered[index]);
            float top = (index / columns) * stride, bottom = top + stride;
            float position = content.anchoredPosition.y;
            if (top < position) content.anchoredPosition = new Vector2(0, top);
            else if (bottom > position + viewport.rect.height)
                content.anchoredPosition = new Vector2(0, Mathf.Max(0, bottom - viewport.rect.height));
            RefreshVisible();
        }
        private void UpdateDetail()
        {
            bool has = selected != null;
            int language = Main.Settings.Language;
            play.interactable = has;
            summaryButton.interactable = has;
            favorite.interactable = has;
            folderButton.interactable = has && !string.IsNullOrEmpty(selected.Directory);
            tags.interactable = has;
            heroLevelTitle.text = has ? selected.Title : Localization.Text(language, "emptyTitle");
            selectedMapper.text = has ? Localization.Credit(language, "mapper", selected.Author) : "";
            selectedArtist.text = has ? Localization.Credit(language, "composer", selected.Artist) : "";
            heroSource.text = has ? Localization.Text(language, selected.IsFolder ? "folderTag" : selected.IsWorkshop ? "workshopTag" : "localTag")
                + (selected.Difficulty > 0 ? "  ·  " + Localization.Text(language, "difficulty") + " " + selected.Difficulty : "")
                + "  ·  " + string.Format(Localization.Text(language, "playedLabel"), StatsTracker.GameAttempts(selected)) : "";
            play.GetComponentInChildren<Text>().text = Localization.Text(language, has && selected.IsFolder ? "browse" : "referencePlay");
            favoriteText.text = Localization.Text(language, has && Main.UserData.Get(selected.Key).Favorite ? "favorited" : "favorite");
            seizurePanel.gameObject.SetActive(has && selected.SeizureWarning);
            settingTags = true; tags.text = has ? Main.UserData.Get(selected.Key).Tags : ""; settingTags = false;
            detailIcon.Bind(selected);
            RefreshSelectedPreview();
            if (summaryRoot.activeSelf && has)
            {
                ResizeSummaryCredits();
                UpdateDescription();
                UpdateSummaryStats();
            }
        }

        private void RefreshSelectedPreview()
        {
            var texture = selected == null ? null : previews.Get(selected.PreviewPath);
            if (selectedSongPreview.texture == texture) return;
            selectedSongPreview.texture = texture;
            selectedSongPreview.color = texture ? Color.white : Color.clear;
            LayoutPreviewImage();
        }

        private void SetDescription(string text, string key)
        {
            bool changed = descriptionKey != key || descriptionValue != text;
            if (!changed) return;
            descriptionKey = key; descriptionValue = text;
            ui.SetDescriptionText(description, text);
            descriptionScroll.StopMovement();
            description.rectTransform.anchoredPosition = Vector2.zero;
            ResizeDescription();
        }

        private void UpdateDescription()
        {
            if (selected == null) return;
            string localized = GameBridge.LocalizedDescription(selected.Key);
            if (!string.IsNullOrWhiteSpace(localized))
            {
                string shown = LibraryModel.ChooseDescription(selected.Description, null, false, false,
                    Main.Settings.Language, localized);
                if (descriptionKey != selected.Key || descriptionValue != shown)
                    Main.Entry.Logger.Log("简介显示：本地化 / 原文=" + localized.Length + " / 显示=" + shown.Length);
                SetDescription(shown, selected.Key);
                return;
            }
            // Folders have no level file to read; the index text and its placeholder apply.
            if (selected.IsFolder)
            {
                SetDescription(LibraryModel.ChooseDescription(selected.Description, null, true, false,
                    Main.Settings.Language), selected.Key);
                return;
            }
            // Check file metadata even when the index contains a nonempty placeholder.
            var result = descriptions.Get(selected);
            string text = LibraryModel.ChooseDescription(selected.Description, result == null ? null : result.Description,
                result != null, result != null && result.Error != null, Main.Settings.Language);
            if (descriptionKey != selected.Key || descriptionValue != text)
                Main.Entry.Logger.Log("简介显示：文件 / 索引=" + (selected.Description == null ? 0 : selected.Description.Length)
                    + " / 文件=" + (result == null || result.Description == null ? 0 : result.Description.Length)
                    + " / 错误=" + (result != null && result.Error != null ? "是" : "否")
                    + " / 显示=" + (text == null ? 0 : text.Length));
            SetDescription(text, selected.Key);
        }

        private void ResizeSummaryCredits()
        {
            var viewportRect = summaryCredits.viewport.rect;
            float width = Mathf.Max(1f, viewportRect.width - 4f);
            float top = 0;
            foreach (var label in new[] { heroLevelTitle, selectedMapper, selectedArtist })
            {
                var settings = label.GetGenerationSettings(new Vector2(width, 0));
                settings.verticalOverflow = VerticalWrapMode.Overflow;
                float measured = label.cachedTextGeneratorForLayout.GetPreferredHeight(label.text, settings) / label.pixelsPerUnit;
                float height = Mathf.Max(label.fontSize + 3, Mathf.Ceil(measured) + 2);
                UIFactory.Place(label.rectTransform, 0, top, width, height);
                top += height + 1;
            }
            creditContent.sizeDelta = new Vector2(0, Mathf.Max(top, viewportRect.height));
        }

        private void ResizeDescription()
        {
            if (!descriptionScroll || !descriptionViewport) return;
            // Measure using the current width and font, without truncating long CJK lines.
            float width = Mathf.Max(1, descriptionViewport.rect.width);
            var settings = description.GetGenerationSettings(new Vector2(width, 0));
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            float preferred = description.cachedTextGeneratorForLayout.GetPreferredHeight(description.text, settings) / description.pixelsPerUnit;
            description.rectTransform.sizeDelta = new Vector2(0, Mathf.Max(descriptionViewport.rect.height, preferred + 4));
            description.SetVerticesDirty();
        }
        private void ToggleFavorite() { if (selected != null) ToggleFavorite(selected); }
        private void ToggleFavorite(LevelRecord record)
        {
            var pref = Main.UserData.Get(record.Key); pref.Favorite = !pref.Favorite;
            Save(); QueryNow(true); UpdateDetail();
        }
        private void Play()
        {
            if (selected == null || CarouselMoving || scene.refreshing || scene.initializing) return;
            if (selected.IsFolder) { folderFilter = selected.Key; QueryNow(); return; }
            try
            {
                Main.UserData.LastLevelKey = selected.Key;
                Main.UserData.Get(selected.Key).PlayCount++;
                StatsTracker.Begin(selected.Key);
                GameBridge.Play(scene, selected);
                Main.UserData.Get(selected.Key).LastPlayed = DateTime.UtcNow.Ticks; Save(); Close();
            }
            catch (Exception e) { status.text = Localization.Text(Main.Settings.Language, "loadFailed") + e.Message; Main.Entry.Logger.Error(e.ToString()); }
        }

        private void OpenFolder()
        {
            if (selected == null || string.IsNullOrEmpty(selected.Directory)) return;
            try { Process.Start(new ProcessStartInfo(selected.Directory) { UseShellExecute = true }); }
            catch (Exception e) { status.text = Localization.Text(Main.Settings.Language, "openFolderFailed") + e.Message; }
        }
        private void RefreshLibrary()
        {
            if (scene.refreshing || scene.initializing) return;
            StartCoroutine(RefreshCo());
        }
        private IEnumerator RefreshCo()
        {
            var task = scene.Refresh(false);
            while (!task.IsCompleted) yield return null;
            if (task.IsFaulted) { status.text = Localization.Text(Main.Settings.Language, "refreshFailed"); Main.Entry.Logger.Error(task.Exception.ToString()); }
            else MarkDirty();
        }

        public void Toggle() { if (IsOpen) Close(); else { userClosed = false; Open(); } }
        private void Open()
        {
            if (!GameBridge.IsLibrary(scene) || scene.refreshing || scene.initializing) return;
            IsOpen = true; launcher.SetActive(false);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            ShowBrowser();
        }
        private void ShowBrowser()
        {
            if (!IsOpen) return;
            rootGroup.alpha = 1f;
            root.SetActive(true); Layout();
            Main.Entry.Logger.Log("独立库画布 " + root.GetComponent<Canvas>().isRootCanvas +
                "；屏幕 " + Screen.width + "x" + Screen.height + "；面板 " + shell.rect.size);
        }
        public void Close()
        {
            CloseSummary();
            CloseSettings();
            CloseFilters();
            IsOpen = false; userClosed = true;
            InputCooldownFrame = Time.frameCount + 1;
            if (capture != null) { StopCoroutine(capture); capture = null; }
            if (root) root.SetActive(false);
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            Save();
        }
        private void Save()
        {
            try
            {
                Main.Settings.Save(Main.Entry);
                Main.UserData.Save();
            }
            catch (Exception e) { Main.Entry.Logger.Warning("设置保存失败：" + e.Message); }
        }
        private void OnDestroy()
        {
            IsOpen = false;
            ReleaseWallpaper();
            if (crystalTexture) { UnityEngine.Object.Destroy(crystalTexture); crystalTexture = null; }
            if (trackIcons != null) trackIcons.Dispose();
            if (previews != null) previews.Dispose();
            descriptions.Clear();
            StopAllCoroutines();
            if (root) UnityEngine.Object.Destroy(root);
            if (launcher) UnityEngine.Object.Destroy(launcher);
            if (ownedEventSystem) UnityEngine.Object.Destroy(ownedEventSystem);
            if (iconOffTexture) UnityEngine.Object.Destroy(iconOffTexture);
            if (iconOnTexture) UnityEngine.Object.Destroy(iconOnTexture);
            if (colorWheelTexture) UnityEngine.Object.Destroy(colorWheelTexture);
            if (ui != null) ui.Dispose();
            if (Main.UI == this) Main.UI = null;
        }

        private void OnDisable()
        {
            if (root != null) Close();
        }

        private sealed class Card
        {
            public RectTransform Root;
            private readonly Graphic surface;
            private readonly ChamferedGraphic arrow;
            private readonly Button button;
            private readonly ChartIcon icon;
            private readonly ChartCardText text;
            private readonly Text favoriteLabel;
            private readonly Button favoriteButton;
            private readonly UIFactory ui;
            private LevelRecord record;
            private bool selectedState;
            private float lastClick;
            public Card(UIFactory factory, Transform parent, Action<LevelRecord> select, Action<LevelRecord> star)
            {
                ui = factory;
                var hit = ui.Panel("LevelCard", parent, Color.clear, false);
                hit.canvasRenderer.cullTransparentMesh = false;
                Root = hit.rectTransform;
                arrow = ui.ArrowPanel("ChartFace", Root);
                arrow.raycastTarget = false;
                surface = arrow;
                Root.gameObject.AddComponent<ThemeRole>().Kind = ThemeRole.Card;
                button = Root.gameObject.AddComponent<Button>(); button.targetGraphic = surface;
                UIFactory.SetStates(button, ui.Surface, new Color(.25f, .25f, .25f), new Color(.18f, .18f, .18f));
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() =>
                {
                    if (record == null) return;
                    select(record);
                    if (lastClick > 0 && Time.unscaledTime - lastClick < .30f && Main.UI) Main.UI.Play();
                    lastClick = Time.unscaledTime;
                });
                icon = new ChartIcon(ui, Root);
                text = new ChartCardText(ui, Root, 23, 19, 16);
                UnityEngine.Events.UnityAction toggleStar = () => { if (record != null) star(record); };
                favoriteButton = ui.GlassButton("☆", Root, toggleStar);
                favoriteButton.navigation = new Navigation { mode = Navigation.Mode.None };
                favoriteLabel = favoriteButton.GetComponentInChildren<Text>();
            }
            public void Bind(LevelRecord value, bool starred, bool selected, float x, float y, float width, float height)
            {
                bool changed = record == null || record.Key != value.Key;
                if (changed) lastClick = 0;
                record = value;
                selectedState = selected;
                var role = Root.GetComponent<ThemeRole>();
                if (role) role.Selected = selectedState;
                ui.ApplyRole(role);
                favoriteLabel.text = starred ? "★" : "☆";
                favoriteLabel.color = starred ? new Color(.48f, .34f, .02f) : ui.Muted;
                UIFactory.Place(Root, x, y, width - 5, height - 8);
                float panelWidth = width - 5;
                float panelHeight = height - 8;
                float diamond = 121f;
                float textLeft = diamond + 10;
                float tip = ReferenceLayout.ArrowTip(panelWidth - diamond * .5f, panelHeight);
                float textWidth = ReferenceLayout.TextWidth(panelWidth, panelHeight, diamond, 10);
                UIFactory.Place(arrow.rectTransform, diamond * .5f, 0, panelWidth - diamond * .5f, panelHeight);
                icon.Bind(value);
                icon.Place(0, (panelHeight - diamond) * .5f, diamond);
                text.Place(value, textLeft, 34, textWidth, 50, 25);
                UIFactory.Place((RectTransform)favoriteButton.transform, panelWidth - tip - 39, 8, 31, 25);
            }
            public void ApplyThemeState()
            {
                if (record == null) return;
                var role = Root.GetComponent<ThemeRole>();
                if (role) role.Selected = selectedState;
                ui.ApplyRole(role);
            }
            public void UpdateTexture(ColorTrackIcons icons)
            {
                if (!Root.gameObject.activeSelf || record == null) return;
                icon.UpdateTexture(icons);
            }
        }
    }
}
