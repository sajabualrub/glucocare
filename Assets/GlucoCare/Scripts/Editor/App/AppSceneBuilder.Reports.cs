using GlucoCare.App.Meds;
using GlucoCare.App.Nutrition;
using GlucoCare.App.Reports;
using GlucoCare.Editor.DesignSystem;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GlucoCare.Editor.DesignSystem.UiFactory;

namespace GlucoCare.Editor.App
{
    /// <summary>Milestone 2: Reports screen and its off-screen A4 export canvas.</summary>
    static partial class AppSceneBuilder
    {
        static MealBarRowView BarRow(Transform parent, string name)
        {
            var row = Create(name, parent);
            VStack(row, Dp(6), Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.XS), Dp(DesignTokens.Spacing.XS)));
            var top = Create("Top", row.transform);
            HStack(top, Dp(DesignTokens.Spacing.SM), Pad(0), TextAnchor.MiddleLeft);
            var label = Text(top.transform, "Label", "", TextStyle.Body, ColorToken.TextPrimary, TextAlignmentOptions.MidlineLeft);
            Layout(label.gameObject, preferredWidth: 1, flexibleWidth: 1);
            var value = Text(top.transform, "Value", "", TextStyle.LabelStrong, ColorToken.TextPrimary, TextAlignmentOptions.MidlineRight, wrap: false);
            var bar = Bar(row.transform, "Bar", 8);
            var view = row.AddComponent<MealBarRowView>();
            Set(view, "label", label);
            Set(view, "bar", bar);
            Set(view, "value", value);
            return view;
        }

        /// <summary>Report layout (shared by the on-screen report and the export page).</summary>
        static ReportView BuildReportView(Transform parent, ComponentPrefabBuilder.Library lib, Rows rows, string name)
        {
            var root = Create(name, parent);
            VStack(root, Dp(DesignTokens.Spacing.MD), Pad(0));
            LText(root.transform, "Heading", "report.heading", TextStyle.H2, ColorToken.TextPrimary);
            var period = Text(root.transform, "Period", "", TextStyle.H3, ColorToken.TextPrimary);
            var meta = Text(root.transform, "Meta", "", TextStyle.Caption, ColorToken.TextSecondary);

            // Glucose
            var glucose = Card(root.transform, "Card_Glucose");
            LText(glucose.transform, "Title", "report.glucose", TextStyle.H3, ColorToken.TextPrimary);
            // Label / value lines: fit any phone width and read well in print.
            var stats = Create("Stats", glucose.transform);
            VStack(stats, Dp(DesignTokens.Spacing.XS), Pad(0));
            TMP_Text StatLine(string lineName, string key)
            {
                var line = Create(lineName, stats.transform);
                HStack(line, Dp(DesignTokens.Spacing.SM), Pad(0), TextAnchor.MiddleLeft);
                var l = LText(line.transform, "Label", key, TextStyle.Body, ColorToken.TextSecondary, TextAlignmentOptions.MidlineLeft);
                Layout(l.gameObject, preferredWidth: 1, flexibleWidth: 1);
                return Text(line.transform, "Value", "", TextStyle.H3, ColorToken.TextPrimary, TextAlignmentOptions.MidlineRight, wrap: false);
            }
            var avgV = StatLine("Average", "report.glucose.average");
            var cntV = StatLine("Count", "report.glucose.count");
            var inV = StatLine("Within", "report.glucose.within");
            var lowHigh = Text(glucose.transform, "LowHigh", "", TextStyle.Body, ColorToken.TextPrimary);
            var trend = BuildTrend(lib, glucose.transform, "Trend", "home.trend.title", "period.7d", "period.30d", new[] { 168, 720 });
            trend.transform.Find("WindowControl").gameObject.SetActive(false);
            var caveat = Text(glucose.transform, "Caveat", "", TextStyle.Caption, ColorToken.TextSecondary);

            // Medication
            var meds = Card(root.transform, "Card_Medication");
            LText(meds.transform, "Title", "report.medication", TextStyle.H3, ColorToken.TextPrimary);
            var medGroup = Create("Rows", meds.transform);
            VStack(medGroup, 0, Pad(0));
            var medRows = InstantiateMany<RecordedDosesRowView>(rows.recordedRow, medGroup.transform, "Medication_", 5);
            var medEmpty = LText(meds.transform, "Empty", "report.medication.none", TextStyle.Body, ColorToken.TextSecondary);

            // Carbs
            var carbs = Card(root.transform, "Card_Carbs");
            LText(carbs.transform, "Title", "report.carbs", TextStyle.H3, ColorToken.TextPrimary);
            var carbSummary = Text(carbs.transform, "Summary", "", TextStyle.Body, ColorToken.TextPrimary);
            var carbBlock = Create("Days", carbs.transform);
            VStack(carbBlock, 0, Pad(0));
            var carbRows = new MealBarRowView[7];
            for (int i = 0; i < 7; i++) carbRows[i] = BarRow(carbBlock.transform, "Day_" + i);

            // Activity
            var activity = Card(root.transform, "Card_Activity");
            LText(activity.transform, "Title", "report.activity", TextStyle.H3, ColorToken.TextPrimary);
            var activitySummary = Text(activity.transform, "Summary", "", TextStyle.Body, ColorToken.TextPrimary);

            LText(root.transform, "Footer", "report.footer", TextStyle.Caption, ColorToken.TextTertiary);

            var view = root.AddComponent<ReportView>();
            Set(view, "period", period);
            Set(view, "meta", meta);
            Set(view, "glucoseAverage", avgV);
            Set(view, "glucoseCount", cntV);
            Set(view, "glucoseWithin", inV);
            Set(view, "glucoseLowHigh", lowHigh);
            Set(view, "trend", trend);
            Set(view, "caveat", caveat);
            SetArray(view, "medicationRows", medRows);
            Set(view, "medicationEmpty", medEmpty.gameObject);
            Set(view, "carbsSummary", carbSummary);
            SetArray(view, "carbDays", carbRows);
            Set(view, "carbDaysBlock", carbBlock);
            Set(view, "activitySummary", activitySummary);
            return view;
        }

        static ReportsScreen BuildReportsScreen(Transform canvas, ComponentPrefabBuilder.Library lib, Rows rows)
        {
            var p = Sheet(canvas, lib, "ReportsScreen", footer: false);
            BindKey(p.title.gameObject, "report.title");
            var content = p.content;
            var period = Instantiate(lib.segmentedControl, content, "Period");
            SetLabelKey(period.transform.Find("Segment_0").gameObject, "report.weekly");
            SetLabelKey(period.transform.Find("Segment_1").gameObject, "report.monthly");
            Set(period.GetComponent<SegmentedControl>(), "selectedIndex", 0);
            var view = BuildReportView(content, lib, rows, "Report");
            var export = Instantiate(lib.buttonPrimary, content, "Export");
            SetLabelKey(export, "report.export");
            LText(content, "ExportNote", "report.export.note", TextStyle.Caption, ColorToken.TextSecondary);
            var status = Text(content, "ExportStatus", "", TextStyle.Caption, ColorToken.TextPrimary);

            // Off-screen export page: its own camera-space canvas rendered into a texture on demand.
            var camGo = new GameObject("ReportExportCamera");
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false; // rendered manually during export only
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = DesignSystemSettings.Instance.Light.Get(ColorToken.Background);
            cam.cullingMask = 1 << 5;
            camGo.transform.position = new Vector3(5000, 0, -10);

            var exportRoot = new GameObject("ReportExport", typeof(RectTransform)) { layer = 5 };
            var exportCanvas = exportRoot.AddComponent<Canvas>();
            exportCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            exportCanvas.worldCamera = cam;
            exportCanvas.planeDistance = 5;
            var scaler = exportRoot.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1528);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;
            exportRoot.AddComponent<RtlLayoutMirror>();
            var bg = Create("Background", exportRoot.transform);
            Stretch(bg);
            Image(bg, null, ColorToken.Background);
            var page = Create("Page", exportRoot.transform);
            var prt = Rect(page);
            prt.anchorMin = new Vector2(0, 1); prt.anchorMax = new Vector2(1, 1); prt.pivot = new Vector2(0.5f, 1);
            prt.offsetMin = prt.offsetMax = Vector2.zero;
            VStack(page, Dp(DesignTokens.Spacing.MD), Pad(Dp(48), Dp(48), Dp(40), Dp(40)));
            page.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var exportView = BuildReportView(page.transform, lib, rows, "Report");
            foreach (var t in exportRoot.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 5;
            exportRoot.SetActive(false);

            var screen = p.root.AddComponent<ReportsScreen>();
            Set(screen, "sheet", p.modal);
            Set(screen, "close", p.close);
            Set(screen, "periodControl", period.GetComponent<SegmentedControl>());
            Set(screen, "view", view);
            Set(screen, "export", export.GetComponent<Button>());
            Set(screen, "exportStatus", status);
            Set(screen, "scroll", p.scroll);
            Set(screen, "exportRoot", exportRoot);
            Set(screen, "exportCamera", cam);
            Set(screen, "exportScaler", scaler);
            Set(screen, "exportContent", prt);
            Set(screen, "exportView", exportView);
            return screen;
        }
    }
}
