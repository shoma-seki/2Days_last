using UnityEditor;

namespace HammerGame.Integration.Editor
{
    internal abstract class JapaneseIntegrationHelpEditor : UnityEditor.Editor
    {
        protected abstract string HelpText { get; }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox(HelpText, MessageType.Info);
            EditorGUILayout.Space(4f);
            DrawDefaultInspector();
        }
    }

    [CustomEditor(typeof(TitleSceneController))]
    internal sealed class TitleSceneControllerEditor : JapaneseIntegrationHelpEditor
    { protected override string HelpText => "タイトルでハンマー投擲を検知し、ゲームシーンへ遷移します。"; }

    [CustomEditor(typeof(GameSceneFlowController))]
    internal sealed class GameSceneFlowControllerEditor : JapaneseIntegrationHelpEditor
    { protected override string HelpText => "全ステージ完了時にフェードしてクリアシーンへ遷移します。"; }

    [CustomEditor(typeof(ClearSceneController))]
    internal sealed class ClearSceneControllerEditor : JapaneseIntegrationHelpEditor
    { protected override string HelpText => "撃破数を表示し、入力を受けるとタイトルシーンへ戻ります。"; }

    [CustomEditor(typeof(SceneFadeController))]
    internal sealed class SceneFadeControllerEditor : JapaneseIntegrationHelpEditor
    { protected override string HelpText => "シーン遷移時のフェードイン・フェードアウトを制御します。"; }

    [CustomEditor(typeof(IntegrationFlowBridge))]
    internal sealed class IntegrationFlowBridgeEditor : JapaneseIntegrationHelpEditor
    { protected override string HelpText => "ステージ進行・再スタート・死亡をキーボードで確認するための開発用コンポーネントです。"; }
}
