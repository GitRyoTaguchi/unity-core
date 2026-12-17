#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.UI;

namespace UnityCore.DebugTools
{
    /// <summary> 実機デバッグメニューのUI部品をコードで生成する共通処理。プレハブを持たないためリリースビルドへの混入物がない </summary>
    internal static class DebugMenuUI
    {
        // 行の背景色
        public static readonly Color RowColor = new Color(0.28f, 0.28f, 0.36f, 1f);

        // フォルダ行の背景色。項目と見分けやすくする
        public static readonly Color FolderRowColor = new Color(0.22f, 0.3f, 0.4f, 1f);

        // 実行ボタン行の背景色
        public static readonly Color ActionRowColor = new Color(0.42f, 0.3f, 0.22f, 1f);

        // ヘッダーなどのボタンの背景色
        public static readonly Color ButtonColor = new Color(0.5f, 0.48f, 0.42f, 1f);

        // 変更中の印・選択中の強調に使う色
        public static readonly Color AccentColor = new Color(0.43f, 0.78f, 0.47f, 1f);

        // ボタンの文字サイズ
        private const int ButtonFontSize = 22;

        // 入力欄の文字サイズ
        private const int InputFontSize = 20;

        // スライダーのつまみの大きさ。指で掴みやすいよう標準より大きくする
        private static readonly Vector2 SliderHandleSize = new Vector2(28f, 16f);

        // スライダーの溝の色
        private static readonly Color SliderTrackColor = new Color(0.12f, 0.12f, 0.16f, 1f);

        // 日本語をOSフォントフォールバックで表示するためLegacy Textを使う
        private static Font font = null;

        public static Font Font => font ??= Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        /// <summary> リッチテキストで文字に色を付ける </summary>
        public static string Colorize(string text, Color color)
        {
            return $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";
        }

        /// <summary> RectTransform付きのUIオブジェクトを生成する </summary>
        public static GameObject CreateObject(string name, Transform parent)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            gameObject.layer = LayerMask.NameToLayer("UI");
            gameObject.transform.SetParent(parent, false);
            return gameObject;
        }

        /// <summary> タップを受けないLegacy Textを生成する </summary>
        public static Text CreateText(string name, Transform parent, string value, int fontSize, TextAnchor alignment)
        {
            var text = CreateObject(name, parent).AddComponent<Text>();
            text.font = Font;
            text.text = value;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        /// <summary> 背景色と中央寄せの文字を持つボタンを生成する </summary>
        public static Button CreateButton(string name, Transform parent, string label, Color color)
        {
            var buttonObject = CreateObject(name, parent);
            var image = buttonObject.AddComponent<Image>();
            image.color = color;

            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;

            var text = CreateText("Label", buttonObject.transform, label, ButtonFontSize, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform, Vector2.zero, Vector2.zero);
            return button;
        }

        /// <summary> 文字入力欄を生成する。標準部品の文字にはフォントが入らないため差し替える </summary>
        public static InputField CreateInputField(string name, Transform parent, string placeholder)
        {
            var inputObject = DefaultControls.CreateInputField(new DefaultControls.Resources());
            inputObject.name = name;
            inputObject.transform.SetParent(parent, false);

            var input = inputObject.GetComponent<InputField>();
            input.textComponent.font = Font;
            input.textComponent.fontSize = InputFontSize;
            input.textComponent.alignment = TextAnchor.MiddleLeft;

            var placeholderText = (Text)input.placeholder;
            placeholderText.font = Font;
            placeholderText.fontSize = InputFontSize;
            placeholderText.alignment = TextAnchor.MiddleLeft;
            placeholderText.text = placeholder;
            return input;
        }

        /// <summary> スライダーを生成する。指で掴みやすいようつまみを大きくし、配色をメニューに合わせる </summary>
        public static Slider CreateSlider(string name, Transform parent)
        {
            var sliderObject = DefaultControls.CreateSlider(new DefaultControls.Resources());
            sliderObject.name = name;
            sliderObject.transform.SetParent(parent, false);

            var slider = sliderObject.GetComponent<Slider>();
            sliderObject.transform.Find("Background").GetComponent<Image>().color = SliderTrackColor;
            slider.fillRect.GetComponent<Image>().color = AccentColor;
            slider.handleRect.sizeDelta = SliderHandleSize;
            return slider;
        }

        /// <summary> 親いっぱいに広げ、四辺の余白をオフセットで指定する </summary>
        public static void Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        /// <summary> 親の上端に沿って横いっぱいに広げ、上端からの位置と高さを指定する </summary>
        public static void StretchTop(RectTransform rect, float top, float height, float left, float right)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(left, -top - height);
            rect.offsetMax = new Vector2(-right, -top);
        }
    }
}
#endif
