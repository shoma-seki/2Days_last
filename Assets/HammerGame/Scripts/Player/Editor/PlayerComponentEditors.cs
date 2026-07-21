using UnityEditor;

namespace HammerGame.Player.Editor
{
    internal abstract class JapaneseHelpEditor : UnityEditor.Editor
    {
        protected abstract string HelpText { get; }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox(HelpText, MessageType.Info);
            EditorGUILayout.Space(4f);
            DrawDefaultInspector();
        }
    }

    [CustomEditor(typeof(PlayerMovement2D))]
    internal sealed class PlayerMovement2DEditor : JapaneseHelpEditor
    {
        protected override string HelpText =>
            "プレイヤーの移動を制御します。Move Actionが未設定の場合はWASDキーが使用されます。";
    }

    [CustomEditor(typeof(HammerOrbitThrowController))]
    internal sealed class HammerOrbitThrowControllerEditor : JapaneseHelpEditor
    {
        protected override string HelpText =>
            "ハンマーの周回、投擲、飛距離、着弾ダメージ、帰還をまとめて制御します。参照欄はPrefabで接続済みのため、通常は回転・投擲・ダメージ設定だけを調整してください。";
    }

    [CustomEditor(typeof(PlayerLifeRespawnBridge))]
    internal sealed class PlayerLifeRespawnBridgeEditor : JapaneseHelpEditor
    {
        protected override string HelpText =>
            "プレイヤーの死亡を検知し、現在のステージに対するリスポーン要求を送ります。実際のスポーン位置はステージPrefab内のPlayerStartで決まります。";
    }

    [CustomEditor(typeof(HammerContactRelay))]
    internal sealed class HammerContactRelayEditor : JapaneseHelpEditor
    {
        protected override string HelpText =>
            "ハンマーまたは紐の接触をPlayerへ中継する内部コンポーネントです。Prefabの構造を変更しない限り設定変更は不要です。";
    }
}
