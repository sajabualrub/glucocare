using System;
using System.Collections.Generic;
using GlucoCare.HealthData;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.App.Nutrition
{
    /// <summary>One meal card in the diary: name, carb subtotal, logged foods, "Add food" and an optional note.</summary>
    public sealed class MealSectionView : MonoBehaviour
    {
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text subtotal;
        [SerializeField] RectTransform rows;
        [SerializeField] GameObject empty;
        [SerializeField] Button add;
        [SerializeField] TMP_InputField note;

        readonly List<FoodEntryRowView> pool = new List<FoodEntryRowView>();
        FoodEntryRowView prefab;
        Action<string> onEntryClicked;

        public MealType Meal { get; private set; }
        public Button AddButton => add;
        public TMP_InputField Note => note;
        public IReadOnlyList<FoodEntryRowView> Rows => pool;
        public int VisibleRows { get; private set; }

        public event Action<MealType> AddRequested;
        public event Action<MealType, string> NoteEdited;

        public void Initialize(MealType meal, FoodEntryRowView rowPrefab, Action<string> entryClicked)
        {
            Meal = meal;
            prefab = rowPrefab;
            onEntryClicked = entryClicked;
            add.onClick.AddListener(() => AddRequested?.Invoke(Meal));
            note.onEndEdit.AddListener(text => NoteEdited?.Invoke(Meal, text));
        }

        public void Bind(IReadOnlyList<FoodEntry> entries, string mealNote)
        {
            title.text = AppFormat.MealName(Meal);
            double total = 0;
            int count = 0;
            foreach (var e in entries)
            {
                if (e.Meal != Meal) continue;
                while (pool.Count <= count)
                {
                    var row = Instantiate(prefab, rows, false);
                    row.Clicked += id => onEntryClicked?.Invoke(id);
                    pool.Add(row);
                }
                total += e.Carbs;
                pool[count].gameObject.SetActive(true);
                pool[count].transform.SetSiblingIndex(count);
                pool[count++].Bind(e, showDivider: true);
            }
            for (int i = count; i < pool.Count; i++) pool[i].gameObject.SetActive(false);
            if (count > 0) pool[count - 1].Bind(LastEntry(entries), showDivider: false);
            VisibleRows = count;
            rows.gameObject.SetActive(count > 0);
            empty.SetActive(count == 0);
            subtotal.text = AppFormat.Carbs(total);
            if (!note.isFocused) note.SetTextWithoutNotify(mealNote ?? string.Empty);
        }

        FoodEntry LastEntry(IReadOnlyList<FoodEntry> entries)
        {
            FoodEntry last = null;
            foreach (var e in entries) if (e.Meal == Meal) last = e;
            return last;
        }
    }
}
