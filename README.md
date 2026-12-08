# unity-core

複数の Unity プロジェクトで使う基盤機能のパッケージ。

| 機能 | 内容 | 名前空間 |
| --- | --- | --- |
| 共通基盤 | `SingletonBase` `SingletonMonoBehaviour` `Logger` | `UnityCore` |
| UI | `ScrollGrid` `ScrollGridItem` | `UnityCore.UI` |
| マスタ | `IMasterEntry` `MasterDatabase` `MasterTable`、コード生成、ビューア、JSON 解釈の部品、SerializeReference 配列の編集欄 | `UnityCore.Master` / `UnityCore.Editor.Master` |
| デバッグ | 実機用メニュー（左上ダブルタップ）、タップ可視化、オプション Window | `UnityCore.DebugTools` |
| スマート UI 選択 | `Tools/Smart UI Selection` | `UnityCore.Editor.SmartUISelection` |

## 導入

`Packages/manifest.json` の `dependencies` に追加する（非公開リポジトリなので Git の認証が必要）。

```json
"com.gitryotaguchi.unity-core": "https://github.com/GitRyoTaguchi/unity-core.git?path=/Package"
```

編集するときは、参照を一時的に `file:<このリポジトリの絶対パス>/Package` に切り替える。

`UnityEngine.Logger` と名前が重なるため、`UnityEngine` を using するファイルでは次の別名を使う。

```csharp
using Logger = UnityCore.Logger;
```

## マスタ

### 手順

1. `IMasterEntry` を実装するモデルを作る。
2. `Project Settings > UnityCore Master` で、JSON の場所、アセットの場所、生成コードの出力先と名前空間を指定する。
3. `UnityCore/Master/Generate Code` でコードを生成する。
4. `<型名>.json`（`{ "records": [...] }`）を置き、`UnityCore/Master/Import` で取り込む。
5. 実行時にマスタアセットを読み込み、`MasterManager.Instance.Load(...)` へ渡す。

アセットの読み込み方法（Addressables、Resources、直接参照など）は、このパッケージでは決めない。

### インポートのカスタム

`MasterImporter` を継承して override する。派生クラスは自動で使われる（プロジェクトに1つまで）。

| メソッド | 用途 |
| --- | --- |
| `ReadJson` | JSON の取得元やファイル名を変える |
| `Validate` | 検証を追加する（`base` を呼ぶと Id の重複確認が残る） |
| `OnDatabaseImported` | 取り込んだアセットを Addressables などへ登録する |

マスタごとの JSON の解釈を変える場合は、`MasterJsonImporter<TEntry>` を継承する。

```csharp
public sealed class MyMasterImporter : MasterImporter
{
    protected override void OnDatabaseImported(MasterDatabaseBase database, string assetPath)
    {
        // ラベルやアドレスの付け方はプロジェクトで決める
    }
}
```

## デバッグオプション

プロジェクト固有の項目は `DebugOptionRegistry.Register` で追加する。実行時とエディタの Window の両方に出すため、次の2つの属性を付けたメソッドから呼ぶ。

```csharp
#if UNITY_EDITOR
[UnityEditor.InitializeOnLoadMethod]
#endif
[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
private static void Register()
{
    DebugOptionRegistry.Register(PlayerInvincible);
}
```

パッケージを入れると、エディタと Development Build ではデバッグメニューが自動で生成される。
