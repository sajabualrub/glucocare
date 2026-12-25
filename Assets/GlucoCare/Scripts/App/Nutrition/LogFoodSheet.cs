using System;
using System.Collections.Generic;
using GlucoCare.App.Common;
using GlucoCare.Core.Localization;
using GlucoCare.Core.Time;
using GlucoCare.HealthData;
using GlucoCare.UI.DesignSystem;
using GlucoCare.UI.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Nutrition
{
    /// <summary>
    /// Log or edit a food: search the bundled database (favourites and recent when the query is
    /// empty), pick a portion and quantity or custom grams, or quick-add a name and carbs from a
    /// label. Carbs are arithmetic only (carbs per 100 g × grams); nothing here relates to doses.
    /// </summary>
    public sealed class LogFoodSheet : MonoBehaviour
    {
        enum Mode { Search, Portion, Quick }

        [SerializeField] ModalDialog sheet;
        [SerializeField] TMP_Text title;
        [SerializeField] Button close;
        [SerializeField] ChoiceChips mealChips;           // MealType order
        [SerializeField] ScrollRect scroll;

        [Header("Search")]
        [SerializeField] GameObject searchPanel;
        [SerializeField] TMP_InputField search;
        [SerializeField] Button quickAddButton;
        [SerializeField] GameObject favouritesBlock;
        [SerializeField] RectTransform favouritesList;
        [SerializeField] GameObject recentBlock;
        [SerializeField] RectTransform recentList;
        [SerializeField] GameObject resultsBlock;
        [SerializeField] RectTransform resultsList;
        [SerializeField] GameObject noResults;
        [SerializeField] FoodResultRowView resultPrefab;
        [SerializeField] int maxResults = 20;

        [Header("Portion")]
        [SerializeField] GameObject portionPanel;
        [SerializeField] IconTile foodTile;
        [SerializeField] TMP_Text foodName;
        [SerializeField] TMP_Text foodDetail;
        [SerializeField] TMP_Text foodSource;
        [SerializeField] GameObject approxNote;
        [SerializeField] Button favouriteButton;
        [SerializeField] TMP_Text favouriteLabel;
        [SerializeField] ChoiceChips portionChips;        // up to 4 portions from the food
        [SerializeField] ChoiceChips quantityChips;       // ½, 1, 1½, 2, custom grams
        [SerializeField] GameObject gramsBlock;
        [SerializeField] TMP_InputField gramsInput;
        [SerializeField] TMP_Text carbsResult;
        [SerializeField] TMP_Text weightResult;
        [SerializeField] GameObject portionError;
        [SerializeField] TMP_Text portionErrorText;
        [SerializeField] Button portionSave;
        [SerializeField] TMP_Text portionSaveLabel;
        [SerializeField] Button portionDelete;
        [SerializeField] Button portionBack;

        [Header("Quick add")]
        [SerializeField] GameObject quickPanel;
        [SerializeField] TMP_InputField quickName;
        [SerializeField] TMP_InputField quickCarbs;
        [SerializeField] GameObject quickError;
        [SerializeField] TMP_Text quickErrorText;
        [SerializeField] Button quickSave;
        [SerializeField] TMP_Text quickSaveLabel;
        [SerializeField] Button quickDelete;
        [SerializeField] Button quickBack;

        static readonly double[] Quantities = { 0.5, 1, 1.5, 2 };
        const int CustomQuantityIndex = 4;
        const double MaxGrams = 2000, MaxQuickCarbs = 500;

        IHealthRepository repository;
        IFoodDatabase foods;
        IClock clock;
        Snackbar snackbar;

        Mode mode;
        DateTime day;
        FoodEntry editing;
        FoodItem food;
        readonly Dictionary<RectTransform, List<FoodResultRowView>> pools = new Dictionary<RectTransform, List<FoodResultRowView>>();

        public bool IsOpen => sheet.IsOpen;
        public string LastError { get; private set; }

        // Test hooks (Play-mode QC drives these real controls).
        public TMP_InputField Search => search;
        public Button QuickAddButton => quickAddButton;
        public ChoiceChips MealChips => mealChips;
        public ChoiceChips PortionChips => portionChips;
        public ChoiceChips QuantityChips => quantityChips;
        public TMP_InputField GramsInput => gramsInput;
        public Button PortionSave => portionSave;
        public Button PortionDelete => portionDelete;
        public Button FavouriteButton => favouriteButton;
        public TMP_InputField QuickName => quickName;
        public TMP_InputField QuickCarbs => quickCarbs;
        public Button QuickSave => quickSave;
        public string CarbsText => carbsResult.text;
        public IReadOnlyList<FoodResultRowView> Results => Pool(resultsList);
        public IReadOnlyList<FoodResultRowView> Favourites => Pool(favouritesList);

        public void Initialize(IHealthRepository repo, IFoodDatabase database, IClock time, Snackbar bar)
        {
            repository = repo;
            foods = database;
            clock = time;
            snackbar = bar;

            close.onClick.AddListener(sheet.Hide);
            search.onValueChanged.AddListener(_ => RenderSearch());
            quickAddButton.onClick.AddListener(() => ShowQuick(null));
            portionChips.SelectionChanged += _ => RenderPortion();
            quantityChips.SelectionChanged += OnQuantityChanged;
            gramsInput.onValueChanged.AddListener(_ => RenderPortion());
            favouriteButton.onClick.AddListener(ToggleFavourite);
            portionSave.onClick.AddListener(SavePortion);
            portionDelete.onClick.AddListener(Delete);
            portionBack.onClick.AddListener(() => SetMode(Mode.Search));
            quickSave.onClick.AddListener(SaveQuick);
            quickDelete.onClick.AddListener(Delete);
            quickBack.onClick.AddListener(() => SetMode(Mode.Search));
            Strings.LanguageChanged += OnLanguageChanged;
        }

        void OnDestroy() => Strings.LanguageChanged -= OnLanguageChanged;

        void OnLanguageChanged()
        {
            if (!sheet.IsOpen) return;
            if (mode == Mode.Search) RenderSearch();
            else if (mode == Mode.Portion) ShowFood(food, keepSelection: true);
            RenderTitles();
        }

        /// <summary>Open on the search step for <paramref name="logDay"/>; the meal defaults from the time of day.</summary>
        public void OpenAdd(MealType? meal, DateTime logDay)
        {
            editing = null;
            day = logDay.Date;
            mealChips.Select((int)(meal ?? GuessMeal(clock.Now)), notify: false);
            search.SetTextWithoutNotify(string.Empty);
            SetMode(Mode.Search);
            sheet.Show();
        }

        public void OpenEdit(string entryId)
        {
            editing = repository.GetFoodEntry(entryId);
            if (editing == null) return;
            day = editing.Day;
            mealChips.Select((int)editing.Meal, notify: false);
            var item = editing.IsQuickAdd ? null : foods.Get(editing.FoodId);
            if (item == null) ShowQuick(editing);
            else
            {
                food = item;
                ShowFood(item, keepSelection: false);
                SelectFromEntry(editing);
                SetMode(Mode.Portion);
            }
            sheet.Show();
        }

        static MealType GuessMeal(DateTime t)
        {
            if (t.Hour < 11) return MealType.Breakfast;
            if (t.Hour < 16) return MealType.Lunch;
            if (t.Hour < 22) return MealType.Dinner;
            return MealType.Snack;
        }

        void SetMode(Mode value)
        {
            mode = value;
            searchPanel.SetActive(mode == Mode.Search);
            portionPanel.SetActive(mode == Mode.Portion);
            quickPanel.SetActive(mode == Mode.Quick);
            bool edit = editing != null;
            portionDelete.gameObject.SetActive(edit);
            quickDelete.gameObject.SetActive(edit);
            portionBack.gameObject.SetActive(!edit);
            quickBack.gameObject.SetActive(!edit);
            ClearErrors();
            RenderTitles();
            if (mode == Mode.Search) RenderSearch();
            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
            MirrorIfNeeded();
        }

        void RenderTitles()
        {
            title.text = Strings.Get(editing == null ? "food.title.add" : "food.title.edit");
            portionSaveLabel.text = Strings.Get(editing == null ? "food.add" : "food.save");
            quickSaveLabel.text = Strings.Get(editing == null ? "food.add" : "food.save");
        }

        // ---------------- Search ----------------

        void RenderSearch()
        {
            string query = search.text;
            bool searching = !string.IsNullOrWhiteSpace(query);
            favouritesBlock.SetActive(!searching);
            recentBlock.SetActive(!searching);
            resultsBlock.SetActive(searching);
            if (searching)
            {
                var results = foods.Search(query, maxResults);
                Fill(resultsList, results);
                noResults.SetActive(results.Count == 0);
            }
            else
            {
                noResults.SetActive(false);
                var favs = Resolve(repository.GetFavouriteFoodIds());
                Fill(favouritesList, favs);
                favouritesBlock.SetActive(favs.Count > 0);
                var recent = Resolve(repository.GetRecentFoodIds(6));
                Fill(recentList, recent);
                recentBlock.SetActive(recent.Count > 0);
            }
            MirrorIfNeeded();
        }

        List<FoodItem> Resolve(IReadOnlyList<string> ids)
        {
            var list = new List<FoodItem>(ids.Count);
            foreach (var id in ids) { var f = foods.Get(id); if (f != null) list.Add(f); }
            return list;
        }

        List<FoodResultRowView> Pool(RectTransform list)
        {
            if (!pools.TryGetValue(list, out var pool)) pools[list] = pool = new List<FoodResultRowView>();
            return pool;
        }

        void Fill(RectTransform list, IReadOnlyList<FoodItem> items)
        {
            var pool = Pool(list);
            // The list surface keeps its Fill/Stroke layers first; rows go after them.
            int first = list.childCount - pool.Count;
            for (int i = 0; i < items.Count; i++)
            {
                if (pool.Count <= i)
                {
                    var row = Instantiate(resultPrefab, list, false);
                    row.Selected += OnFoodSelected;
                    pool.Add(row);
                }
                pool[i].gameObject.SetActive(true);
                pool[i].transform.SetSiblingIndex(first + i);
                pool[i].Bind(items[i], repository.IsFavouriteFood(items[i].Id), showDivider: i < items.Count - 1);
            }
            for (int i = items.Count; i < pool.Count; i++) pool[i].gameObject.SetActive(false);
            list.gameObject.SetActive(items.Count > 0);
        }

        void OnFoodSelected(string foodId)
        {
            var item = foods.Get(foodId);
            if (item == null) return;
            food = item;
            ShowFood(item, keepSelection: false);
            SetMode(Mode.Portion);
        }

        // ---------------- Portion ----------------

        void ShowFood(FoodItem item, bool keepSelection)
        {
            foodTile.SetIcon(DesignSystemSettings.Instance.Shapes.GetIcon(AppFormat.FoodIcon(item.Category)));
            foodName.text = AppFormat.FoodName(item);
            foodDetail.text = Strings.Format("food.result.detail", AppFormat.FoodCategoryName(item.Category),
                Strings.Format("food.per100", AppFormat.GramsWithUnit(item.CarbsPer100g)));
            foodSource.text = Strings.Format("food.source", item.Source, item.SourceId);
            approxNote.SetActive(!item.Reviewed);
            RenderFavourite();

            int chipCount = portionChips.Count;
            for (int i = 0; i < chipCount; i++)
            {
                var chip = portionChips.transform.GetComponentsInChildren<Button>(true)[i];
                bool has = i < item.Portions.Count;
                chip.gameObject.SetActive(has);
                if (has)
                {
                    var p = item.Portions[i];
                    chip.GetComponentInChildren<TMP_Text>(true).text = AppFormat.PortionWithGrams(AppFormat.PortionLabel(p), p.Grams);
                }
            }
            if (!keepSelection)
            {
                portionChips.Select(0, notify: false);
                quantityChips.Select(1, notify: false);
                gramsInput.SetTextWithoutNotify(string.Empty);
            }
            gramsBlock.SetActive(quantityChips.SelectedIndex == CustomQuantityIndex);
            RenderPortion();
        }

        void SelectFromEntry(FoodEntry entry)
        {
            int portionIndex = -1;
            for (int i = 0; i < food.Portions.Count; i++)
                if (food.Portions[i].LabelEn == entry.PortionLabelEn && Math.Abs(food.Portions[i].Grams - (entry.PortionGrams ?? -1)) < 0.01) portionIndex = i;
            int qtyIndex = Array.FindIndex(Quantities, q => Math.Abs(q - entry.Quantity) < 0.001);
            if (portionIndex < 0 || qtyIndex < 0)
            {
                quantityChips.Select(CustomQuantityIndex, notify: false);
                gramsInput.SetTextWithoutNotify(AppFormat.Grams(entry.Grams ?? 0));
            }
            else
            {
                portionChips.Select(portionIndex, notify: false);
                quantityChips.Select(qtyIndex, notify: false);
            }
            gramsBlock.SetActive(quantityChips.SelectedIndex == CustomQuantityIndex);
            RenderPortion();
        }

        void OnQuantityChanged(int index)
        {
            bool custom = index == CustomQuantityIndex;
            if (custom && string.IsNullOrWhiteSpace(gramsInput.text))
            {
                // Start from the selected portion's weight; the user adjusts it.
                var p = SelectedPortion();
                if (p != null) gramsInput.SetTextWithoutNotify(AppFormat.Grams(p.Grams));
            }
            gramsBlock.SetActive(custom);
            portionChips.gameObject.SetActive(true);
            RenderPortion();
        }

        FoodPortion SelectedPortion()
        {
            int i = portionChips.SelectedIndex;
            return food != null && i >= 0 && i < food.Portions.Count ? food.Portions[i] : null;
        }

        /// <summary>Grams from the selection, or null when the custom value is missing or out of range.</summary>
        double? CurrentGrams()
        {
            if (food == null) return null;
            if (quantityChips.SelectedIndex == CustomQuantityIndex)
                return AppFormat.TryParseValue(gramsInput.text, out var g) && g >= 1 && g <= MaxGrams ? g : (double?)null;
            var p = SelectedPortion();
            return p == null ? (double?)null : p.Grams * Quantities[Mathf.Clamp(quantityChips.SelectedIndex, 0, Quantities.Length - 1)];
        }

        void RenderPortion()
        {
            if (food == null) return;
            ClearErrors();
            var grams = CurrentGrams();
            carbsResult.text = Strings.Format("food.result.carbs", grams.HasValue ? AppFormat.Carbs(NutritionMath.CarbsFor(food, grams.Value)) : "—");
            weightResult.text = Strings.Format("food.result.weight", grams.HasValue ? AppFormat.GramsWithUnit(grams.Value) : "—");
        }

        void RenderFavourite() =>
            favouriteLabel.text = Strings.Get(repository.IsFavouriteFood(food.Id) ? "food.favourite.remove" : "food.favourite.add");

        void ToggleFavourite()
        {
            if (food == null) return;
            repository.SetFavouriteFood(food.Id, !repository.IsFavouriteFood(food.Id));
            RenderFavourite();
        }

        void SavePortion()
        {
            var grams = CurrentGrams();
            if (!grams.HasValue) { ShowError(portionError, portionErrorText, "food.error.grams"); return; }
            bool custom = quantityChips.SelectedIndex == CustomQuantityIndex;
            var portion = custom ? null : SelectedPortion();
            double qty = custom ? 1 : Quantities[quantityChips.SelectedIndex];
            var meal = (MealType)Mathf.Clamp(mealChips.SelectedIndex, 0, 3);
            var entry = FoodEntry.FromFood(editing?.Id ?? repository.NewFoodEntryId(), day, meal, food, portion, qty, grams.Value,
                editing?.LoggedAt ?? clock.Now);
            Commit(entry);
        }

        // ---------------- Quick add ----------------

        void ShowQuick(FoodEntry entry)
        {
            quickName.SetTextWithoutNotify(entry?.NameEn ?? string.Empty);
            quickCarbs.SetTextWithoutNotify(entry != null ? AppFormat.Grams(entry.Carbs) : string.Empty);
            SetMode(Mode.Quick);
        }

        void SaveQuick()
        {
            string name = quickName.text?.Trim();
            if (string.IsNullOrEmpty(name)) { ShowError(quickError, quickErrorText, "food.error.name"); return; }
            if (!AppFormat.TryParseValue(quickCarbs.text, out var carbs) || carbs < 0 || carbs > MaxQuickCarbs)
            {
                ShowError(quickError, quickErrorText, "food.error.carbs");
                return;
            }
            var meal = (MealType)Mathf.Clamp(mealChips.SelectedIndex, 0, 3);
            Commit(FoodEntry.QuickAdd(editing?.Id ?? repository.NewFoodEntryId(), day, meal, name, carbs, editing?.LoggedAt ?? clock.Now));
        }

        // ---------------- Save / delete ----------------

        void Commit(FoodEntry entry)
        {
            bool isNew = editing == null;
            if (isNew) repository.AddFoodEntry(entry);
            else repository.UpdateFoodEntry(entry);
            sheet.Hide();
            if (isNew)
                snackbar.Show(Strings.Format("snackbar.food_added", AppFormat.MealName(entry.Meal)), Strings.Get("snackbar.undo"),
                    () => repository.DeleteFoodEntry(entry.Id));
            else snackbar.Show(Strings.Get("snackbar.food_saved"));
        }

        void Delete()
        {
            if (editing == null) return;
            var removed = repository.DeleteFoodEntry(editing.Id);
            sheet.Hide();
            if (removed != null)
                snackbar.Show(Strings.Get("snackbar.food_deleted"), Strings.Get("snackbar.undo"), () => repository.AddFoodEntry(removed));
        }

        void ShowError(GameObject row, TMP_Text text, string key)
        {
            LastError = key;
            text.text = Strings.Get(key);
            row.SetActive(true);
        }

        void ClearErrors()
        {
            LastError = null;
            portionError.SetActive(false);
            quickError.SetActive(false);
        }

        void MirrorIfNeeded()
        {
            var mirror = GetComponentInParent<RtlLayoutMirror>();
            if (mirror != null && Strings.IsRightToLeft) mirror.Apply();
        }
    }
}
