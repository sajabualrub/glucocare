using System;
using System.Collections;
using System.IO;
using GlucoCare.App.Common;
using GlucoCare.Core.Localization;
using GlucoCare.Core.Time;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using GlucoCare.Core.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Reports
{
    /// <summary>
    /// Weekly / monthly report (opened from Home and Profile) with an export to a PNG image sized
    /// like an A4 page, saved on this device. Sharing through the system share sheet needs a native
    /// plugin and is not part of this build; the saved file path is shown instead.
    /// </summary>
    public sealed class ReportsScreen : MonoBehaviour
    {
        [SerializeField] ModalDialog sheet;
        [SerializeField] Button close;
        [SerializeField] SegmentedControl periodControl;   // 0 = week, 1 = month
        [SerializeField] ReportView view;
        [SerializeField] Button export;
        [SerializeField] TMP_Text exportStatus;
        [SerializeField] ScrollRect scroll;

        [Header("Export (off-screen, light theme)")]
        [SerializeField] GameObject exportRoot;
        [SerializeField] Camera exportCamera;
        [SerializeField] CanvasScaler exportScaler;
        [SerializeField] RectTransform exportContent;
        [SerializeField] ReportView exportView;
        [SerializeField] int exportWidth = 1240, exportHeight = 1754; // A4 at 150 dpi

        IHealthRepository repository;
        DisplayPreferences preferences;
        IClock clock;
        Snackbar snackbar;
        bool exporting;

        public bool IsOpen => sheet.IsOpen;
        public SegmentedControl PeriodControl => periodControl;
        public Button ExportButton => export;
        public ReportView View => view;
        public string LastExportPath { get; private set; }
        public bool Exporting => exporting;

        public void Initialize(IHealthRepository repo, DisplayPreferences prefs, IClock time, Snackbar bar)
        {
            repository = repo;
            preferences = prefs;
            clock = time;
            snackbar = bar;
            close.onClick.AddListener(sheet.Hide);
            periodControl.SelectionChanged += _ => Render();
            export.onClick.AddListener(() => { if (!exporting) StartCoroutine(Export()); });
            Strings.LanguageChanged += () => { if (sheet.IsOpen) Render(); };
            exportRoot.SetActive(false);
        }

        public void Open()
        {
            exportStatus.gameObject.SetActive(false);
            Render();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
            sheet.Show();
        }

        ReportPeriod Period => periodControl.SelectedIndex == 1 ? ReportPeriod.Month : ReportPeriod.Week;

        void Render() => view.Bind(ReportData.Build(repository, Period, clock.Now), repository, preferences.Unit);

        IEnumerator Export()
        {
            exporting = true;
            export.interactable = false;
            bool wasDark = ThemeManager.CurrentMode == ThemeMode.Dark;
            if (wasDark) ThemeManager.Instance.SetDark(false); // printable: always light
            var data = ReportData.Build(repository, Period, clock.Now);
            var rt = new RenderTexture(exportWidth, exportHeight, 24, RenderTextureFormat.ARGB32);
            exportCamera.targetTexture = rt;
            exportRoot.SetActive(true);
            exportScaler.referenceResolution = new Vector2(1080, 1080f * exportHeight / exportWidth);
            exportView.Bind(data, repository, preferences.Unit);
            yield return null; // let layout and text settle
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(exportContent);
            // Fit long reports on one page by scaling the whole page down.
            float available = 1080f * exportHeight / exportWidth;
            float needed = LayoutUtility.GetPreferredHeight(exportContent);
            if (needed > available) exportScaler.referenceResolution = new Vector2(1080 * needed / available, needed);
            yield return null;
            Canvas.ForceUpdateCanvases();
            exportCamera.Render();

            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(exportWidth, exportHeight, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, exportWidth, exportHeight), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            exportCamera.targetTexture = null;
            exportRoot.SetActive(false);
            rt.Release();
            Destroy(rt);
            if (wasDark) ThemeManager.Instance.SetDark(true);

            string error = null;
            try
            {
                var dir = Path.Combine(Application.persistentDataPath, "reports");
                Directory.CreateDirectory(dir);
                var file = Path.Combine(dir, $"GlucoCare-report-{(Period == ReportPeriod.Week ? "7d" : "30d")}-{Strings.Language}-{data.GeneratedAt:yyyy-MM-dd-HHmmss}.png");
                File.WriteAllBytes(file, tex.EncodeToPNG());
                LastExportPath = file;
            }
            catch (Exception e) { error = e.Message; }
            Destroy(tex);

            exportStatus.gameObject.SetActive(true);
            exportStatus.text = error == null ? Strings.Format("report.export.saved", LastExportPath) : Strings.Format("report.export.failed", error);
            snackbar.Show(Strings.Get(error == null ? "report.export.done" : "report.export.error"));
            export.interactable = true;
            exporting = false;
        }
    }
}
