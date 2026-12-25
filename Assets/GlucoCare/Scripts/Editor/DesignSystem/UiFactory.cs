using GlucoCare.UI.DesignSystem;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace GlucoCare.Editor.DesignSystem
{
    /// <summary>Small helpers for building uGUI hierarchies from code.</summary>
    static class UiFactory
    {
        const int UiLayer = 5;

        public static float Dp(float dp) => DesignTokens.Dp(dp);

        public static ShapeLibrary Shapes => DesignSystemSettings.Instance.Shapes;

        public static GameObject Create(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = UiLayer };
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        public static RectTransform Rect(GameObject go) => (RectTransform)go.transform;

        public static void Stretch(GameObject go, float left = 0, float right = 0, float top = 0, float bottom = 0)
        {
            var rt = Rect(go);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void Center(GameObject go, float width, float height)
        {
            var rt = Rect(go);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = Vector2.zero;
        }

        public static Image Image(GameObject go, Sprite sprite, ColorToken? token, bool raycast = false)
        {
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sprite != null && sprite.border != Vector4.zero ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.raycastTarget = raycast;
            if (token.HasValue) Themed(go, token.Value);
            return image;
        }

        public static ThemedGraphic Themed(GameObject go, ColorToken token)
        {
            var themed = go.AddComponent<ThemedGraphic>();
            Set(themed, "token", (int)token);
            return themed;
        }

        /// <summary>Background layer that ignores layout and stretches over its parent (optionally outset).</summary>
        public static Image Layer(Transform parent, string name, Sprite sprite, ColorToken? token, float outLeft = 0, float outRight = 0, float outTop = 0, float outBottom = 0)
        {
            var go = Create(name, parent);
            Stretch(go, -outLeft, -outRight, -outTop, -outBottom);
            go.AddComponent<LayoutElement>().ignoreLayout = true;
            return Image(go, sprite, token);
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string content, TextStyle style, ColorToken color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Left, bool wrap = true)
        {
            var go = Create(name, parent);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.alignment = alignment;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
            text.richText = false;
            var themed = go.AddComponent<ThemedText>();
            Set(themed, "style", (int)style);
            Set(themed, "color", (int)color);
            themed.Refresh();
            return text;
        }

        /// <summary>Static text bound to a Strings key (no hardcoded copy in the scene).</summary>
        public static TextMeshProUGUI LText(Transform parent, string name, string key, TextStyle style, ColorToken color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Left, bool wrap = true)
        {
            var text = Text(parent, name, GlucoCare.Core.Localization.Strings.Get(key), style, color, alignment, wrap);
            BindKey(text.gameObject, key);
            return text;
        }

        public static void BindKey(GameObject textObject, string key)
        {
            var localized = textObject.GetComponent<LocalizedText>();
            if (localized == null) localized = textObject.AddComponent<LocalizedText>();
            Set(localized, "key", key);
            textObject.GetComponent<TMP_Text>().text = GlucoCare.Core.Localization.Strings.Get(key);
        }

        /// <summary>Binds the "Label" (or named) child of a prefab instance to a Strings key.</summary>
        public static void SetLabelKey(GameObject root, string key, string childName = "Label")
        {
            var t = root.transform.Find(childName);
            if (t != null) BindKey(t.gameObject, key);
        }

        public static LayoutElement Layout(GameObject go, float minWidth = -1, float minHeight = -1, float preferredWidth = -1,
            float preferredHeight = -1, float flexibleWidth = -1, float flexibleHeight = -1)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.minWidth = minWidth;
            le.minHeight = minHeight;
            le.preferredWidth = preferredWidth;
            le.preferredHeight = preferredHeight;
            le.flexibleWidth = flexibleWidth;
            le.flexibleHeight = flexibleHeight;
            return le;
        }

        public static LayoutElement Fixed(GameObject go, float width, float height) => Layout(go, width, height, width, height, 0, 0);

        public static VerticalLayoutGroup VStack(GameObject go, float spacing, RectOffset padding, TextAnchor alignment = TextAnchor.UpperLeft, bool expandWidth = true)
        {
            var group = go.AddComponent<VerticalLayoutGroup>();
            group.spacing = spacing;
            group.padding = padding ?? new RectOffset();
            group.childAlignment = alignment;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = expandWidth;
            group.childForceExpandHeight = false;
            return group;
        }

        public static HorizontalLayoutGroup HStack(GameObject go, float spacing, RectOffset padding, TextAnchor alignment = TextAnchor.MiddleLeft, bool expandWidth = false)
        {
            var group = go.AddComponent<HorizontalLayoutGroup>();
            group.spacing = spacing;
            group.padding = padding ?? new RectOffset();
            group.childAlignment = alignment;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = expandWidth;
            group.childForceExpandHeight = false;
            return group;
        }

        public static RectOffset Pad(float left, float right, float top, float bottom) =>
            new RectOffset(Mathf.RoundToInt(left), Mathf.RoundToInt(right), Mathf.RoundToInt(top), Mathf.RoundToInt(bottom));

        public static RectOffset Pad(float all) => Pad(all, all, all, all);

        public static GameObject Instantiate(GameObject prefab, Transform parent, string name = null)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (!string.IsNullOrEmpty(name)) go.name = name;
            return go;
        }

        public static void SetLabel(GameObject root, string text, string childName = "Label")
        {
            var t = root.transform.Find(childName);
            if (t != null) t.GetComponent<TMP_Text>().text = text;
        }

        /// <summary>Sets a (possibly private) serialized field.</summary>
        public static void Set(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(field);
            if (prop == null)
            {
                Debug.LogError($"[GlucoCare] {target.GetType().Name} has no serialized field '{field}'.");
                return;
            }

            switch (value)
            {
                case int i: prop.intValue = i; break;
                case float f: prop.floatValue = f; break;
                case bool b: prop.boolValue = b; break;
                case string s: prop.stringValue = s; break;
                case Object o: prop.objectReferenceValue = o; break;
                case null: prop.objectReferenceValue = null; break;
                default: Debug.LogError($"[GlucoCare] Unsupported value type {value.GetType()} for '{field}'."); break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void RefreshThemes(GameObject root)
        {
            foreach (var element in root.GetComponentsInChildren<ThemedElement>(true))
                element.Refresh();
        }
    }
}
