#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using UnityEngine;
using UnityEngine.UI;

namespace UnityCore.DebugTools
{
    /// <summary> 実機デバッグメニューの一覧に並べる行(フォルダ・各種項目・選択肢など)を生成する </summary>
    internal sealed class DebugMenuRowFactory : IDebugOptionRowFactory<GameObject>
    {
        // 名前と説明だけの行の高さ
        private const float LabelRowHeight = 76f;

        // 名前と説明の下に操作部品を置く行の高さ
        private const float ControlRowHeight = 124f;

        // 行の左右の余白
        private const float RowPadding = 20f;

        // 行の生成先(スクロールの中身)
        private readonly Transform content;

        // Enum行が押されたときに選択肢画面を開く処理
        private readonly Action<IDebugEnumOption> openEnumChoices;

        /// <summary> 行の生成先と、Enumの選択肢画面を開く処理を指定して生成する </summary>
        public DebugMenuRowFactory(Transform content, Action<IDebugEnumOption> openEnumChoices)
        {
            this.content = content;
            this.openEnumChoices = openEnumChoices;
        }

        /// <summary> フォルダ行を生成する。配下の変更件数を右端に表示する </summary>
        public GameObject CreateFolder(DebugOptionFolder folder, Action onClick)
        {
            int modifiedCount = folder.CountModified();
            var row = CreateRowBase("Folder_" + folder.Name, 68f, DebugMenuUI.FolderRowColor, modifiedCount > 0);
            row.Button.onClick.AddListener(() => onClick());

            var name = DebugMenuUI.CreateText("Name", row.Root.transform, folder.Name, 24, TextAnchor.MiddleLeft);
            name.fontStyle = FontStyle.Bold;
            DebugMenuUI.Stretch(name.rectTransform, new Vector2(RowPadding, 0f), new Vector2(-120f, 0f));

            string countLabel = modifiedCount > 0 ? $"<color=#6ec878>変更 {modifiedCount}</color>　＞" : "＞";
            var arrow = DebugMenuUI.CreateText("Arrow", row.Root.transform, countLabel, 22, TextAnchor.MiddleRight);
            DebugMenuUI.Stretch(arrow.rectTransform, new Vector2(RowPadding, 0f), new Vector2(-RowPadding, 0f));
            return row.Root;
        }

        /// <summary> 検索結果の項目の上に添える、所属フォルダの見出し行を生成する </summary>
        public GameObject CreatePathCaption(string folderPath)
        {
            var caption = DebugMenuUI.CreateObject("PathCaption", content);
            caption.AddComponent<LayoutElement>().preferredHeight = 22f;
            var text = DebugMenuUI.CreateText("Text", caption.transform, DebugOptionSearch.ToDisplayPath(folderPath), 15, TextAnchor.LowerLeft);
            text.color = new Color(0.55f, 0.7f, 0.85f, 1f);
            DebugMenuUI.Stretch(text.rectTransform, new Vector2(8f, 0f), Vector2.zero);
            return caption;
        }

        /// <summary> Enumの選択肢1件分の行を生成する。選択中の選択肢は強調する </summary>
        public GameObject CreateEnumChoice(IDebugEnumOption option, int index, Action onSelected)
        {
            bool isSelected = option.SelectedIndex == index;
            var row = CreateRowBase("Choice_" + option.ChoiceNames[index], 60f, DebugMenuUI.RowColor, false);
            row.Button.onClick.AddListener(() => onSelected());

            var text = DebugMenuUI.CreateText("Label", row.Root.transform, (isSelected ? "● " : "　 ") + option.ChoiceNames[index], 22, TextAnchor.MiddleLeft);
            text.color = isSelected ? DebugMenuUI.AccentColor : Color.white;
            DebugMenuUI.Stretch(text.rectTransform, new Vector2(RowPadding, 0f), new Vector2(-RowPadding, 0f));
            return row.Root;
        }

        /// <summary> 一覧が空のときなどに出す案内の行を生成する </summary>
        public GameObject CreateMessage(string message)
        {
            var row = DebugMenuUI.CreateObject("Message", content);
            row.AddComponent<LayoutElement>().preferredHeight = 80f;
            var text = DebugMenuUI.CreateText("Text", row.transform, message, 20, TextAnchor.MiddleCenter);
            text.color = new Color(0.67f, 0.67f, 0.67f, 1f);
            DebugMenuUI.Stretch(text.rectTransform, Vector2.zero, Vector2.zero);
            return row;
        }

        /// <summary> 行全体のタップでON/OFFを切り替える行を生成する </summary>
        public GameObject CreateBool(DebugBoolOption option)
        {
            var row = CreateRowBase("Bool_" + option.Label, LabelRowHeight, DebugMenuUI.RowColor, option.IsModified);
            var text = CreateLabelText(row, BuildBoolLabel(option), LabelRowHeight);
            row.Button.onClick.AddListener(() =>
            {
                option.Enabled = !option.Enabled;
                text.text = BuildBoolLabel(option);
                row.RefreshMark(option);
            });
            return row.Root;
        }

        /// <summary> 整数スライダーの行を生成する </summary>
        public GameObject CreateInt(DebugIntOption option)
        {
            return CreateSliderRow(option, option.Min, option.Max, true, option.Value,
                value => option.Value = Mathf.RoundToInt(value), () => option.Value.ToString());
        }

        /// <summary> 小数スライダーの行を生成する </summary>
        public GameObject CreateFloat(DebugFloatOption option)
        {
            return CreateSliderRow(option, option.Min, option.Max, false, option.Value,
                value => option.Value = value, () => option.Value.ToString("0.###"));
        }

        /// <summary> 選択中の値を表示し、タップで選択肢画面を開く行を生成する </summary>
        public GameObject CreateEnum(IDebugEnumOption option)
        {
            var row = CreateRowBase("Enum_" + option.Label, LabelRowHeight, DebugMenuUI.RowColor, option.IsModified);
            row.Button.onClick.AddListener(() => openEnumChoices(option));
            CreateLabelText(row, BuildLabel(option.Label, option.Description), LabelRowHeight, 220f);

            string selected = $"<color=#6ec878>{option.ChoiceNames[option.SelectedIndex]}</color>　＞";
            var value = DebugMenuUI.CreateText("Value", row.Root.transform, selected, 22, TextAnchor.MiddleRight);
            DebugMenuUI.Stretch(value.rectTransform, new Vector2(RowPadding, 0f), new Vector2(-RowPadding, 0f));
            return row.Root;
        }

        /// <summary> 名前と説明の下に文字入力欄を置く行を生成する。入力の確定時に保存する </summary>
        public GameObject CreateString(DebugStringOption option)
        {
            var row = CreateRowBase("String_" + option.Label, ControlRowHeight, DebugMenuUI.RowColor, option.IsModified, false);
            CreateLabelText(row, BuildLabel(option.Label, option.Description), LabelRowHeight - 8f);

            var input = DebugMenuUI.CreateInputField("Input", row.Root.transform, "未入力");
            PlaceBottomControl((RectTransform)input.transform, 44f);
            input.text = option.Value;
            input.onEndEdit.AddListener(value =>
            {
                option.Value = value;
                row.RefreshMark(option);
            });
            return row.Root;
        }

        /// <summary> タップで処理を実行する行を生成する。実行できない状態なら押せない </summary>
        public GameObject CreateAction(DebugActionOption option)
        {
            var row = CreateRowBase("Action_" + option.Label, LabelRowHeight, DebugMenuUI.ActionRowColor, false);
            row.Button.interactable = option.CanExecute;
            row.Button.onClick.AddListener(option.Execute);
            CreateLabelText(row, BuildLabel("▶ " + option.Label, option.Description), LabelRowHeight);
            return row.Root;
        }

        /// <summary> 名前・説明・現在値と、その下にスライダーを置く行を生成する </summary>
        /// <param name="setValue"> スライダーの値を項目へ書き込む処理 </param>
        /// <param name="formatValue"> 項目の現在値を表示用の文字列にする処理 </param>
        private GameObject CreateSliderRow(DebugOption option, float min, float max, bool wholeNumbers, float value,
            Action<float> setValue, Func<string> formatValue)
        {
            var row = CreateRowBase("Slider_" + option.Label, ControlRowHeight, DebugMenuUI.RowColor, option.IsModified, false);
            CreateLabelText(row, BuildLabel(option.Label, option.Description), LabelRowHeight - 8f, 140f);

            var valueText = DebugMenuUI.CreateText("Value", row.Root.transform, formatValue(), 24, TextAnchor.MiddleRight);
            valueText.color = DebugMenuUI.AccentColor;
            DebugMenuUI.StretchTop(valueText.rectTransform, 0f, LabelRowHeight - 8f, RowPadding, RowPadding);

            var slider = DebugMenuUI.CreateSlider("Slider", row.Root.transform);
            PlaceBottomControl((RectTransform)slider.transform, 36f);
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = wholeNumbers;
            slider.SetValueWithoutNotify(value);
            slider.onValueChanged.AddListener(changed =>
            {
                setValue(changed);
                valueText.text = formatValue();
                row.RefreshMark(option);
            });
            return row.Root;
        }

        /// <summary> 背景・変更中の印と、必要なら行全体のタップ判定を持つ行の土台を生成する </summary>
        /// <param name="tappable"> 行全体をボタンにするか。中に操作部品を置く行では押しても何も起きないため付けない </param>
        private Row CreateRowBase(string name, float height, Color color, bool isModified, bool tappable = true)
        {
            var root = DebugMenuUI.CreateObject(name, content);
            root.AddComponent<LayoutElement>().preferredHeight = height;

            var background = root.AddComponent<Image>();
            background.color = color;
            Button button = null;
            if (tappable)
            {
                button = root.AddComponent<Button>();
                button.targetGraphic = background;
            }

            // 変更中の項目は左端の色帯で示す(エディタWindowと同じ表現)
            var mark = DebugMenuUI.CreateObject("ModifiedMark", root.transform);
            var markRect = (RectTransform)mark.transform;
            markRect.anchorMin = Vector2.zero;
            markRect.anchorMax = new Vector2(0f, 1f);
            markRect.pivot = new Vector2(0f, 0.5f);
            markRect.sizeDelta = new Vector2(6f, 0f);
            var markImage = mark.AddComponent<Image>();
            markImage.color = DebugMenuUI.AccentColor;
            markImage.raycastTarget = false;
            mark.SetActive(isModified);

            return new Row(root, button, mark);
        }

        /// <summary> 行の上部に名前と説明のテキストを置く </summary>
        /// <param name="rightSpace"> 右端に値などを置くために空けておく幅 </param>
        private Text CreateLabelText(Row row, string value, float height, float rightSpace = 0f)
        {
            var text = DebugMenuUI.CreateText("Label", row.Root.transform, value, 22, TextAnchor.MiddleLeft);
            DebugMenuUI.StretchTop(text.rectTransform, 0f, height, RowPadding, RowPadding + rightSpace);
            return text;
        }

        /// <summary> 行の下部に横いっぱいの操作部品を置く </summary>
        private void PlaceBottomControl(RectTransform rect, float height)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(RowPadding, 12f);
            rect.offsetMax = new Vector2(-RowPadding, 12f + height);
        }

        /// <summary> チェック状態+名前+説明の行表示テキストを組み立てる </summary>
        private static string BuildBoolLabel(DebugBoolOption option)
        {
            string check = option.Enabled ? "<color=#6ec878>[✓]</color>" : "[　]";
            return $"{check} {BuildLabel(option.Label, option.Description)}";
        }

        /// <summary> 名前と、小さく薄い説明の2段の表示テキストを組み立てる </summary>
        private static string BuildLabel(string label, string description)
        {
            return $"{label}\n<size=16><color=#aaaaaa>{description}</color></size>";
        }

        /// <summary> 生成した行の土台。変更中の印を後から更新するために要素を保持する </summary>
        private sealed class Row
        {
            public GameObject Root { get; }

            // 行全体のタップ判定。タップできない行ではnull
            public Button Button { get; }

            // 変更中の印(左端の色帯)
            private GameObject ModifiedMark { get; }

            /// <summary> 行の要素を指定して生成する </summary>
            public Row(GameObject root, Button button, GameObject modifiedMark)
            {
                Root = root;
                Button = button;
                ModifiedMark = modifiedMark;
            }

            /// <summary> 項目の現在の状態に合わせて変更中の印を出し入れする </summary>
            public void RefreshMark(DebugOption option)
            {
                ModifiedMark.SetActive(option.IsModified);
            }
        }
    }
}
#endif
