using GlucoCare.App.Common;
using GlucoCare.App.Glucose;
using GlucoCare.App.Home;
using GlucoCare.Editor.DesignSystem;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Motion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GlucoCare.Editor.DesignSystem.UiFactory;

namespace GlucoCare.Editor.App
{
    /// <summary>Phase 5: Glucose tab, reading editor, confirm dialog and snackbar.</summary>
    static partial class AppSceneBuilder
    {
        // ================= Glucose tab =================

        static GlucoseScreenController BuildGlucoseScreen(Transform parent, ComponentPrefabBuilder.Library lib, Rows rows)
        {
            var screen = Create("Screen_Glucose", parent);
            Stretch(screen);
            var content = ScrollView(screen.transform);
            var c = screen.AddComponent<GlucoseScreenController>();

            var header = Create("Header", content);
            VStack(header, Dp(DesignTokens.Spacing.MD), Pad(0, 0, Dp(DesignTokens.Spacing.XS), 0));
            LText(header.transform, "Title", "glucose.title", TextStyle.H1, ColorToken.TextPrimary);
            var add = Instantiate(lib.buttonPrimary, header.transform, "AddReading");
            SetLabelKey(add, "action.add_reading");
            Set(c, "addReading", add.GetComponent<Button>());

            // Overview: weekly / monthly chart + descriptive statistics.
            SectionTitle(content, "Overview", "glucose.overview", Category.Glucose, IconId.Chart);
            var overview = BuildTrend(lib, content, "Card_Overview", "home.trend.title", "period.7d", "period.30d", new[] { 168, 720 });
            Set(overview, "windowIndex", 0);
            Set(overview.transform.Find("WindowControl").GetComponent<SegmentedControl>(), "selectedIndex", 0);
            Set(c, "overview", overview);

            var stats = Create("Stats", content);
            VStack(stats, Dp(DesignTokens.Spacing.SM), Pad(0));
            var row1 = StatRow(stats.transform, "Row1");
            var row2 = StatRow(stats.transform, "Row2");
            var row3 = StatRow(stats.transform, "Row3");
            var (avgV, avgL) = StatTile(row1, "Stat_Average", Category.Glucose, IconId.Droplet);
            var (cntV, cntL) = StatTile(row1, "Stat_Count", Category.Neutral, IconId.List);
            var (lowV, lowL) = StatTile(row2, "Stat_Lowest", Category.Glucose, IconId.ArrowDown);
            var (highV, highL) = StatTile(row2, "Stat_Highest", Category.Glucose, IconId.ArrowUp);
            var (inV, inL) = StatTile(row3, "Stat_Within", Category.Glucose, IconId.Check);
            Set(c, "averageValue", avgV); Set(c, "averageLabel", avgL);
            Set(c, "countValue", cntV); Set(c, "countLabel", cntL);
            Set(c, "lowestValue", lowV); Set(c, "lowestLabel", lowL);
            Set(c, "highestValue", highV); Set(c, "highestLabel", highL);
            Set(c, "withinValue", inV); Set(c, "withinLabel", inL);
            Set(c, "caveat", Text(content, "Caveat", "", TextStyle.Caption, ColorToken.TextTertiary));

            // History: period, context filter, note search, list grouped by day.
            SectionTitle(content, "History", "glucose.history", Category.Neutral, IconId.List);
            var filters = Create("Filters", content);
            VStack(filters, Dp(DesignTokens.Spacing.SM), Pad(0));
            Set(c, "rangeFilter", Chips(filters.transform, "RangeFilter", new[] { new[] { "period.7d", "period.30d", "period.90d" } }, selected: 1));
            Set(c, "contextFilter", Chips(filters.transform, "ContextFilter", new[]
            {
                new[] { "filter.all", "context.fasting" },
                new[] { "context.before_meal", "context.after_meal" },
                new[] { "context.bedtime", "context.other" },
            }, selected: 0));
            var search = Instantiate(lib.textField, filters.transform, "Search");
            search.transform.Find("Label").gameObject.SetActive(false);
            search.transform.Find("Helper").gameObject.SetActive(false);
            BindKey(search.transform.Find("Input/Text Area/Placeholder").gameObject, "history.search");
            Set(c, "search", search.transform.Find("Input").GetComponent<TMP_InputField>());

            Set(c, "resultCount", Text(content, "ResultCount", "", TextStyle.Caption, ColorToken.TextSecondary));
            var list = Create("List", content);
            VStack(list, Dp(DesignTokens.Spacing.MD), Pad(0));
            Set(c, "list", Rect(list));
            Set(c, "dayGroupPrefab", rows.dayGroup.GetComponent<DayGroupView>());
            Set(c, "rowPrefab", rows.reading.GetComponent<ReadingRowView>());
            Set(c, "emptyState", LText(content, "Empty", "history.empty", TextStyle.Body, ColorToken.TextSecondary, TextAlignmentOptions.Center).gameObject);

            AddReveal(screen, content);
            return c;
        }

        static GameObject BuildDayGroup()
        {
            var go = Create("DayGroup", null);
            Rect(go).sizeDelta = new Vector2(Dp(360), Dp(120));
            VStack(go, Dp(DesignTokens.Spacing.XS), Pad(0));
            var heading = Text(go.transform, "Heading", "Today", TextStyle.LabelStrong, ColorToken.TextSecondary);
            var rows = Create("Rows", go.transform);
            VStack(rows, 0, Pad(0, 0, Dp(4), Dp(4)));
            Layer(rows.transform, "Fill", Shapes.fillLg, ColorToken.Surface);
            Layer(rows.transform, "Stroke", Shapes.strokeLg, ColorToken.Border);
            var view = go.AddComponent<DayGroupView>();
            Set(view, "heading", heading);
            Set(view, "rows", Rect(rows));
            return go;
        }

        static Transform StatRow(Transform parent, string name)
        {
            var row = Create(name, parent);
            HStack(row, Dp(DesignTokens.Spacing.SM), Pad(0), TextAnchor.UpperCenter, expandWidth: true).childForceExpandHeight = true;
            return row.transform;
        }

        static (TMP_Text value, TMP_Text label) StatTile(Transform parent, string name, Category category, IconId icon)
        {
            var tile = Create(name, parent);
            VStack(tile, Dp(DesignTokens.Spacing.XS), Pad(Dp(DesignTokens.Spacing.MD)));
            Layout(tile, minHeight: Dp(112), preferredWidth: 1, flexibleWidth: 1);
            Layer(tile.transform, "Fill", Shapes.fillLg, ColorToken.Surface);
            Layer(tile.transform, "Stroke", Shapes.strokeLg, ColorToken.Border);
            var iconRow = Create("IconRow", tile.transform);
            HStack(iconRow, 0, Pad(0), TextAnchor.MiddleLeft);
            Tile(iconRow.transform, "IconTile", category, icon, 32);
            var value = Text(tile.transform, "Value", "—", TextStyle.H2, ColorToken.TextPrimary, TextAlignmentOptions.Left, wrap: false);
            var label = Text(tile.transform, "Label", "", TextStyle.Caption, ColorToken.TextSecondary);
            return (value, label);
        }

        /// <summary>Single-select chip group; each inner array is one row of chip label keys (or literal text when not localized).</summary>
        static ChoiceChips Chips(Transform parent, string name, string[][] rowsOfKeys, int selected, bool localized = true)
        {
            var group = Create(name, parent);
            VStack(group, Dp(DesignTokens.Spacing.XS), Pad(0));
            var chips = new System.Collections.Generic.List<ChoiceChips.Chip>();
            for (int r = 0; r < rowsOfKeys.Length; r++)
            {
                var row = Create("Row" + r, group.transform);
                HStack(row, Dp(DesignTokens.Spacing.XS), Pad(0), TextAnchor.MiddleLeft);
                foreach (var key in rowsOfKeys[r])
                {
                    var chip = Create("Chip_" + key, row.transform);
                    var fill = Layer(chip.transform, "Fill", Shapes.fillPill, null);
                    fill.raycastTarget = true;
                    var stroke = Layer(chip.transform, "Stroke", Shapes.strokePill, null);
                    var button = chip.AddComponent<Button>();
                    button.targetGraphic = fill;
                    button.transition = Selectable.Transition.None;
                    chip.AddComponent<PressScale>();
                    HStack(chip, Dp(6), Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), 0, 0), TextAnchor.MiddleCenter);
                    Layout(chip, minWidth: Dp(DesignTokens.Size.TouchTargetMin), minHeight: Dp(DesignTokens.Size.TouchTargetMin));
                    var check = Create("Check", chip.transform);
                    Fixed(check, Dp(18), Dp(18));
                    Image(check, Shapes.GetIcon(IconId.Check), ColorToken.AccentText);
                    var label = localized
                        ? LText(chip.transform, "Label", key, TextStyle.Label, ColorToken.TextPrimary, TextAlignmentOptions.Center, wrap: false)
                        : Text(chip.transform, "Label", key, TextStyle.Label, ColorToken.TextPrimary, TextAlignmentOptions.Center, wrap: false);
                    chips.Add(new ChoiceChips.Chip { button = button, fill = fill, stroke = stroke, check = check, label = label.GetComponent<ThemedText>() });
                }
            }
            var control = group.AddComponent<ChoiceChips>();
            control.EditorSetChips(chips.ToArray());
            Set(control, "selectedIndex", selected);
            control.Refresh();
            return control;
        }

        static Button IconButton(Transform parent, string name, IconId icon, bool directional = false, bool backward = false)
        {
            var go = Create(name, parent);
            Fixed(go, Dp(DesignTokens.Size.TouchTargetMin), Dp(DesignTokens.Size.TouchTargetMin));
            var hit = Image(go, Shapes.circle, null, raycast: true);
            hit.color = Color.clear;
            var button = go.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            go.AddComponent<PressScale>();
            var iconGo = Create("Icon", go.transform);
            Center(iconGo, Dp(24), Dp(24));
            Image(iconGo, Shapes.GetIcon(icon), ColorToken.TextSecondary);
            if (directional) Set(iconGo.AddComponent<DirectionalIcon>(), "backward", backward);
            return button;
        }

        // ================= Reading editor =================

        static ReadingEditorSheet BuildReadingEditor(Transform canvas, ComponentPrefabBuilder.Library lib)
        {
            var root = Create("ReadingEditor", canvas);
            Stretch(root);
            var group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;
            var modal = root.AddComponent<ModalDialog>();
            Image(root, null, ColorToken.Background, raycast: true);

            var safe = Create("SafeArea", root.transform);
            Stretch(safe);
            safe.AddComponent<SafeAreaFitter>();

            float headerHeight = Dp(DesignTokens.Size.AppBarHeight), footerHeight = Dp(88);
            var header = Create("Header", safe.transform);
            var hrt = Rect(header);
            hrt.anchorMin = new Vector2(0, 1); hrt.anchorMax = new Vector2(1, 1); hrt.pivot = new Vector2(0.5f, 1);
            hrt.offsetMin = new Vector2(0, -headerHeight); hrt.offsetMax = Vector2.zero;
            HStack(header, Dp(DesignTokens.Spacing.SM), Pad(Gutter, Dp(DesignTokens.Spacing.XS), 0, 0), TextAnchor.MiddleLeft);
            var title = Text(header.transform, "Title", "", TextStyle.H2, ColorToken.TextPrimary, TextAlignmentOptions.MidlineLeft, wrap: false);
            Layout(title.gameObject, preferredWidth: 1, flexibleWidth: 1);
            var close = IconButton(header.transform, "Close", IconId.Close);

            var footer = Create("Footer", safe.transform);
            var frt = Rect(footer);
            frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(1, 0); frt.pivot = new Vector2(0.5f, 0);
            frt.offsetMin = Vector2.zero; frt.offsetMax = new Vector2(0, footerHeight);
            Layer(footer.transform, "Fill", null, ColorToken.Surface);
            HStack(footer, Dp(DesignTokens.Spacing.SM), Pad(Gutter, Gutter, Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD)), TextAnchor.MiddleCenter, expandWidth: true);
            var cancel = Instantiate(lib.buttonSecondary, footer.transform, "Cancel");
            SetLabelKey(cancel, "common.cancel");
            cancel.GetComponent<LayoutElement>().flexibleWidth = 1;
            var save = Instantiate(lib.buttonPrimary, footer.transform, "Save");
            SetLabelKey(save, "entry.save");
            save.GetComponent<LayoutElement>().flexibleWidth = 1;
            TopDivider(footer.transform);

            var body = Create("Body", safe.transform);
            Stretch(body, 0, 0, headerHeight, footerHeight);
            var content = ScrollView(body.transform);

            // Value (large) + unit
            var value = Instantiate(lib.textField, content, "Value");
            SetLabelKey(value, "entry.value");
            value.transform.Find("Helper").gameObject.SetActive(false);
            var valueInputGo = value.transform.Find("Input").gameObject;
            var valueLayout = valueInputGo.GetComponent<LayoutElement>();
            valueLayout.minHeight = valueLayout.preferredHeight = Dp(88);
            Set(valueInputGo.transform.Find("Text Area/Text").GetComponent<ThemedText>(), "style", (int)TextStyle.DisplayMetric);
            // Neutral hint (never an example value) in a calmer size than the entered number.
            var valuePlaceholder = valueInputGo.transform.Find("Text Area/Placeholder");
            Set(valuePlaceholder.GetComponent<ThemedText>(), "style", (int)TextStyle.H3);
            BindKey(valuePlaceholder.gameObject, "entry.value.placeholder");
            // Unit suffix inside the field, on the trailing side; it follows the unit switch.
            float suffixWidth = Dp(120);
            var valueArea = valueInputGo.transform.Find("Text Area").gameObject;
            Stretch(valueArea, Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD) + suffixWidth, Dp(4), Dp(4));
            valueArea.AddComponent<RectMirror>();
            var valueUnit = Text(valueInputGo.transform, "UnitSuffix", "mg/dL", TextStyle.H3, ColorToken.TextSecondary, TextAlignmentOptions.MidlineRight, wrap: false);
            var suffixRt = valueUnit.rectTransform;
            suffixRt.anchorMin = new Vector2(1, 0); suffixRt.anchorMax = new Vector2(1, 1); suffixRt.pivot = new Vector2(1, 0.5f);
            suffixRt.offsetMin = new Vector2(-Dp(DesignTokens.Spacing.MD) - suffixWidth, 0);
            suffixRt.offsetMax = new Vector2(-Dp(DesignTokens.Spacing.MD), 0);
            valueUnit.raycastTarget = false;
            valueUnit.gameObject.AddComponent<RectMirror>();
            var valueInput = valueInputGo.GetComponent<TMP_InputField>();
            valueInput.contentType = TMP_InputField.ContentType.DecimalNumber;
            valueInput.characterLimit = 6;

            var unitBlock = Create("Unit", content);
            VStack(unitBlock, Dp(DesignTokens.Spacing.XS), Pad(0));
            LText(unitBlock.transform, "Label", "entry.unit", TextStyle.Label, ColorToken.TextSecondary);
            var unit = Instantiate(lib.segmentedControl, unitBlock.transform, "UnitControl");
            SetLabelKey(unit.transform.Find("Segment_0").gameObject, "unit.mg_dl");
            SetLabelKey(unit.transform.Find("Segment_1").gameObject, "unit.mmol_l");

            // Date: ‹ value ›
            var dateRow = Create("DateRow", content);
            HStack(dateRow, Dp(DesignTokens.Spacing.XS), Pad(0), TextAnchor.MiddleLeft);
            Layout(dateRow, minHeight: Dp(DesignTokens.Size.TouchTargetMin));
            var dateLabel = LText(dateRow.transform, "Label", "entry.date", TextStyle.Body, ColorToken.TextPrimary, TextAlignmentOptions.MidlineLeft);
            Layout(dateLabel.gameObject, preferredWidth: 1, flexibleWidth: 1);
            var datePrev = IconButton(dateRow.transform, "Previous", IconId.ChevronForward, directional: true, backward: true);
            var dateValue = Text(dateRow.transform, "Value", "", TextStyle.LabelStrong, ColorToken.TextPrimary, TextAlignmentOptions.Center, wrap: false);
            Layout(dateValue.gameObject, minWidth: Dp(120));
            var dateNext = IconButton(dateRow.transform, "Next", IconId.ChevronForward, directional: true);

            // Time: value + Now, then −15 / +15
            var timeRow = Create("TimeRow", content);
            HStack(timeRow, Dp(DesignTokens.Spacing.SM), Pad(0), TextAnchor.MiddleLeft);
            Layout(timeRow, minHeight: Dp(DesignTokens.Size.TouchTargetMin));
            var timeLabel = LText(timeRow.transform, "Label", "entry.time", TextStyle.Body, ColorToken.TextPrimary, TextAlignmentOptions.MidlineLeft);
            Layout(timeLabel.gameObject, preferredWidth: 1, flexibleWidth: 1);
            var timeValue = Text(timeRow.transform, "Value", "", TextStyle.LabelStrong, ColorToken.TextPrimary, TextAlignmentOptions.Center, wrap: false);
            var now = Instantiate(lib.buttonText, timeRow.transform, "Now");
            SetLabelKey(now, "entry.now");
            var stepRow = Create("TimeStepRow", content);
            HStack(stepRow, Dp(DesignTokens.Spacing.SM), Pad(0), TextAnchor.MiddleCenter, expandWidth: true);
            var earlier = Instantiate(lib.buttonSecondary, stepRow.transform, "Earlier");
            SetLabelKey(earlier, "entry.time.earlier");
            earlier.GetComponent<LayoutElement>().flexibleWidth = 1;
            var later = Instantiate(lib.buttonSecondary, stepRow.transform, "Later");
            SetLabelKey(later, "entry.time.later");
            later.GetComponent<LayoutElement>().flexibleWidth = 1;

            // Context
            var contextBlock = Create("Context", content);
            VStack(contextBlock, Dp(DesignTokens.Spacing.XS), Pad(0));
            LText(contextBlock.transform, "Label", "entry.context", TextStyle.Label, ColorToken.TextSecondary);
            var contextChips = Chips(contextBlock.transform, "ContextChips", new[]
            {
                new[] { "context.fasting", "context.before_meal" },
                new[] { "context.after_meal", "context.bedtime" },
                new[] { "context.other" },
            }, selected: 0);

            // Note
            var note = Instantiate(lib.textField, content, "Note");
            SetLabelKey(note, "entry.note");
            note.transform.Find("Helper").gameObject.SetActive(false);
            BindKey(note.transform.Find("Input/Text Area/Placeholder").gameObject, "entry.note.placeholder");
            var noteInput = note.transform.Find("Input").GetComponent<TMP_InputField>();
            noteInput.characterLimit = 200;

            // Error (plain language, icon + text)
            var errorRow = Create("Error", content);
            HStack(errorRow, Dp(DesignTokens.Spacing.XS), Pad(0), TextAnchor.UpperLeft);
            var errorIcon = Create("Icon", errorRow.transform);
            Fixed(errorIcon, Dp(20), Dp(20));
            Image(errorIcon, Shapes.GetIcon(IconId.Alert), ColorToken.StatusLow);
            var errorText = Text(errorRow.transform, "Text", "", TextStyle.Body, ColorToken.StatusLow);
            Layout(errorText.gameObject, preferredWidth: 1, flexibleWidth: 1);
            errorRow.SetActive(false);

            var delete = Instantiate(lib.buttonText, content, "Delete");
            SetLabelKey(delete, "entry.delete");
            Set(delete.transform.Find("Label").GetComponent<ThemedText>(), "color", (int)ColorToken.StatusLow);

            var sheet = root.AddComponent<ReadingEditorSheet>();
            Set(sheet, "sheet", modal);
            Set(sheet, "title", title);
            Set(sheet, "close", close);
            Set(sheet, "valueInput", valueInput);
            Set(sheet, "valueUnit", valueUnit);
            Set(sheet, "unitControl", unit.GetComponent<SegmentedControl>());
            Set(sheet, "dateLabel", dateValue);
            Set(sheet, "datePrevious", datePrev);
            Set(sheet, "dateNext", dateNext);
            Set(sheet, "timeLabel", timeValue);
            Set(sheet, "timeEarlier", earlier.GetComponent<Button>());
            Set(sheet, "timeLater", later.GetComponent<Button>());
            Set(sheet, "timeNow", now.GetComponent<Button>());
            Set(sheet, "contextChips", contextChips);
            Set(sheet, "noteInput", noteInput);
            Set(sheet, "errorRow", errorRow);
            Set(sheet, "errorText", errorText);
            Set(sheet, "save", save.GetComponent<Button>());
            Set(sheet, "cancel", cancel.GetComponent<Button>());
            Set(sheet, "delete", delete.GetComponent<Button>());
            Set(sheet, "scroll", body.GetComponentInChildren<ScrollRect>());
            return sheet;
        }

        // ================= Confirm dialog =================

        static ConfirmDialog BuildConfirmDialog(Transform canvas, ComponentPrefabBuilder.Library lib)
        {
            var root = Create("ConfirmDialog", canvas);
            Stretch(root);
            var group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;
            var modal = root.AddComponent<ModalDialog>();

            var scrim = Create("Scrim", root.transform);
            Stretch(scrim);
            Image(scrim, null, ColorToken.Scrim, raycast: true);

            var panel = Create("Panel", root.transform);
            var rt = Rect(panel);
            rt.anchorMin = new Vector2(0, 0.5f); rt.anchorMax = new Vector2(1, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(Dp(DesignTokens.Spacing.LG), 0); rt.offsetMax = new Vector2(-Dp(DesignTokens.Spacing.LG), 0);
            VStack(panel, Dp(DesignTokens.Spacing.MD), Pad(Dp(DesignTokens.Spacing.LG)));
            panel.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ComponentPrefabBuilder.AddSurfaceLayers(panel, Shapes.fillXl, Shapes.strokeXl, ColorToken.SurfaceElevated, ColorToken.ShadowStrong, DesignTokens.Elevation.Level2OffsetY);

            var iconRow = Create("IconRow", panel.transform);
            HStack(iconRow, 0, Pad(0), TextAnchor.MiddleLeft);
            var icon = Tile(iconRow.transform, "IconTile", Category.Neutral, IconId.Alert, 48);
            var title = Text(panel.transform, "Title", "", TextStyle.H3, ColorToken.TextPrimary);
            var body = Text(panel.transform, "Body", "", TextStyle.Body, ColorToken.TextSecondary);

            var actions = Create("Actions", panel.transform);
            HStack(actions, Dp(DesignTokens.Spacing.SM), Pad(0, 0, Dp(DesignTokens.Spacing.XS), 0), TextAnchor.MiddleRight, expandWidth: true);
            var secondary = Instantiate(lib.buttonSecondary, actions.transform, "Secondary");
            secondary.GetComponent<LayoutElement>().flexibleWidth = 1;
            var primary = Instantiate(lib.buttonPrimary, actions.transform, "Primary");
            primary.GetComponent<LayoutElement>().flexibleWidth = 1;

            var dialog = root.AddComponent<ConfirmDialog>();
            Set(dialog, "dialog", modal);
            Set(dialog, "title", title);
            Set(dialog, "body", body);
            Set(dialog, "primary", primary.GetComponent<Button>());
            Set(dialog, "primaryLabel", primary.transform.Find("Label").GetComponent<TMP_Text>());
            Set(dialog, "secondary", secondary.GetComponent<Button>());
            Set(dialog, "secondaryLabel", secondary.transform.Find("Label").GetComponent<TMP_Text>());
            Set(dialog, "icon", icon);
            return dialog;
        }

        // ================= Snackbar =================

        static Snackbar BuildSnackbar(Transform safe)
        {
            float nav = Dp(DesignTokens.Size.BottomNavHeight);
            var root = Create("Snackbar", safe);
            var rt = Rect(root);
            rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(1, 0); rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = new Vector2(Gutter, nav + Dp(DesignTokens.Spacing.SM));
            rt.offsetMax = new Vector2(-Gutter, nav + Dp(DesignTokens.Spacing.SM) + Dp(64));
            root.AddComponent<CanvasGroup>();
            // Inverse surface: text-primary fill with background-coloured text (high contrast in both themes).
            Layer(root.transform, "Fill", Shapes.fillMd, ColorToken.TextPrimary);
            HStack(root, Dp(DesignTokens.Spacing.SM), Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.XS), 0, 0), TextAnchor.MiddleLeft);
            var message = Text(root.transform, "Message", "", TextStyle.Body, ColorToken.Background, TextAlignmentOptions.MidlineLeft);
            Layout(message.gameObject, preferredWidth: 1, flexibleWidth: 1);

            var action = Create("Action", root.transform);
            var hit = Image(action, null, null, raycast: true);
            hit.color = Color.clear;
            var button = action.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            action.AddComponent<PressScale>();
            HStack(action, 0, Pad(Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.SM), 0, 0), TextAnchor.MiddleCenter);
            Layout(action, minWidth: Dp(DesignTokens.Size.TouchTargetMin), minHeight: Dp(DesignTokens.Size.TouchTargetMin));
            var actionLabel = Text(action.transform, "Label", "", TextStyle.LabelStrong, ColorToken.AccentSubtle, TextAlignmentOptions.Center, wrap: false);

            var snackbar = root.AddComponent<Snackbar>();
            Set(snackbar, "message", message);
            Set(snackbar, "action", button);
            Set(snackbar, "actionLabel", actionLabel);
            return snackbar;
        }
    }
}
