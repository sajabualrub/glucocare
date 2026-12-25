using GlucoCare.App.Nutrition;
using GlucoCare.Editor.DesignSystem;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Motion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GlucoCare.Editor.DesignSystem.UiFactory;

namespace GlucoCare.Editor.App
{
    /// <summary>Phase 7: Nutrition tab, log-food sheet and their row prefabs.</summary>
    static partial class AppSceneBuilder
    {
        const string FoodDatabasePath = "Assets/GlucoCare/Data/foods.json";

        // ================= Row prefabs =================

        static GameObject BuildFoodEntryRow()
        {
            var go = RowShell("FoodEntryRow");
            var button = RowButton(go);
            var tile = Leading(go, IconId.Bowl, Category.Nutrition);
            var (title, subtitle) = Texts(go);
            var carbs = Text(go.transform, "Carbs", "0 g", TextStyle.LabelStrong, ColorToken.TextPrimary, TextAlignmentOptions.MidlineRight, wrap: false);
            var divider = Divider(go);
            var view = go.AddComponent<FoodEntryRowView>();
            Set(view, "button", button);
            Set(view, "tile", tile);
            Set(view, "title", title);
            Set(view, "subtitle", subtitle);
            Set(view, "carbs", carbs);
            Set(view, "divider", divider);
            return go;
        }

        static GameObject BuildFoodResultRow()
        {
            var go = RowShell("FoodResultRow");
            var button = RowButton(go);
            var tile = Leading(go, IconId.Bowl, Category.Nutrition);
            var (title, subtitle) = Texts(go);
            var star = Create("Favourite", go.transform);
            Fixed(star, Dp(20), Dp(20));
            Image(star, Shapes.GetIcon(IconId.Star), ColorToken.AccentText);
            var divider = Divider(go);
            var view = go.AddComponent<FoodResultRowView>();
            Set(view, "button", button);
            Set(view, "tile", tile);
            Set(view, "title", title);
            Set(view, "subtitle", subtitle);
            Set(view, "favourite", star);
            Set(view, "divider", divider);
            return go;
        }

        /// <summary>Label that code sets at runtime: removes any Strings binding so it is not overwritten.</summary>
        static TMP_Text Unbound(GameObject textObject)
        {
            var localized = textObject.GetComponent<LocalizedText>();
            if (localized != null) Object.DestroyImmediate(localized);
            return textObject.GetComponent<TMP_Text>();
        }

        static (GameObject row, TMP_Text text) ErrorRow(Transform parent)
        {
            var row = Create("Error", parent);
            HStack(row, Dp(DesignTokens.Spacing.XS), Pad(0), TextAnchor.UpperLeft);
            var icon = Create("Icon", row.transform);
            Fixed(icon, Dp(20), Dp(20));
            Image(icon, Shapes.GetIcon(IconId.Alert), ColorToken.StatusLow);
            var text = Text(row.transform, "Text", "", TextStyle.Body, ColorToken.StatusLow);
            Layout(text.gameObject, preferredWidth: 1, flexibleWidth: 1);
            row.SetActive(false);
            return (row, text);
        }

        // ================= Nutrition tab =================

        static NutritionScreenController BuildNutritionScreen(Transform parent, ComponentPrefabBuilder.Library lib, Rows rows)
        {
            var screen = Create("Screen_Nutrition", parent);
            Stretch(screen);
            var content = ScrollView(screen.transform);
            var c = screen.AddComponent<NutritionScreenController>();

            var header = Create("Header", content);
            VStack(header, Dp(DesignTokens.Spacing.MD), Pad(0, 0, Dp(DesignTokens.Spacing.XS), 0));
            LText(header.transform, "Title", "nutrition.title", TextStyle.H1, ColorToken.TextPrimary);
            var log = Instantiate(lib.buttonPrimary, header.transform, "LogFood");
            SetLabelKey(log, "nutrition.log");
            Set(c, "logFood", log.GetComponent<Button>());

            // Day switcher + day summary
            var dayCard = Create("DayCard", content);
            VStack(dayCard, Dp(DesignTokens.Spacing.XS), Pad(Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.MD)));
            Layer(dayCard.transform, "Fill", Shapes.fillLg, ColorToken.Surface);
            Layer(dayCard.transform, "Stroke", Shapes.strokeLg, ColorToken.Border);
            var dayRow = Create("DayRow", dayCard.transform);
            HStack(dayRow, Dp(DesignTokens.Spacing.XS), Pad(0), TextAnchor.MiddleCenter);
            var prev = IconButton(dayRow.transform, "Previous", IconId.ChevronForward, directional: true, backward: true);
            var dayLabel = Text(dayRow.transform, "Day", "Today", TextStyle.H3, ColorToken.TextPrimary, TextAlignmentOptions.Center);
            Layout(dayLabel.gameObject, preferredWidth: 1, flexibleWidth: 1);
            var next = IconButton(dayRow.transform, "Next", IconId.ChevronForward, directional: true);
            var total = Text(dayCard.transform, "Total", "", TextStyle.H2, ColorToken.TextPrimary, TextAlignmentOptions.Center);
            var mealsLogged = Text(dayCard.transform, "MealsLogged", "", TextStyle.Body, ColorToken.TextSecondary, TextAlignmentOptions.Center);
            Set(c, "dayLabel", dayLabel);
            Set(c, "previousDay", prev);
            Set(c, "nextDay", next);
            Set(c, "dayTotal", total);
            Set(c, "mealsLogged", mealsLogged);

            // Meal sections
            var sections = new MealSectionView[4];
            for (int i = 0; i < 4; i++) sections[i] = MealSection(content, lib, i);
            SetArray(c, "meals", sections);
            Set(c, "entryRowPrefab", rows.foodEntryRow.GetComponent<FoodEntryRowView>());

            // Carbs by meal (bars always paired with the value)
            SectionTitle(content, "ByMeal", "nutrition.by_meal", Category.Nutrition, IconId.Chart);
            var bars = Group(content, "Group_ByMeal");
            var barViews = new MealBarRowView[4];
            for (int i = 0; i < 4; i++)
            {
                var row = Create("MealBar_" + i, bars);
                VStack(row, Dp(6), Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.SM)));
                var top = Create("Top", row.transform);
                HStack(top, Dp(DesignTokens.Spacing.SM), Pad(0), TextAnchor.MiddleLeft);
                var label = Text(top.transform, "Label", "Meal", TextStyle.Body, ColorToken.TextPrimary, TextAlignmentOptions.MidlineLeft);
                Layout(label.gameObject, preferredWidth: 1, flexibleWidth: 1);
                var value = Text(top.transform, "Value", "0 g", TextStyle.LabelStrong, ColorToken.TextPrimary, TextAlignmentOptions.MidlineRight, wrap: false);
                var bar = Bar(row.transform, "Bar", 10);
                var view = row.AddComponent<MealBarRowView>();
                Set(view, "label", label);
                Set(view, "bar", bar);
                Set(view, "value", value);
                barViews[i] = view;
            }
            SetArray(c, "mealBars", barViews);

            // Last 7 days
            SectionTitle(content, "Week", "nutrition.week", Category.Neutral, IconId.Calendar);
            var week = Create("WeekBlock", content);
            VStack(week, Dp(DesignTokens.Spacing.SM), Pad(0));
            var statRow = StatRow(week.transform, "Stats");
            var (avgV, avgL) = StatTile(statRow, "Stat_Average", Category.Nutrition, IconId.Bowl);
            var (mealsV, mealsL) = StatTile(statRow, "Stat_Meals", Category.Neutral, IconId.List);
            BindKey(avgL.gameObject, "nutrition.week.average");
            BindKey(mealsL.gameObject, "nutrition.week.meals");
            Set(c, "weekAverage", avgV);
            Set(c, "weekMeals", mealsV);
            LText(week.transform, "Note", "nutrition.week.note", TextStyle.Caption, ColorToken.TextTertiary);

            // Optional personal target (off by default; the app never proposes a value)
            var target = Create("Target", content);
            VStack(target, Dp(DesignTokens.Spacing.SM), Pad(Dp(DesignTokens.Spacing.MD)));
            Layer(target.transform, "Fill", Shapes.fillLg, ColorToken.Surface);
            Layer(target.transform, "Stroke", Shapes.strokeLg, ColorToken.Border);
            LText(target.transform, "Title", "nutrition.target.title", TextStyle.H3, ColorToken.TextPrimary);
            LText(target.transform, "Help", "nutrition.target.help", TextStyle.Caption, ColorToken.TextSecondary);
            var toggle = Instantiate(lib.segmentedControl, target.transform, "TargetToggle");
            SetLabelKey(toggle.transform.Find("Segment_0").gameObject, "common.off");
            SetLabelKey(toggle.transform.Find("Segment_1").gameObject, "common.on");
            Set(toggle.GetComponent<SegmentedControl>(), "selectedIndex", 0);
            var inputBlock = Create("InputBlock", target.transform);
            VStack(inputBlock, 0, Pad(0));
            var targetInput = Field(lib, inputBlock.transform, "TargetInput", "nutrition.target.input", "nutrition.target.placeholder", characterLimit: 4);
            targetInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            inputBlock.SetActive(false);
            var targetLine = Text(target.transform, "Line", "", TextStyle.Body, ColorToken.TextPrimary);
            targetLine.gameObject.SetActive(false);
            Set(c, "targetToggle", toggle.GetComponent<SegmentedControl>());
            Set(c, "targetInputBlock", inputBlock);
            Set(c, "targetInput", targetInput);
            Set(c, "targetLine", targetLine);

            Set(c, "footnote", Text(content, "Footnote", "", TextStyle.Caption, ColorToken.TextTertiary));
            AddReveal(screen, content);
            return c;
        }

        static MealSectionView MealSection(Transform content, ComponentPrefabBuilder.Library lib, int meal)
        {
            var card = Create("Meal_" + meal, content);
            VStack(card, 0, Pad(0, 0, Dp(DesignTokens.Spacing.SM), Dp(DesignTokens.Spacing.SM)));
            Layer(card.transform, "Fill", Shapes.fillLg, ColorToken.Surface);
            Layer(card.transform, "Stroke", Shapes.strokeLg, ColorToken.Border);

            var header = Create("Header", card.transform);
            HStack(header, Dp(DesignTokens.Spacing.SM), Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.XS), Dp(DesignTokens.Spacing.XS)), TextAnchor.MiddleLeft);
            Layout(header, minHeight: Dp(DesignTokens.Size.TouchTargetMin));
            var title = Text(header.transform, "Title", "Meal", TextStyle.H3, ColorToken.TextPrimary, TextAlignmentOptions.MidlineLeft);
            Layout(title.gameObject, preferredWidth: 1, flexibleWidth: 1);
            var subtotal = Text(header.transform, "Subtotal", "0 g", TextStyle.LabelStrong, ColorToken.TextPrimary, TextAlignmentOptions.MidlineRight, wrap: false);

            var rowsGo = Create("Rows", card.transform);
            VStack(rowsGo, 0, Pad(0));

            var footer = Create("Footer", card.transform);
            VStack(footer, Dp(DesignTokens.Spacing.XS), Pad(Dp(DesignTokens.Spacing.MD), Dp(DesignTokens.Spacing.MD), 0, 0));
            var empty = LText(footer.transform, "Empty", "meal.empty", TextStyle.Body, ColorToken.TextTertiary);
            var addRow = Create("AddRow", footer.transform);
            HStack(addRow, 0, Pad(0), TextAnchor.MiddleLeft);
            var add = Instantiate(lib.buttonText, addRow.transform, "Add");
            SetLabelKey(add, "meal.add");
            var note = Instantiate(lib.textField, footer.transform, "Note");
            note.transform.Find("Label").gameObject.SetActive(false);
            note.transform.Find("Helper").gameObject.SetActive(false);
            BindKey(note.transform.Find("Input/Text Area/Placeholder").gameObject, "meal.note.placeholder");
            var noteInput = note.transform.Find("Input").GetComponent<TMP_InputField>();
            noteInput.characterLimit = 140;

            var view = card.AddComponent<MealSectionView>();
            Set(view, "title", title);
            Set(view, "subtotal", subtotal);
            Set(view, "rows", Rect(rowsGo));
            Set(view, "empty", empty.gameObject);
            Set(view, "add", add.GetComponent<Button>());
            Set(view, "note", noteInput);
            return view;
        }

        // ================= Log food sheet =================

        static LogFoodSheet BuildLogFoodSheet(Transform canvas, ComponentPrefabBuilder.Library lib, Rows rows)
        {
            var p = Sheet(canvas, lib, "LogFoodSheet", footer: false);
            var content = p.content;

            var mealBlock = Create("Meal", content);
            VStack(mealBlock, Dp(DesignTokens.Spacing.XS), Pad(0));
            Label(mealBlock.transform, "food.meal");
            var mealChips = Chips(mealBlock.transform, "MealChips", new[] { new[] { "meal.0", "meal.1" }, new[] { "meal.2", "meal.3" } }, selected: 0);

            // ---- Search ----
            var search = Create("SearchPanel", content);
            VStack(search, Dp(DesignTokens.Spacing.MD), Pad(0));
            var field = Instantiate(lib.textField, search.transform, "Search");
            field.transform.Find("Label").gameObject.SetActive(false);
            field.transform.Find("Helper").gameObject.SetActive(false);
            BindKey(field.transform.Find("Input/Text Area/Placeholder").gameObject, "food.search.placeholder");
            var searchInput = field.transform.Find("Input").GetComponent<TMP_InputField>();
            searchInput.characterLimit = 40;
            var quick = Instantiate(lib.buttonSecondary, search.transform, "QuickAdd");
            SetLabelKey(quick, "food.quick_add");

            (GameObject block, RectTransform list) ListBlock(string name, string titleKey)
            {
                var block = Create(name, search.transform);
                VStack(block, Dp(DesignTokens.Spacing.XS), Pad(0));
                LText(block.transform, "Title", titleKey, TextStyle.LabelStrong, ColorToken.TextSecondary);
                return (block, (RectTransform)Group(block.transform, "List"));
            }
            var (favBlock, favList) = ListBlock("Favourites", "food.favourites");
            var (recentBlock, recentList) = ListBlock("Recent", "food.recent");
            var (resultsBlock, resultsList) = ListBlock("Results", "food.results");
            var noResults = LText(search.transform, "NoResults", "food.no_results", TextStyle.Body, ColorToken.TextSecondary);

            // ---- Portion ----
            var portion = Create("PortionPanel", content);
            VStack(portion, Dp(DesignTokens.Spacing.MD), Pad(0));
            var foodHeader = Create("Food", portion.transform);
            HStack(foodHeader, Dp(DesignTokens.Spacing.SM), Pad(0), TextAnchor.MiddleLeft);
            var foodTile = Tile(foodHeader.transform, "IconTile", Category.Nutrition, IconId.Bowl, 48);
            var foodTexts = Create("Texts", foodHeader.transform);
            VStack(foodTexts, Dp(2), Pad(0));
            Layout(foodTexts, preferredWidth: 1, flexibleWidth: 1);
            var foodName = Text(foodTexts.transform, "Name", "", TextStyle.H3, ColorToken.TextPrimary);
            var foodDetail = Text(foodTexts.transform, "Detail", "", TextStyle.Caption, ColorToken.TextSecondary);
            var foodSource = Text(portion.transform, "Source", "", TextStyle.Caption, ColorToken.TextTertiary);
            var approx = Create("Approx", portion.transform);
            HStack(approx, Dp(DesignTokens.Spacing.XS), Pad(0), TextAnchor.MiddleLeft);
            var approxIcon = Create("Icon", approx.transform);
            Fixed(approxIcon, Dp(18), Dp(18));
            Image(approxIcon, Shapes.GetIcon(IconId.Alert), ColorToken.TextSecondary);
            var approxText = LText(approx.transform, "Text", "nutrition.approx", TextStyle.Caption, ColorToken.TextSecondary);
            Layout(approxText.gameObject, preferredWidth: 1, flexibleWidth: 1);

            var favGo = Create("Favourite", portion.transform);
            var favHit = Image(favGo, null, null, raycast: true);
            favHit.color = Color.clear;
            var favButton = favGo.AddComponent<Button>();
            favButton.targetGraphic = favHit;
            favButton.transition = Selectable.Transition.None;
            favGo.AddComponent<PressScale>();
            HStack(favGo, Dp(DesignTokens.Spacing.XS), Pad(0), TextAnchor.MiddleLeft);
            Layout(favGo, minHeight: Dp(DesignTokens.Size.TouchTargetMin));
            var starIcon = Create("Icon", favGo.transform);
            Fixed(starIcon, Dp(22), Dp(22));
            Image(starIcon, Shapes.GetIcon(IconId.Star), ColorToken.AccentText);
            var favLabel = Text(favGo.transform, "Label", "", TextStyle.LabelStrong, ColorToken.AccentText, TextAlignmentOptions.MidlineLeft);
            Layout(favLabel.gameObject, preferredWidth: 1, flexibleWidth: 1);

            var portionBlock = Create("Portion", portion.transform);
            VStack(portionBlock, Dp(DesignTokens.Spacing.XS), Pad(0));
            Label(portionBlock.transform, "food.portion");
            var portionChips = Chips(portionBlock.transform, "PortionChips",
                new[] { new[] { "portion 1" }, new[] { "portion 2" }, new[] { "portion 3" }, new[] { "portion 4" } }, selected: 0, localized: false);

            var qtyBlock = Create("Quantity", portion.transform);
            VStack(qtyBlock, Dp(DesignTokens.Spacing.XS), Pad(0));
            Label(qtyBlock.transform, "food.quantity");
            var qtyChips = Chips(qtyBlock.transform, "QuantityChips",
                new[] { new[] { "qty.half", "qty.one", "qty.one_half", "qty.two" }, new[] { "food.quantity.custom" } }, selected: 1);
            var gramsBlock = Create("Grams", portion.transform);
            VStack(gramsBlock, 0, Pad(0));
            var grams = Field(lib, gramsBlock.transform, "GramsField", "food.grams", "food.grams.placeholder", characterLimit: 6);
            grams.contentType = TMP_InputField.ContentType.DecimalNumber;
            gramsBlock.SetActive(false);

            var result = Create("Result", portion.transform);
            VStack(result, Dp(4), Pad(Dp(DesignTokens.Spacing.MD)));
            Layer(result.transform, "Fill", Shapes.fillLg, ColorToken.AccentSubtle);
            var carbs = Text(result.transform, "Carbs", "", TextStyle.H2, ColorToken.TextPrimary);
            var weight = Text(result.transform, "Weight", "", TextStyle.Body, ColorToken.TextSecondary);
            var (portionError, portionErrorText) = ErrorRow(portion.transform);
            var portionSave = Instantiate(lib.buttonPrimary, portion.transform, "Save");
            var portionSaveLabel = Unbound(portionSave.transform.Find("Label").gameObject);
            var portionDelete = Instantiate(lib.buttonText, portion.transform, "Delete");
            SetLabelKey(portionDelete, "food.delete");
            Set(portionDelete.transform.Find("Label").GetComponent<ThemedText>(), "color", (int)ColorToken.StatusLow);
            var portionBack = Instantiate(lib.buttonText, portion.transform, "Back");
            SetLabelKey(portionBack, "food.back");
            portion.SetActive(false);

            // ---- Quick add ----
            var quickPanel = Create("QuickPanel", content);
            VStack(quickPanel, Dp(DesignTokens.Spacing.MD), Pad(0));
            var quickName = Field(lib, quickPanel.transform, "Name", "food.quick.name", "food.quick.name.placeholder", characterLimit: 60);
            var quickCarbs = Field(lib, quickPanel.transform, "Carbs", "food.quick.carbs", "food.quick.carbs.placeholder", characterLimit: 5);
            quickCarbs.contentType = TMP_InputField.ContentType.DecimalNumber;
            var (quickError, quickErrorText) = ErrorRow(quickPanel.transform);
            var quickSave = Instantiate(lib.buttonPrimary, quickPanel.transform, "Save");
            var quickSaveLabel = Unbound(quickSave.transform.Find("Label").gameObject);
            var quickDelete = Instantiate(lib.buttonText, quickPanel.transform, "Delete");
            SetLabelKey(quickDelete, "food.delete");
            Set(quickDelete.transform.Find("Label").GetComponent<ThemedText>(), "color", (int)ColorToken.StatusLow);
            var quickBack = Instantiate(lib.buttonText, quickPanel.transform, "Back");
            SetLabelKey(quickBack, "food.back");
            quickPanel.SetActive(false);

            var sheet = p.root.AddComponent<LogFoodSheet>();
            Set(sheet, "sheet", p.modal);
            Set(sheet, "title", p.title);
            Set(sheet, "close", p.close);
            Set(sheet, "mealChips", mealChips);
            Set(sheet, "scroll", p.scroll);
            Set(sheet, "searchPanel", search);
            Set(sheet, "search", searchInput);
            Set(sheet, "quickAddButton", quick.GetComponent<Button>());
            Set(sheet, "favouritesBlock", favBlock);
            Set(sheet, "favouritesList", favList);
            Set(sheet, "recentBlock", recentBlock);
            Set(sheet, "recentList", recentList);
            Set(sheet, "resultsBlock", resultsBlock);
            Set(sheet, "resultsList", resultsList);
            Set(sheet, "noResults", noResults.gameObject);
            Set(sheet, "resultPrefab", rows.foodResultRow.GetComponent<FoodResultRowView>());
            Set(sheet, "portionPanel", portion);
            Set(sheet, "foodTile", foodTile);
            Set(sheet, "foodName", foodName);
            Set(sheet, "foodDetail", foodDetail);
            Set(sheet, "foodSource", foodSource);
            Set(sheet, "approxNote", approx);
            Set(sheet, "favouriteButton", favButton);
            Set(sheet, "favouriteLabel", favLabel);
            Set(sheet, "portionChips", portionChips);
            Set(sheet, "quantityChips", qtyChips);
            Set(sheet, "gramsBlock", gramsBlock);
            Set(sheet, "gramsInput", grams);
            Set(sheet, "carbsResult", carbs);
            Set(sheet, "weightResult", weight);
            Set(sheet, "portionError", portionError);
            Set(sheet, "portionErrorText", portionErrorText);
            Set(sheet, "portionSave", portionSave.GetComponent<Button>());
            Set(sheet, "portionSaveLabel", portionSaveLabel);
            Set(sheet, "portionDelete", portionDelete.GetComponent<Button>());
            Set(sheet, "portionBack", portionBack.GetComponent<Button>());
            Set(sheet, "quickPanel", quickPanel);
            Set(sheet, "quickName", quickName);
            Set(sheet, "quickCarbs", quickCarbs);
            Set(sheet, "quickError", quickError);
            Set(sheet, "quickErrorText", quickErrorText);
            Set(sheet, "quickSave", quickSave.GetComponent<Button>());
            Set(sheet, "quickSaveLabel", quickSaveLabel);
            Set(sheet, "quickDelete", quickDelete.GetComponent<Button>());
            Set(sheet, "quickBack", quickBack.GetComponent<Button>());
            return sheet;
        }
    }
}
