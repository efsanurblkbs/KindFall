using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Video;
using KindFall.UI;

namespace KindFall.Editor
{
    /// <summary>
    /// Giriş sinematiği sahnesini (IntroScene.unity) VideoPlayer ile kuran Editor aracı.
    /// </summary>
    [InitializeOnLoad]
    public static class IntroSceneBuilder
    {
        private const string IntroScenePath = "Assets/Scenes/IntroScene.unity";
        private const string VideoPath = "Assets/Video/IntroCutscene.mp4";

        static IntroSceneBuilder()
        {
            EditorApplication.delayCall += EnsureIntroSceneOnce;
        }

        private static void EnsureIntroSceneOnce()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(IntroScenePath)) return;
            if (!File.Exists(VideoPath)) return;

            CreateAndOpenIntroScene(promptToSave: false);
        }

        [MenuItem("KindFall/Create & Open Intro Scene")]
        public static void CreateAndOpenMenu()
        {
            CreateAndOpenIntroScene(promptToSave: true);
        }

        private static void CreateAndOpenIntroScene(bool promptToSave)
        {
            Scene active = SceneManager.GetActiveScene();
            if (!promptToSave && active.isDirty) return;
            if (promptToSave && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            VideoClip clip = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoPath);
            if (clip == null)
            {
                AssetDatabase.ImportAsset(VideoPath, ImportAssetOptions.ForceUpdate);
                clip = AssetDatabase.LoadAssetAtPath<VideoClip>(VideoPath);
            }

            Scene introScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Siyah Arka Planlı Ana Kamera
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camObj.AddComponent<AudioListener>();

            // 2. VideoPlayer + IntroCutsceneController
            GameObject playerObj = new GameObject("IntroVideoPlayer");
            VideoPlayer vp = playerObj.AddComponent<VideoPlayer>();
            vp.playOnAwake = false;
            vp.isLooping = false;
            vp.renderMode = VideoRenderMode.CameraNearPlane;
            vp.targetCamera = cam;
            vp.aspectRatio = VideoAspectRatio.FitInside;
            vp.audioOutputMode = VideoAudioOutputMode.Direct;
            vp.clip = clip;

            IntroCutsceneController ctrl = playerObj.AddComponent<IntroCutsceneController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("nextSceneName").stringValue = "MainMenu";
            Sprite plaque = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/MenuButton_Normal.png");
            if (plaque != null) so.FindProperty("skipButtonSprite").objectReferenceValue = plaque;
            so.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(IntroScenePath)!);
            EditorSceneManager.SaveScene(introScene, IntroScenePath);

            EnsureSceneInBuildSettings(IntroScenePath, insertAtStart: true);
            AssetDatabase.Refresh();

            Debug.Log($"[KindFall] Giriş sinematiği sahnesi oluşturuldu ve açıldı: {IntroScenePath}");
        }

        public static void EnsureSceneInBuildSettings(string scenePath, bool insertAtStart = false)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (EditorBuildSettingsScene s in scenes)
            {
                if (s.path == scenePath) return;
            }

            EditorBuildSettingsScene entry = new EditorBuildSettingsScene(scenePath, true);
            if (insertAtStart)
            {
                scenes.Insert(0, entry);
            }
            else
            {
                scenes.Add(entry);
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
