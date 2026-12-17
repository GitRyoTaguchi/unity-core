#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using UnityEngine;
using UnityEngine.UI;

namespace UnityCore.DebugTools
{
    /// <summary>
    /// 実機デバッグメニューの一覧に並べる行(フォルダ・各種項目・選択肢など)を生成する。
    /// 項目の行は公開関数CreateOptionから生成する。中で項目のクラスごとに種類別の関数へ振り分け、
    /// 土台・名前と説明・変更中の印・値変更時の更新は共通の関数(CreateOptionRow)がまとめて作る。種類別の関数は固有の操作部品だけを足す。
    /// </summary>
    internal sealed class DebugMenuRowFactory
    {
        // フォルダ行の高さ
        private const float FolderRowHeight = 68f;

        // 名前と説明だけの項目行の高さ
        private const float LabelRowHeight = 76f;

        // 名前と説明の下に操作部品を置く項目行の高さ
        private const float ControlRowHeight = 124f;

        // Enumの選択肢行の高さ
        private const float ChoiceRowHeight = 60f;

        // 案内行の高さ
        private const float MessageRowHeight = 80f;

        // 所属フォルダの見出し行の高さ
        private const float PathCaptionHeight = 22f;

        // 操作部品を下に置く行で、名前と説明に割く上部の高さ
        private const float ControlRowLabelHeight = 68f;

        // 文字入力欄の高さ
        private const float InputHeight = 44f;

        // スライダーの高さ
        private const float SliderHeight = 36f;

        // 操作部品と行の下端との間隔
        private const float ControlBottomMargin = 12f;

        // 行の左右の余白
        private const float RowPadding = 20f;

        // 所属フォルダの見出しの左の余白
        private const float PathCaptionPadding = 8f;

        // フォルダ行で、名前の右に空ける幅(変更件数と矢印を置く)
        private const float FolderNameRightSpace = 120f;

        // Enum行で、名前と説明の右に空ける幅(選択中の値を置く)
        private const float EnumValueSpace = 220f;

        // スライダー行で、名前と説明の右に空ける幅(現在値を置く)
        private const float SliderValueSpace = 140f;

        // 変更中の印(左端の色帯)の幅
        private const float ModifiedMarkWidth = 6f;

        // 名前・値・選択肢など標準の文字サイズ
        private const int LabelFontSize = 22;

        // フォルダ名の文字サイズ
        private const int FolderNameFontSize = 24;

        // スライダーの現在値の文字サイズ
        private const int SliderValueFontSize = 24;

        // 案内の文字サイズ
        private const int MessageFontSize = 20;

        // 所属フォルダの見出しの文字サイズ
        private const int PathCaptionFontSize = 15;

        // 説明の文字サイズ
        private const int DescriptionFontSize = 16;

        // 次の画面へ進む行の右端に出す矢印
        private const string ArrowMark = "＞";

        // 実行ボタンの名前の前に付ける印
        private const string ActionMark = "▶ ";

        // 選択中の選択肢の前に付ける印
        private const string SelectedMark = "● ";

        // 選択していない選択肢の前に付ける、印と同じ幅の空白
        private const string UnselectedMark = "　 ";

        // ONのトグルの表示
        private const string CheckedMark = "[✓]";

        // OFFのトグルの表示
        private const string UncheckedMark = "[　]";

        // 説明の文字色
        private static readonly Color DescriptionColor = new Color(0.67f, 0.67f, 0.67f, 1f);

        // 案内の文字色
        private static readonly Color MessageColor = new Color(0.67f, 0.67f, 0.67f, 1f);

        // 所属フォルダの見出しの文字色
        private static readonly Color PathCaptionColor = new Color(0.55f, 0.7f, 0.85f, 1f);

        // 行の生成先(スクロールの中身)
        private readonly Transform content;

        // Enum行が押されたときに選択肢画面を開く処理
        private readonly Action<IDebugEnumOption> openEnumChoices;

        /// <summary> 項目行の形。名前・説明だけで行全体をタップする形か、下に操作部品を置く形か </summary>
        private enum RowLayout
        {
            Tappable,
            WithControl,
        }

        /// <summary> 行の生成先と、Enumの選択肢画面を開く処理を指定して生成する </summary>
        public DebugMenuRowFactory(Transform content, Action<IDebugEnumOption> openEnumChoices)
        {
            this.content = content;
            this.openEnumChoices = openEnumChoices;
        }

        /// <summary> 項目の行を生成する。項目のクラスに応じた行を作る </summary>
        public GameObject CreateOption(DebugOption option)
        {
            switch (option)
            {
                case DebugBoolOption boolOption:
                    return CreateBool(boolOption);
                case DebugIntOption intOption:
                    return CreateInt(intOption);
                case DebugFloatOption floatOption:
                    return CreateFloat(floatOption);
                case IDebugEnumOption enumOption:
                    return CreateEnum(enumOption);
                case DebugStringOption stringOption:
                    return CreateString(stringOption);
                case DebugActionOption actionOption:
                    return CreateAction(actionOption);
                default:
                    throw new NotSupportedException($"デバッグメニューが未対応の項目: {option.GetType().Name}");
            }
        }

        /// <summary> フォルダ行を生成する。配下の変更件数を右端に表示する </summary>
        public GameObject CreateFolder(DebugOptionFolder folder, Action onClick)
        {
            int modifiedCount = folder.CountModified();
            var row = CreateRowBase("Folder_" + folder.Name, FolderRowHeight, DebugMenuUI.FolderRowColor, modifiedCount > 0, true);
            row.Button.onClick.AddListener(() => onClick());

            var name = DebugMenuUI.CreateText("Name", row.Root.transform, folder.Name, FolderNameFontSize, TextAnchor.MiddleLeft);
            name.fontStyle = FontStyle.Bold;
            DebugMenuUI.Stretch(name.rectTransform, new Vector2(RowPadding, 0f), new Vector2(-FolderNameRightSpace, 0f));

            string countLabel = modifiedCount > 0 ? $"{DebugMenuUI.Colorize($"変更 {modifiedCount}", DebugMenuUI.AccentColor)}　{ArrowMark}" : ArrowMark;
            CreateRightText(row.Root.transform, countLabel, LabelFontSize);
            return row.Root;
        }

        /// <summary> 検索結果の項目の上に添える、所属フォルダの見出し行を生成する </summary>
        public GameObject CreatePathCaption(string folderPath)
        {
            var caption = DebugMenuUI.CreateObject("PathCaption", content);
            caption.AddComponent<LayoutElement>().preferredHeight = PathCaptionHeight;
            var text = DebugMenuUI.CreateText("Text", caption.transform, DebugOptionSearch.ToDisplayPath(folderPath), PathCaptionFontSize, TextAnchor.LowerLeft);
            text.color = PathCaptionColor;
            DebugMenuUI.Stretch(text.rectTransform, new Vector2(PathCaptionPadding, 0f), Vector2.zero);
            return caption;
        }

        /// <summary> Enumの選択肢1件分の行を生成する。選択中の選択肢は強調する </summary>
        public GameObject CreateEnumChoice(IDebugEnumOption option, int index, Action onSelected)
        {
            bool isSelected = option.SelectedIndex == index;
            var row = CreateRowBase("Choice_" + option.ChoiceNames[index], ChoiceRowHeight, DebugMenuUI.RowColor, false, true);
            row.Button.onClick.AddListener(() => onSelected());

            var text = DebugMenuUI.CreateText("Label", row.Root.transform, (isSelected ? SelectedMark : UnselectedMark) + option.ChoiceNames[index], LabelFontSize, TextAnchor.MiddleLeft);
            text.color = isSelected ? DebugMenuUI.AccentColor : Color.white;
            DebugMenuUI.Stretch(text.rectTransform, new Vector2(RowPadding, 0f), new Vector2(-RowPadding, 0f));
            return row.Root;
        }

        /// <summary> 一覧が空のときなどに出す案内の行を生成する </summary>
        public GameObject CreateMessage(string message)
        {
            var row = DebugMenuUI.CreateObject("Message", content);
            row.AddComponent<LayoutElement>().preferredHeight = MessageRowHeight;
            var text = DebugMenuUI.CreateText("Text", row.transform, message, MessageFontSize, TextAnchor.MiddleCenter);
            text.color = MessageColor;
            DebugMenuUI.Stretch(text.rectTransform, Vector2.zero, Vector2.zero);
            return row;
        }

        /// <summary> 行全体のタップでON/OFFを切り替える行を生成する </summary>
        private GameObject CreateBool(DebugBoolOption option)
        {
            var row = CreateOptionRow(option, RowLayout.Tappable, DebugMenuUI.RowColor, () => BuildBoolLabel(option));
            row.Button.onClick.AddListener(() => option.Enabled = !option.Enabled);
            return row.Root;
        }

        /// <summary> 整数スライダーの行を生成する </summary>
        private GameObject CreateInt(DebugIntOption option)
        {
            return CreateSliderRow(option, option.Min, option.Max, true, () => option.Value,
                value => option.Value = Mathf.RoundToInt(value), () => option.Value.ToString());
        }

        /// <summary> 小数スライダーの行を生成する </summary>
        private GameObject CreateFloat(DebugFloatOption option)
        {
            return CreateSliderRow(option, option.Min, option.Max, false, () => option.Value,
                value => option.Value = value, () => option.Value.ToString("0.###"));
        }

        /// <summary> 選択中の値を表示し、タップで選択肢画面を開く行を生成する </summary>
        private GameObject CreateEnum(IDebugEnumOption option)
        {
            var row = CreateOptionRow(option.Option, RowLayout.Tappable, DebugMenuUI.RowColor,
                () => BuildLabel(option.Label, option.Description), EnumValueSpace);
            row.Button.onClick.AddListener(() => openEnumChoices(option));

            var value = CreateRightText(row.Root.transform, BuildEnumValue(option), LabelFontSize);
            row.OnRefresh(() => value.text = BuildEnumValue(option));
            return row.Root;
        }

        /// <summary> 名前と説明の下に文字入力欄を置く行を生成する。入力の確定時に保存する </summary>
        private GameObject CreateString(DebugStringOption option)
        {
            var row = CreateOptionRow(option, RowLayout.WithControl, DebugMenuUI.RowColor);

            var input = DebugMenuUI.CreateInputField("Input", row.Root.transform, "未入力");
            PlaceBottomControl((RectTransform)input.transform, InputHeight);
            input.text = option.Value;
            input.onEndEdit.AddListener(value => option.Value = value);
            row.OnRefresh(() => input.SetTextWithoutNotify(option.Value));
            return row.Root;
        }

        /// <summary> タップで処理を実行する行を生成する。実行できない状態なら押せない </summary>
        private GameObject CreateAction(DebugActionOption option)
        {
            var row = CreateOptionRow(option, RowLayout.Tappable, DebugMenuUI.ActionRowColor,
                () => BuildLabel(ActionMark + option.Label, option.Description));
            row.Button.interactable = option.CanExecute;
            row.Button.onClick.AddListener(option.Execute);
            return row.Root;
        }

        /// <summary> 名前・説明・現在値と、その下にスライダーを置く行を生成する </summary>
        /// <param name="getValue"> 項目の現在値を取得する処理 </param>
        /// <param name="setValue"> スライダーの値を項目へ書き込む処理 </param>
        /// <param name="formatValue"> 項目の現在値を表示用の文字列にする処理 </param>
        private GameObject CreateSliderRow(DebugOption option, float min, float max, bool wholeNumbers,
            Func<float> getValue, Action<float> setValue, Func<string> formatValue)
        {
            var row = CreateOptionRow(option, RowLayout.WithControl, DebugMenuUI.RowColor, null, SliderValueSpace);

            var valueText = DebugMenuUI.CreateText("Value", row.Root.transform, formatValue(), SliderValueFontSize, TextAnchor.MiddleRight);
            valueText.color = DebugMenuUI.AccentColor;
            DebugMenuUI.StretchTop(valueText.rectTransform, 0f, ControlRowLabelHeight, RowPadding, RowPadding);

            var slider = DebugMenuUI.CreateSlider("Slider", row.Root.transform);
            PlaceBottomControl((RectTransform)slider.transform, SliderHeight);
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = wholeNumbers;
            slider.SetValueWithoutNotify(getValue());
            slider.onValueChanged.AddListener(changed => setValue(changed));
            row.OnRefresh(() =>
            {
                valueText.text = formatValue();
                slider.SetValueWithoutNotify(getValue());
            });
            return row.Root;
        }

        /// <summary>
        /// 項目の行の共通の入口。土台・名前と説明・変更中の印を作り、項目の値が変わったら表示を更新するよう結び付ける。
        /// 種類ごとの操作部品は、戻り値の行へ呼び出し側が足す。
        /// </summary>
        /// <param name="buildLabel"> 名前と説明の表示テキストを組み立てる処理。nullなら名前と説明をそのまま使う </param>
        /// <param name="labelRightSpace"> 名前と説明の右に、値などを置くために空けておく幅 </param>
        private OptionRow CreateOptionRow(DebugOption option, RowLayout layout, Color color, Func<string> buildLabel = null, float labelRightSpace = 0f)
        {
            bool hasControl = layout == RowLayout.WithControl;
            var row = CreateRowBase("Option_" + option.Label, hasControl ? ControlRowHeight : LabelRowHeight, color, option.IsModified, !hasControl);

            buildLabel ??= () => BuildLabel(option.Label, option.Description);
            var label = DebugMenuUI.CreateText("Label", row.Root.transform, buildLabel(), LabelFontSize, TextAnchor.MiddleLeft);
            float labelHeight = hasControl ? ControlRowLabelHeight : LabelRowHeight;
            DebugMenuUI.StretchTop(label.rectTransform, 0f, labelHeight, RowPadding, RowPadding + labelRightSpace);

            var optionRow = new OptionRow(row, option, label, buildLabel);
            row.Root.AddComponent<DebugMenuRowBinding>().Bind(option, optionRow.Refresh);
            return optionRow;
        }

        /// <summary> 背景・変更中の印と、必要なら行全体のタップ判定を持つ行の土台を生成する </summary>
        /// <param name="tappable"> 行全体をボタンにするか。中に操作部品を置く行では押しても何も起きないため付けない </param>
        private Row CreateRowBase(string name, float height, Color color, bool isModified, bool tappable)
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
            markRect.sizeDelta = new Vector2(ModifiedMarkWidth, 0f);
            var markImage = mark.AddComponent<Image>();
            markImage.color = DebugMenuUI.AccentColor;
            markImage.raycastTarget = false;
            mark.SetActive(isModified);

            return new Row(root, button, mark);
        }

        /// <summary> 行の右端に寄せた文字を置く </summary>
        private Text CreateRightText(Transform rowTransform, string value, int fontSize)
        {
            var text = DebugMenuUI.CreateText("Value", rowTransform, value, fontSize, TextAnchor.MiddleRight);
            DebugMenuUI.Stretch(text.rectTransform, new Vector2(RowPadding, 0f), new Vector2(-RowPadding, 0f));
            return text;
        }

        /// <summary> 行の下部に横いっぱいの操作部品を置く </summary>
        private void PlaceBottomControl(RectTransform rect, float height)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.offsetMin = new Vector2(RowPadding, ControlBottomMargin);
            rect.offsetMax = new Vector2(-RowPadding, ControlBottomMargin + height);
        }

        /// <summary> チェック状態+名前+説明の行表示テキストを組み立てる </summary>
        private static string BuildBoolLabel(DebugBoolOption option)
        {
            string check = option.Enabled ? DebugMenuUI.Colorize(CheckedMark, DebugMenuUI.AccentColor) : UncheckedMark;
            return $"{check} {BuildLabel(option.Label, option.Description)}";
        }

        /// <summary> 選択中の値と矢印の表示テキストを組み立てる </summary>
        private static string BuildEnumValue(IDebugEnumOption option)
        {
            return $"{DebugMenuUI.Colorize(option.ChoiceNames[option.SelectedIndex], DebugMenuUI.AccentColor)}　{ArrowMark}";
        }

        /// <summary> 名前と、小さく薄い説明の2段の表示テキストを組み立てる </summary>
        private static string BuildLabel(string label, string description)
        {
            return $"{label}\n<size={DescriptionFontSize}>{DebugMenuUI.Colorize(description, DescriptionColor)}</size>";
        }

        /// <summary> 生成した行の土台 </summary>
        private sealed class Row
        {
            public GameObject Root { get; }

            // 行全体のタップ判定。タップできない行ではnull
            public Button Button { get; }

            // 変更中の印(左端の色帯)
            public GameObject ModifiedMark { get; }

            /// <summary> 行の要素を指定して生成する </summary>
            public Row(GameObject root, Button button, GameObject modifiedMark)
            {
                Root = root;
                Button = button;
                ModifiedMark = modifiedMark;
            }
        }

        /// <summary> 項目の行。項目の値が変わったときに、共通の表示と種類固有の表示をまとめて更新する </summary>
        private sealed class OptionRow
        {
            // 土台の行
            private readonly Row row;

            // 行が表す項目
            private readonly DebugOption option;

            // 名前と説明のテキスト
            private readonly Text label;

            // 名前と説明の表示テキストを組み立てる処理
            private readonly Func<string> buildLabel;

            // 種類固有の表示(現在値・スライダー・入力欄など)を更新する処理
            private Action refreshed;

            public GameObject Root => row.Root;

            public Button Button => row.Button;

            /// <summary> 土台・項目・名前のテキストを指定して生成する </summary>
            public OptionRow(Row row, DebugOption option, Text label, Func<string> buildLabel)
            {
                this.row = row;
                this.option = option;
                this.label = label;
                this.buildLabel = buildLabel;
            }

            /// <summary> 項目の値が変わったときに実行する、種類固有の表示の更新を追加する </summary>
            public void OnRefresh(Action refresh)
            {
                refreshed += refresh;
            }

            /// <summary> 項目の現在の状態に合わせて、変更中の印・名前と説明・種類固有の表示を更新する </summary>
            public void Refresh()
            {
                row.ModifiedMark.SetActive(option.IsModified);
                label.text = buildLabel();
                refreshed?.Invoke();
            }
        }
    }
}
#endif
