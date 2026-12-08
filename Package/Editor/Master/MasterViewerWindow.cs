using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityCore.Editor.Utility;
using UnityCore.Master;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityCore.Editor.Master
{
    /// <summary> ベイク済みマスタSOをテーブル表示・検索・フィルタできるビューア </summary>
    public class MasterViewerWindow : EditorWindow
    {
        private const string StyleSheetPath = "Packages/com.gitryotaguchi.unity-core/Editor/Master/MasterViewerWindow.uss";
        // 循環参照を持つデータで無限展開しないための上限
        private const int MaxFormatDepth = 4;

        private List<MasterInfo> masters;
        private List<MasterInfo> visibleMasters;

        private ListView masterListView;
        private Label countLabel;
        private Label masterNameLabel;
        private VisualElement filterContainer;
        private VisualElement tableContainer;

        private MasterInfo currentMaster;
        private FieldInfo[] columns;
        private string[][] cellTable;
        private readonly List<MasterFilterCondition> conditions = new();
        private bool matchAnyCondition;
        private VisualElement conditionContainer;
        private List<int> visibleRows;
        private MultiColumnListView tableView;

        /// <summary> マスタ一覧に表示する1件分の情報 </summary>
        private class MasterInfo
        {
            public Type EntryType;
            public Type DatabaseType;
            public string Name => EntryType.Name;
        }

        /// <summary> マスタビューアウィンドウを開く </summary>
        [MenuItem("UnityCore/Master/Viewer")]
        public static void Open()
        {
            var window = GetWindow<MasterViewerWindow>("Master Viewer");
            window.minSize = new Vector2(700f, 300f);
        }

        /// <summary> ウィンドウ全体のUIを構築する </summary>
        public void CreateGUI()
        {
            masters = CollectMasters();
            visibleMasters = new List<MasterInfo>(masters);

            rootVisualElement.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(StyleSheetPath));

            var split = new TwoPaneSplitView(0, 220f, TwoPaneSplitViewOrientation.Horizontal);
            split.Add(BuildMasterListPane());
            split.Add(BuildTablePane());
            rootVisualElement.Add(split);
        }

        /// <summary> マスタ一覧(左ペイン)を生成する </summary>
        private VisualElement BuildMasterListPane()
        {
            var pane = new VisualElement();

            var searchField = new ToolbarSearchField();
            searchField.AddToClassList("mv-search");
            searchField.RegisterValueChangedCallback(changed => ApplyMasterSearch(changed.newValue));
            pane.Add(searchField);

            masterListView = new ListView
            {
                itemsSource = visibleMasters,
                fixedItemHeight = 22f,
                makeItem = MakeMasterItem,
                bindItem = (element, index) => ((Label)element).text = visibleMasters[index].Name,
            };
            masterListView.AddToClassList("mv-list");
            masterListView.style.flexGrow = 1f;
            masterListView.selectionChanged += selected =>
            {
                if (selected.FirstOrDefault() is MasterInfo info)
                {
                    SelectMaster(info);
                }
            };
            pane.Add(masterListView);

            return pane;
        }

        /// <summary> 一覧の1行分のVisualElementを生成する </summary>
        private static VisualElement MakeMasterItem()
        {
            var label = new Label();
            label.AddToClassList("mv-list-item");
            return label;
        }

        /// <summary> キーワードでマスタ一覧を絞り込む </summary>
        private void ApplyMasterSearch(string keyword)
        {
            visibleMasters.Clear();
            visibleMasters.AddRange(masters.Where(info =>
                string.IsNullOrEmpty(keyword)
                || info.Name.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0));
            masterListView.RefreshItems();
        }

        /// <summary> テーブル表示(右ペイン)を生成する </summary>
        private VisualElement BuildTablePane()
        {
            var pane = new VisualElement();

            var toolbar = new Toolbar();
            masterNameLabel = new Label("マスタを選択してください");
            masterNameLabel.AddToClassList("mv-title");
            toolbar.Add(masterNameLabel);

            var spacer = new VisualElement();
            spacer.AddToClassList("mv-spacer");
            toolbar.Add(spacer);

            countLabel = new Label();
            countLabel.AddToClassList("mv-count");
            toolbar.Add(countLabel);

            toolbar.Add(new ToolbarButton(ReloadCurrentMaster) { text = "更新" });
            pane.Add(toolbar);

            filterContainer = new VisualElement();
            pane.Add(filterContainer);

            tableContainer = new VisualElement();
            tableContainer.style.flexGrow = 1f;
            pane.Add(tableContainer);

            return pane;
        }

        /// <summary> 選択中のマスタを読み込み直して表示する </summary>
        private void ReloadCurrentMaster()
        {
            if (currentMaster != null)
            {
                SelectMaster(currentMaster);
            }
        }

        /// <summary> マスタを選択し、そのエントリをテーブルに表示する </summary>
        private void SelectMaster(MasterInfo info)
        {
            currentMaster = info;
            masterNameLabel.text = info.Name;
            filterContainer.Clear();
            tableContainer.Clear();
            tableView = null;
            countLabel.text = string.Empty;

            if (info.DatabaseType == null)
            {
                tableContainer.Add(new HelpBox(
                    $"{info.Name} のDatabaseクラスが未生成です。UnityCore/Master/Generate Code を実行してください", HelpBoxMessageType.Warning));
                return;
            }

            var assetPath = $"{UnityCoreMasterSettings.instance.AssetDirectory}/{info.DatabaseType.Name}.asset";
            var database = (MasterDatabaseBase)AssetDatabase.LoadAssetAtPath(assetPath, info.DatabaseType);
            if (database == null)
            {
                tableContainer.Add(new HelpBox(
                    $"{assetPath} がありません。UnityCore/Master/Import を実行してください", HelpBoxMessageType.Warning));
                return;
            }

            var entries = database.GetEntriesForViewer() ?? Array.Empty<object>();
            columns = GetSerializedFields(info.EntryType);
            cellTable = BuildCellTable(entries);
            conditions.Clear();
            matchAnyCondition = false;
            visibleRows = Enumerable.Range(0, cellTable.Length).ToList();

            BuildFilterFields();
            BuildTableView();
            UpdateCountLabel();
        }

        /// <summary> エントリ配列を表示用の文字列テーブル(行×列)に変換する </summary>
        private string[][] BuildCellTable(Array entries)
        {
            var table = new string[entries.Length][];
            for (var row = 0; row < entries.Length; row++)
            {
                var cells = new string[columns.Length];
                for (var column = 0; column < columns.Length; column++)
                {
                    cells[column] = FormatValue(columns[column].GetValue(entries.GetValue(row)), 0);
                }
                table[row] = cells;
            }
            return table;
        }

        /// <summary> カラムごとの絞り込み入力欄を構築する </summary>
        private void BuildFilterFields()
        {
            var foldout = new Foldout { text = "フィルタ", value = true };
            foldout.AddToClassList("mv-filter");

            var headerRow = new VisualElement();
            headerRow.AddToClassList("mv-filter-actions");
            var modeField = new DropdownField(new List<string> { "すべて満たす (AND)", "いずれか満たす (OR)" }, 0);
            modeField.RegisterValueChangedCallback(_ =>
            {
                matchAnyCondition = modeField.index == 1;
                ApplyFilter();
            });
            headerRow.Add(modeField);
            headerRow.Add(new Button(() => AddCondition(new MasterFilterCondition())) { text = "+ 条件追加" });
            headerRow.Add(new Button(ClearConditions) { text = "クリア" });
            foldout.Add(headerRow);

            conditionContainer = new VisualElement();
            foldout.Add(conditionContainer);
            filterContainer.Add(foldout);

            AddCondition(new MasterFilterCondition());
        }

        /// <summary> 絞り込み条件を追加し、条件行のUIを生成する </summary>
        private void AddCondition(MasterFilterCondition condition)
        {
            conditions.Add(condition);

            var row = new VisualElement();
            row.AddToClassList("mv-filter-row");

            var columnField = new DropdownField(columns.Select(field => field.Name).ToList(), condition.ColumnIndex);
            columnField.AddToClassList("mv-filter-column");
            columnField.RegisterValueChangedCallback(_ =>
            {
                condition.ColumnIndex = columnField.index;
                ApplyFilter();
            });
            row.Add(columnField);

            var operatorField = new DropdownField(
                new List<string>(MasterFilterCondition.OperatorLabels), (int)condition.Operator);
            operatorField.AddToClassList("mv-filter-operator");
            operatorField.RegisterValueChangedCallback(_ =>
            {
                condition.Operator = (MasterFilterOperator)operatorField.index;
                ApplyFilter();
            });
            row.Add(operatorField);

            var valueField = new TextField();
            valueField.AddToClassList("mv-filter-value");
            valueField.RegisterValueChangedCallback(changed =>
            {
                condition.Value = changed.newValue;
                ApplyFilter();
            });
            row.Add(valueField);

            var removeButton = new Button(() => RemoveCondition(condition, row)) { text = "×" };
            removeButton.AddToClassList("mv-filter-remove");
            row.Add(removeButton);
            conditionContainer.Add(row);
        }

        /// <summary> 絞り込み条件とその行UIを削除する </summary>
        private void RemoveCondition(MasterFilterCondition condition, VisualElement row)
        {
            conditions.Remove(condition);
            row.RemoveFromHierarchy();
            ApplyFilter();
        }

        /// <summary> 絞り込み条件をすべて削除する </summary>
        private void ClearConditions()
        {
            conditions.Clear();
            conditionContainer.Clear();
            AddCondition(new MasterFilterCondition());
            ApplyFilter();
        }

        /// <summary> カラム定義に基づいてテーブルのListViewを構築する </summary>
        private void BuildTableView()
        {
            var columnCollection = new Columns();
            for (var column = 0; column < columns.Length; column++)
            {
                var columnIndex = column;
                var isNumber = IsNumberType(columns[column].FieldType);
                columnCollection.Add(new Column
                {
                    name = columns[column].Name,
                    title = columns[column].Name,
                    width = column == 0 ? 60f : 150f,
                    resizable = true,
                    sortable = true,
                    makeCell = () => MakeCell(isNumber),
                    bindCell = (element, row) => BindCell((Label)element, row, columnIndex),
                });
            }

            tableView = new MultiColumnListView(columnCollection)
            {
                itemsSource = visibleRows,
                fixedItemHeight = 22f,
                sortingMode = ColumnSortingMode.Custom,
                horizontalScrollingEnabled = true,
                showAlternatingRowBackgrounds = AlternatingRowBackground.ContentOnly,
            };
            tableView.columnSortingChanged += ApplySort;
            tableView.AddToClassList("mv-table");
            tableContainer.Add(tableView);
        }

        /// <summary> 数値型か判定する(右寄せ表示とソートの判断に使う) </summary>
        private static bool IsNumberType(Type type)
        {
            return type.IsPrimitive && type != typeof(bool) && type != typeof(char);
        }

        /// <summary> テーブルの1セル分のLabelを生成する </summary>
        private static VisualElement MakeCell(bool isNumber)
        {
            var label = new Label();
            label.AddToClassList("mv-cell");
            label.EnableInClassList("mv-cell--number", isNumber);
            return label;
        }

        /// <summary> 表示する行・カラムの値をセルのLabelへ反映する </summary>
        private void BindCell(Label label, int row, int columnIndex)
        {
            var text = cellTable[visibleRows[row]][columnIndex];
            label.text = text;
            // セル幅に収まらない値はツールチップで全文確認できるようにする
            label.tooltip = text;
            label.EnableInClassList("mv-cell--null", text == "null");
        }

        /// <summary> 絞り込み条件に合う行だけを抽出して表示を更新する </summary>
        private void ApplyFilter()
        {
            visibleRows.Clear();
            for (var row = 0; row < cellTable.Length; row++)
            {
                if (MatchesFilters(cellTable[row]))
                {
                    visibleRows.Add(row);
                }
            }
            ApplySort();
            UpdateCountLabel();
        }

        /// <summary> 行のセルがすべての有効な絞り込み条件に一致するか判定する </summary>
        private bool MatchesFilters(string[] cells)
        {
            var activeConditions = conditions.Where(condition => condition.IsActive).ToList();
            if (activeConditions.Count == 0)
            {
                return true;
            }
            return matchAnyCondition
                ? activeConditions.Any(condition => condition.Matches(cells))
                : activeConditions.All(condition => condition.Matches(cells));
        }

        /// <summary> ソート設定に従って表示行を並べ替える </summary>
        private void ApplySort()
        {
            var description = tableView.sortedColumns.FirstOrDefault();
            if (description == null)
            {
                visibleRows.Sort();
            }
            else
            {
                var columnIndex = Array.FindIndex(columns, field => field.Name == description.columnName);
                var sign = description.direction == SortDirection.Ascending ? 1 : -1;
                visibleRows.Sort((a, b) => sign * NaturalValueComparer.Compare(cellTable[a][columnIndex], cellTable[b][columnIndex]));
            }
            tableView.RefreshItems();
        }

        /// <summary> 表示件数のラベルを更新する </summary>
        private void UpdateCountLabel()
        {
            countLabel.text = $"{visibleRows.Count} / {cellTable.Length} 件";
        }

        /// <summary> プロジェクト内のDatabaseアセットからマスタ情報を収集する </summary>
        private static List<MasterInfo> CollectMasters()
        {
            var databaseTypes = new Dictionary<Type, Type>();
            foreach (var type in TypeCache.GetTypesDerivedFrom<MasterDatabaseBase>())
            {
                if (type.IsAbstract || type.IsGenericType)
                {
                    continue;
                }
                databaseTypes.Add(GetEntryType(type), type);
            }

            return MasterEntryTypes.Find()
                .Select(entryType => new MasterInfo
                {
                    EntryType = entryType,
                    DatabaseType = databaseTypes.GetValueOrDefault(entryType),
                })
                .ToList();
        }

        /// <summary> Databaseの型からエントリの型を取得する </summary>
        private static Type GetEntryType(Type databaseType)
        {
            var current = databaseType.BaseType;
            while (current != null)
            {
                if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(MasterDatabase<>))
                {
                    return current.GetGenericArguments()[0];
                }
                current = current.BaseType;
            }
            throw new InvalidOperationException($"{databaseType.Name} は MasterDatabase<T> を継承していません");
        }

        /// <summary> シリアライズ対象フィールドをカラムとして扱う(基底クラスのフィールドが先頭) </summary>
        private static FieldInfo[] GetSerializedFields(Type type)
        {
            var hierarchy = new List<Type>();
            for (var current = type; current != null && current != typeof(object); current = current.BaseType)
            {
                hierarchy.Insert(0, current);
            }

            var fields = new List<FieldInfo>();
            foreach (var current in hierarchy)
            {
                foreach (var field in current.GetFields(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if ((field.IsPublic && !Attribute.IsDefined(field, typeof(NonSerializedAttribute)))
                        || Attribute.IsDefined(field, typeof(SerializeField))
                        || Attribute.IsDefined(field, typeof(SerializeReference)))
                    {
                        fields.Add(field);
                    }
                }
            }
            return fields.ToArray();
        }

        /// <summary> 値をセル表示用の文字列に変換する </summary>
        private static string FormatValue(object value, int depth)
        {
            if (value == null)
            {
                return "null";
            }
            if (depth >= MaxFormatDepth)
            {
                return "...";
            }

            var type = value.GetType();
            if (type.IsPrimitive || type.IsEnum || value is string)
            {
                return value.ToString();
            }
            if (value is Array array)
            {
                var elements = array.Cast<object>().Select(element => FormatValue(element, depth + 1));
                return $"[{string.Join(", ", elements)}]";
            }

            var fields = GetSerializedFields(type)
                .Select(field => $"{field.Name}={FormatValue(field.GetValue(value), depth + 1)}");
            return $"{type.Name} {{{string.Join(", ", fields)}}}";
        }
    }
}
