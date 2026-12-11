# マスタ

ゲームの定義データ（カード、敵など）を JSON で管理し、ScriptableObject に変換して使う仕組み。
JSON が元データで、ScriptableObject はそこから作る実行用の生成物。

- 実行時: `UnityCore.Master`
- エディタ: `UnityCore.Editor.Master`（[Editor/Master](../../Editor/Master)）

[← リポジトリの README](../../../README.md)

## 使い方

1. マスタ 1 件分のモデルを作る。

   ```csharp
   [Serializable]
   public class ItemModel : IMasterEntry
   {
       [SerializeField] private int id;
       [SerializeField] private string name;

       public int Id => id;
       public string Name => name;
   }
   ```

2. `Project Settings > UnityCore Master` で入出力先を指定する。

   | 項目 | 既定値 |
   | --- | --- |
   | マスタJSONの場所 | `Assets/MasterJson` |
   | マスタアセットの場所 | `Assets/MasterData` |
   | 生成コードの出力先 | `Assets/Scripts/Generated/Master` |
   | 生成コードの名前空間 | `Generated` |

3. `UnityCore/Master/Generate Code` を実行する（`ItemModelDatabase` が生成される）。
4. JSON の場所に `ItemModel.json` を置き、`UnityCore/Master/Import` を実行する。

   ```json
   { "records": [ { "id": 1, "name": "薬草" } ] }
   ```

5. 実行時にマスタアセットを読み込んで渡し、Id で引く。

   ```csharp
   MasterManager.Instance.Load(databases); // IEnumerable<MasterDatabaseBase>

   var item = MasterManager.Instance.Get<ItemModel>().Find(1);
   ```

   アセットの読み込み方法（Addressables、Resources、直接参照など）は、このパッケージでは決めない。

## ビューア

`UnityCore/Master/Viewer` で、取り込んだマスタを表形式で確認する。キーワード検索、列ごとの絞り込み、並べ替えができる。

![マスタビューア](Documentation~/master-viewer.png)

## インポートのカスタム

Editor 用のアセンブリで `MasterImporter` を継承して override する。派生クラスは自動で使われる（プロジェクトに 1 つまで）。

| メソッド | 用途 |
| --- | --- |
| `ReadJson` | JSON の取得元やファイル名を変える |
| `Validate` | 検証を追加する（`base` を呼ぶと Id の重複確認が残る） |
| `OnDatabaseImported` | 取り込んだアセットを Addressables などへ登録する |

```csharp
public sealed class MyMasterImporter : MasterImporter
{
    protected override void OnDatabaseImported(MasterDatabaseBase database, string assetPath)
    {
        // ラベルやアドレスの付け方はプロジェクトで決める
    }
}
```

## 特殊な JSON を扱う

| 部品 | 用途 |
| --- | --- |
| `MasterJsonImporter<TEntry>` | 継承すると、そのマスタだけ JSON の解釈を変えられる（自動で使われる） |
| `PolymorphicJsonConverter<TBase, TTypeEnum>` | 種別の番号に応じて、別々のクラスとして読み書きする |
| `PolymorphicListField` | `SerializeReference` の配列を編集する UI 部品 |
