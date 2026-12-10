# Smart UI Selection

Scene ビューで UI をクリックしたとき、見た目の手前にある要素を選択できるようにする Editor ツール。
パッケージを入れると有効になる。

[← リポジトリの README](../../../README.md)

## できること

| 操作 | 動き |
| --- | --- |
| クリック | 手前の UI 要素を選択する。透明な要素は対象外 |
| 同じ場所を続けてクリック | 奥の要素へ順に切り替える |
| Shift / Ctrl を押してクリック | 選択に追加・解除する |
| UI の背後をクリック | 背後の 3D / 2D オブジェクトも選択できる |
| ESC を押しながらクリック | 除外リストを一時的に無効にする |

## メニュー

| メニュー | 内容 |
| --- | --- |
| `Tools/Smart UI Selection/Enabled` | 有効 / 無効の切り替え |
| `Tools/Smart UI Selection/Turn Auto Hide On` | Scene ビューのカメラが近づいた Overlay Canvas を自動で隠す |
| `Tools/Smart UI Selection/Settings...` | 設定画面（`Project Settings`）を開く |

## 主な設定

| 設定 | 内容 |
| --- | --- |
| スプライトのアルファ判定 | 画像の透明な部分をクリックが通り抜ける |
| クリックスルー | UI の背後のオブジェクトを選択する |
| Push-to-Use | 指定キーを押している間だけ有効（または無効）にする |
| 除外リスト | 名前、タグ、Canvas 名で選択対象から外す |

設定は `ProjectSettings/SmartUISelectionSettings.asset` に保存される。
