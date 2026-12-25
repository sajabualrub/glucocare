using TMPro;
using UnityEngine;

namespace GlucoCare.App.Glucose
{
    /// <summary>History section for one day: a heading and a surface holding that day's reading rows.</summary>
    public sealed class DayGroupView : MonoBehaviour
    {
        [SerializeField] TMP_Text heading;
        [SerializeField] RectTransform rows;

        int decorationCount = -1;

        void Awake() => _ = FirstRowIndex; // capture before any pooled row is parented here

        public TMP_Text Heading => heading;
        public RectTransform Rows => rows;

        /// <summary>
        /// Sibling index of the first reading row. The surface's Fill and Stroke children come first so
        /// they draw behind the rows; counted once, before any pooled row is parented here.
        /// </summary>
        public int FirstRowIndex
        {
            get
            {
                if (decorationCount < 0) decorationCount = rows.childCount;
                return decorationCount;
            }
        }
    }
}
