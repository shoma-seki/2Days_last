using HammerGame.Camera.Follow;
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
}
