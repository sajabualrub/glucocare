using GlucoCare.App.Activity;
using GlucoCare.App.Glucose;
using GlucoCare.Editor.DesignSystem;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Motion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GlucoCare.Editor.DesignSystem.UiFactory;

namespace GlucoCare.Editor.App
{
    /// <summary>Milestone 2: Activity screen and editor (opened from Home).</summary>
    static partial class AppSceneBuilder
    {
        static GameObject BuildActivityRow()
        {
            var go = RowShell("ActivityRow");
            var button = RowButton(go);
            Leading(go, IconId.Activity, Category.Activity);
            var (title, subtitle) = Texts(go);
            var note = Text(title.transform.parent, "Note", "", TextStyle.Caption, ColorToken.TextTertiary);
            var minutes = Text(go.transform, "Minutes", "0 min", TextStyle.LabelStrong, ColorToken.TextPrimary, TextAlignmentOptions.MidlineRight, wrap: false);
            var divider = Divider(go);
            var view = go.AddComponent<ActivityRowView>();
            Set(view, "button", button);
            Set(view, "title", title);
            Set(view, "subtitle", subtitle);
            Set(view, "note", note);
            Set(view, "minutes", minutes);
            Set(view, "divider", divider);
            return go;
        }

        /// <summary>Makes a summary tile tappable (its fill is the hit area) and returns the button.</summary>
        static Button TappableTile(Transform tile)
        {
            var fill = tile.Find("Fill").GetComponent<Image>();
            fill.raycastTarget = true;
            var button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            button.transition = Selectable.Transition.None;
            tile.gameObject.AddComponent<PressScale>();
            var chevron = Create("Chevron", tile.Find("IconRow"));
            Fixed(chevron, Dp(20), Dp(20));
            Image(chevron, Shapes.GetIcon(IconId.ChevronForward), ColorToken.TextTertiary);
            chevron.AddComponent<DirectionalIcon>();
            var row = tile.Find("IconRow").GetComponent<HorizontalLayoutGroup>();
            row.childForceExpandWidth = false;
            var spacer = Create("Spacer", tile.Find("IconRow"));
            Layout(spacer, preferredWidth: 1, flexibleWidth: 1);
            spacer.transform.SetSiblingIndex(1);
            return button;
        }

        static ActivityScreen BuildActivityScreen(Transform canvas, ComponentPrefabBuilder.Library lib, Rows rows)
        {
            var p = Sheet(canvas, lib, "ActivityScreen", footer: false);
            BindKey(p.title.gameObject, "activity.title");
            var content = p.content;

            var log = Instantiate(lib.buttonPrimary, content, "LogActivity");
            SetLabelKey(log, "activity.log");

            SectionTitle(content, "Week", "activity.week", Category.Activity, IconId.Activity);
            var week = Card(content, "Card_Week");
            var minutes = Text(week.transform, "Minutes", "", TextStyle.H2, ColorToken.TextPrimary);
            LText(week.transform, "MinutesLabel", "activity.week.minutes", TextStyle.Caption, ColorToken.TextSecondary);
            var sessions = Text(week.transform, "Sessions", "", TextStyle.Body, ColorToken.TextSecondary);
            var progress = Create("Goal", week.transform);
            VStack(progress, Dp(6), Pad(0, 0, Dp(DesignTokens.Spacing.XS), 0));
            var goalLine = Text(progress.transform, "Line", "", TextStyle.Body, ColorToken.TextPrimary);
            var goalBar = Bar(progress.transform, "Bar", 10);
            progress.SetActive(false);
            LText(week.transform, "Note", "activity.note.neutral", TextStyle.Caption, ColorToken.TextTertiary);

            var goalCard = Card(content, "Card_Goal");
            LText(goalCard.transform, "Title", "activity.goal.title", TextStyle.H3, ColorToken.TextPrimary);
            var goal = Field(lib, goalCard.transform, "GoalInput", "activity.goal.input", "activity.goal.placeholder", "activity.goal.help", characterLimit: 4);
            goal.contentType = TMP_InputField.ContentType.IntegerNumber;

            SectionTitle(content, "History", "activity.history", Category.Neutral, IconId.List);
            var list = Create("HistoryList", content);
            VStack(list, Dp(DesignTokens.Spacing.MD), Pad(0));
            var empty = LText(content, "Empty", "activity.empty", TextStyle.Body, ColorToken.TextSecondary);

            var screen = p.root.AddComponent<ActivityScreen>();
            Set(screen, "sheet", p.modal);
            Set(screen, "close", p.close);
            Set(screen, "logActivity", log.GetComponent<Button>());
            Set(screen, "weekMinutes", minutes);
            Set(screen, "weekSessions", sessions);
            Set(screen, "goalProgress", progress);
            Set(screen, "goalLine", goalLine);
            Set(screen, "goalBar", goalBar);
            Set(screen, "goalInput", goal);
            Set(screen, "historyList", Rect(list));
            Set(screen, "historyEmpty", empty.gameObject);
            Set(screen, "dayGroupPrefab", rows.dayGroup.GetComponent<DayGroupView>());
            Set(screen, "rowPrefab", rows.activityRow.GetComponent<ActivityRowView>());
            return screen;
        }

        static ActivityEditorSheet BuildActivityEditor(Transform canvas, ComponentPrefabBuilder.Library lib)
        {
            var p = Sheet(canvas, lib, "ActivityEditor", footer: true);
            var content = p.content;

            var typeBlock = Create("Type", content);
            VStack(typeBlock, Dp(DesignTokens.Spacing.XS), Pad(0));
            Label(typeBlock.transform, "activity.type");
            // Chip order = ActivityEditorSheet.KindOrder: Walk, Running, Cycling, Swimming, Strength, Other.
            var kinds = Chips(typeBlock.transform, "KindChips", new[]
            {
                new[] { "activity.kind.0", "activity.kind.4" },
                new[] { "activity.kind.1", "activity.kind.5" },
                new[] { "activity.kind.2", "activity.kind.3" },
            }, selected: 0);

            var durBlock = Create("Duration", content);
            VStack(durBlock, Dp(DesignTokens.Spacing.XS), Pad(0));
            Label(durBlock.transform, "activity.duration");
            var durValue = Text(durBlock.transform, "Value", "30 min", TextStyle.H2, ColorToken.TextPrimary, TextAlignmentOptions.Center);
            var durRow = Create("Steppers", durBlock.transform);
            HStack(durRow, Dp(DesignTokens.Spacing.SM), Pad(0), TextAnchor.MiddleCenter, expandWidth: true);
            var less = Instantiate(lib.buttonSecondary, durRow.transform, "Less");
            SetLabelKey(less, "activity.less");
            less.GetComponent<LayoutElement>().flexibleWidth = 1;
            var more = Instantiate(lib.buttonSecondary, durRow.transform, "More");
            SetLabelKey(more, "activity.more");
            more.GetComponent<LayoutElement>().flexibleWidth = 1;

            DateStepper(content, "Date", "entry.date", out var dateValue, out var datePrev, out var dateNext);
            var timeBlock = DateStepper(content, "Time", "entry.time", out var timeValue, out var timeEarlier, out var timeLater);

            var steps = Field(lib, content, "Steps", "activity.steps", "activity.steps.placeholder", characterLimit: 7);
            steps.contentType = TMP_InputField.ContentType.IntegerNumber;
            var note = Field(lib, content, "Note", "activity.note", "activity.note.placeholder", characterLimit: 140);
            var (errorRow, errorText) = ErrorRow(content);
            var delete = Instantiate(lib.buttonText, content, "Delete");
            SetLabelKey(delete, "activity.delete");
            Set(delete.transform.Find("Label").GetComponent<ThemedText>(), "color", (int)ColorToken.StatusLow);

            var sheet = p.root.AddComponent<ActivityEditorSheet>();
            Set(sheet, "sheet", p.modal);
            Set(sheet, "title", p.title);
            Set(sheet, "close", p.close);
            Set(sheet, "kindChips", kinds);
            Set(sheet, "durationLabel", durValue);
            Set(sheet, "durationLess", less.GetComponent<Button>());
            Set(sheet, "durationMore", more.GetComponent<Button>());
            Set(sheet, "stepsInput", steps);
            Set(sheet, "dateLabel", dateValue);
            Set(sheet, "datePrevious", datePrev);
            Set(sheet, "dateNext", dateNext);
            Set(sheet, "timeLabel", timeValue);
            Set(sheet, "timeEarlier", timeEarlier);
            Set(sheet, "timeLater", timeLater);
            Set(sheet, "noteInput", note);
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
