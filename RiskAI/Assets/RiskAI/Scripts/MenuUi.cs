using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiskAI
{
    /// <summary>Building blocks shared by the setup screen and the in-battle menu, so both look and behave the same.</summary>
    public static class MenuUi
    {
        public static readonly Color Selected = new Color(.33f, .25f, .10f, 1);
        public static readonly Color Line = new Color(.72f, .56f, .30f, .38f);
        static readonly Color PrimaryFill = new Color(.56f, .40f, .13f, 1), DangerFill = new Color(.36f, .12f, .09f, 1);

        public static float ControlHeight => UiViewport.IsTouchLayout ? UiViewport.MinimumTouchTarget : 40;

        public static void Border(VisualElement element, Color color, float width = 1)
        {
            element.style.borderTopWidth = element.style.borderBottomWidth = element.style.borderLeftWidth = element.style.borderRightWidth = width;
            element.style.borderTopColor = element.style.borderBottomColor = element.style.borderLeftColor = element.style.borderRightColor = color;
        }
        public static void Padding(VisualElement element, float horizontal, float vertical)
        {
            element.style.paddingLeft = element.style.paddingRight = horizontal;
            element.style.paddingTop = element.style.paddingBottom = vertical;
        }
        public static void Margin(VisualElement element, float value) =>
            element.style.marginLeft = element.style.marginRight = element.style.marginTop = element.style.marginBottom = value;

        /// <summary>The one gold action of a screen.</summary>
        public static Button Primary(string text, Action action, string name)
        {
            var button = RtsUiStyle.Button(text, action, name);
            button.style.backgroundColor = PrimaryFill; button.style.color = new Color(1f, .95f, .80f);
            button.style.unityFontStyleAndWeight = FontStyle.Bold; button.style.fontSize = 16;
            button.style.minHeight = 52; button.style.marginRight = 0; button.style.marginBottom = 0;
            Border(button, RtsUiStyle.Gold, 2);
            return button;
        }

        public static Button Danger(string text, Action action, string name)
        {
            var button = RtsUiStyle.Button(text, action, name);
            button.style.backgroundColor = DangerFill; Border(button, new Color(.80f, .38f, .28f));
            return button;
        }

        public static Label Paragraph(string text, int size = 13, Color? color = null)
        {
            var label = RtsUiStyle.Label(text, null, size);
            label.style.whiteSpace = WhiteSpace.Normal; label.style.minWidth = 0; label.style.flexShrink = 1;
            label.style.color = color ?? RtsUiStyle.Muted; Margin(label, 0); Padding(label, 0, 0);
            return label;
        }

        public static Label FieldLabel(string text)
        {
            var label = Paragraph(text, 12, RtsUiStyle.Bronze);
            label.style.letterSpacing = .8f; label.style.unityFontStyleAndWeight = FontStyle.Bold; label.style.marginBottom = 5;
            return label;
        }

        /// <summary>One exclusive choice out of a few: a single bar of equal segments.</summary>
        public static VisualElement Segmented(string name, string[] options, int selected, Action<int> select)
        {
            var bar = new VisualElement { name = name }; RtsUiStyle.Row(bar); bar.style.alignItems = Align.Stretch;
            Border(bar, RtsUiStyle.Bronze); bar.style.backgroundColor = RtsUiStyle.Slate;
            for (int i = 0; i < options.Length; i++)
            {
                int index = i; bool on = i == selected;
                var option = RtsUiStyle.Button(options[i], () => select(index), name + " " + i);
                Margin(option, 0); Padding(option, 4, 4); Border(option, Color.clear, 0);
                option.style.flexGrow = 1; option.style.flexShrink = 1; option.style.flexBasis = 0; option.style.minWidth = 0;
                option.style.minHeight = ControlHeight; option.style.whiteSpace = WhiteSpace.Normal; option.style.fontSize = 13;
                option.style.backgroundColor = on ? Selected : Color.clear;
                option.style.color = on ? RtsUiStyle.Gold : RtsUiStyle.Text;
                option.style.unityFontStyleAndWeight = on ? FontStyle.Bold : FontStyle.Normal;
                option.style.borderBottomWidth = 3; option.style.borderBottomColor = on ? RtsUiStyle.Gold : Color.clear;
                if (i > 0) { option.style.borderLeftWidth = 1; option.style.borderLeftColor = Line; }
                bar.Add(option);
            }
            return bar;
        }

        /// <summary>Square icon button (close, steppers).</summary>
        public static Button Square(string text, Action action, string name, bool enabled = true)
        {
            var button = RtsUiStyle.Button(text, action, name);
            button.style.width = button.style.minWidth = UiViewport.MinimumTouchTarget; button.style.height = button.style.minHeight = UiViewport.MinimumTouchTarget;
            Margin(button, 0); Padding(button, 0, 0); button.style.fontSize = 22; button.style.flexShrink = 0;
            button.SetEnabled(enabled); button.style.opacity = enabled ? 1 : .4f;
            return button;
        }

        /// <summary>Icon, figure and caption of a summary strip.</summary>
        public static VisualElement Fact(RtsGlyph glyph, string value, string caption, out Label figure)
        {
            var fact = new VisualElement { pickingMode = PickingMode.Ignore }; RtsUiStyle.Row(fact);
            fact.style.flexGrow = 1; fact.style.flexShrink = 1; fact.style.flexBasis = 0; fact.style.minWidth = 0;
            var icon = new RtsIcon(glyph, UiViewport.IsCompact ? 20 : 24); icon.style.marginRight = 8; fact.Add(icon);
            var words = new VisualElement { pickingMode = PickingMode.Ignore }; words.style.minWidth = 0; words.style.flexShrink = 1;
            figure = Paragraph(value, UiViewport.IsCompact ? 15 : 17, RtsUiStyle.Text); figure.style.unityFontStyleAndWeight = FontStyle.Bold;
            words.Add(figure); words.Add(Paragraph(caption, 11)); fact.Add(words);
            return fact;
        }
        public static VisualElement Fact(RtsGlyph glyph, string value, string caption) => Fact(glyph, value, caption, out _);

        public static VisualElement Bar(string name, out VisualElement fill, float height = 8)
        {
            var track = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            track.style.height = height; track.style.flexShrink = 0; track.style.backgroundColor = RtsUiStyle.Slate; Border(track, Line);
            fill = new VisualElement { name = name + " fill", pickingMode = PickingMode.Ignore };
            fill.style.height = Length.Percent(100); fill.style.width = 0; fill.style.backgroundColor = RtsUiStyle.Gold; track.Add(fill);
            return track;
        }

        static readonly System.Collections.Generic.Dictionary<ScenarioMap, Texture2D> previews = new System.Collections.Generic.Dictionary<ScenarioMap, Texture2D>();
        /// <summary>Overhead render of the real battlefield, used by the map cards and the loading screen.</summary>
        public static Texture2D MapPreview(ScenarioMap map)
        {
            if (!previews.TryGetValue(map, out var texture) || !texture) previews[map] = texture = Resources.Load<Texture2D>("UI/Maps/" + map);
            return texture;
        }
        public static VisualElement MapImage(ScenarioMap map)
        {
            var image = new Image { name = "Map preview " + map, image = MapPreview(map), scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore };
            image.style.backgroundColor = new Color(.06f, .14f, .24f); image.style.flexShrink = 0;
            return image;
        }
        public static string MapTitle(ScenarioMap map) => map == ScenarioMap.Classic ? "LAS MARCAS" : map == ScenarioMap.Riverlands ? "CUATRO RIBERAS" : map == ScenarioMap.Europe ? "EUROPA" : "NUEVO MUNDO";
    }
}
