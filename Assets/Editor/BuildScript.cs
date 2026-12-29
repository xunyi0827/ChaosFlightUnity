using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using ChaosFlight;
using System.Collections.Generic;
using System.IO;

namespace ChaosFlight.Editor
{
    public static class BuildScript
    {
        [MenuItem("ChaosFlight/Setup Project")]
        public static void SetupProject()
        {
            CreatePlayerPrefab();
            CreateGameStatePrefab();
            CreateMainScene();

            PlayerSettings.companyName = "sen";
            PlayerSettings.productName = "胡闹客舱";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.sen.chaosflightunity");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

            AssetDatabase.SaveAssets();
            Debug.Log("Project Setup Complete");
        }

        [MenuItem("ChaosFlight/Build Android")]
        public static void BuildAndroid()
        {
            SetupProject();
            string buildPath = "Builds/ChaosFlight.apk";
            if (!Directory.Exists("Builds")) Directory.CreateDirectory("Builds");

            BuildPlayerOptions opt = new BuildPlayerOptions();
            opt.scenes = new[] { "Assets/Scenes/Main.unity" };
            opt.locationPathName = buildPath;
            opt.target = BuildTarget.Android;
            opt.options = BuildOptions.None;

            var report = BuildPipeline.BuildPlayer(opt);
            Debug.Log($"Build Result: {report.summary.result}");
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception("Build Failed");
        }

        private static void CreatePlayerPrefab()
        {
            var go = new GameObject("Player");
            
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(go.transform);
            body.transform.localPosition = new Vector3(0, 1, 0);
            
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.transform.SetParent(go.transform);
            head.transform.localPosition = new Vector3(0, 1.8f, 0.2f);
            head.transform.localScale = Vector3.one * 0.5f;

            var hat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hat.transform.SetParent(go.transform);
            hat.transform.localPosition = new Vector3(0, 2.1f, 0.2f);
            hat.transform.localScale = new Vector3(0.6f, 0.1f, 0.6f);
            hat.GetComponent<Renderer>().material.color = Color.black;

            go.AddComponent<CharacterController>();
            go.AddComponent<NetworkObject>();
            go.AddComponent<ClientNetworkTransform>();
            go.AddComponent<PlayerController>();

            if (!Directory.Exists("Assets/Resources")) Directory.CreateDirectory("Assets/Resources");
            PrefabUtility.SaveAsPrefabAsset(go, "Assets/Resources/Player.prefab");
            Object.DestroyImmediate(go);
        }

        private static void CreateGameStatePrefab()
        {
            var go = new GameObject("GameState");
            go.AddComponent<NetworkObject>();
            go.AddComponent<GameState>();
            PrefabUtility.SaveAsPrefabAsset(go, "Assets/Resources/GameState.prefab");
            Object.DestroyImmediate(go);
        }

        private static void CreateMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            
            var bootGo = new GameObject("Bootstrap");
            bootGo.AddComponent<Bootstrap>();

            var nmGo = new GameObject("NetworkManager");
            var nm = nmGo.AddComponent<NetworkManager>();
            var utp = nmGo.AddComponent<UnityTransport>();
            utp.ConnectionData.Port = 7777;
            nm.NetworkConfig.NetworkTransport = utp;
            
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Player.prefab");
            var gameStatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/GameState.prefab");

            nm.NetworkConfig.PlayerPrefab = playerPrefab;
            nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = playerPrefab });
            nm.NetworkConfig.Prefabs.Add(new NetworkPrefab { Prefab = gameStatePrefab });
            nm.NetworkConfig.EnableSceneManagement = false;
            nm.NetworkConfig.TickRate = 30;

            if (!Directory.Exists("Assets/Scenes")) Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");

            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            bool found = false;
            foreach (var s in scenes) if (s.path == "Assets/Scenes/Main.unity") found = true;
            if (!found)
            {
                scenes.Add(new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}
