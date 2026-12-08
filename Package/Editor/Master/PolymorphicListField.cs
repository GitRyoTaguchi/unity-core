using System;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnityCore.Editor.Master
{
    /// <summary>
    /// SerializeReference配列の編集UI。
    /// 型選択の入口だけ自作し、中身のフィールド描画はPropertyFieldに任せる。
    /// 候補型はTypeCacheで動的収集するため、基底型の実装を追加してもこのクラスは無改修で追随する
    /// </summary>
    public sealed class PolymorphicListField : VisualElement
    {
        private const string StyleSheetPath = "Packages/com.gitryotaguchi.unity-core/Editor/Master/PolymorphicListField.uss";

        private readonly Type baseType;
        private readonly VisualElement rowContainer;
        private SerializedProperty arrayProperty;

        /// <summary> baseTypeの実装を並べる編集欄を、見出しtitleで生成する </summary>
        public PolymorphicListField(Type baseType, string title)
        {
            this.baseType = baseType;
            styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>(StyleSheetPath));

            var header = new VisualElement();
            header.AddToClassList("poly-list-header");

            var titleLabel = new Label(title);
            titleLabel.AddToClassList("poly-list-title");
            header.Add(titleLabel);

            header.Add(new Button(() => ShowTypeMenu(AddElement)) { text = $"+ {title}を追加" });
            Add(header);

            rowContainer = new VisualElement();
            Add(rowContainer);
        }

        /// <summary> 編集対象のSerializedPropertyをバインドして一覧を構築する </summary>
        public void Bind(SerializedProperty property)
        {
            arrayProperty = property;
            Rebuild();
        }

        /// <summary> 要素の一覧を再構築する </summary>
        private void Rebuild()
        {
            rowContainer.Clear();
            for (var i = 0; i < arrayProperty.arraySize; i++)
            {
                rowContainer.Add(BuildRow(i));
            }
        }

        /// <summary> 要素1件分の行(種類変更・並べ替え・削除つき)を生成する </summary>
        private VisualElement BuildRow(int index)
        {
            var elementProperty = arrayProperty.GetArrayElementAtIndex(index);

            var displayName = GetDisplayName(elementProperty);

            var box = new Box();
            box.AddToClassList("poly-list-item");
            // 種別ごとに色帯を変え、並んだ要素を一目で見分けられるようにする
            box.style.borderLeftColor = GetAccentColor(displayName);

            var toolbar = new VisualElement();
            toolbar.AddToClassList("poly-list-toolbar");

            var typeLabel = new Label(displayName);
            typeLabel.AddToClassList("poly-list-type");
            toolbar.Add(typeLabel);

            toolbar.Add(new Button(() => MoveElement(index, -1)) { text = "↑" });
            toolbar.Add(new Button(() => MoveElement(index, 1)) { text = "↓" });
            toolbar.Add(new Button(() => ShowTypeMenu(type => ReplaceElement(index, type)))
            {
                text = "型変更",
                tooltip = "型を変更すると現在のパラメータは失われます",
            });
            toolbar.Add(new Button(() => RemoveElement(index)) { text = "×" });
            box.Add(toolbar);

            box.Add(new PropertyField(elementProperty, string.Empty));

            return box;
        }

        /// <summary> 要素の表示名を返す </summary>
        private static string GetDisplayName(SerializedProperty elementProperty)
        {
            var typeName = elementProperty.managedReferenceFullTypename;
            var shortName = typeName.Substring(typeName.LastIndexOf('.') + 1);
            return string.IsNullOrEmpty(shortName) ? "(未設定)" : shortName;
        }

        /// <summary> 要素の型ごとのアクセント色を返す </summary>
        private static Color GetAccentColor(string typeName)
        {
            // string.GetHashCode()は実行ごとに値が変わりうるため、安定する自前の合計で色相を決める
            var hue = typeName.Sum(character => character) * 37 % 360 / 360f;
            return Color.HSVToRGB(hue, 0.55f, 0.85f);
        }

        /// <summary> 要素の型選択メニューを表示し、選ばれた型を通知する </summary>
        private void ShowTypeMenu(Action<Type> onSelected)
        {
            var menu = new GenericMenu();
            foreach (var type in GetCandidateTypes())
            {
                var capturedType = type;
                menu.AddItem(new GUIContent(type.Name), false, () => onSelected(capturedType));
            }
            menu.ShowAsContext();
        }

        /// <summary> 指定した型の要素を末尾に追加する </summary>
        private void AddElement(Type type)
        {
            arrayProperty.arraySize++;
            var element = arrayProperty.GetArrayElementAtIndex(arrayProperty.arraySize - 1);
            element.managedReferenceValue = Activator.CreateInstance(type);
            Apply();
        }

        /// <summary> 指定インデックスの要素を別の型に差し替える </summary>
        private void ReplaceElement(int index, Type type)
        {
            var element = arrayProperty.GetArrayElementAtIndex(index);
            element.managedReferenceValue = Activator.CreateInstance(type);
            Apply();
        }

        /// <summary> 指定インデックスの要素を削除する </summary>
        private void RemoveElement(int index)
        {
            arrayProperty.DeleteArrayElementAtIndex(index);
            Apply();
        }

        /// <summary> 指定インデックスの要素を前後に移動する </summary>
        private void MoveElement(int index, int offset)
        {
            var target = index + offset;
            if (target < 0 || target >= arrayProperty.arraySize)
            {
                return;
            }
            arrayProperty.MoveArrayElement(index, target);
            Apply();
        }

        /// <summary> 変更をSerializedObjectへ適用して一覧を再構築する </summary>
        private void Apply()
        {
            arrayProperty.serializedObject.ApplyModifiedProperties();
            Rebuild();
        }

        /// <summary> 基底型の実装をTypeCacheから動的収集する。引数なしコンストラクタがない型は除く </summary>
        private Type[] GetCandidateTypes()
        {
            return TypeCache.GetTypesDerivedFrom(baseType)
                .Where(type => !type.IsAbstract && !type.IsInterface && type.GetConstructor(Type.EmptyTypes) != null)
                .OrderBy(type => type.Name)
                .ToArray();
        }
    }
}
