using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ZenGardenPlus
{
    public static class UiFactory
    {
        private static Font _uiFont;

        public static Font GetFont()
        {
            if (_uiFont != null) return _uiFont;
            try
            {
                _uiFont = Font.CreateDynamicFontFromOSFont(
                    new string[] { "Microsoft YaHei", "SimHei", "Arial" }, 16);
            }
            catch { }
            if (_uiFont == null)
            {
                try { _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            }
            if (_uiFont == null)
            {
                try { _uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
            }
            return _uiFont;
        }

        public static GameObject CreatePanel(string name, Transform parent, Color bgColor, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            return go;
        }

        public static Text CreateText(string name, Transform parent, string text, int fontSize, Color color, TextAnchor align)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Text t = go.AddComponent<Text>();
            t.font = GetFont();
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button CreateButton(string name, Transform parent, string label, int fontSize, Color bgColor, Color textColor, Action onClick, float width, float height)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            if (width > 0f || height > 0f)
            {
                LayoutElement le = go.AddComponent<LayoutElement>();
                if (width > 0f) { le.preferredWidth = width; le.minWidth = width; }
                if (height > 0f) { le.preferredHeight = height; le.minHeight = height; }
                rt.sizeDelta = new Vector2(width > 0f ? width : 100f, height > 0f ? height : 28f);
            }

            Image img = go.AddComponent<Image>();
            img.color = bgColor;

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = cb;

            Text txt = CreateText("Label", go.transform, label, fontSize, textColor, TextAnchor.MiddleCenter);
            txt.rectTransform.offsetMin = new Vector2(4f, 2f);
            txt.rectTransform.offsetMax = new Vector2(-4f, -2f);

            if (onClick != null)
            {
                btn.onClick.AddListener((UnityAction)(delegate { onClick(); }));
            }
            return btn;
        }

        public static InputField CreateInputField(string name, Transform parent, string placeholder, int fontSize, float width, float height, Action<string> onChanged)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            LayoutElement le = go.AddComponent<LayoutElement>();
            if (width > 0f) { le.preferredWidth = width; le.minWidth = width; }
            else { le.flexibleWidth = 1f; }
            le.preferredHeight = height;
            le.minHeight = height;
            rt.sizeDelta = new Vector2(width > 0f ? width : 160f, height);

            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.10f, 0.13f, 0.96f);

            Text textComp = CreateText("Text", go.transform, "", fontSize, Color.white, TextAnchor.MiddleLeft);
            textComp.rectTransform.offsetMin = new Vector2(8f, 2f);
            textComp.rectTransform.offsetMax = new Vector2(-8f, -2f);
            textComp.supportRichText = false;

            Text phComp = CreateText("Placeholder", go.transform, placeholder, fontSize, new Color(0.55f, 0.60f, 0.68f, 0.85f), TextAnchor.MiddleLeft);
            phComp.rectTransform.offsetMin = new Vector2(8f, 2f);
            phComp.rectTransform.offsetMax = new Vector2(-8f, -2f);

            InputField input = go.AddComponent<InputField>();
            input.targetGraphic = bg;
            input.textComponent = textComp;
            input.placeholder = phComp;
            input.caretColor = new Color(0.45f, 0.90f, 0.60f, 1f);
            input.selectionColor = new Color(0.25f, 0.55f, 0.85f, 0.45f);

            if (onChanged != null)
            {
                input.onValueChanged.AddListener((UnityAction<string>)(delegate(string v) { onChanged(v); }));
            }
            return input;
        }

        public static GameObject CreateHorizontalRow(string name, Transform parent, float spacing, float height)
        {
            GameObject row = new GameObject(name);
            RectTransform rt = row.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            if (height > 0f)
            {
                LayoutElement le = row.AddComponent<LayoutElement>();
                le.preferredHeight = height;
                le.minHeight = height;
                rt.sizeDelta = new Vector2(0f, height);
            }
            return row;
        }

        public static RectTransform CreateScrollView(string name, Transform parent, out ScrollRect scrollRect)
        {
            GameObject root = new GameObject(name);
            RectTransform rootRt = root.AddComponent<RectTransform>();
            rootRt.SetParent(parent, false);
            LayoutElement le = root.AddComponent<LayoutElement>();
            le.flexibleHeight = 1f;
            le.flexibleWidth = 1f;
            Image rootBg = root.AddComponent<Image>();
            rootBg.color = new Color(0.09f, 0.11f, 0.14f, 0.85f);

            scrollRect = root.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.scrollSensitivity = 36f;

            GameObject viewport = new GameObject("Viewport");
            RectTransform vpRt = viewport.AddComponent<RectTransform>();
            vpRt.SetParent(root.transform, false);
            vpRt.anchorMin = Vector2.zero;
            vpRt.anchorMax = Vector2.one;
            vpRt.offsetMin = new Vector2(4f, 4f);
            vpRt.offsetMax = new Vector2(-4f, -4f);
            Image vpImg = viewport.AddComponent<Image>();
            vpImg.color = new Color(1f, 1f, 1f, 0.01f);
            Mask mask = viewport.AddComponent<Mask>();
            mask.showMaskGraphic = false;

            GameObject content = new GameObject("Content");
            RectTransform contentRt = content.AddComponent<RectTransform>();
            contentRt.SetParent(viewport.transform, false);
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 0f);

            VerticalLayoutGroup vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 4f;
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = content.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport = vpRt;
            scrollRect.content = contentRt;
            return contentRt;
        }

        public static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
            }
        }
    }
}
