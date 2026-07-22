using System.IO;
using HammerGame.Camera.Follow;
using HammerGame.Camera.Prediction;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;

namespace HammerGame.Camera.Editor
{
    public static class CameraRigPrefabBuilder
    {
        private const string PrefabFolder = "Assets/HammerGame/Prefabs/Camera";
        private const string PrefabPath = PrefabFolder + "/HammerCameraRig.prefab";

        [MenuItem("Hammer Game/Camera/Create Camera Rig Prefab")]
        public static void CreateCameraRigPrefab()
        {
            Directory.CreateDirectory(PrefabFolder);
            AssetDatabase.Refresh();

            var root = new GameObject("HammerCameraRig");
            try
            {
                root.AddComponent<CinemachineImpulseSource>();
                root.AddComponent<CameraRig2D>();

                var cameraObject = new GameObject("Camera");
                cameraObject.transform.SetParent(root.transform, false);
                cameraObject.transform.localPosition = new Vector3(0f, 0f, -10f);
                var camera = cameraObject.AddComponent<UnityEngine.Camera>();
                camera.orthographic = true;
                cameraObject.AddComponent<CinemachineExternalImpulseListener>();
                cameraObject.AddComponent<AudioListener>();

                var crosshair = new GameObject("LandingCrosshair");
                crosshair.transform.SetParent(root.transform, false);
                var crosshairRenderer = crosshair.AddComponent<SpriteRenderer>();
                crosshairRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
                crosshair.AddComponent<LandingCrosshair2D>();

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                Debug.Log($"Created camera rig prefab at {PrefabPath}");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
