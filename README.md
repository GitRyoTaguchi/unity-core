# unity-core

複数の Unity プロジェクトで使う基盤機能のパッケージ（`com.gitryotaguchi.unity-core`）。

## ツール一覧

名前を押すと、役割と使い方の説明が開く。

### ゲームで使うもの

| ツール | できること | 名前空間 |
| --- | --- | --- |
| [シングルトン](Package/Runtime/Common/README.md) | 1 つだけ存在するクラスを作る基底クラス | `UnityCore` |
| [Logger](Package/Runtime/Logger/README.md) | エディタでだけ出力するログ | `UnityCore` |
| [ScrollGrid](Package/Runtime/UI/README.md) | 項目を使い回すスクロール Grid | `UnityCore.UI` |
| [マスタ](Package/Runtime/Master/README.md) | JSON の定義データを ScriptableObject にして使う | `UnityCore.Master` |
| [デバッグ機能](Package/Runtime/DebugTools/README.md) | 実機用のデバッグメニュー（フォルダ分け・検索・トグル/スライダー/ドロップダウン/入力/ボタン）、タップ可視化 | `UnityCore.DebugTools` |

### エディタで使うもの

| ツール | できること |
| --- | --- |
| [Smart UI Selection](Package/Editor/SmartUISelection/README.md) | Scene ビューで手前の UI を正しく選択する |

マスタのコード生成・インポート・ビューアと、デバッグオプションの Window は、上の各ツールの説明にまとめている。

## 導入

`Packages/manifest.json` の `dependencies` に追加する（非公開リポジトリなので Git の認証が必要）。

```json
"com.gitryotaguchi.unity-core": "https://github.com/GitRyoTaguchi/unity-core.git?path=/Package"
```
