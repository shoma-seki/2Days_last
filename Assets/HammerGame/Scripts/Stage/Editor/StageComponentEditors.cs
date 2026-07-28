using HammerGame.Core.Flow;
using HammerGame.Stage.Enemies;
using UnityEditor;

namespace HammerGame.Stage.Editor
{
    internal abstract class JapaneseStageHelpEditor : UnityEditor.Editor
    {
        protected abstract string HelpText { get; }

        public override void OnInspectorGUI()
        {
            EditorGUILayout.HelpBox(HelpText, MessageType.Info);
            EditorGUILayout.Space(4f);
            DrawDefaultInspector();
        }
    }

    [CustomEditor(typeof(StageDefinition))]
    internal sealed class StageDefinitionEditor : JapaneseStageHelpEditor
    { protected override string HelpText => "1ステージ分のID、Content Prefab、代替スポーン位置を定義するアセットです。"; }

    [CustomEditor(typeof(StageSequence))]
    internal sealed class StageSequenceEditor : JapaneseStageHelpEditor
    { protected override string HelpText => "Stage Definitionをゲームで進行する順番に並べるアセットです。"; }

    [CustomEditor(typeof(StageRuntimeState))]
    internal sealed class StageRuntimeStateEditor : JapaneseStageHelpEditor
    { protected override string HelpText => "現在のステージIDをPlayerやStage間で共有する実行時状態アセットです。"; }

    [CustomEditor(typeof(StageLayoutAnchors))]
    internal sealed class StageLayoutAnchorsEditor : JapaneseStageHelpEditor
    { protected override string HelpText => "ステージのワールド原点に合わせるアンカー、Player開始位置、ボス向け投擲エリアを指定します。"; }

    [CustomEditor(typeof(StageProgressionController))]
    internal sealed class StageProgressionControllerEditor : JapaneseStageHelpEditor
    { protected override string HelpText => "ステージPrefabの生成・破棄、Player配置、敵撃破後の進行、死亡時の再読み込みを管理します。"; }

    [CustomEditor(typeof(StageProgressGate))]
    internal sealed class StageProgressGateEditor : JapaneseStageHelpEditor
    { protected override string HelpText => "次のステージへ進める状態かを管理します。通常は全敵撃破後に許可されます。"; }

    [CustomEditor(typeof(BossThrowAimBridge))]
    internal sealed class BossThrowAimBridgeEditor : JapaneseStageHelpEditor
    { protected override string HelpText => "指定エリア内から投げたハンマーをボス方向へ補正し、専用イベントを発行します。"; }

    [CustomEditor(typeof(BossHealthReceiver))]
    internal sealed class BossHealthReceiverEditor : JapaneseStageHelpEditor
    { protected override string HelpText => "ボスHPと、ハンマーの投擲距離に応じたダメージを管理します。"; }

    [CustomEditor(typeof(BossHealthDisplay))]
    internal sealed class BossHealthDisplayEditor : JapaneseStageHelpEditor
    { protected override string HelpText => "ボスHPを数値と即時・遅延の2本のゲージで表示します。"; }

    [CustomEditor(typeof(ThrowDistanceDisplay))]
    internal sealed class ThrowDistanceDisplayEditor : JapaneseStageHelpEditor
    { protected override string HelpText => "ハンマーの投擲距離をHUDのTextへ表示します。"; }

    [CustomEditor(typeof(EnemyBrain2D))]
    internal sealed class EnemyBrain2DEditor : JapaneseStageHelpEditor
    { protected override string HelpText => "Playerの検出、追跡、障害物回避と「歩く→狙う→攻撃」の状態・画像切り替えを制御します。"; }

    [CustomEditor(typeof(EnemyHealthReceiver))]
    internal sealed class EnemyHealthReceiverEditor : JapaneseStageHelpEditor
    { protected override string HelpText => "通常敵のHP、撃破状態、撃破時イベントを管理します。"; }

    [CustomEditor(typeof(EnemyMeleeAttack2D))]
    internal sealed class EnemyMeleeAttack2DEditor : JapaneseStageHelpEditor
    { protected override string HelpText => "敵の正面に矩形の近接攻撃判定を発生させます。"; }

    [CustomEditor(typeof(EnemyProjectileAttack2D))]
    internal sealed class EnemyProjectileAttack2DEditor : JapaneseStageHelpEditor
    { protected override string HelpText => "Player方向へ敵弾Prefabを生成して発射します。"; }

    [CustomEditor(typeof(EnemyProjectile2D))]
    internal sealed class EnemyProjectile2DEditor : JapaneseStageHelpEditor
    { protected override string HelpText => "敵弾の移動、Playerへのダメージ、衝突・時間経過による消滅を管理します。"; }
}
