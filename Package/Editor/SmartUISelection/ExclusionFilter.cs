using UnityEngine.UI;

namespace UnityCore.Editor.SmartUISelection
{
    /// <summary> 選択候補から除外するGraphicを判定するフィルター </summary>
    public static class ExclusionFilter
    {
        // ESC押下中に除外リストを一時無効化するためのフラグ
        public static bool TemporarilyDisabled;

        /// <summary> 除外対象のGraphicか判定する </summary>
        public static bool IsExcluded(Graphic graphic)
        {
            if (TemporarilyDisabled)
            {
                return false;
            }

            var settings = SmartUISelectionSettings.instance;
            var gameObject = graphic.gameObject;

            foreach (var name in settings.excludeNames)
            {
                if (!string.IsNullOrEmpty(name) && gameObject.name.Contains(name))
                {
                    return true;
                }
            }

            foreach (var tag in settings.excludeTags)
            {
                // CompareTagは未定義タグで例外になるため文字列比較にしている
                if (!string.IsNullOrEmpty(tag) && gameObject.tag == tag)
                {
                    return true;
                }
            }

            // graphic.canvasは最も近い親Canvasを返すため「直下のみ除外・サブCanvasは対象外」が成立する
            var canvas = graphic.canvas;
            if (canvas != null)
            {
                foreach (var canvasName in settings.excludeCanvasNames)
                {
                    if (!string.IsNullOrEmpty(canvasName) && canvas.name == canvasName)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
