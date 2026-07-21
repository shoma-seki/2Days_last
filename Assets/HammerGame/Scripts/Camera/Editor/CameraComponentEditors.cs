using HammerGame.Camera.Follow;
using HammerGame.Camera.Prediction;
using UnityEditor;

namespace HammerGame.Camera.Editor
{
    internal abstract class JapaneseCameraHelpEditor : UnityEditor.Editor
    {
        protected abstract string HelpText { get; }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox(HelpText, MessageType.Info);
            EditorGUILayout.Space(4f);
            DrawDefaultInspector();
        }
    }

    [CustomEditor(typeof(CameraRig2D))]
    internal sealed class CameraRig2DEditor : JapaneseCameraHelpEditor
    {
        protected override string HelpText => "Playerを滑らかに追従し、ボス向けハンマー投擲中は追従対象をハンマーへ切り替えます。";
    }

    [CustomEditor(typeof(LandingCrosshair2D))]
    internal sealed class LandingCrosshair2DEditor : JapaneseCameraHelpEditor
    {
        protected override string HelpText => "ボス向け投擲の予想着地点を計算し、照準マーカーを表示します。";
    }
}
