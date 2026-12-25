using GlucoCare.App;
using GlucoCare.App.Home;
using GlucoCare.App.Navigation;
using GlucoCare.Editor.DesignSystem;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Localization;
using GlucoCare.UI.Motion;
using GlucoCare.UI.Charts;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static GlucoCare.Editor.DesignSystem.UiFactory;

namespace GlucoCare.Editor.App
{
    /// <summary>
    /// Builds the GlucoCareApp scene (app shell + Home dashboard) and its row prefabs from the
    /// Phase 1 design-system prefabs. Idempotent: rerun after changing the design system.
    /// </summary>
    static partial class AppSceneBuilder
    {
        const string PrefabFolder = "Assets/GlucoCare/Prefabs/Dashboard";
        const string ScenePath = "Assets/GlucoCare/Scenes/GlucoCareApp.unity";

        static float Gutter => Dp(DesignTokens.Spacing.Gutter);

        sealed class Rows
        {
            public GameObject reading, medication, reminder, dayDot, quickAction, dayGroup, doseRow, medListRow, recordedRow, timeRow, foodEntryRow, foodResultRow, activityRow, careRow;
        }

        [MenuItem("GlucoCare/App/Build GlucoCareApp Scene")]
        public static void Build()
        {
            var lib = ComponentPrefabBuilder.Load();
            if (lib.card == null || lib.segmentedControl == null)
            {
                Debug.LogError("[GlucoCare] Build the design system first (GlucoCare > Design System > 2 and 3).");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            DesignSystemPaths.Ensure(PrefabFolder);
            var rows = new Rows
            {
                reading = SavePrefab(BuildReadingRow()),
                medication = SavePrefab(BuildMedicationRow(lib)),
                reminder = SavePrefab(BuildReminderRow()),
                dayDot = SavePrefab(BuildDayDot()),
                quickAction = SavePrefab(BuildQuickAction()),
            };
            rows.dayGroup = SavePrefab(BuildDayGroup());
            rows.doseRow = SavePrefab(BuildDoseRow(lib));
            rows.medListRow = SavePrefab(BuildMedicationListRow());
            rows.recordedRow = SavePrefab(BuildRecordedRow());
            rows.timeRow = SavePrefab(BuildScheduleTimeRow(lib));
            rows.foodEntryRow = SavePrefab(BuildFoodEntryRow());
            rows.foodResultRow = SavePrefab(BuildFoodResultRow());
            rows.activityRow = SavePrefab(BuildActivityRow());
            rows.careRow = SavePrefab(BuildCareShareRow(lib));

            BuildScene(lib, rows);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[GlucoCare] App scene saved to {ScenePath}; row prefabs in {PrefabFolder}.");
        }

        static GameObject SavePrefab(GameObject root)
        {
            RefreshThemes(root);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabFolder}/{root.name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ================= Row prefabs =================

        static GameObject RowShell(string name)
        {
            var go = Create(name, null);
            Rect(go).sizeDelta = new Vector2(Dp(360), Dp(DesignTokens.Size.ListRowMin));
            HStack(go, Dp(DesignTokens.Spacing.SM), Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.SM)));
            Layout(go, minHeight: Dp(DesignTokens.Size.ListRowMin));
            return go;
        }

        static IconTile Leading(GameObject row, IconId icon, Category category) => Tile(row.transform, "Leading", category, icon, 40);

        /// <summary>Rounded-square category tile (tint background + strong icon).</summary>
        static IconTile Tile(Transform parent, string name, Category category, IconId icon, float sizeDp)
        {
            var go = Create(name, parent);
            Fixed(go, Dp(sizeDp), Dp(sizeDp));
            var background = Image(go, sizeDp >= 40 ? Shapes.fillMd : Shapes.fillSm, null);
            var iconGo = Create("Icon", go.transform);
            Center(iconGo, Dp(sizeDp * 0.55f), Dp(sizeDp * 0.55f));
            var image = Image(iconGo, Shapes.GetIcon(icon), null);
            var tile = go.AddComponent<IconTile>();
            Set(tile, "category", (int)category);
            Set(tile, "background", background);
            Set(tile, "icon", image);
            tile.Refresh();
            return tile;
        }

        static (TMP_Text title, TMP_Text subtitle) Texts(GameObject row)
        {
            var texts = Create("Texts", row.transform);
            VStack(texts, Dp(2), Pad(0));
            // Tiny preferred width: the text column takes leftover space and wraps, instead of its
            // unwrapped width squeezing the trailing value/button below their preferred size.
            Layout(texts, preferredWidth: 1, flexibleWidth: 1);
            var title = Text(texts.transform, "Title", "Title", TextStyle.Body, ColorToken.TextPrimary);
            var subtitle = Text(texts.transform, "Subtitle", "Subtitle", TextStyle.Caption, ColorToken.TextSecondary);
            return (title, subtitle);
        }

        static GameObject Divider(GameObject row)
        {
            var divider = Create("Divider", row.transform);
            divider.AddComponent<LayoutElement>().ignoreLayout = true;
            var rt = Rect(divider);
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.offsetMin = new Vector2(Dp(DesignTokens.Spacing.MD + 40 + DesignTokens.Spacing.SM), 0);
            rt.offsetMax = new Vector2(0, Dp(DesignTokens.Size.StrokeHairline));
            divider.AddComponent<RectMirror>(); // inset follows the leading edge in RTL
            Image(divider, null, ColorToken.Divider);
            return divider;
        }

        static GameObject BuildReadingRow()
        {
            var go = RowShell("ReadingRow");
            // Whole row is tappable (view / edit / delete): transparent at rest, sunken tint when pressed.
            var hit = Image(go, null, null, raycast: true);
            var rowButton = go.AddComponent<Button>();
            rowButton.targetGraphic = hit;
            var rowTint = go.AddComponent<ThemedSelectable>();
            Set(rowTint, "normal", (int)ColorToken.SurfaceSunken);
            Set(rowTint, "pressed", (int)ColorToken.SurfaceSunken);
            Set(rowTint, "disabled", (int)ColorToken.Surface);
            Set(rowTint, "transparentWhenIdle", true);
            Leading(go, IconId.Droplet, Category.Glucose);
            var (title, subtitle) = Texts(go);
            var note = Text(title.transform.parent, "Note", "", TextStyle.Caption, ColorToken.TextTertiary);
            note.gameObject.SetActive(false);

            var trailing = Create("Trailing", go.transform);
            VStack(trailing, Dp(2), Pad(0), TextAnchor.MiddleRight, expandWidth: false);
            var value = Text(trailing.transform, "Value", "000 mg/dL", TextStyle.LabelStrong, ColorToken.TextPrimary, TextAlignmentOptions.Right, wrap: false);

            var status = Create("Status", trailing.transform);
            HStack(status, Dp(4), Pad(0), TextAnchor.MiddleRight);
            var iconGo = Create("Icon", status.transform);
            Fixed(iconGo, Dp(16), Dp(16));
            var icon = Image(iconGo, Shapes.GetIcon(IconId.Check), ColorToken.StatusInRange);
            var label = Text(status.transform, "Label", "In range", TextStyle.LabelSmall, ColorToken.StatusInRange, TextAlignmentOptions.Right, wrap: false);

            var divider = Divider(go);
            var view = go.AddComponent<ReadingRowView>();
            Set(view, "title", title);
            Set(view, "subtitle", subtitle);
            Set(view, "note", note);
            Set(view, "button", rowButton);
            Set(view, "value", value);
            Set(view, "statusIcon", icon);
            Set(view, "statusIconTheme", icon.GetComponent<ThemedGraphic>());
            Set(view, "statusLabel", label);
            Set(view, "statusLabelTheme", label.GetComponent<ThemedText>());
            Set(view, "divider", divider);
            return go;
        }

        static GameObject BuildMedicationRow(ComponentPrefabBuilder.Library lib)
        {
            var go = RowShell("MedicationRow");
            Leading(go, IconId.Pill, Category.Medication);
            var (title, subtitle) = Texts(go);

            // The action sits under the texts (start-aligned) so names and times get the full width,
            // which matters for longer translations and large text sizes.
            var texts = title.transform.parent;
            texts.GetComponent<VerticalLayoutGroup>().spacing = Dp(4);
            var action = Create("Action", texts);
            HStack(action, 0, Pad(0, 0, Dp(DesignTokens.Spacing.XS), 0), TextAnchor.MiddleLeft);

            var mark = Instantiate(lib.buttonSecondary, action.transform, "MarkTaken");
            SetLabelKey(mark, "home.meds.mark_taken");
            var le = mark.GetComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = Dp(DesignTokens.Size.TouchTargetMin);
            le.flexibleWidth = 0;
            mark.GetComponent<HorizontalLayoutGroup>().padding = Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), 0, 0);

            var taken = Create("Taken", action.transform);
            HStack(taken, Dp(6), Pad(0), TextAnchor.MiddleLeft);
            Layout(taken, minHeight: Dp(DesignTokens.Size.TouchTargetMin));
            var check = Create("Icon", taken.transform);
            Fixed(check, Dp(20), Dp(20));
            Image(check, Shapes.GetIcon(IconId.Check), ColorToken.AccentText);
            var takenLabel = Text(taken.transform, "Label", "Taken", TextStyle.LabelSmallStrong, ColorToken.AccentText, TextAlignmentOptions.Left, wrap: false);

            var divider = Divider(go);
            var view = go.AddComponent<MedicationRowView>();
            Set(view, "title", title);
            Set(view, "subtitle", subtitle);
            Set(view, "markTaken", mark.GetComponent<Button>());
            Set(view, "takenGroup", taken);
            Set(view, "takenLabel", takenLabel);
            Set(view, "divider", divider);
            return go;
        }

        static GameObject BuildReminderRow()
        {
            var go = RowShell("ReminderRow");
            var tile = Leading(go, IconId.Bell, Category.Neutral);
            var (title, subtitle) = Texts(go);
            var divider = Divider(go);
            var view = go.AddComponent<ReminderRowView>();
            Set(view, "tile", tile);
            Set(view, "title", title);
            Set(view, "subtitle", subtitle);
            Set(view, "divider", divider);
            return go;
        }

        static GameObject BuildDayDot()
        {
            var go = Create("DayDot", null);
            VStack(go, Dp(6), Pad(0), TextAnchor.UpperCenter, expandWidth: false);
            Layout(go, flexibleWidth: 1);

            var dot = Create("Dot", go.transform);
            Fixed(dot, Dp(32), Dp(32));
            var fillGo = Create("Fill", dot.transform);
            Stretch(fillGo);
            var fill = Image(fillGo, Shapes.circle, ColorToken.Accent);
            var ringGo = Create("Ring", dot.transform);
            Stretch(ringGo);
            var ring = Image(ringGo, Shapes.strokePill, ColorToken.BorderStrong);
            var checkGo = Create("Check", dot.transform);
            Center(checkGo, Dp(18), Dp(18));
            var check = Image(checkGo, Shapes.GetIcon(IconId.Check), ColorToken.TextOnAccent);

            var label = Text(go.transform, "Day", "Mo", TextStyle.LabelSmall, ColorToken.TextSecondary, TextAlignmentOptions.Center, wrap: false);

            var view = go.AddComponent<DayDotView>();
            Set(view, "fill", fill);
            Set(view, "ring", ring);
            Set(view, "check", check);
            Set(view, "dayLabel", label.GetComponent<ThemedText>());
            return go;
        }

        static GameObject BuildQuickAction()
        {
            var go = Create("QuickAction", null);
            Rect(go).sizeDelta = new Vector2(Dp(104), Dp(112));
            var fill = Layer(go.transform, "Fill", Shapes.fillLg, null);
            Layer(go.transform, "Stroke", Shapes.strokeLg, ColorToken.Border);
            var button = go.AddComponent<Button>();
            button.targetGraphic = fill;
            fill.raycastTarget = true;
            var themed = go.AddComponent<ThemedSelectable>();
            Set(themed, "normal", (int)ColorToken.Surface);
            Set(themed, "pressed", (int)ColorToken.AccentSubtle);
            Set(themed, "disabled", (int)ColorToken.FillDisabled);

            var stack = VStack(go, Dp(DesignTokens.Spacing.XS), Pad(Dp(DesignTokens.Spacing.XS), Dp(DesignTokens.Spacing.XS), Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD)), TextAnchor.UpperCenter, expandWidth: false);
            stack.childForceExpandWidth = false;
            Layout(go, minHeight: Dp(112), flexibleWidth: 1);

            Tile(go.transform, "IconTile", Category.Neutral, IconId.Plus, 48);

            var label = Text(go.transform, "Label", "Action", TextStyle.LabelSmall, ColorToken.TextPrimary, TextAlignmentOptions.Center);
            Layout(label.gameObject, preferredWidth: 1, flexibleWidth: 1);
            go.AddComponent<PressScale>();
            return go;
        }

        // ================= Scene =================

        static void BuildScene(ComponentPrefabBuilder.Library lib, Rows rows)
        {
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
            canvasGo.AddComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100;
            canvasGo.AddComponent<GraphicRaycaster>();
            canvasGo.AddComponent<RtlLayoutMirror>();

            var background = Create("Background", canvasGo.transform);
            Stretch(background);
            Image(background, null, ColorToken.Background);

            var bottomInset = Create("BottomInsetFill", canvasGo.transform);
            Stretch(bottomInset);
            Image(bottomInset, null, ColorToken.Surface);
            Set(bottomInset.AddComponent<SafeAreaFitter>(), "mode", (int)SafeAreaFitter.FitMode.BottomInset);

            var safe = Create("SafeArea", canvasGo.transform);
            Stretch(safe);
            safe.AddComponent<SafeAreaFitter>();

            float navHeight = Dp(DesignTokens.Size.BottomNavHeight);
            var screens = Create("Screens", safe.transform);
            Stretch(screens, 0, 0, 0, navHeight);

            var nav = Instantiate(lib.bottomNavBar, safe.transform, "BottomNavBar");
            var navRt = Rect(nav);
            navRt.anchorMin = new Vector2(0, 0);
            navRt.anchorMax = new Vector2(1, 0);
            navRt.pivot = new Vector2(0.5f, 0);
            navRt.offsetMin = Vector2.zero;
            navRt.offsetMax = new Vector2(0, navHeight);

            var modal = Instantiate(lib.modalDialog, canvasGo.transform, "ComingSoonDialog");
            var veil = Create("TransitionVeil", canvasGo.transform);
            Stretch(veil);
            Image(veil, null, null).color = Color.clear;
            veil.AddComponent<TransitionVeil>();
            Stretch(modal);
            modal.transform.Find("Panel/Actions/Cancel").gameObject.SetActive(false);
            SetLabelKey(modal.transform.Find("Panel/Actions/Confirm").gameObject, "common.got_it");

            var rootGo = new GameObject("AppRoot");
            var sheet = rootGo.AddComponent<ComingSoonSheet>();
            Set(sheet, "dialog", modal.GetComponent<ModalDialog>());
            Set(sheet, "title", modal.transform.Find("Panel/Title").GetComponent<TMP_Text>());
            Set(sheet, "body", modal.transform.Find("Panel/Body").GetComponent<TMP_Text>());

            var home = BuildHome(screens.transform, lib, rows, sheet);
            var glucoseScreen = BuildGlucoseScreen(screens.transform, lib, rows);
            var glucose = glucoseScreen.gameObject;
            var medsScreen = BuildMedsScreen(screens.transform, lib, rows);
            var meds = medsScreen.gameObject;
            var nutritionScreen = BuildNutritionScreen(screens.transform, lib, rows);
            var nutrition = nutritionScreen.gameObject;
            var profileScreen = BuildProfileScreen(screens.transform, lib);
            var profile = profileScreen.gameObject;

            var navigator = rootGo.AddComponent<ScreenNavigator>();
            navigator.EditorConfigure(new[]
            {
                new ScreenNavigator.Entry { id = ScreenId.Home, root = home.gameObject },
                new ScreenNavigator.Entry { id = ScreenId.Glucose, root = glucose },
                new ScreenNavigator.Entry { id = ScreenId.Meds, root = meds },
                new ScreenNavigator.Entry { id = ScreenId.Nutrition, root = nutrition },
                new ScreenNavigator.Entry { id = ScreenId.Profile, root = profile },
            }, nav.GetComponent<BottomNavBar>());

            var app = rootGo.AddComponent<AppRoot>();
            Set(app, "navigator", navigator);
            Set(app, "home", home);
            Set(app, "glucose", glucoseScreen);
            var editor = BuildReadingEditor(canvasGo.transform, lib);
            var confirm = BuildConfirmDialog(canvasGo.transform, lib);
            var snackbar = BuildSnackbar(safe.transform);
            Set(app, "readingEditor", editor);
            Set(app, "confirmDialog", confirm);
            Set(app, "snackbar", snackbar);
            Set(home, "readingEditor", editor);
            Set(home, "navigator", navigator);
            Set(app, "meds", medsScreen);
            Set(app, "doseSheet", BuildDoseSheet(canvasGo.transform, lib));
            Set(app, "medicationEditor", BuildMedicationEditor(canvasGo.transform, lib, rows));
            var logFood = BuildLogFoodSheet(canvasGo.transform, lib, rows);
            Set(app, "nutrition", nutritionScreen);
            Set(app, "logFoodSheet", logFood);
            Set(app, "foodDatabase", AssetDatabase.LoadAssetAtPath<TextAsset>(FoodDatabasePath));
            Set(home, "logFoodSheet", logFood);
            Set(app, "profile", profileScreen);
            var activityScreen = BuildActivityScreen(canvasGo.transform, lib, rows);
            var activityEditor = BuildActivityEditor(canvasGo.transform, lib);
            Set(app, "activity", activityScreen);
            Set(app, "activityEditor", activityEditor);
            Set(home, "activityScreen", activityScreen);
            Set(home, "activityEditor", activityEditor);
            var reportsScreen = BuildReportsScreen(canvasGo.transform, lib, rows);
            Set(app, "reports", reportsScreen);
            Set(home, "reportsScreen", reportsScreen);
            Set(profileScreen, "reportsScreen", reportsScreen);
            Set(app, "careTeam", BuildCareTeamScreen(canvasGo.transform, lib, rows));
            Set(app, "careInvite", BuildCareInviteSheet(canvasGo.transform, lib));
            Set(app, "onboarding", BuildOnboarding(canvasGo.transform, lib));
            Set(app, "accountSheet", BuildAccountSheet(canvasGo.transform, lib)); // above onboarding: opened from its last step
            confirm.transform.SetAsLastSibling(); // confirmations sit above the full-screen sheets
            veil.transform.SetAsLastSibling();

            foreach (var placeholder in new[] { glucose, meds, nutrition, profile }) placeholder.SetActive(false);
            RefreshThemes(canvasGo);
        }

        static GameObject Placeholder(Transform parent, string title, string titleKey, IconId icon, Category category)
        {
            var go = Create("Screen_" + title, parent);
            Stretch(go);
            VStack(go, Dp(DesignTokens.Spacing.MD), Pad(Gutter), TextAnchor.MiddleCenter, expandWidth: false);

            Tile(go.transform, "IconTile", category, icon, 72);
            LText(go.transform, "Title", titleKey, TextStyle.H1, ColorToken.TextPrimary, TextAlignmentOptions.Center);
            LText(go.transform, "Body", "placeholder.coming_later", TextStyle.BodyLarge, ColorToken.TextSecondary, TextAlignmentOptions.Center);
            AddReveal(go, go.transform);
            return go;
        }

        // ================= Home =================

        static HomeDashboardController BuildHome(Transform parent, ComponentPrefabBuilder.Library lib, Rows rows, ComingSoonSheet sheet)
        {
            var screen = Create("Screen_Home", parent);
            Stretch(screen);
            var content = ScrollView(screen.transform);
            var c = screen.AddComponent<HomeDashboardController>();

            // Header
            var header = Create("Header", content);
            VStack(header, Dp(4), Pad(0, 0, Dp(DesignTokens.Spacing.XS), 0));
            Set(c, "greeting", Text(header.transform, "Greeting", "Good afternoon, Alex", TextStyle.H1, ColorToken.TextPrimary));
            Set(c, "date", Text(header.transform, "Date", "Saturday, 31 October 2026", TextStyle.Body, ColorToken.TextSecondary));
            Set(c, "dataSource", Text(header.transform, "DataSource", "Synthetic sample data", TextStyle.Caption, ColorToken.TextTertiary));

            // Latest reading (hero): filled accent card, white text, light status chip, sparkline.
            var hero = Create("Card_Latest", content);
            VStack(hero, Dp(DesignTokens.Spacing.XS), Pad(Dp(DesignTokens.Spacing.LG)));
            ComponentPrefabBuilder.AddSurfaceLayers(hero, Shapes.fillXl, null, ColorToken.Hero, ColorToken.ShadowStrong, DesignTokens.Elevation.Level2OffsetY);
            Object.DestroyImmediate(hero.transform.Find("Stroke").gameObject);
            var heroFill = hero.transform.Find("Fill").GetComponent<Image>();
            heroFill.raycastTarget = true;
            var heroButton = hero.AddComponent<Button>();
            heroButton.targetGraphic = heroFill;
            heroButton.transition = Selectable.Transition.None;
            hero.AddComponent<PressScale>();
            Set(c, "heroButton", heroButton);
            LText(hero.transform, "Title", "home.latest.title", TextStyle.Label, ColorToken.TextOnHeroMuted);
            var latest = Create("Content", hero.transform);
            VStack(latest, Dp(DesignTokens.Spacing.XS), Pad(0));
            var metric = Create("Metric", latest.transform);
            HStack(metric, Dp(DesignTokens.Spacing.XS), Pad(0), TextAnchor.LowerLeft);
            var value = Text(metric.transform, "Value", "000", TextStyle.DisplayMetric, ColorToken.TextOnHero, TextAlignmentOptions.BottomLeft, wrap: false);
            Set(c, "latestValue", value);
            Set(c, "latestReveal", value.gameObject.AddComponent<FadeRiseText>());
            Set(c, "latestUnit", Text(metric.transform, "Unit", "mg/dL", TextStyle.BodyLarge, ColorToken.TextOnHeroMuted, TextAlignmentOptions.BottomLeft, wrap: false));
            var spacer = Create("Spacer", metric.transform);
            Layout(spacer, flexibleWidth: 1);
            var spark = Create("Sparkline", metric.transform);
            Fixed(spark, Dp(120), Dp(52));
            var sparkline = spark.AddComponent<SparklineGraphic>();
            sparkline.raycastTarget = false;
            Set(sparkline, "lineWidth", Dp(2));
            Set(sparkline, "dotRadius", Dp(3.5f));
            Set(sparkline, "padding", Dp(4));
            Set(c, "latestSparkline", sparkline);
            Set(c, "latestMeta", Text(latest.transform, "Meta", "Context · time", TextStyle.Body, ColorToken.TextOnHeroMuted));
            var chipRow = Create("ChipRow", latest.transform);
            var chipGroup = HStack(chipRow, 0, Pad(0, 0, Dp(4), 0));
            chipGroup.childControlWidth = chipGroup.childControlHeight = false;
            Layout(chipRow, minHeight: Dp(DesignTokens.Size.ChipHeight + 4));
            var heroChip = Instantiate(lib.statusChip, chipRow.transform, "StatusChip");
            // 2dp light ring: keeps the chip edge visible on the green card for every level, incl. the solid critical fill.
            var ring = Layer(heroChip.transform, "Ring", Shapes.fillPill, ColorToken.Surface, Dp(2), Dp(2), Dp(2), Dp(2));
            ring.transform.SetAsFirstSibling();
            // Light-tint chip with dark text in both themes: AA on the chip, and clearly separated from the green card.
            foreach (var element in heroChip.GetComponentsInChildren<ThemedElement>(true)) Set(element, "lightThemeOnly", true);
            Set(c, "latestStatus", heroChip.GetComponent<StatusChip>());
            Set(c, "latestContent", latest);
            var empty = LText(hero.transform, "Empty", "home.latest.empty", TextStyle.Body, ColorToken.TextOnHeroMuted);
            Set(c, "latestEmpty", empty.gameObject);

            // Today summary: 2 x 2 tiles
            SectionTitle(content, "Today", "today.title", Category.Neutral, IconId.Calendar);
            var grid = Create("TodayGrid", content);
            VStack(grid, Dp(DesignTokens.Spacing.SM), Pad(0));
            var gridRow1 = Create("Row1", grid.transform);
            HStack(gridRow1, Dp(DesignTokens.Spacing.SM), Pad(0), TextAnchor.UpperCenter, expandWidth: true).childForceExpandHeight = true;
            var gridRow2 = Create("Row2", grid.transform);
            HStack(gridRow2, Dp(DesignTokens.Spacing.SM), Pad(0), TextAnchor.UpperCenter, expandWidth: true).childForceExpandHeight = true;
            Set(c, "todayMedsValue", SummaryTile(gridRow1.transform, "Tile_Meds", Category.Medication, IconId.Pill, "today.meds.label", null));
            // Carbs: value and label are set from the food diary at runtime (no Strings binding to overwrite them).
            var carbsValue = SummaryTile(gridRow1.transform, "Tile_Carbs", Category.Nutrition, IconId.Bowl, "today.carbs.label", null);
            Set(c, "todayCarbsValue", carbsValue);
            Set(c, "todayCarbsValueTheme", carbsValue.GetComponent<ThemedText>());
            Set(c, "todayCarbsLabel", Unbound(carbsValue.transform.parent.Find("Label").gameObject));
            var activityValue = SummaryTile(gridRow2.transform, "Tile_Activity", Category.Activity, IconId.Activity, "today.activity.label", null);
            Set(c, "todayActivityValue", activityValue);
            Set(c, "activityTile", TappableTile(activityValue.transform.parent));
            Set(c, "todayDaysValue", SummaryTile(gridRow2.transform, "Tile_Days", Category.Glucose, IconId.Calendar, "today.days.label", null));

            // Trend
            Set(c, "trend", BuildTrend(lib, content));

            // Recent readings
            SectionTitle(content, "Recentreadings", "home.recent.title", Category.Glucose, IconId.Droplet);
            var recent = Group(content, "Group_Recent");
            SetArray(c, "recentRows", InstantiateMany<ReadingRowView>(rows.reading, recent, "Reading_", 4));

            // Medication
            SectionTitle(content, "Todaysmedication", "home.meds.title", Category.Medication, IconId.Pill);
            var medsBlock = Create("MedsBlock", content);
            VStack(medsBlock, Dp(DesignTokens.Spacing.XS), Pad(0));
            Set(c, "dosesSummary", Text(medsBlock.transform, "Summary", "0 of 0 marked as taken", TextStyle.Body, ColorToken.TextSecondary));
            var doses = Group(medsBlock.transform, "Group_Doses");
            SetArray(c, "doseRows", InstantiateMany<MedicationRowView>(rows.medication, doses, "Dose_", 4));
            LText(medsBlock.transform, "Note", "home.meds.note", TextStyle.Caption, ColorToken.TextTertiary);

            // Reminders
            SectionTitle(content, "Upcomingreminders", "home.reminders.title", Category.Neutral, IconId.Bell);
            var reminders = Group(content, "Group_Reminders");
            SetArray(c, "reminderRows", InstantiateMany<ReminderRowView>(rows.reminder, reminders, "Reminder_", 3));

            // Weekly consistency
            var week = CardInstance(lib, content, "Card_Week", "home.week.title");
            var dots = Create("Dots", week.transform);
            HStack(dots, Dp(4), Pad(0, 0, Dp(DesignTokens.Spacing.XS), Dp(DesignTokens.Spacing.XS)), TextAnchor.UpperCenter, expandWidth: true);
            SetArray(c, "weekDots", InstantiateMany<DayDotView>(rows.dayDot, dots.transform, "Day_", 7));
            Set(c, "weekSummary", Text(week.transform, "Summary", "Readings logged on 0 of the last 7 days", TextStyle.Body, ColorToken.TextPrimary));
            LText(week.transform, "Note", "home.week.note", TextStyle.Caption, ColorToken.TextTertiary);

            // This week (engagement: logging only; can be turned off in Profile)
            var thisWeek = CardInstance(lib, content, "Card_ThisWeek", "engage.title");
            Set(c, "thisWeekLines", Text(thisWeek.transform, "Lines", "", TextStyle.Body, ColorToken.TextPrimary));
            LText(thisWeek.transform, "Note", "engage.note", TextStyle.Caption, ColorToken.TextTertiary);
            Set(c, "thisWeekCard", thisWeek);

            // Quick actions
            SectionTitle(content, "Quickactions", "home.actions.title", Category.Neutral, IconId.Plus);
            // 2 x 2 grid: four labels like "Log medication" need half the width each at large text sizes.
            var actions = Create("QuickActions", content);
            VStack(actions, Dp(DesignTokens.Spacing.SM), Pad(0));
            var actionsRow1 = Create("Row1", actions.transform);
            HStack(actionsRow1, Dp(DesignTokens.Spacing.SM), Pad(0), TextAnchor.UpperCenter, expandWidth: true).childForceExpandHeight = true;
            var actionsRow2 = Create("Row2", actions.transform);
            HStack(actionsRow2, Dp(DesignTokens.Spacing.SM), Pad(0), TextAnchor.UpperCenter, expandWidth: true).childForceExpandHeight = true;
            Set(c, "addReading", QuickAction(rows, actionsRow1.transform, "AddReading", "action.add_reading", IconId.Droplet, Category.Glucose));
            Set(c, "logMeal", QuickAction(rows, actionsRow1.transform, "LogMeal", "action.log_meal", IconId.Bowl, Category.Nutrition));
            Set(c, "logMedication", QuickAction(rows, actionsRow2.transform, "LogMedication", "action.log_medication", IconId.Pill, Category.Medication));
            Set(c, "logActivity", QuickAction(rows, actionsRow2.transform, "LogActivity", "action.log_activity", IconId.Activity, Category.Activity));
            var reportsButton = Instantiate(lib.buttonSecondary, content, "OpenReports");
            SetLabelKey(reportsButton, "report.open");
            Set(c, "openReports", reportsButton.GetComponent<Button>());
            Set(c, "comingSoon", sheet);

            // Display settings live in Profile only (milestone 1 decision).
            LText(content, "Disclaimer", "home.disclaimer", TextStyle.Caption, ColorToken.TextTertiary, TextAlignmentOptions.Center);
            AddReveal(screen, content);
            return c;
        }

        static GlucoseTrendView BuildTrend(ComponentPrefabBuilder.Library lib, Transform content) =>
            BuildTrend(lib, content, "Card_Trend", "home.trend.title", "home.trend.window_24h", "home.trend.window_7d", new[] { 24, 168 });

        static GlucoseTrendView BuildTrend(ComponentPrefabBuilder.Library lib, Transform content, string name, string titleKey,
            string window0Key, string window1Key, int[] windowHours)
        {
            var card = CardInstance(lib, content, name, titleKey);
            var view = card.AddComponent<GlucoseTrendView>();
            var hoursProp = new SerializedObject(view);
            var hours = hoursProp.FindProperty("windowHours");
            hours.arraySize = windowHours.Length;
            for (int i = 0; i < windowHours.Length; i++) hours.GetArrayElementAtIndex(i).intValue = windowHours[i];
            hoursProp.ApplyModifiedPropertiesWithoutUndo();

            var window = Instantiate(lib.segmentedControl, card.transform, "WindowControl");
            SetLabelKey(window.transform.Find("Segment_0").gameObject, window0Key);
            SetLabelKey(window.transform.Find("Segment_1").gameObject, window1Key);
            var windowControl = window.GetComponent<SegmentedControl>();
            Set(windowControl, "selectedIndex", 1);
            Set(view, "windowControl", windowControl);


            float axisWidth = Dp(44);
            float xAxisHeight = Dp(28);
            var area = Create("ChartArea", card.transform);
            Layout(area, minHeight: Dp(196), preferredHeight: Dp(196));

            // Unit sits in the axis column, directly above the top tick (no separate row = no dead gap).
            float unitHeight = Dp(20);
            var unitLabel = Text(area.transform, "UnitLabel", "mg/dL", TextStyle.LabelSmall, ColorToken.TextSecondary, TextAlignmentOptions.TopLeft, wrap: false);
            var urt = unitLabel.rectTransform;
            urt.anchorMin = new Vector2(0, 1);
            urt.anchorMax = new Vector2(0, 1);
            urt.pivot = new Vector2(0, 1);
            urt.sizeDelta = new Vector2(Dp(120), unitHeight);
            urt.anchoredPosition = Vector2.zero;
            unitLabel.gameObject.AddComponent<RectMirror>();
            Set(view, "unitLabel", unitLabel);

            var yAxis = Create("YAxis", area.transform);
            var yrt = Rect(yAxis);
            yrt.anchorMin = new Vector2(0, 0);
            yrt.anchorMax = new Vector2(0, 1);
            yrt.pivot = new Vector2(0, 0.5f);
            yrt.offsetMin = new Vector2(0, xAxisHeight);
            yrt.offsetMax = new Vector2(axisWidth, -unitHeight - Dp(4));
            yAxis.AddComponent<RectMirror>();
            var yLabels = new TMP_Text[3];
            for (int i = 0; i < yLabels.Length; i++)
            {
                var t = Text(yAxis.transform, "Y" + i, "000", TextStyle.LabelSmall, ColorToken.TextSecondary, TextAlignmentOptions.MidlineRight, wrap: false);
                var rt = t.rectTransform;
                rt.pivot = new Vector2(0, 0.5f);
                rt.sizeDelta = new Vector2(-Dp(8), Dp(20));
                yLabels[i] = t;
            }

            var plot = Create("Plot", area.transform);
            var prt = Rect(plot);
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.one;
            prt.offsetMin = new Vector2(axisWidth, xAxisHeight);
            prt.offsetMax = new Vector2(0, -unitHeight - Dp(4));
            plot.AddComponent<RectMirror>();
            var chart = plot.AddComponent<TrendChartGraphic>();
            chart.raycastTarget = false;
            Set(chart, "lineWidth", Dp(2));
            Set(chart, "pointRadius", Dp(4));
            Set(chart, "outlierRadius", Dp(6));
            Set(chart, "guideWidth", Dp(1));
            var empty = Text(plot.transform, "Empty", "No readings", TextStyle.Body, ColorToken.TextSecondary, TextAlignmentOptions.Center);
            Stretch(empty.gameObject);

            var xAxis = Create("XAxis", area.transform);
            var xrt = Rect(xAxis);
            xrt.anchorMin = new Vector2(0, 0);
            xrt.anchorMax = new Vector2(1, 0);
            xrt.pivot = new Vector2(0.5f, 0);
            xrt.offsetMin = new Vector2(axisWidth, 0);
            xrt.offsetMax = new Vector2(0, xAxisHeight);
            xAxis.AddComponent<RectMirror>();
            var xLabels = new TMP_Text[4];
            for (int i = 0; i < xLabels.Length; i++)
            {
                var t = Text(xAxis.transform, "X" + i, "Mon", TextStyle.LabelSmall, ColorToken.TextSecondary, TextAlignmentOptions.Midline, wrap: false);
                t.rectTransform.sizeDelta = new Vector2(Dp(72), 0);
                // Time runs left-to-right in every language (decision for Phase 3); GlucoseTrendView sets alignment.
                Set(t.GetComponent<ThemedText>(), "mirrorAlignment", false);
                xLabels[i] = t;
            }

            Set(view, "chart", chart);
            Set(view, "yAxis", yrt);
            Set(view, "xAxis", xrt);
            Set(view, "emptyState", empty);
            Set(view, "legend", Text(card.transform, "Legend", "Shaded band: target range", TextStyle.Caption, ColorToken.TextSecondary));
            Set(view, "summary", Text(card.transform, "Summary", "", TextStyle.Caption, ColorToken.TextSecondary));

            var so = new SerializedObject(view);
            var ys = so.FindProperty("yLabels");
            ys.arraySize = yLabels.Length;
            for (int i = 0; i < yLabels.Length; i++) ys.GetArrayElementAtIndex(i).objectReferenceValue = yLabels[i];
            var xs = so.FindProperty("xLabels");
            xs.arraySize = xLabels.Length;
            for (int i = 0; i < xLabels.Length; i++) xs.GetArrayElementAtIndex(i).objectReferenceValue = xLabels[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ================= Helpers =================

        /// <summary>Hairline across the top of a settings row, inset on the leading side.</summary>
        static void TopDivider(Transform row)
        {
            var divider = Create("Divider", row);
            divider.AddComponent<LayoutElement>().ignoreLayout = true;
            var rt = Rect(divider);
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(Dp(DesignTokens.Spacing.MD), -Dp(DesignTokens.Size.StrokeHairline));
            rt.offsetMax = Vector2.zero;
            divider.AddComponent<RectMirror>();
            Image(divider, null, ColorToken.Divider);
        }

        static Transform ScrollView(Transform parent)
        {
            var scrollGo = Create("ScrollView", parent);
            Stretch(scrollGo);
            var scroll = scrollGo.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 60f;

            var viewport = Create("Viewport", scrollGo.transform);
            Stretch(viewport);
            Image(viewport, null, null, raycast: true).color = Color.clear;
            viewport.AddComponent<RectMask2D>();

            var content = Create("Content", viewport.transform);
            var rt = Rect(content);
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            VStack(content, Dp(DesignTokens.Spacing.LG), Pad(Gutter, Gutter, Dp(DesignTokens.Spacing.LG), Dp(DesignTokens.Spacing.XL)));
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = Rect(viewport);
            scroll.content = rt;
            return content.transform;
        }

        static GameObject CardInstance(ComponentPrefabBuilder.Library lib, Transform parent, string name, string titleKey)
        {
            var card = Instantiate(lib.card, parent, name);
            BindKey(card.transform.Find("Title").gameObject, titleKey);
            card.transform.Find("Body").gameObject.SetActive(false);
            Set(card.GetComponent<VerticalLayoutGroup>(), "m_Spacing", Dp(DesignTokens.Spacing.SM));
            return card;
        }

        /// <summary>Section heading with a category tile (no "See all" until a destination exists).</summary>
        static void SectionTitle(Transform parent, string name, string titleKey, Category category, IconId icon)
        {
            var header = Create("Header_" + name, parent);
            HStack(header, Dp(DesignTokens.Spacing.SM), Pad(0, 0, Dp(DesignTokens.Spacing.XS), 0), TextAnchor.MiddleLeft);
            Layout(header, minHeight: Dp(DesignTokens.Size.TouchTargetMin));
            Tile(header.transform, "IconTile", category, icon, 32);
            var title = LText(header.transform, "Title", titleKey, TextStyle.H2, ColorToken.TextPrimary, TextAlignmentOptions.MidlineLeft);
            Layout(title.gameObject, preferredWidth: 1, flexibleWidth: 1);
        }

        /// <summary>Today tile: category icon, large value, caption. Returns the value text.</summary>
        static TMP_Text SummaryTile(Transform parent, string name, Category category, IconId icon, string labelKey, string fixedValueKey)
        {
            var tile = Create(name, parent);
            VStack(tile, Dp(DesignTokens.Spacing.XS), Pad(Dp(DesignTokens.Spacing.MD)));
            Layout(tile, minHeight: Dp(120), preferredWidth: 1, flexibleWidth: 1); // equal columns regardless of text
            Layer(tile.transform, "Fill", Shapes.fillLg, ColorToken.Surface);
            Layer(tile.transform, "Stroke", Shapes.strokeLg, ColorToken.Border);
            var iconRow = Create("IconRow", tile.transform);
            HStack(iconRow, 0, Pad(0), TextAnchor.MiddleLeft);
            Tile(iconRow.transform, "IconTile", category, icon, 36);
            TMP_Text value = fixedValueKey != null
                ? LText(tile.transform, "Value", fixedValueKey, TextStyle.H2, ColorToken.TextTertiary, TextAlignmentOptions.Left, wrap: false)
                : Text(tile.transform, "Value", "0", TextStyle.H2, ColorToken.TextPrimary, TextAlignmentOptions.Left, wrap: false);
            LText(tile.transform, "Label", labelKey, TextStyle.Caption, ColorToken.TextSecondary);
            return value;
        }

        /// <summary>Staggered fade-and-rise for every direct child of <paramref name="items"/> when the screen shows.</summary>
        static void AddReveal(GameObject screen, Transform items)
        {
            var list = new System.Collections.Generic.List<RectTransform>();
            foreach (Transform child in items)
            {
                if (child.GetComponent<CanvasGroup>() == null) child.gameObject.AddComponent<CanvasGroup>();
                list.Add((RectTransform)child);
            }
            screen.AddComponent<StaggeredReveal>().EditorSetItems(list.ToArray());
        }

        /// <summary>Flat surface group (hairline border, no shadow) holding list rows.</summary>
        static Transform Group(Transform parent, string name)
        {
            var group = Create(name, parent);
            VStack(group, 0, Pad(0, 0, Dp(4), Dp(4)));
            Layer(group.transform, "Fill", Shapes.fillLg, ColorToken.Surface);
            Layer(group.transform, "Stroke", Shapes.strokeLg, ColorToken.Border);
            return group.transform;
        }

        static T[] InstantiateMany<T>(GameObject prefab, Transform parent, string prefix, int count) where T : Component
        {
            var result = new T[count];
            for (int i = 0; i < count; i++)
                result[i] = Instantiate(prefab, parent, prefix + i).GetComponent<T>();
            return result;
        }

        static Button QuickAction(Rows rows, Transform parent, string name, string labelKey, IconId icon, Category category)
        {
            var tile = Instantiate(rows.quickAction, parent, name);
            SetLabelKey(tile, labelKey);
            var iconTile = tile.transform.Find("IconTile").GetComponent<IconTile>();
            Set(iconTile, "category", (int)category);
            iconTile.SetIcon(Shapes.GetIcon(icon));
            return tile.GetComponent<Button>();
        }

        static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
