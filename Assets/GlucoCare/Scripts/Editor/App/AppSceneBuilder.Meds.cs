using GlucoCare.App.Glucose;
using GlucoCare.App.Meds;
using GlucoCare.Editor.DesignSystem;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Motion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GlucoCare.Editor.DesignSystem.UiFactory;

namespace GlucoCare.Editor.App
{
    /// <summary>Phase 6: Meds tab, dose sheet, medication editor and their row prefabs.</summary>
    static partial class AppSceneBuilder
    {
        // ================= Row prefabs =================

        /// <summary>Whole-row tap target: transparent at rest, sunken tint when pressed.</summary>
        static Button RowButton(GameObject go)
        {
            var hit = Image(go, null, null, raycast: true);
            var button = go.AddComponent<Button>();
            button.targetGraphic = hit;
            var tint = go.AddComponent<ThemedSelectable>();
            Set(tint, "normal", (int)ColorToken.SurfaceSunken);
            Set(tint, "pressed", (int)ColorToken.SurfaceSunken);
            Set(tint, "disabled", (int)ColorToken.Surface);
            Set(tint, "transparentWhenIdle", true);
            return button;
        }

        static GameObject BuildDoseRow(ComponentPrefabBuilder.Library lib)
        {
            var go = RowShell("DoseRow");
            var button = RowButton(go);
            Leading(go, IconId.Pill, Category.Medication);
            var (title, subtitle) = Texts(go);
            var texts = title.transform.parent;
            texts.GetComponent<VerticalLayoutGroup>().spacing = Dp(4);

            var status = Create("Status", texts);
            HStack(status, Dp(6), Pad(0), TextAnchor.MiddleLeft);
            var iconGo = Create("Icon", status.transform);
            Fixed(iconGo, Dp(18), Dp(18));
            var icon = Image(iconGo, Shapes.GetIcon(IconId.Calendar), ColorToken.TextSecondary);
            var label = Text(status.transform, "Label", "Upcoming", TextStyle.LabelSmallStrong, ColorToken.TextSecondary, TextAlignmentOptions.Left);
            Layout(label.gameObject, preferredWidth: 1, flexibleWidth: 1);

            var action = Create("Action", texts);
            HStack(action, 0, Pad(0, 0, Dp(DesignTokens.Spacing.XXS), 0), TextAnchor.MiddleLeft);
            var mark = Instantiate(lib.buttonSecondary, action.transform, "MarkTaken");
            SetLabelKey(mark, "home.meds.mark_taken");
            var le = mark.GetComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = Dp(DesignTokens.Size.TouchTargetMin);
            le.flexibleWidth = 0;
            mark.GetComponent<HorizontalLayoutGroup>().padding = Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), 0, 0);

            var divider = Divider(go);
            var view = go.AddComponent<DoseRowView>();
            Set(view, "button", button);
            Set(view, "title", title);
            Set(view, "subtitle", subtitle);
            Set(view, "statusIcon", icon);
            Set(view, "statusIconTheme", icon.GetComponent<ThemedGraphic>());
            Set(view, "statusLabel", label);
            Set(view, "statusLabelTheme", label.GetComponent<ThemedText>());
            Set(view, "markTaken", mark.GetComponent<Button>());
            Set(view, "divider", divider);
            return go;
        }

        static GameObject BuildMedicationListRow()
        {
            var go = RowShell("MedicationListRow");
            var button = RowButton(go);
            Leading(go, IconId.Pill, Category.Medication);
            var (title, subtitle) = Texts(go);
            var detail = Text(title.transform.parent, "Detail", "", TextStyle.Caption, ColorToken.TextTertiary);

            // "Paused" badge: icon + word on a sunken pill (never colour alone).
            var badge = Create("Paused", title.transform.parent);
            var badgeRow = HStack(badge, Dp(4), Pad(Dp(10), Dp(10), Dp(4), Dp(4)), TextAnchor.MiddleLeft);
            badgeRow.childControlWidth = true;
            Layer(badge.transform, "Fill", Shapes.fillPill, ColorToken.SurfaceSunken);
            var badgeIcon = Create("Icon", badge.transform);
            Fixed(badgeIcon, Dp(16), Dp(16));
            Image(badgeIcon, Shapes.GetIcon(IconId.Clock), ColorToken.TextSecondary);
            LText(badge.transform, "Label", "meds.paused", TextStyle.LabelSmallStrong, ColorToken.TextSecondary, TextAlignmentOptions.Left, wrap: false);
            var badgeFit = badge.AddComponent<ContentSizeFitter>();
            badgeFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var badgeWrap = Create("PausedRow", title.transform.parent);
            HStack(badgeWrap, 0, Pad(0, 0, Dp(4), 0), TextAnchor.MiddleLeft);
            badge.transform.SetParent(badgeWrap.transform, false);
            badgeWrap.SetActive(false);

            var chevron = Create("Chevron", go.transform);
            Fixed(chevron, Dp(20), Dp(20));
            Image(chevron, Shapes.GetIcon(IconId.ChevronForward), ColorToken.TextTertiary);
            chevron.AddComponent<DirectionalIcon>();

            var divider = Divider(go);
            var view = go.AddComponent<MedicationListRowView>();
            Set(view, "button", button);
            Set(view, "title", title);
            Set(view, "subtitle", subtitle);
            Set(view, "detail", detail);
            Set(view, "pausedBadge", badgeWrap);
            Set(view, "divider", divider);
            return go;
        }

        static GameObject BuildRecordedRow()
        {
            var go = Create("RecordedDosesRow", null);
            Rect(go).sizeDelta = new Vector2(Dp(360), Dp(72));
            VStack(go, Dp(6), Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.SM)));
            var title = Text(go.transform, "Title", "Medication", TextStyle.Body, ColorToken.TextPrimary);
            var detail = Text(go.transform, "Detail", "0 of 0", TextStyle.Caption, ColorToken.TextSecondary);
            var bar = Bar(go.transform, "Bar", 10);
            var view = go.AddComponent<RecordedDosesRowView>();
            Set(view, "title", title);
            Set(view, "detail", detail);
            Set(view, "bar", bar);
            return go;
        }

        /// <summary>Round-capped bar (track + accent fill) of the given height in dp.</summary>
        static PillBar Bar(Transform parent, string name, float heightDp)
        {
            var bar = Create(name, parent);
            Layout(bar, minHeight: Dp(heightDp), preferredHeight: Dp(heightDp), flexibleWidth: 1);
            var track = Layer(bar.transform, "Track", Shapes.fillPill, ColorToken.SurfaceSunken);
            var fill = Create("Fill", bar.transform);
            fill.AddComponent<LayoutElement>().ignoreLayout = true;
            var fillImage = Image(fill, Shapes.fillPill, ColorToken.Accent);
            var pill = bar.AddComponent<PillBar>();
            pill.EditorSet(track, fillImage);
            return pill;
        }

        static GameObject BuildScheduleTimeRow(ComponentPrefabBuilder.Library lib)
        {
            var go = Create("ScheduleTimeRow", null);
            Rect(go).sizeDelta = new Vector2(Dp(360), Dp(112));
            VStack(go, Dp(DesignTokens.Spacing.XXS), Pad(Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.XS), Dp(DesignTokens.Spacing.XS)));
            Layer(go.transform, "Fill", Shapes.fillLg, ColorToken.Surface);
            Layer(go.transform, "Stroke", Shapes.strokeLg, ColorToken.Border);

            var timeRow = Create("TimeRow", go.transform);
            HStack(timeRow, Dp(DesignTokens.Spacing.XS), Pad(0), TextAnchor.MiddleLeft);
            var earlier = IconButton(timeRow.transform, "Earlier", IconId.ChevronForward, directional: true, backward: true);
            var time = Text(timeRow.transform, "Time", "08:00", TextStyle.H3, ColorToken.TextPrimary, TextAlignmentOptions.Center, wrap: false);
            Layout(time.gameObject, minWidth: Dp(104));
            var later = IconButton(timeRow.transform, "Later", IconId.ChevronForward, directional: true);
            var spacer = Create("Spacer", timeRow.transform);
            Layout(spacer, preferredWidth: 1, flexibleWidth: 1);
            var remove = IconButton(timeRow.transform, "Remove", IconId.Close);

            var reminderGo = Create("Reminder", go.transform);
            var hit = Image(reminderGo, null, null, raycast: true);
            hit.color = Color.clear;
            var reminder = reminderGo.AddComponent<Button>();
            reminder.targetGraphic = hit;
            reminder.transition = Selectable.Transition.None;
            reminderGo.AddComponent<PressScale>();
            HStack(reminderGo, Dp(DesignTokens.Spacing.XS), Pad(Dp(DesignTokens.Spacing.XS), 0, 0, 0), TextAnchor.MiddleLeft);
            Layout(reminderGo, minHeight: Dp(DesignTokens.Size.TouchTargetMin));
            var bell = Create("Icon", reminderGo.transform);
            Fixed(bell, Dp(20), Dp(20));
            Image(bell, Shapes.GetIcon(IconId.Bell), ColorToken.AccentText);
            var reminderLabel = Text(reminderGo.transform, "Label", "Remind at this time", TextStyle.LabelStrong, ColorToken.AccentText, TextAlignmentOptions.MidlineLeft);
            Layout(reminderLabel.gameObject, preferredWidth: 1, flexibleWidth: 1);

            var view = go.AddComponent<ScheduleTimeRowView>();
            Set(view, "timeLabel", time);
            Set(view, "earlier", earlier);
            Set(view, "later", later);
            Set(view, "reminder", reminder);
            Set(view, "reminderLabel", reminderLabel);
            Set(view, "remove", remove);
            return go;
        }

        // ================= Meds tab =================

        static MedsScreenController BuildMedsScreen(Transform parent, ComponentPrefabBuilder.Library lib, Rows rows)
        {
            var screen = Create("Screen_Meds", parent);
            Stretch(screen);
            var content = ScrollView(screen.transform);
            var c = screen.AddComponent<MedsScreenController>();

            var header = Create("Header", content);
            VStack(header, Dp(DesignTokens.Spacing.MD), Pad(0, 0, Dp(DesignTokens.Spacing.XS), 0));
            LText(header.transform, "Title", "meds.title", TextStyle.H1, ColorToken.TextPrimary);
            LText(header.transform, "Safety", "meds.safety", TextStyle.Body, ColorToken.TextSecondary);
            var add = Instantiate(lib.buttonPrimary, header.transform, "AddMedication");
            SetLabelKey(add, "meds.add");
            Set(c, "addMedication", add.GetComponent<Button>());

            // Today: doses grouped by part of day.
            SectionTitle(content, "Today", "meds.today", Category.Medication, IconId.Clock);
            var today = Create("TodayBlock", content);
            VStack(today, Dp(DesignTokens.Spacing.SM), Pad(0));
            Set(c, "todaySummary", Text(today.transform, "Summary", "", TextStyle.Body, ColorToken.TextSecondary));
            var todayList = Create("TodayList", today.transform);
            VStack(todayList, Dp(DesignTokens.Spacing.MD), Pad(0));
            Set(c, "todayList", Rect(todayList));
            Set(c, "todayEmpty", LText(today.transform, "Empty", "home.meds.none", TextStyle.Body, ColorToken.TextSecondary).gameObject);

            // My medications
            SectionTitle(content, "Medications", "meds.list", Category.Medication, IconId.Pill);
            var listBlock = Create("ListBlock", content);
            VStack(listBlock, Dp(DesignTokens.Spacing.SM), Pad(0));
            Set(c, "medsGroup", (RectTransform)Group(listBlock.transform, "Group_Medications"));
            Set(c, "medsEmpty", LText(listBlock.transform, "Empty", "meds.empty", TextStyle.Body, ColorToken.TextSecondary).gameObject);
            Set(c, "medRowPrefab", rows.medListRow.GetComponent<MedicationListRowView>());

            // History: recorded doses per medication, then per day.
            SectionTitle(content, "History", "meds.history", Category.Neutral, IconId.List);
            var history = Create("HistoryBlock", content);
            VStack(history, Dp(DesignTokens.Spacing.SM), Pad(0));
            Set(c, "rangeFilter", Chips(history.transform, "RangeFilter", new[] { new[] { "period.7d", "period.30d" } }, selected: 0));
            LText(history.transform, "RecordedTitle", "meds.recorded.title", TextStyle.LabelStrong, ColorToken.TextSecondary);
            Set(c, "recordedGroup", (RectTransform)Group(history.transform, "Group_Recorded"));
            Set(c, "recordedRowPrefab", rows.recordedRow.GetComponent<RecordedDosesRowView>());
            Set(c, "recordedNote", Text(history.transform, "RecordedNote", "", TextStyle.Caption, ColorToken.TextTertiary));
            var historyList = Create("HistoryList", history.transform);
            VStack(historyList, Dp(DesignTokens.Spacing.MD), Pad(0, 0, Dp(DesignTokens.Spacing.SM), 0));
            Set(c, "historyList", Rect(historyList));
            Set(c, "historyEmpty", LText(history.transform, "Empty", "meds.history.empty", TextStyle.Body, ColorToken.TextSecondary, TextAlignmentOptions.Center).gameObject);

            Set(c, "dayGroupPrefab", rows.dayGroup.GetComponent<DayGroupView>());
            Set(c, "doseRowPrefab", rows.doseRow.GetComponent<DoseRowView>());
            AddReveal(screen, content);
            return c;
        }

        // ================= Full-screen sheet shell =================

        sealed class SheetParts
        {
            public GameObject root;
            public ModalDialog modal;
            public TMP_Text title;
            public Button close;
            public Transform content;
            public ScrollRect scroll;
            public Button cancel, save;
        }

        static SheetParts Sheet(Transform canvas, ComponentPrefabBuilder.Library lib, string name, bool footer)
        {
            var p = new SheetParts();
            var root = Create(name, canvas);
            p.root = root;
            Stretch(root);
            var group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = group.blocksRaycasts = false;
            p.modal = root.AddComponent<ModalDialog>();
            Image(root, null, ColorToken.Background, raycast: true);

            var safe = Create("SafeArea", root.transform);
            Stretch(safe);
            safe.AddComponent<SafeAreaFitter>();

            float headerHeight = Dp(DesignTokens.Size.AppBarHeight), footerHeight = footer ? Dp(88) : 0;
            var header = Create("Header", safe.transform);
            var hrt = Rect(header);
            hrt.anchorMin = new Vector2(0, 1); hrt.anchorMax = new Vector2(1, 1); hrt.pivot = new Vector2(0.5f, 1);
            hrt.offsetMin = new Vector2(0, -headerHeight); hrt.offsetMax = Vector2.zero;
            HStack(header, Dp(DesignTokens.Spacing.SM), Pad(Gutter, Dp(DesignTokens.Spacing.XS), 0, 0), TextAnchor.MiddleLeft);
            p.title = Text(header.transform, "Title", "", TextStyle.H2, ColorToken.TextPrimary, TextAlignmentOptions.MidlineLeft);
            Layout(p.title.gameObject, preferredWidth: 1, flexibleWidth: 1);
            p.close = IconButton(header.transform, "Close", IconId.Close);

            if (footer)
            {
                var f = Create("Footer", safe.transform);
                var frt = Rect(f);
                frt.anchorMin = Vector2.zero; frt.anchorMax = new Vector2(1, 0); frt.pivot = new Vector2(0.5f, 0);
                frt.offsetMin = Vector2.zero; frt.offsetMax = new Vector2(0, footerHeight);
                Layer(f.transform, "Fill", null, ColorToken.Surface);
                HStack(f, Dp(DesignTokens.Spacing.SM), Pad(Gutter, Gutter, Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD)), TextAnchor.MiddleCenter, expandWidth: true);
                var cancel = Instantiate(lib.buttonSecondary, f.transform, "Cancel");
                SetLabelKey(cancel, "common.cancel");
                cancel.GetComponent<LayoutElement>().flexibleWidth = 1;
                var save = Instantiate(lib.buttonPrimary, f.transform, "Save");
                SetLabelKey(save, "entry.save");
                save.GetComponent<LayoutElement>().flexibleWidth = 1;
                TopDivider(f.transform);
                p.cancel = cancel.GetComponent<Button>();
                p.save = save.GetComponent<Button>();
            }

            var body = Create("Body", safe.transform);
            Stretch(body, 0, 0, headerHeight, footerHeight);
            p.content = ScrollView(body.transform);
            p.scroll = body.GetComponentInChildren<ScrollRect>();
            return p;
        }

        static TMP_InputField Field(ComponentPrefabBuilder.Library lib, Transform parent, string name, string labelKey, string placeholderKey,
            string helperKey = null, int characterLimit = 80)
        {
            var field = Instantiate(lib.textField, parent, name);
            SetLabelKey(field, labelKey);
            var helper = field.transform.Find("Helper").gameObject;
            if (helperKey != null) BindKey(helper, helperKey);
            else helper.SetActive(false);
            BindKey(field.transform.Find("Input/Text Area/Placeholder").gameObject, placeholderKey);
            var input = field.transform.Find("Input").GetComponent<TMP_InputField>();
            input.characterLimit = characterLimit;
            return input;
        }

        /// <summary>Label above a ‹ value › stepper (value gets the full width for long dates).</summary>
        static GameObject DateStepper(Transform parent, string name, string labelKey, out TMP_Text value, out Button previous, out Button next)
        {
            var block = Create(name, parent);
            VStack(block, Dp(DesignTokens.Spacing.XXS), Pad(0));
            if (labelKey != null) LText(block.transform, "Label", labelKey, TextStyle.Label, ColorToken.TextSecondary);
            var row = Create("Stepper", block.transform);
            HStack(row, Dp(DesignTokens.Spacing.XS), Pad(0), TextAnchor.MiddleCenter);
            Layout(row, minHeight: Dp(DesignTokens.Size.TouchTargetMin));
            previous = IconButton(row.transform, "Previous", IconId.ChevronForward, directional: true, backward: true);
            value = Text(row.transform, "Value", "", TextStyle.LabelStrong, ColorToken.TextPrimary, TextAlignmentOptions.Center);
            Layout(value.gameObject, preferredWidth: 1, flexibleWidth: 1);
            next = IconButton(row.transform, "Next", IconId.ChevronForward, directional: true);
            return block;
        }

        static void Label(Transform parent, string key) => LText(parent, "Label_" + key, key, TextStyle.Label, ColorToken.TextSecondary);

        // ================= Dose sheet =================

        static DoseSheet BuildDoseSheet(Transform canvas, ComponentPrefabBuilder.Library lib)
        {
            var p = Sheet(canvas, lib, "DoseSheet", footer: false);
            var content = p.content;

            BindKey(p.title.gameObject, "dose.sheet.title");
            var medicationName = Text(content, "Medication", "", TextStyle.H2, ColorToken.TextPrimary);
            var scheduled = Text(content, "Scheduled", "", TextStyle.BodyLarge, ColorToken.TextPrimary);
            var status = Text(content, "Status", "", TextStyle.Body, ColorToken.TextSecondary);
            var dose = Text(content, "Dose", "", TextStyle.Body, ColorToken.TextSecondary);
            LText(content, "Note", "dose.sheet.note", TextStyle.Caption, ColorToken.TextTertiary);

            // Taken
            var takenBlock = Create("Taken", content);
            VStack(takenBlock, Dp(DesignTokens.Spacing.SM), Pad(Dp(DesignTokens.Spacing.MD)));
            Layer(takenBlock.transform, "Fill", Shapes.fillLg, ColorToken.Surface);
            Layer(takenBlock.transform, "Stroke", Shapes.strokeLg, ColorToken.Border);
            var stepper = DateStepper(takenBlock.transform, "TimeTaken", "dose.sheet.time_taken", out var timeValue, out var earlier, out var later);
            var now = Instantiate(lib.buttonText, stepper.transform.Find("Stepper"), "Now");
            SetLabelKey(now, "entry.now");
            var mark = Instantiate(lib.buttonPrimary, takenBlock.transform, "MarkTaken");
            SetLabelKey(mark, "dose.sheet.mark");

            // Skip
            var skipBlock = Create("Skip", content);
            VStack(skipBlock, Dp(DesignTokens.Spacing.SM), Pad(Dp(DesignTokens.Spacing.MD)));
            Layer(skipBlock.transform, "Fill", Shapes.fillLg, ColorToken.Surface);
            Layer(skipBlock.transform, "Stroke", Shapes.strokeLg, ColorToken.Border);
            LText(skipBlock.transform, "Title", "dose.sheet.skip_title", TextStyle.H3, ColorToken.TextPrimary);
            Label(skipBlock.transform, "dose.sheet.reason");
            var reasons = Chips(skipBlock.transform, "Reasons", new[]
            {
                new[] { "skip.0", "skip.2" },
                new[] { "skip.1" },
                new[] { "skip.3" },
                new[] { "skip.4" },
            }, selected: 0);
            var skip = Instantiate(lib.buttonSecondary, skipBlock.transform, "SkipDose");
            SetLabelKey(skip, "dose.sheet.skip");

            var clear = Instantiate(lib.buttonText, content, "Clear");
            SetLabelKey(clear, "dose.sheet.clear");

            var sheet = p.root.AddComponent<DoseSheet>();
            Set(sheet, "sheet", p.modal);
            Set(sheet, "close", p.close);
            Set(sheet, "medicationName", medicationName);
            Set(sheet, "scheduled", scheduled);
            Set(sheet, "status", status);
            Set(sheet, "doseNote", dose);
            Set(sheet, "timeLabel", timeValue);
            Set(sheet, "timeEarlier", earlier);
            Set(sheet, "timeLater", later);
            Set(sheet, "timeNow", now.GetComponent<Button>());
            Set(sheet, "markTaken", mark.GetComponent<Button>());
            Set(sheet, "reasonChips", reasons);
            Set(sheet, "skip", skip.GetComponent<Button>());
            Set(sheet, "clear", clear.GetComponent<Button>());
            Set(sheet, "scroll", p.scroll);
            return sheet;
        }

        // ================= Medication editor =================

        static MedicationEditorSheet BuildMedicationEditor(Transform canvas, ComponentPrefabBuilder.Library lib, Rows rows)
        {
            var p = Sheet(canvas, lib, "MedicationEditor", footer: true);
            var content = p.content;

            var name = Field(lib, content, "Name", "med.name", "med.name.placeholder");
            var strength = Field(lib, content, "Strength", "med.strength", "med.strength.placeholder", characterLimit: 40);

            var formBlock = Create("Form", content);
            VStack(formBlock, Dp(DesignTokens.Spacing.XS), Pad(0));
            Label(formBlock.transform, "med.form");
            var form = Chips(formBlock.transform, "FormChips", new[]
            {
                new[] { "med.form.0", "med.form.1" },
                new[] { "med.form.2" },
                new[] { "med.form.3", "med.form.4" },
            }, selected: 0);

            var dose = Field(lib, content, "Dose", "med.dose", "med.dose.placeholder", "med.dose.helper", characterLimit: 120);

            // Times + reminder settings
            var timesBlock = Create("Times", content);
            VStack(timesBlock, Dp(DesignTokens.Spacing.SM), Pad(0));
            Label(timesBlock.transform, "med.times");
            var timesList = Create("TimesList", timesBlock.transform);
            VStack(timesList, Dp(DesignTokens.Spacing.SM), Pad(0));
            var addTime = Instantiate(lib.buttonSecondary, timesBlock.transform, "AddTime");
            SetLabelKey(addTime, "med.time.add");
            LText(timesBlock.transform, "ReminderNote", "med.reminder.note", TextStyle.Caption, ColorToken.TextTertiary);

            // Days
            var daysBlock = Create("Days", content);
            VStack(daysBlock, Dp(DesignTokens.Spacing.XS), Pad(0));
            Label(daysBlock.transform, "med.days");
            var daysMode = Chips(daysBlock.transform, "DaysMode", new[] { new[] { "med.days.every", "med.days.specific" } }, selected: 0);
            var weekdayBlock = Create("Weekdays", daysBlock.transform);
            VStack(weekdayBlock, 0, Pad(0, 0, Dp(DesignTokens.Spacing.XS), 0));
            // Chip order = AppFormat.WeekOrder (Monday first).
            var weekdays = Chips(weekdayBlock.transform, "WeekdayChips", new[]
            {
                new[] { "weekday.name.1", "weekday.name.2", "weekday.name.3" },
                new[] { "weekday.name.4", "weekday.name.5", "weekday.name.6" },
                new[] { "weekday.name.0" },
            }, selected: 0);
            Set(weekdays, "multiple", true);
            Set(weekdays, "selectedMask", 0);
            weekdays.Refresh();
            weekdayBlock.SetActive(false);

            // Dates
            DateStepper(content, "StartDate", "med.start", out var startValue, out var startPrev, out var startNext);
            var endBlock = Create("End", content);
            VStack(endBlock, Dp(DesignTokens.Spacing.XS), Pad(0));
            Label(endBlock.transform, "med.end");
            var endMode = Chips(endBlock.transform, "EndMode", new[] { new[] { "med.end.none" }, new[] { "med.end.on" } }, selected: 0);
            var endRow = DateStepper(endBlock.transform, "EndDate", null, out var endValue, out var endPrev, out var endNext);
            endRow.SetActive(false);

            var instructions = Field(lib, content, "Instructions", "med.instructions", "med.instructions.placeholder", characterLimit: 120);
            var prescriber = Field(lib, content, "Prescriber", "med.prescriber", "med.prescriber.placeholder");

            var statusBlock = Create("Status", content);
            VStack(statusBlock, Dp(DesignTokens.Spacing.XS), Pad(0));
            Label(statusBlock.transform, "med.status");
            var status = Instantiate(lib.segmentedControl, statusBlock.transform, "StatusControl");
            SetLabelKey(status.transform.Find("Segment_0").gameObject, "med.status.active");
            SetLabelKey(status.transform.Find("Segment_1").gameObject, "med.status.paused");

            var errorRow = Create("Error", content);
            HStack(errorRow, Dp(DesignTokens.Spacing.XS), Pad(0), TextAnchor.UpperLeft);
            var errorIcon = Create("Icon", errorRow.transform);
            Fixed(errorIcon, Dp(20), Dp(20));
            Image(errorIcon, Shapes.GetIcon(IconId.Alert), ColorToken.StatusLow);
            var errorText = Text(errorRow.transform, "Text", "", TextStyle.Body, ColorToken.StatusLow);
            Layout(errorText.gameObject, preferredWidth: 1, flexibleWidth: 1);
            errorRow.SetActive(false);

            var delete = Instantiate(lib.buttonText, content, "Delete");
            SetLabelKey(delete, "med.delete");
            Set(delete.transform.Find("Label").GetComponent<ThemedText>(), "color", (int)ColorToken.StatusLow);

            var sheet = p.root.AddComponent<MedicationEditorSheet>();
            Set(sheet, "sheet", p.modal);
            Set(sheet, "title", p.title);
            Set(sheet, "close", p.close);
            Set(sheet, "nameInput", name);
            Set(sheet, "strengthInput", strength);
            Set(sheet, "formChips", form);
            Set(sheet, "doseInput", dose);
            Set(sheet, "timesList", Rect(timesList));
            Set(sheet, "timeRowPrefab", rows.timeRow.GetComponent<ScheduleTimeRowView>());
            Set(sheet, "addTime", addTime.GetComponent<Button>());
            Set(sheet, "daysMode", daysMode);
            Set(sheet, "weekdayBlock", weekdayBlock);
            Set(sheet, "weekdayChips", weekdays);
            Set(sheet, "startLabel", startValue);
            Set(sheet, "startPrevious", startPrev);
            Set(sheet, "startNext", startNext);
            Set(sheet, "endMode", endMode);
            Set(sheet, "endRow", endRow);
            Set(sheet, "endLabel", endValue);
            Set(sheet, "endPrevious", endPrev);
            Set(sheet, "endNext", endNext);
            Set(sheet, "instructionsInput", instructions);
            Set(sheet, "prescriberInput", prescriber);
            Set(sheet, "statusControl", status.GetComponent<SegmentedControl>());
            Set(sheet, "errorRow", errorRow);
            Set(sheet, "errorText", errorText);
            Set(sheet, "save", p.save);
            Set(sheet, "cancel", p.cancel);
            Set(sheet, "delete", delete.GetComponent<Button>());
            Set(sheet, "scroll", p.scroll);
            return sheet;
        }
    }
}
