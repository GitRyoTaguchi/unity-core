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

プロジェクト側で用意するもの:

- `IMasterEntry` を実装するモデル
- JSON を読み込んで `MasterDatabaseBase.SetEntriesForImport` へ渡すインポータ
- 実行時に `MasterDatabaseBase` を読み込み、`CreateMaster()` で保持する管理クラス

読み込みとインポートは Addressables などの方式に依存するため、このパッケージには含めていない。

出力先は `Project Settings > UnityCore Master` で設定する。コードは `UnityCore/Master/Generate Code` で生成する。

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
