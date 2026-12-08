using UnityEngine;
using UnityEngine.UI;

namespace UnityCore.Editor.SmartUISelection
{
    /// <summary> スプライトのアルファ値でクリック当たり判定を行うテスター </summary>
    public static class SpriteAlphaHitTester
    {
        static bool warnedUnreadableTexture;

        /// <summary>
        /// RectTransformローカル座標のクリック位置がスプライトの不透明ピクセル上かを判定する。
        /// 判定不能な場合は矩形判定にフォールバックするためtrueを返す。
        /// </summary>
        public static bool IsOpaqueAt(Image image, Vector2 localPoint, float alphaThreshold)
        {
            var sprite = image.sprite;

            // Simple以外(Sliced/Tiled等)はUV変換が複雑なため矩形判定にフォールバック
            if (sprite == null || image.type != Image.Type.Simple || image.preserveAspect)
            {
                return true;
            }

            // TightパッキングされたスプライトはtextureRectが取得できない
            if (sprite.packed && sprite.packingMode == SpritePackingMode.Tight)
            {
                return true;
            }

            if (!sprite.texture.isReadable)
            {
                if (!warnedUnreadableTexture)
                {
                    Debug.Log($"[SmartUISelection] テクスチャ '{sprite.texture.name}' はRead/Write無効のためアルファヒットテストをスキップします(この警告は初回のみ表示)");
                    warnedUnreadableTexture = true;
                }
                return true;
            }

            var rect = image.rectTransform.rect;
            var normalizedX = (localPoint.x - rect.x) / rect.width;
            var normalizedY = (localPoint.y - rect.y) / rect.height;

            var textureRect = sprite.textureRect;
            var pixelX = Mathf.FloorToInt(textureRect.x + normalizedX * textureRect.width);
            var pixelY = Mathf.FloorToInt(textureRect.y + normalizedY * textureRect.height);
            return sprite.texture.GetPixel(pixelX, pixelY).a >= alphaThreshold;
        }
    }
}
