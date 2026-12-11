# ScrollGrid

大量の項目を表示するためのスクロール Grid。画面に見える分だけを生成し、スクロールで外れたものを使い回す。
`ScrollRect` の派生クラス。名前空間は `UnityCore.UI`。

[← リポジトリの README](../../../README.md)

## 使い方

1. 項目 1 件分の表示クラスを作る。

   ```csharp
   public class ItemCell : ScrollGridItem<ItemViewData>
   {
       [SerializeField] private Text label;

       protected override void SetView(ItemViewData viewData)
       {
           label.text = viewData.Name;
       }
   }
   ```

2. そのクラスを付けた Prefab を作る。Prefab の大きさがセルの大きさになる。
3. `ScrollRect` の代わりに `ScrollGrid` を付けて、`content`、`viewport`、`itemPrefab` を設定する。
4. データを渡す。

   ```csharp
   scrollGrid.SetItems(viewDataList); // List や配列
   ```

## Inspector の項目

| 項目 | 内容 |
| --- | --- |
| `itemPrefab` | 使い回す Prefab |
| `direction` | スクロール方向（縦 / 横） |
| `spacing` / `padding` | セルの間隔と内側の余白 |
| `bufferLineCount` | 画面の前後に余分に用意する行（列）数 |

**今はこれらの項目が通常の Inspector に表示されない。** `ScrollRect` の Inspector が派生クラスにも使われるため。
設定するときは、Inspector 右上のメニューから `Debug` に切り替える。

## 操作

| メソッド | 内容 |
| --- | --- |
| `SetItems(list)` | 表示するデータを設定して作り直す |
| `RefreshAllItems()` | 表示中の項目を再反映する（件数が変わらないとき） |
| `RefreshItem(index)` | 指定の 1 件を再反映する |
| `ScrollToIndex(index)` | 指定の項目が先頭に来る位置へ移動する |
| `GetActiveItem(index)` | 表示中ならその項目を返す。非表示なら `null` |

## 注意

- `content` に `LayoutGroup` や `ContentSizeFitter` を付けない（サイズの計算が崩れる）。
- Prefab のアンカーは stretch にしない（セルの大きさが決まらない）。
