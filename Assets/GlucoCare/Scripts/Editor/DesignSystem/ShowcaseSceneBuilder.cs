using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.DesignSystem.Showcase;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static GlucoCare.Editor.DesignSystem.UiFactory;

namespace GlucoCare.Editor.DesignSystem
{
    /// <summary>Builds DesignSystemShowcase.unity: every token and component on one scrollable page.</summary>
    static class ShowcaseSceneBuilder
    {
        const float SectionSpacingDp = 32f;

        public static void Build(ComponentPrefabBuilder.Library lib)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = DesignSystemSettings.Instance.Light.Get(ColorToken.Background);
            cameraGo.transform.position = new Vector3(0, 0, -10);

            new GameObject("ThemeManager").AddComponent<ThemeManager>();

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var canvasGo = new GameObject("Canvas", typeof(RectTransform)) { layer = 5 };
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100;
            canvasGo.AddComponent<GraphicRaycaster>();
            canvasGo.AddComponent<GlucoCare.UI.Localization.RtlLayoutMirror>();

            var background = Create("Background", canvasGo.transform);
            Stretch(background);
            Image(background, null, ColorToken.Background);

            var bottomInset = Create("BottomInsetFill", canvasGo.transform);
            Stretch(bottomInset);
            Image(bottomInset, null, ColorToken.Surface);
            bottomInset.AddComponent<SafeAreaFitter>();
            Set(bottomInset.GetComponent<SafeAreaFitter>(), "mode", (int)SafeAreaFitter.FitMode.BottomInset);

            var safe = Create("SafeArea", canvasGo.transform);
            Stretch(safe);
            safe.AddComponent<SafeAreaFitter>();

            float appBarHeight = Dp(DesignTokens.Size.AppBarHeight);
            float navHeight = Dp(DesignTokens.Size.BottomNavHeight);

            BuildAppBar(safe.transform, lib, appBarHeight);
            var content = BuildScrollView(safe.transform, appBarHeight, navHeight);

            var nav = Instantiate(lib.bottomNavBar, safe.transform, "BottomNavBar");
            var navRt = Rect(nav);
            navRt.anchorMin = new Vector2(0, 0);
            navRt.anchorMax = new Vector2(1, 0);
            navRt.pivot = new Vector2(0.5f, 0);
            navRt.offsetMin = Vector2.zero;
            navRt.offsetMax = new Vector2(0, navHeight);

            var modal = Instantiate(lib.modalDialog, canvasGo.transform, "ModalDialog");
            Stretch(modal);

            BuildThemeRow(content, lib);
            BuildColors(content);
            BuildTypography(content);
            BuildSpacing(content);
            BuildRadiiAndElevation(content, lib);
            BuildButtons(content, lib, modal.GetComponent<ModalDialog>());
            BuildInputs(content, lib);
            BuildCardsAndRows(content, lib);
            BuildStatus(content, lib);
            BuildFooter(content);

            RefreshThemes(canvasGo);
            DesignSystemPaths.Ensure(DesignSystemPaths.Scenes);
            EditorSceneManager.SaveScene(scene, DesignSystemPaths.ShowcaseScene);
        }

        // ---------- Frame ----------

        static void BuildAppBar(Transform parent, ComponentPrefabBuilder.Library lib, float height)
        {
            var bar = Create("AppBar", parent);
            var rt = Rect(bar);
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(0, -height);
            rt.offsetMax = Vector2.zero;
            Image(bar, null, ColorToken.Background, raycast: true);
            HStack(bar, Dp(DesignTokens.Spacing.SM), Pad(Dp(DesignTokens.Spacing.Gutter), Dp(DesignTokens.Spacing.MD), 0, 0), TextAnchor.MiddleLeft);

            var title = Text(bar.transform, "Title", "Design system", TextStyle.H2, ColorToken.TextPrimary, TextAlignmentOptions.MidlineLeft, wrap: false);
            Layout(title.gameObject, flexibleWidth: 1);

            var divider = Create("Divider", bar.transform);
            divider.AddComponent<LayoutElement>().ignoreLayout = true;
            var drt = Rect(divider);
            drt.anchorMin = new Vector2(0, 0);
            drt.anchorMax = new Vector2(1, 0);
            drt.pivot = new Vector2(0.5f, 0);
            drt.offsetMin = Vector2.zero;
            drt.offsetMax = new Vector2(0, Dp(DesignTokens.Size.StrokeHairline));
            Image(divider, null, ColorToken.Divider);
        }

        /// <summary>Settings-style row hosting the live Light/Dark switch.</summary>
        static void BuildThemeRow(Transform content, ComponentPrefabBuilder.Library lib)
        {
            var row = Create("ThemeRow", content);
            VStack(row, 0, Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.XS), Dp(DesignTokens.Spacing.XS)));
            Layer(row.transform, "Fill", Shapes.fillLg, ColorToken.Surface);
            Layer(row.transform, "Stroke", Shapes.strokeLg, ColorToken.Border);
            Instantiate(lib.themeToggle, row.transform, "ThemeToggle");
        }

        static Transform BuildScrollView(Transform parent, float top, float bottom)
        {
            var scrollGo = Create("ScrollView", parent);
            Stretch(scrollGo, 0, 0, top, bottom);
            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.scrollSensitivity = 60f;

            var viewport = Create("Viewport", scrollGo.transform);
            Stretch(viewport);
            var hit = Image(viewport, null, null, raycast: true);
            hit.color = Color.clear;
            viewport.AddComponent<RectMask2D>();

            var content = Create("Content", viewport.transform);
            var rt = Rect(content);
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            float gutter = Dp(DesignTokens.Spacing.Gutter);
            VStack(content, Dp(SectionSpacingDp), Pad(gutter, gutter, Dp(DesignTokens.Spacing.LG), Dp(DesignTokens.Spacing.XXL)));
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = Rect(viewport);
            scroll.content = rt;
            return content.transform;
        }

        static Transform Section(Transform content, string title, string description)
        {
            var section = Create("Section_" + title.Replace(" ", ""), content);
            VStack(section, Dp(DesignTokens.Spacing.SM), Pad(0));
            Text(section.transform, "Title", title, TextStyle.H2, ColorToken.TextPrimary);
            if (!string.IsNullOrEmpty(description))
                Text(section.transform, "Description", description, TextStyle.Body, ColorToken.TextSecondary);
            return section.transform;
        }

        static Transform Row(Transform parent, string name, float spacingDp, TextAnchor alignment = TextAnchor.MiddleLeft, bool controlSize = true)
        {
            var row = Create(name, parent);
            var group = HStack(row, Dp(spacingDp), Pad(0), alignment);
            group.childControlWidth = controlSize;
            group.childControlHeight = controlSize;
            return row.transform;
        }

        // ---------- Tokens ----------

        static void BuildColors(Transform content)
        {
            var section = Section(content, "Colour", "Semantic tokens. Values and contrast ratios update live when the theme changes.");
            var groups = new (string title, (ColorToken token, ColorToken? against, float min)[] items)[]
            {
                ("Surfaces", new (ColorToken, ColorToken?, float)[]
                {
                    (ColorToken.Background, null, 0), (ColorToken.Surface, null, 0), (ColorToken.SurfaceElevated, null, 0),
                    (ColorToken.SurfaceSunken, null, 0), (ColorToken.Border, null, 0), (ColorToken.BorderStrong, ColorToken.Surface, Contrast.AANonText),
                    (ColorToken.Divider, null, 0), (ColorToken.Scrim, null, 0), (ColorToken.Shadow, null, 0),
                }),
                ("Text", new (ColorToken, ColorToken?, float)[]
                {
                    (ColorToken.TextPrimary, ColorToken.Background, Contrast.AANormalText), (ColorToken.TextSecondary, ColorToken.Surface, Contrast.AANormalText),
                    (ColorToken.TextTertiary, ColorToken.Surface, Contrast.AANormalText), (ColorToken.TextDisabled, null, 0),
                    (ColorToken.TextOnAccent, ColorToken.Accent, Contrast.AANormalText),
                }),
                ("Accent", new (ColorToken, ColorToken?, float)[]
                {
                    (ColorToken.Accent, ColorToken.Surface, Contrast.AANonText), (ColorToken.AccentPressed, null, 0),
                    (ColorToken.AccentSubtle, null, 0), (ColorToken.AccentText, ColorToken.Background, Contrast.AANormalText),
                    (ColorToken.FillDisabled, null, 0),
                }),
                ("Status", new (ColorToken, ColorToken?, float)[]
                {
                    (ColorToken.StatusLow, ColorToken.StatusLowSubtle, Contrast.AANormalText), (ColorToken.StatusLowSubtle, null, 0),
                    (ColorToken.StatusInRange, ColorToken.StatusInRangeSubtle, Contrast.AANormalText), (ColorToken.StatusInRangeSubtle, null, 0),
                    (ColorToken.StatusHigh, ColorToken.StatusHighSubtle, Contrast.AANormalText), (ColorToken.StatusHighSubtle, null, 0),
                    (ColorToken.StatusCritical, ColorToken.Surface, Contrast.AANonText), (ColorToken.TextOnCritical, ColorToken.StatusCritical, Contrast.AANormalText),
                }),
            };

            foreach (var (title, items) in groups)
            {
                Text(section, "Group_" + title, title, TextStyle.H3, ColorToken.TextPrimary);
                foreach (var (token, against, min) in items)
                    Swatch(section, token, against, min);
            }
        }

        static void Swatch(Transform parent, ColorToken token, ColorToken? against, float min)
        {
            var row = Row(parent, "Swatch_" + token, DesignTokens.Spacing.MD);
            Layout(row.gameObject, minHeight: Dp(48));

            var chip = Create("Chip", row);
            Fixed(chip, Dp(48), Dp(48));
            var chipImage = Image(chip, Shapes.fillMd, null);
            Layer(chip.transform, "Outline", Shapes.strokeMd, ColorToken.Border);

            var texts = Create("Texts", row);
            VStack(texts, Dp(2), Pad(0));
            Layout(texts, flexibleWidth: 1);
            var name = Text(texts.transform, "Name", token.ToString(), TextStyle.Label, ColorToken.TextPrimary);
            var value = Text(texts.transform, "Value", "", TextStyle.Caption, ColorToken.TextSecondary);

            var view = row.gameObject.AddComponent<ColorSwatchView>();
            view.EditorConfigure(token, against.HasValue, against ?? ColorToken.Background, min, chipImage, name, value);
        }

        static void BuildTypography(Transform content)
        {
            var section = Section(content, "Typography", "Inter for Latin script. IBM Plex Sans Arabic is bundled for the localization phase (needs shaping/RTL support first). Sizes in sp; 14 sp is the floor.");
            var typography = DesignSystemSettings.Instance.Typography;
            foreach (var spec in typography.Styles)
            {
                var block = Create("Type_" + spec.style, section);
                VStack(block, Dp(2), Pad(0, 0, 0, Dp(DesignTokens.Spacing.XS)));
                string weight = spec.latinFont != null ? spec.latinFont.name.Replace("Inter-", "").Replace(" SDF", "") : "?";
                Text(block.transform, "Meta", $"{spec.style} · {spec.sizeSp:0}/{spec.lineHeightSp:0} sp · {weight} · {spec.usage}", TextStyle.Caption, ColorToken.TextTertiary);
                string sample = spec.style == TextStyle.DisplayMetric ? "112 mg/dL" : "Steady days start with small habits";
                Text(block.transform, "Sample", sample, spec.style, ColorToken.TextPrimary);
            }
        }

        static void BuildSpacing(Transform content)
        {
            var section = Section(content, "Spacing & touch targets", "4/8-based scale in dp (1 dp = 3 canvas units at the 1080 reference width).");
            var steps = new (string name, float dp)[]
            {
                ("XXS", DesignTokens.Spacing.XXS), ("XS", DesignTokens.Spacing.XS), ("SM", DesignTokens.Spacing.SM), ("MD", DesignTokens.Spacing.MD),
                ("LG", DesignTokens.Spacing.LG), ("XL", DesignTokens.Spacing.XL), ("XXL", DesignTokens.Spacing.XXL), ("XXXL", DesignTokens.Spacing.XXXL),
            };
            foreach (var (name, dp) in steps)
            {
                var row = Row(section, "Space_" + name, DesignTokens.Spacing.MD);
                var label = Text(row, "Label", $"{name} · {dp:0} dp", TextStyle.Caption, ColorToken.TextSecondary, TextAlignmentOptions.MidlineLeft, wrap: false);
                Layout(label.gameObject, minWidth: Dp(110), preferredWidth: Dp(110));
                var bar = Create("Bar", row);
                Fixed(bar, Dp(dp), Dp(8));
                Image(bar, null, ColorToken.Accent);
            }

            var touch = Row(section, "TouchTarget", DesignTokens.Spacing.MD);
            var box = Create("Box", touch);
            Fixed(box, Dp(DesignTokens.Size.TouchTargetMin), Dp(DesignTokens.Size.TouchTargetMin));
            Image(box, Shapes.fillMd, ColorToken.AccentSubtle);
            Layer(box.transform, "Outline", Shapes.strokeMd, ColorToken.BorderStrong);
            var note = Text(touch, "Note", "48 × 48 dp minimum for every interactive element. Buttons and inputs are 56 dp tall.", TextStyle.Caption, ColorToken.TextSecondary);
            Layout(note.gameObject, flexibleWidth: 1);
        }

        static void BuildRadiiAndElevation(Transform content, ComponentPrefabBuilder.Library lib)
        {
            var section = Section(content, "Radius & elevation", null);
            var row = Row(section, "Radii", DesignTokens.Spacing.SM, TextAnchor.UpperLeft);
            var radii = new (string name, Sprite sprite)[]
            {
                ("SM 8", Shapes.fillSm), ("MD 12", Shapes.fillMd), ("LG 16", Shapes.fillLg), ("XL 24", Shapes.fillXl), ("Full", Shapes.fillPill)
            };
            foreach (var (name, sprite) in radii)
            {
                var item = Create("Radius_" + name, row);
                VStack(item, Dp(4), Pad(0), TextAnchor.UpperCenter, expandWidth: false);
                Layout(item, flexibleWidth: 1);
                var shape = Create("Shape", item.transform);
                Fixed(shape, Dp(52), Dp(52));
                Image(shape, sprite, ColorToken.AccentSubtle);
                Text(item.transform, "Label", name, TextStyle.Caption, ColorToken.TextSecondary, TextAlignmentOptions.Center, wrap: false);
            }

            Elevation(section, lib, "Level 0 · flat", "Hairline border only. Lists, inline groups.", 0);
            Elevation(section, lib, "Level 1 · raised", "Soft 1 dp shadow. Cards.", 1);
            Elevation(section, lib, "Level 2 · overlay", "Stronger 4 dp shadow on an elevated surface. Dialogs, sheets.", 2);
        }

        static void Elevation(Transform parent, ComponentPrefabBuilder.Library lib, string title, string body, int level)
        {
            var card = Instantiate(lib.card, parent, "Elevation_" + level);
            card.transform.Find("Title").GetComponent<TMP_Text>().text = title;
            card.transform.Find("Body").GetComponent<TMP_Text>().text = body;
            var shadow = card.transform.Find("Shadow").gameObject;
            if (level == 0)
            {
                shadow.SetActive(false);
                return;
            }
            if (level == 2)
            {
                Set(shadow.GetComponent<ThemedGraphic>(), "token", (int)ColorToken.ShadowStrong);
                Set(card.transform.Find("Fill").GetComponent<ThemedGraphic>(), "token", (int)ColorToken.SurfaceElevated);
                int inset = ShapeSpriteGenerator.ShadowInsetPx;
                float offset = Dp(DesignTokens.Elevation.Level2OffsetY);
                var rt = Rect(shadow);
                rt.offsetMin = new Vector2(-inset, -(inset + offset));
                rt.offsetMax = new Vector2(inset, inset - offset);
            }
        }

        // ---------- Components ----------

        static void BuildButtons(Transform content, ComponentPrefabBuilder.Library lib, ModalDialog modal)
        {
            var section = Section(content, "Buttons", "Primary for the main action on a screen, secondary for alternatives, text for low-emphasis actions.");
            SetLabel(Instantiate(lib.buttonPrimary, section, "Primary"), "Save reading");
            SetLabel(Instantiate(lib.buttonSecondary, section, "Secondary"), "Add a note");

            var textRow = Row(section, "TextButtons", DesignTokens.Spacing.SM);
            SetLabel(Instantiate(lib.buttonText, textRow, "TextButton"), "Learn more");

            var disabled = Instantiate(lib.buttonPrimary, section, "PrimaryDisabled");
            SetLabel(disabled, "Unavailable");
            disabled.GetComponent<Button>().interactable = false;
            Set(disabled.transform.Find("Label").GetComponent<ThemedText>(), "color", (int)ColorToken.TextDisabled);

            var open = Instantiate(lib.buttonSecondary, section, "OpenDialog");
            SetLabel(open, "Open dialog");
            UnityEventTools.AddPersistentListener(open.GetComponent<Button>().onClick, modal.Show);
        }

        static void BuildInputs(Transform content, ComponentPrefabBuilder.Library lib)
        {
            var section = Section(content, "Text input", "Focus is shown by a 2 dp accent border, not colour alone.");
            var note = Instantiate(lib.textField, section, "Field_Note");
            SetLabel(note, "Note");
            SetLabel(note, "Optional. Visible only to you.", "Helper");
            note.transform.Find("Input/Text Area/Placeholder").GetComponent<TMP_Text>().text = "Add a note";

            var value = Instantiate(lib.textField, section, "Field_Value");
            SetLabel(value, "Reading (sample)");
            SetLabel(value, "Synthetic value for layout only.", "Helper");
            value.transform.Find("Input/Text Area/Placeholder").GetComponent<TMP_Text>().text = "mg/dL";
            var field = value.transform.Find("Input").GetComponent<TMP_InputField>();
            field.contentType = TMP_InputField.ContentType.DecimalNumber;
            field.text = "112";
        }

        static void BuildCardsAndRows(Transform content, ComponentPrefabBuilder.Library lib)
        {
            var section = Section(content, "Card", null);
            var card = Instantiate(lib.card, section, "Card_Reading");
            card.transform.Find("Title").GetComponent<TMP_Text>().text = "Latest reading";
            var body = card.transform.Find("Body").GetComponent<TMP_Text>();
            body.text = "Today, 08:15 · Synthetic sample data";
            Set(body.GetComponent<ThemedText>(), "style", (int)TextStyle.Caption);

            var metric = Row(card.transform, "Metric", DesignTokens.Spacing.XS, TextAnchor.LowerLeft);
            Text(metric, "Value", "112", TextStyle.DisplayMetric, ColorToken.TextPrimary, TextAlignmentOptions.BottomLeft, wrap: false);
            Text(metric, "Unit", "mg/dL", TextStyle.BodyLarge, ColorToken.TextSecondary, TextAlignmentOptions.BottomLeft, wrap: false);

            var chipRow = Row(card.transform, "ChipRow", DesignTokens.Spacing.XS, TextAnchor.MiddleLeft, controlSize: false);
            Layout(chipRow.gameObject, minHeight: Dp(DesignTokens.Size.ChipHeight));
            Chip(lib, chipRow, StatusLevel.InRange);

            var lists = Section(content, "List rows", "Full-width rows, 72 dp minimum height, inset dividers.");
            var group = Create("ListGroup", lists);
            VStack(group, 0, Pad(0));
            var rows = new (IconId icon, string title, string subtitle, string value)[]
            {
                (IconId.Clock, "Before breakfast", "Today, 07:40", "96 mg/dL"),
                (IconId.List, "Logbook", "12 entries this week", ""),
                (IconId.Chart, "Weekly summary", "Sample data", "7 days"),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var (icon, title, subtitle, value) = rows[i];
                var row = Instantiate(lib.listRow, group.transform, "Row_" + i);
                row.transform.Find("Leading/Icon").GetComponent<Image>().sprite = Shapes.GetIcon(icon);
                row.transform.Find("Texts/Title").GetComponent<TMP_Text>().text = title;
                row.transform.Find("Texts/Subtitle").GetComponent<TMP_Text>().text = subtitle;
                row.transform.Find("Value").GetComponent<TMP_Text>().text = value;
                if (i == rows.Length - 1) row.transform.Find("Divider").gameObject.SetActive(false);
            }

            var headers = Section(content, "Section header", null);
            Instantiate(lib.sectionHeader, headers, "SectionHeader").transform.Find("Title").GetComponent<TMP_Text>().text = "Recent readings";
        }

        static void BuildStatus(Transform content, ComponentPrefabBuilder.Library lib)
        {
            var section = Section(content, "Status", "Each level has a distinct icon and label, so status never depends on colour alone.");
            var first = Row(section, "Chips_1", DesignTokens.Spacing.XS, TextAnchor.MiddleLeft, controlSize: false);
            Layout(first.gameObject, minHeight: Dp(DesignTokens.Size.ChipHeight));
            Chip(lib, first, StatusLevel.Low);
            Chip(lib, first, StatusLevel.InRange);
            var second = Row(section, "Chips_2", DesignTokens.Spacing.XS, TextAnchor.MiddleLeft, controlSize: false);
            Layout(second.gameObject, minHeight: Dp(DesignTokens.Size.ChipHeight));
            Chip(lib, second, StatusLevel.High);
            Chip(lib, second, StatusLevel.Critical);

            Text(section, "Navigation", "Bottom navigation is pinned below. The selected item has an indicator pill and a heavier label, as well as the accent colour.", TextStyle.Caption, ColorToken.TextTertiary);
        }

        static void Chip(ComponentPrefabBuilder.Library lib, Transform parent, StatusLevel level)
        {
            var chip = Instantiate(lib.statusChip, parent, "Chip_" + level);
            chip.GetComponent<StatusChip>().Level = level;
            Set(chip.GetComponent<StatusChip>(), "level", (int)level);
        }

        static void BuildFooter(Transform content)
        {
            Text(content, "Footer", "GlucoCare design system · Phase 1 · All values shown are synthetic.", TextStyle.Caption, ColorToken.TextTertiary, TextAlignmentOptions.Center);
        }
    }
}
