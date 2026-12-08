using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace UnityCore.Editor.SmartUISelection
{
    /// <summary> スマート選択を一時的に使用するための押下キーの方式 </summary>
    public enum PushToUseMode
    {
        Disabled,
        HoldToActivate,
        HoldToDeactivate,
    }

    /// <summary> スマートUI選択の設定を保持するScriptableSingleton </summary>
    [FilePath("ProjectSettings/SmartUISelectionSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    public class SmartUISelectionSettings : ScriptableSingleton<SmartUISelectionSettings>
    {
        [Tooltip("スマート選択全体の有効/無効")]
        public bool enabled = true;

        [Tooltip("UIにヒットしなかった場合に背後の3D/2Dオブジェクトを選択する")]
        public bool clickThroughEnabled = true;

        [Tooltip("クリックスルー時にコライダー(Physics.Raycast)でも選択する")]
        public bool physicsRaycastEnabled = true;

        [Tooltip("Imageのスプライト実ピクセル(アルファ値)でヒット判定する")]
        public bool spriteAlphaHitTestEnabled;

        [Range(0f, 1f)]
        [Tooltip("この値未満のアルファはクリック透過する")]
        public float alphaThreshold = 0.05f;

        [Tooltip("SceneViewカメラが近づいたOverlay Canvasを自動非表示にする")]
        public bool autoHideEnabled;

        [Tooltip("自動非表示の距離しきい値(ワールド単位。OverlayのCanvasはピクセル=ワールド単位)")]
        public float autoHideDistance = 50f;

        public PushToUseMode pushToUseMode = PushToUseMode.Disabled;

        [Tooltip("Push-to-Useで押下判定するキー")]
        public KeyCode pushToUseKey = KeyCode.Space;

        [Tooltip("この文字列を名前に含む要素を選択対象から除外する(部分一致)")]
        public List<string> excludeNames = new();

        [Tooltip("このタグを持つ要素を選択対象から除外する")]
        public List<string> excludeTags = new();

        [Tooltip("このCanvas直下の要素を選択対象から除外する(サブCanvasは対象外)")]
        public List<string> excludeCanvasNames = new();

        public void Save() => Save(true);
    }
}
