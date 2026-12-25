using System;
using GlucoCare.HealthData;
using UnityEngine;

namespace GlucoCare.App
{
    /// <summary>
    /// Display-only preferences (glucose unit). Stored readings are never converted in place;
    /// only presentation changes. Persisting the unit choice is a cosmetic setting, not health data.
    /// </summary>
    public sealed class DisplayPreferences
    {
        const string UnitKey = "glucocare.ui.glucose_unit";

        GlucoseUnit unit;

        public event Action<GlucoseUnit> UnitChanged;

        public GlucoseUnit Unit
        {
            get => unit;
            set
            {
                if (value == unit) return;
                unit = value;
                PlayerPrefs.SetInt(UnitKey, (int)unit);
                PlayerPrefs.Save();
                UnitChanged?.Invoke(unit);
            }
        }

        public static DisplayPreferences Load(GlucoseUnit fallback)
        {
            return new DisplayPreferences
            {
                unit = PlayerPrefs.HasKey(UnitKey) ? (GlucoseUnit)PlayerPrefs.GetInt(UnitKey) : fallback
            };
        }
    }
}
