using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HammerGame.Integration.Editor
{
    [InitializeOnLoad]
    internal static class SceneFlowAutoBuilder
    {
        private const string MarkerPath = "Assets/HammerGame/Data/Integration/SceneFlow.completed.txt";

        static SceneFlowAutoBuilder()
        {
            EditorApplication.delayCall += TryBuild;
        }

        private static void TryBuild()
        {
            if (File.Exists(MarkerPath))
            {
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.delayCall += TryBuild;
                return;
            }

            if (Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            {
                Debug.LogWarning("Scene flow build is waiting for open scenes to be saved.");
                return;
            }

            HammerGameIntegrationBuilder.RebuildFromMenu();
        }
    }
}
