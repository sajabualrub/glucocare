using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using static GlucoCare.Editor.DesignSystem.UiFactory;

namespace GlucoCare.Editor.DesignSystem
{
    /// <summary>Builds the base component prefabs from real uGUI objects.</summary>
    static class ComponentPrefabBuilder
    {
        public sealed class Library
        {
            public GameObject buttonPrimary, buttonSecondary, buttonText, textField, card, listRow,
                statusChip, bottomNavItem, bottomNavBar, modalDialog, sectionHeader, themeToggle, segmentedControl;
        }

        enum ButtonKind { Primary, Secondary, Text }

        public static Library BuildAll()
        {
            DesignSystemPaths.Ensure(DesignSystemPaths.Prefabs);
            var lib = new Library();
            lib.buttonPrimary = Save(BuildButton("Button_Primary", "Primary action", ButtonKind.Primary));
            lib.buttonSecondary = Save(BuildButton("Button_Secondary", "Secondary action", ButtonKind.Secondary));
            lib.buttonText = Save(BuildButton("Button_Text", "Text action", ButtonKind.Text));
            lib.textField = Save(BuildTextField());
            lib.card = Save(BuildCard());
            lib.listRow = Save(BuildListRow());
            lib.statusChip = Save(BuildStatusChip());
            lib.sectionHeader = Save(BuildSectionHeader(lib.buttonText));
            lib.bottomNavItem = Save(BuildBottomNavItem());
            lib.bottomNavBar = Save(BuildBottomNavBar(lib.bottomNavItem));
            lib.modalDialog = Save(BuildModalDialog(lib.buttonPrimary, lib.buttonSecondary));
            lib.themeToggle = Save(BuildThemeToggle());
            lib.segmentedControl = Save(BuildSegmentedControl());
            return lib;
        }

        /// <summary>Loads the saved prefabs without rebuilding them.</summary>
        public static Library Load()
        {
            GameObject P(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{DesignSystemPaths.Prefabs}/{name}.prefab");
            return new Library
            {
                buttonPrimary = P("Button_Primary"), buttonSecondary = P("Button_Secondary"), buttonText = P("Button_Text"),
                textField = P("TextField"), card = P("Card"), listRow = P("ListRow"), statusChip = P("StatusChip"),
                bottomNavItem = P("BottomNavItem"), bottomNavBar = P("BottomNavBar"), modalDialog = P("ModalDialog"),
                sectionHeader = P("SectionHeader"), themeToggle = P("ThemeToggle"), segmentedControl = P("SegmentedControl"),
            };
        }

        // ---------- Segmented control ----------

        static GameObject BuildSegmentedControl()
        {
            var go = Create("SegmentedControl", null);
            Rect(go).sizeDelta = new Vector2(Dp(200), Dp(DesignTokens.Size.TouchTargetMin));
            Layer(go.transform, "Track", Shapes.fillPill, ColorToken.SurfaceSunken);
            Layer(go.transform, "TrackStroke", Shapes.strokePill, ColorToken.Border);
            HStack(go, 0, Pad(Dp(DesignTokens.Spacing.XXS)), TextAnchor.MiddleCenter, expandWidth: true);
            Layout(go, minHeight: Dp(DesignTokens.Size.TouchTargetMin), preferredHeight: Dp(DesignTokens.Size.TouchTargetMin));

            string[] options = { "Option A", "Option B" };
            var segments = new SegmentedControl.Segment[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                var seg = Create("Segment_" + i, go.transform);
                var hit = Image(seg, null, null, raycast: true);
                hit.color = Color.clear;
                var button = seg.AddComponent<Button>();
                button.targetGraphic = hit;
                button.transition = Selectable.Transition.None;
                seg.AddComponent<GlucoCare.UI.Motion.PressScale>();
                HStack(seg, 0, Pad(Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.SM), 0, 0), TextAnchor.MiddleCenter);
                Layout(seg, minHeight: Dp(40), flexibleWidth: 1);
                var fill = Layer(seg.transform, "Fill", Shapes.fillPill, null);
                var label = Text(seg.transform, "Label", options[i], TextStyle.Label, ColorToken.TextSecondary, TextAlignmentOptions.Center, wrap: false);
                segments[i] = new SegmentedControl.Segment { button = button, fill = fill, label = label.GetComponent<ThemedText>() };
            }

            var control = go.AddComponent<SegmentedControl>();
            control.EditorSetSegments(segments);
            Set(control, "selectedIndex", 0);
            return go;
        }

        static GameObject Save(GameObject root)
        {
            RefreshThemes(root);
            string path = $"{DesignSystemPaths.Prefabs}/{root.name}.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------- Buttons ----------

        static GameObject BuildButton(string name, string label, ButtonKind kind)
        {
            float height = Dp(kind == ButtonKind.Text ? DesignTokens.Size.TextButtonHeight : DesignTokens.Size.ButtonHeight);
            var go = Create(name, null);
            Rect(go).sizeDelta = new Vector2(Dp(200), height);

            var image = Image(go, Shapes.fillPill, null, raycast: true);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;

            var themed = go.AddComponent<ThemedSelectable>();
            ColorToken labelColor;
            switch (kind)
            {
                case ButtonKind.Primary:
                    Set(themed, "normal", (int)ColorToken.Accent);
                    Set(themed, "pressed", (int)ColorToken.AccentPressed);
                    labelColor = ColorToken.TextOnAccent;
                    break;
                case ButtonKind.Secondary:
                    Set(themed, "normal", (int)ColorToken.Surface);
                    Set(themed, "pressed", (int)ColorToken.AccentSubtle);
                    Layer(go.transform, "Stroke", Shapes.strokePill, ColorToken.BorderStrong);
                    labelColor = ColorToken.AccentText;
                    break;
                default:
                    Set(themed, "normal", (int)ColorToken.AccentSubtle);
                    Set(themed, "pressed", (int)ColorToken.AccentSubtle);
                    Set(themed, "transparentWhenIdle", true);
                    labelColor = ColorToken.AccentText;
                    break;
            }
            Set(themed, "disabled", (int)ColorToken.FillDisabled);

            float padding = Dp(kind == ButtonKind.Text ? DesignTokens.Spacing.MD : DesignTokens.Spacing.LG);
            HStack(go, 0, Pad(padding, padding, 0, 0), TextAnchor.MiddleCenter);
            Text(go.transform, "Label", label, TextStyle.Label, labelColor, TextAlignmentOptions.Center, wrap: false);
            Layout(go, minWidth: Dp(DesignTokens.Size.TouchTargetMin), minHeight: height, preferredHeight: height);
            go.AddComponent<GlucoCare.UI.Motion.PressScale>();
            return go;
        }

        // ---------- Text field ----------

        static GameObject BuildTextField()
        {
            var root = Create("TextField", null);
            Rect(root).sizeDelta = new Vector2(Dp(320), Dp(110));
            VStack(root, Dp(DesignTokens.Spacing.XS), Pad(0));

            Text(root.transform, "Label", "Label", TextStyle.Label, ColorToken.TextSecondary);

            var input = Create("Input", root.transform);
            var fill = Image(input, Shapes.fillMd, ColorToken.Surface, raycast: true);
            Fixed(input, -1, Dp(DesignTokens.Size.InputHeight)).flexibleWidth = 1;

            var border = Layer(input.transform, "Border", Shapes.strokeMd, null);

            var area = Create("Text Area", input.transform);
            Stretch(area, Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), Dp(4), Dp(4));
            area.AddComponent<RectMask2D>();

            var placeholder = Text(area.transform, "Placeholder", "Placeholder", TextStyle.Body, ColorToken.TextTertiary, TextAlignmentOptions.MidlineLeft, wrap: false);
            Stretch(placeholder.gameObject);
            var text = Text(area.transform, "Text", "", TextStyle.Body, ColorToken.TextPrimary, TextAlignmentOptions.MidlineLeft, wrap: false);
            Stretch(text.gameObject);

            var field = input.AddComponent<TMP_InputField>();
            field.textViewport = Rect(area);
            field.textComponent = text;
            field.placeholder = placeholder;
            field.targetGraphic = fill;
            field.transition = Selectable.Transition.None;
            field.fontAsset = text.font;
            field.pointSize = text.fontSize;
            field.lineType = TMP_InputField.LineType.SingleLine;
            field.richText = false;
            field.caretWidth = 3;

            var themed = input.AddComponent<ThemedInputField>();
            Set(themed, "border", border);
            Set(themed, "borderIdle", Shapes.strokeMd);
            Set(themed, "borderFocused", Shapes.strokeMdFocus);

            Text(root.transform, "Helper", "Helper text", TextStyle.Caption, ColorToken.TextTertiary);
            return root;
        }

        // ---------- Surfaces ----------

        /// <summary>Shadow + fill + hairline layers shared by cards and dialogs.</summary>
        public static void AddSurfaceLayers(GameObject go, Sprite fill, Sprite stroke, ColorToken fillToken, ColorToken shadowToken, float offsetDp)
        {
            int inset = ShapeSpriteGenerator.ShadowInsetPx;
            float offset = Dp(offsetDp);
            Layer(go.transform, "Shadow", Shapes.shadow, shadowToken, inset, inset, inset - offset, inset + offset);
            Layer(go.transform, "Fill", fill, fillToken);
            Layer(go.transform, "Stroke", stroke, ColorToken.Border);
        }

        static GameObject BuildCard()
        {
            var go = Create("Card", null);
            Rect(go).sizeDelta = new Vector2(Dp(320), Dp(120));
            VStack(go, Dp(DesignTokens.Spacing.XS), Pad(Dp(DesignTokens.Spacing.Gutter)));
            AddSurfaceLayers(go, Shapes.fillLg, Shapes.strokeLg, ColorToken.Surface, ColorToken.Shadow, DesignTokens.Elevation.Level1OffsetY);

            Text(go.transform, "Title", "Card title", TextStyle.H3, ColorToken.TextPrimary);
            Text(go.transform, "Body", "Supporting content for this card.", TextStyle.Body, ColorToken.TextSecondary);
            return go;
        }

        // ---------- List row ----------

        static GameObject BuildListRow()
        {
            var go = Create("ListRow", null);
            Rect(go).sizeDelta = new Vector2(Dp(360), Dp(DesignTokens.Size.ListRowMin));
            var image = Image(go, null, null, raycast: true);
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            var themed = go.AddComponent<ThemedSelectable>();
            Set(themed, "normal", (int)ColorToken.Surface);
            Set(themed, "pressed", (int)ColorToken.SurfaceSunken);
            Set(themed, "disabled", (int)ColorToken.FillDisabled);

            HStack(go, Dp(DesignTokens.Spacing.SM), Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.SM)));
            Layout(go, minHeight: Dp(DesignTokens.Size.ListRowMin));

            var leading = Create("Leading", go.transform);
            Fixed(leading, Dp(40), Dp(40));
            Image(leading, Shapes.circle, ColorToken.AccentSubtle);
            var icon = Create("Icon", leading.transform);
            Center(icon, Dp(22), Dp(22));
            Image(icon, Shapes.GetIcon(IconId.Clock), ColorToken.AccentText);

            var texts = Create("Texts", go.transform);
            VStack(texts, Dp(2), Pad(0));
            Layout(texts, preferredWidth: 1, flexibleWidth: 1);
            Text(texts.transform, "Title", "Row title", TextStyle.Body, ColorToken.TextPrimary);
            Text(texts.transform, "Subtitle", "Supporting detail", TextStyle.Caption, ColorToken.TextSecondary);

            Text(go.transform, "Value", "Value", TextStyle.LabelStrong, ColorToken.TextPrimary, TextAlignmentOptions.Right, wrap: false);

            var chevron = Create("Chevron", go.transform);
            Fixed(chevron, Dp(20), Dp(20));
            Image(chevron, Shapes.GetIcon(IconId.ChevronForward), ColorToken.TextTertiary);
            chevron.AddComponent<DirectionalIcon>();

            var divider = Create("Divider", go.transform);
            divider.AddComponent<LayoutElement>().ignoreLayout = true;
            var rt = Rect(divider);
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = new Vector2(Dp(DesignTokens.Spacing.MD + 40 + DesignTokens.Spacing.SM), 0);
            rt.offsetMax = new Vector2(0, Dp(DesignTokens.Size.StrokeHairline));
            divider.AddComponent<RectMirror>();
            Image(divider, null, ColorToken.Divider);
            return go;
        }

        // ---------- Status chip ----------

        static GameObject BuildStatusChip()
        {
            var go = Create("StatusChip", null);
            // Background lives on an ignore-layout child: an Image on the root would report the
            // pill sprite's native size as a preferred size and inflate the chip.
            var background = Layer(go.transform, "Background", Shapes.fillPill, ColorToken.StatusInRangeSubtle);
            HStack(go, Dp(6), Pad(Dp(DesignTokens.Spacing.SM), Dp(14), Dp(6), Dp(6)), TextAnchor.MiddleCenter);
            var fitter = go.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var icon = Create("Icon", go.transform);
            Fixed(icon, Dp(DesignTokens.Size.IconSm), Dp(DesignTokens.Size.IconSm));
            Image(icon, Shapes.GetIcon(IconId.Check), ColorToken.StatusInRange);

            var label = Text(go.transform, "Label", "In range", TextStyle.Label, ColorToken.StatusInRange, TextAlignmentOptions.Left, wrap: false);

            var chip = go.AddComponent<StatusChip>();
            Set(chip, "background", background.GetComponent<ThemedGraphic>());
            Set(chip, "icon", icon.GetComponent<ThemedGraphic>());
            Set(chip, "label", label.GetComponent<ThemedText>());
            Set(chip, "level", (int)StatusLevel.InRange);
            return go;
        }

        // ---------- Section header ----------

        static GameObject BuildSectionHeader(GameObject textButton)
        {
            var go = Create("SectionHeader", null);
            Rect(go).sizeDelta = new Vector2(Dp(320), Dp(DesignTokens.Size.TouchTargetMin));
            HStack(go, Dp(DesignTokens.Spacing.MD), Pad(0), TextAnchor.MiddleLeft);
            Layout(go, minHeight: Dp(DesignTokens.Size.TouchTargetMin));

            var title = Text(go.transform, "Title", "Section", TextStyle.H2, ColorToken.TextPrimary);
            Layout(title.gameObject, flexibleWidth: 1);

            var action = Instantiate(textButton, go.transform, "Action");
            SetLabel(action, "See all");
            return go;
        }

        // ---------- Bottom navigation ----------

        static GameObject BuildBottomNavItem()
        {
            var go = Create("BottomNavItem", null);
            Rect(go).sizeDelta = new Vector2(Dp(90), Dp(DesignTokens.Size.BottomNavHeight));
            var hit = Image(go, null, null, raycast: true);
            hit.color = Color.clear;
            var button = go.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;

            VStack(go, Dp(4), Pad(0, 0, Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.XS)), TextAnchor.UpperCenter, expandWidth: false);
            Layout(go, minWidth: Dp(DesignTokens.Size.TouchTargetMin), minHeight: Dp(DesignTokens.Size.BottomNavHeight), flexibleWidth: 1);

            var indicatorGo = Create("Indicator", go.transform);
            Fixed(indicatorGo, Dp(56), Dp(32));
            var indicator = Image(indicatorGo, Shapes.fillPill, null);

            var iconGo = Create("Icon", indicatorGo.transform);
            Center(iconGo, Dp(DesignTokens.Size.IconMd), Dp(DesignTokens.Size.IconMd));
            var icon = Image(iconGo, Shapes.GetIcon(IconId.Home), null);

            var label = Text(go.transform, "Label", "Label", TextStyle.LabelSmall, ColorToken.TextSecondary, TextAlignmentOptions.Center, wrap: false);

            go.AddComponent<GlucoCare.UI.Motion.PressScale>();
            var item = go.AddComponent<BottomNavItem>();
            Set(item, "indicator", indicator);
            Set(item, "icon", icon);
            Set(item, "label", label.GetComponent<ThemedText>());
            return go;
        }

        static GameObject BuildBottomNavBar(GameObject itemPrefab)
        {
            var go = Create("BottomNavBar", null);
            Rect(go).sizeDelta = new Vector2(1080, Dp(DesignTokens.Size.BottomNavHeight));
            Image(go, null, ColorToken.Surface, raycast: true);
            HStack(go, 0, Pad(Dp(DesignTokens.Spacing.XXS), Dp(DesignTokens.Spacing.XXS), 0, 0), TextAnchor.UpperCenter, expandWidth: true);
            Layout(go, minHeight: Dp(DesignTokens.Size.BottomNavHeight), preferredHeight: Dp(DesignTokens.Size.BottomNavHeight));

            var divider = Create("TopDivider", go.transform);
            divider.AddComponent<LayoutElement>().ignoreLayout = true;
            var rt = Rect(divider);
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(0, -Dp(DesignTokens.Size.StrokeHairline));
            rt.offsetMax = Vector2.zero;
            Image(divider, null, ColorToken.Divider);

            // Shared indicator pill that slides between tabs (behind the items, ignores layout).
            var slider = Create("Slider", go.transform);
            slider.AddComponent<LayoutElement>().ignoreLayout = true;
            Center(slider, Dp(56), Dp(32));
            Image(slider, Shapes.fillPill, ColorToken.AccentSubtle);

            var destinations = new[]
            {
                (IconId.Home, "Home", "nav.home"), (IconId.Droplet, "Glucose", "nav.glucose"), (IconId.Pill, "Meds", "nav.meds"),
                (IconId.Bowl, "Nutrition", "nav.nutrition"), (IconId.Person, "Profile", "nav.profile")
            };
            var items = new BottomNavItem[destinations.Length];
            for (int i = 0; i < destinations.Length; i++)
            {
                var (iconId, id, key) = destinations[i];
                var item = Instantiate(itemPrefab, go.transform, "Item_" + id);
                SetLabelKey(item, key);
                item.transform.Find("Indicator/Icon").GetComponent<Image>().sprite = Shapes.GetIcon(iconId);
                items[i] = item.GetComponent<BottomNavItem>();
                Set(items[i], "selected", i == 0);
            }

            var bar = go.AddComponent<BottomNavBar>();
            bar.EditorSetItems(items);
            bar.EditorSetSlider(Rect(slider));
            return go;
        }

        // ---------- Modal dialog ----------

        static GameObject BuildModalDialog(GameObject primary, GameObject secondary)
        {
            var go = Create("ModalDialog", null);
            Rect(go).sizeDelta = new Vector2(1080, 1920);
            var group = go.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            var dialog = go.AddComponent<ModalDialog>();

            var scrim = Create("Scrim", go.transform);
            Stretch(scrim);
            var scrimImage = Image(scrim, null, ColorToken.Scrim, raycast: true);
            var scrimButton = scrim.AddComponent<Button>();
            scrimButton.targetGraphic = scrimImage;
            scrimButton.transition = Selectable.Transition.None;
            UnityEventTools.AddPersistentListener(scrimButton.onClick, dialog.OnScrimTapped);

            var panel = Create("Panel", go.transform);
            var rt = Rect(panel);
            rt.anchorMin = new Vector2(0, 0.5f);
            rt.anchorMax = new Vector2(1, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(Dp(DesignTokens.Spacing.LG), 0);
            rt.offsetMax = new Vector2(-Dp(DesignTokens.Spacing.LG), 0);
            VStack(panel, Dp(DesignTokens.Spacing.MD), Pad(Dp(DesignTokens.Spacing.LG)));
            panel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            AddSurfaceLayers(panel, Shapes.fillXl, Shapes.strokeXl, ColorToken.SurfaceElevated, ColorToken.ShadowStrong, DesignTokens.Elevation.Level2OffsetY);

            Text(panel.transform, "Title", "Dialog title", TextStyle.H3, ColorToken.TextPrimary);
            Text(panel.transform, "Body", "Dialogs are for decisions that need full attention. The screen that opens this shell supplies its content.", TextStyle.Body, ColorToken.TextSecondary);

            var actions = Create("Actions", panel.transform);
            HStack(actions, Dp(DesignTokens.Spacing.SM), Pad(0, 0, Dp(DesignTokens.Spacing.XS), 0), TextAnchor.MiddleRight, expandWidth: true);

            var cancel = Instantiate(secondary, actions.transform, "Cancel");
            SetLabel(cancel, "Cancel");
            cancel.GetComponent<LayoutElement>().flexibleWidth = 1;
            UnityEventTools.AddPersistentListener(cancel.GetComponent<Button>().onClick, dialog.Hide);

            var confirm = Instantiate(primary, actions.transform, "Confirm");
            SetLabel(confirm, "Confirm");
            confirm.GetComponent<LayoutElement>().flexibleWidth = 1;
            UnityEventTools.AddPersistentListener(confirm.GetComponent<Button>().onClick, dialog.Hide);
            return go;
        }

        // ---------- Theme toggle ----------

        static GameObject BuildThemeToggle()
        {
            var go = Create("ThemeToggle", null);
            Rect(go).sizeDelta = new Vector2(Dp(180), Dp(DesignTokens.Size.TouchTargetMin));
            var hit = Image(go, null, null, raycast: true);
            hit.color = Color.clear;
            var toggle = go.AddComponent<Toggle>();
            toggle.targetGraphic = hit;
            toggle.graphic = null;
            toggle.transition = Selectable.Transition.None;
            toggle.isOn = false;

            HStack(go, Dp(DesignTokens.Spacing.SM), Pad(0), TextAnchor.MiddleLeft);
            Layout(go, minHeight: Dp(DesignTokens.Size.TouchTargetMin));

            var title = LText(go.transform, "Label", "settings.dark_mode", TextStyle.Body, ColorToken.TextPrimary, TextAlignmentOptions.MidlineLeft);
            Layout(title.gameObject, flexibleWidth: 1);
            var state = Text(go.transform, "State", "Off", TextStyle.Label, ColorToken.TextSecondary, TextAlignmentOptions.MidlineRight, wrap: false);
            Layout(state.gameObject, minWidth: Dp(28));

            var sw = Create("Switch", go.transform);
            Fixed(sw, Dp(52), Dp(32));
            var trackGo = Create("Track", sw.transform);
            Stretch(trackGo);
            var track = Image(trackGo, Shapes.fillPill, null);
            var borderGo = Create("TrackBorder", sw.transform);
            Stretch(borderGo);
            var trackBorder = Image(borderGo, Shapes.strokePill, null);
            var knobGo = Create("Knob", sw.transform);
            Center(knobGo, Dp(24), Dp(24));
            var knob = Image(knobGo, Shapes.circle, null);

            var themeToggle = go.AddComponent<ThemeToggle>();
            Set(themeToggle, "track", track);
            Set(themeToggle, "trackBorder", trackBorder);
            Set(themeToggle, "knob", Rect(knobGo));
            Set(themeToggle, "knobImage", knob);
            Set(themeToggle, "stateLabel", state);
            Set(themeToggle, "knobTravel", Dp(52 - 32));
            return go;
        }
    }
}
