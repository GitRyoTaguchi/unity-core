using System;
using System.Collections.Generic;
using UnityCore.DebugTools;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityCore.Editor.DebugTools
{
    /// <summary>
    /// デバッグオプションの設定Window。登録内容(DebugOptionRegistry.Root)をフォルダごとの折りたたみで並べ、検索と「変更中のみ」の絞り込みができる。
    /// 表示は登録内容から生成するので項目追加時の修正は不要。
    /// </summary>
    public class DebugOptionsWindow : EditorWindow
    {
        private const string StyleSheetPath = "Packages/com.gitryotaguchi.unity-core/Editor/DebugTools/DebugOptionsWindow.uss";

        // フォルダの開閉状態をSessionStateへ保存するキーのプレフィックス
        private const string FoldoutStateKeyPrefix = "UnityCore.DebugOptionsWindow.Foldout.";

        // 開いている項目の値・フォルダの変更件数を最新にする処理。表示を作り直すたびに集め直す
        private readonly List<Action> refreshers = new List<Action>();

        // 項目一覧の表示先
        private ScrollView content = null;

        // 検索欄の入力
        private string query = string.Empty;

        // 初期値から変わっている項目だけに絞るか
        private bool modifiedOnly = false;

        /// <summary> デバッグオプションウィンドウを開く </summary>
        [MenuItem("Tools/UnityCore/デバッグオプション")]
        private static void Open()
        {
            var window = GetWindow<DebugOptionsWindow>("デバッグオプション");
            window.minSize = new Vector2(360f, 240f);
        }

        /// <summary> 値の変更とPlay状態の切り替えを購読する </summary>
        private void OnEnable()
        {
            DebugOption.AnyChanged += OnAnyOptionChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        /// <summary> 購読を解除する </summary>
        private void OnDisable()
        {
            DebugOption.AnyChanged -= OnAnyOptionChanged;
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        }

        /// <summary> ツールバー(検索・絞り込み・リセット)と項目一覧のUIを構築する </summary>
        public void CreateGUI()
        {
            rootVisualElement.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(StyleSheetPath));
            rootVisualElement.Add(CreateToolbar());

            content = new ScrollView();
            content.AddToClassList("dbg-root");
            rootVisualElement.Add(content);

            Rebuild();
        }

        /// <summary> 検索欄・「変更中のみ」トグル・リセットボタンのツールバーを生成する </summary>
        private Toolbar CreateToolbar()
        {
            var toolbar = new Toolbar();

            var searchField = new ToolbarSearchField();
            // 標準の検索欄は幅が固定のため、インラインで残り幅いっぱいに広げてボタンを右端へ寄せる
            searchField.style.flexGrow = 1f;
            searchField.style.width = StyleKeyword.Auto;
            searchField.RegisterValueChangedCallback(changed =>
            {
                query = changed.newValue;
                Rebuild();
            });
            toolbar.Add(searchField);

            var modifiedOnlyToggle = new ToolbarToggle { text = "変更中のみ" };
            modifiedOnlyToggle.RegisterValueChangedCallback(changed =>
            {
                modifiedOnly = changed.newValue;
                Rebuild();
            });
            toolbar.Add(modifiedOnlyToggle);

            toolbar.Add(new ToolbarButton(ResetAll) { text = "すべて初期値に戻す" });
            return toolbar;
        }

        /// <summary> 絞り込み中なら該当項目の一覧、そうでなければフォルダのツリーで表示を作り直す </summary>
        private void Rebuild()
        {
            content.Clear();
            refreshers.Clear();

            var root = DebugOptionRegistry.Root;
            if (DebugOptionSearch.IsFiltering(query, modifiedOnly))
            {
                BuildSearchResults(root);
            }
            else
            {
                BuildFolderContents(root, content);
            }
            Refresh();
        }

        /// <summary> 検索結果をフォルダパス付きのフラットな一覧で並べる </summary>
        private void BuildSearchResults(DebugOptionFolder root)
        {
            var results = DebugOptionSearch.Find(root, query, modifiedOnly);
            if (results.Count == 0)
            {
                var empty = new Label("該当する項目はありません");
                empty.AddToClassList("dbg-empty");
                content.Add(empty);
                return;
            }
            foreach (var entry in results)
            {
                content.Add(CreateOptionCard(entry, true));
            }
        }

        /// <summary> フォルダ直下の子フォルダ(折りたたみ)と項目を表示順に並べる </summary>
        private void BuildFolderContents(DebugOptionFolder folder, VisualElement parent)
        {
            foreach (var child in folder.Folders)
            {
                parent.Add(CreateFolderFoldout(child));
            }
            foreach (var entry in folder.Options)
            {
                parent.Add(CreateOptionCard(entry, false));
            }
        }

        /// <summary> フォルダ1件分の折りたたみを生成する。開閉状態はセッション中保持する </summary>
        private Foldout CreateFolderFoldout(DebugOptionFolder folder)
        {
            string stateKey = FoldoutStateKeyPrefix + folder.Path;
            var foldout = new Foldout { value = SessionState.GetBool(stateKey, false) };
            foldout.AddToClassList("dbg-folder");
            foldout.RegisterValueChangedCallback(changed =>
            {
                // 中のトグルの変更イベントも伝わってくるため、折りたたみ自身の開閉だけを保存する
                if (changed.target == foldout)
                {
                    SessionState.SetBool(stateKey, changed.newValue);
                }
            });
            refreshers.Add(() => foldout.text = BuildFolderLabel(folder));

            BuildFolderContents(folder, foldout);
            return foldout;
        }

        /// <summary> 項目1件分のカード(操作部品+説明)を生成する </summary>
        /// <param name="showPath"> 検索結果のようにツリー外で表示するとき、所属フォルダを表示するか </param>
        private VisualElement CreateOptionCard(DebugOptionEntry entry, bool showPath)
        {
            var option = entry.Option;
            var card = new VisualElement();
            card.AddToClassList("dbg-option");

            if (showPath && entry.FolderPath.Length > 0)
            {
                var path = new Label(DebugOptionSearch.ToDisplayPath(entry.FolderPath));
                path.AddToClassList("dbg-option-path");
                card.Add(path);
            }

            card.Add(new RowFactory(refreshers).CreateOption(option));

            var description = new Label(option.Description);
            description.AddToClassList("dbg-option-description");
            card.Add(description);

            refreshers.Add(() => card.EnableInClassList("dbg-option--modified", option.IsModified));
            return card;
        }

        /// <summary> フォルダ名に、配下で変更中の項目数を添えた表示名を作る </summary>
        private static string BuildFolderLabel(DebugOptionFolder folder)
        {
            int modifiedCount = folder.CountModified();
            return modifiedCount > 0 ? $"{folder.Name}  ({modifiedCount})" : folder.Name;
        }

        /// <summary> 表示中の値・変更件数・ボタンの押せる状態を最新にする </summary>
        private void Refresh()
        {
            foreach (var refresher in refreshers)
            {
                refresher();
            }
        }

        /// <summary> 実機メニューなど他の場所での変更も表示へ反映する。操作中の行が消えないよう一覧は作り直さない </summary>
        private void OnAnyOptionChanged(DebugOption option)
        {
            Refresh();
        }

        /// <summary> Play中のみ実行できるボタンの状態を切り替える </summary>
        private void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            Refresh();
        }

        /// <summary> 確認のうえ全項目を初期値に戻す </summary>
        private void ResetAll()
        {
            if (!EditorUtility.DisplayDialog("デバッグオプション", "すべての項目を初期値に戻しますか？", "戻す", "キャンセル"))
            {
                return;
            }
            foreach (var entry in DebugOptionRegistry.Root.EnumerateAll())
            {
                entry.Option.Reset();
            }
        }

        /// <summary> 項目の操作部品を生成する。公開関数CreateOptionで項目のクラスごとに種類別の関数へ振り分ける </summary>
        private sealed class RowFactory
        {
            // 他の場所での変更を部品へ反映する処理の登録先
            private readonly List<Action> refreshers;

            /// <summary> 値の反映処理の登録先を指定して生成する </summary>
            public RowFactory(List<Action> refreshers)
            {
                this.refreshers = refreshers;
            }

            /// <summary> 項目のクラスに応じたUI Toolkitの操作部品を生成する </summary>
            public VisualElement CreateOption(DebugOption option)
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
                        throw new NotSupportedException($"デバッグオプションWindowが未対応の項目: {option.GetType().Name}");
                }
            }

            /// <summary> トグルを生成する </summary>
            private VisualElement CreateBool(DebugBoolOption option)
            {
                var toggle = new Toggle(option.Label);
                return Bind(toggle, () => option.Enabled, value => option.Enabled = value);
            }

            /// <summary> 数値入力欄付きの整数スライダーを生成する </summary>
            private VisualElement CreateInt(DebugIntOption option)
            {
                var slider = new SliderInt(option.Label, option.Min, option.Max) { showInputField = true };
                return Bind(slider, () => option.Value, value => option.Value = value);
            }

            /// <summary> 数値入力欄付きの小数スライダーを生成する </summary>
            private VisualElement CreateFloat(DebugFloatOption option)
            {
                var slider = new Slider(option.Label, option.Min, option.Max) { showInputField = true };
                return Bind(slider, () => option.Value, value => option.Value = value);
            }

            /// <summary> 選択肢のドロップダウンを生成する </summary>
            private VisualElement CreateEnum(IDebugEnumOption option)
            {
                var dropdown = new DropdownField(option.Label,new List<string>(option.ChoiceNames), option.SelectedIndex);
                dropdown.RegisterValueChangedCallback(_ => option.SelectedIndex = dropdown.index);
                refreshers.Add(() => dropdown.SetValueWithoutNotify(option.ChoiceNames[option.SelectedIndex]));
                return dropdown;
            }

            /// <summary> 文字列の入力欄を生成する。確定(Enter・フォーカス外し)時に保存する </summary>
            private VisualElement CreateString(DebugStringOption option)
            {
                var textField = new TextField(option.Label) { isDelayed = true };
                return Bind(textField, () => option.Value, value => option.Value = value);
            }

            /// <summary> 実行ボタンを生成する。Play中のみの項目は非Play中に押せない </summary>
            private VisualElement CreateAction(DebugActionOption option)
            {
                var button = new Button(option.Execute) { text = option.Label };
                button.AddToClassList("dbg-option-action");
                if (option.RequiresPlayMode)
                {
                    button.tooltip = "Play中のみ実行できる";
                }
                refreshers.Add(() => button.SetEnabled(option.CanExecute));
                return button;
            }

            /// <summary> 部品の入力を項目へ書き込み、項目側の変更を部品へ反映するよう結び付ける </summary>
            private VisualElement Bind<T>(BaseField<T> field, Func<T> getValue, Action<T> setValue)
            {
                field.RegisterValueChangedCallback(changed => setValue(changed.newValue));
                refreshers.Add(() => field.SetValueWithoutNotify(getValue()));
                return field;
            }
        }
    }
}
