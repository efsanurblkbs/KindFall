using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using KindFall.CameraSystem;
using KindFall.Mechanics.Puzzle;
using KindFall.World.Puzzles;

namespace KindFall.Editor
{
    /// <summary>
    /// LevelExit & DungeonTorch prefab'larını ve gerçek oyun bölümlerini (Level_01, Level_02) kuran Editor aracı.
    /// </summary>
    public static class LevelBuilder
    {
        private const string CoopScenePath = "Assets/Scenes/CoopTestScene.unity";
        private const string Level1Path = "Assets/Scenes/Level_01.unity";
        private const string PortalSpritePath = "Assets/Art/Props/LevelExitPortal.png";
        private const string PlateSpritePath = "Assets/Art/Props/PressurePlate_Carved.png";
        private const string SideGateSpritePath = "Assets/Art/Props/SideDungeonGate.png";
        private const string CastleArchSpritePath = "Assets/Art/Environment/CastleTransitionArch.png";
        private const string OutdoorBgSpritePath = "Assets/Art/Environment/OutdoorCastleBackground.png";
        private const string OutdoorGroundSpritePath = "Assets/Art/Environment/OutdoorGroundTile.png";
        private const string DungeonBgSpritePath = "Assets/Art/Environment/DungeonBackground.png";
        private const string DungeonGroundSpritePath = "Assets/Art/Environment/DungeonGroundTile.png";
        private const string WallPillarSpritePath = "Assets/Art/Environment/DungeonWallPillar.png";
        private const string TorchSheetPath = "Assets/Art/Props/DungeonTorch_Sheet.png";
        private const string TorchAnimPath = "Assets/Art/Props/DungeonTorch.anim";
        private const string TorchCtrlPath = "Assets/Art/Props/DungeonTorch_Controller.controller";
        private const string LevelExitPrefabPath = "Assets/Prefabs/World/LevelExit.prefab";
        private const string TorchPrefabPath = "Assets/Prefabs/World/DungeonTorch.prefab";

        [MenuItem("KindFall/Build & Open Level_01 (Saray Zindanları)")]
        public static void BuildAndOpenLevel1Menu()
        {
            BuildLevel1(promptToSave: true);
        }

        public static void BuildLevel1(bool promptToSave)
        {
            if (!File.Exists(CoopScenePath))
            {
                Debug.LogError("[LevelBuilder] Assets/Scenes/CoopTestScene.unity bulunamadı!");
                return;
            }

            if (promptToSave && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Sprite outdoorBgSprite = ConfigureSingleSprite(OutdoorBgSpritePath, 32f, fullRect: true);
            Sprite outdoorGroundSprite = ConfigureSingleSprite(OutdoorGroundSpritePath, 64f, fullRect: true);
            Sprite dungeonBgSprite = ConfigureSingleSprite(DungeonBgSpritePath, 32f, fullRect: true);
            Sprite dungeonGroundSprite = ConfigureSingleSprite(DungeonGroundSpritePath, 64f, fullRect: true);
            Sprite wallPillarSprite = ConfigureSingleSprite(WallPillarSpritePath, 64f, fullRect: false);
            Sprite castleArchSprite = ConfigureSingleSprite(CastleArchSpritePath, 32f, fullRect: false);
            Sprite plateSprite = ConfigureSingleSprite(PlateSpritePath, 64f, fullRect: false);
            Sprite sideGateSprite = ConfigureSingleSprite(SideGateSpritePath, 64f, fullRect: false);

            GameObject exitPrefab = EnsureLevelExitPrefab();
            GameObject torchPrefab = EnsureTorchPrefab();

            Scene level1 = EditorSceneManager.OpenScene(CoopScenePath, OpenSceneMode.Single);

            DestroyIfFound("BurnableVine");
            DestroyIfFound("BurnableIce");
            DestroyIfFound("Cage");

            const float groundTopY = -1.7f;

            // 1. Derin Zemin (6 birim kalınlık -> y=-1.7'den y=-7.7'ye kadar tüm alt ekranı kaplar, arkaplan asla alttan taşmaz!)
            GameObject ground = GameObject.Find("Ground");
            if (ground != null)
            {
                ground.transform.position = new Vector3(0f, groundTopY - 3.0f, 0f);
                ground.transform.localScale = Vector3.one;
                if (ground.TryGetComponent(out BoxCollider2D gBox))
                {
                    gBox.size = new Vector2(42f, 6.0f);
                }
                if (ground.TryGetComponent(out SpriteRenderer gSr))
                {
                    gSr.enabled = false;
                }

                CreateTiledFloorVisual(ground.transform, "OutdoorGroundVisual", outdoorGroundSprite, new Vector3(-11.5f, 0f, 0f), new Vector2(16f, 6.0f));
                CreateTiledFloorVisual(ground.transform, "DungeonGroundVisual", dungeonGroundSprite, new Vector3(8.5f, 0f, 0f), new Vector2(24f, 6.0f));
            }

            // 2. Referans Görsellerle Aynı Kalitede Arka Planlar (Alt kenarları tam groundTopY=-1.7 hizasında biter)
            CreateTiledBackdrop("OutdoorBackground", outdoorBgSprite, new Vector3(-11.5f, groundTopY + 4.5f, 5f), new Vector2(16f, 9f), -20);
            CreateTiledBackdrop("DungeonBackground", dungeonBgSprite, new Vector3(8.5f, groundTopY + 4.5f, 5f), new Vector2(32f, 9f), -20);

            // 3. Sınır Duvarları (Zeminin dibinden tavana kadar tam kapalı)
            GameObject wallRight = GameObject.Find("WallRight");
            if (wallRight != null)
            {
                ApplyPillarVisual(wallRight, wallPillarSprite, new Vector3(17.2f, groundTopY + 3.0f, 0f), new Vector3(1.5f, 4.0f, 1f));
                GameObject wallLeft = Object.Instantiate(wallRight);
                wallLeft.name = "WallLeft";
                wallLeft.transform.position = new Vector3(-18.2f, groundTopY + 3.0f, 0f);
            }

            // Kale giriş kemeri (x = -3.5'te ormandan antik zindana doğal taş geçit)
            GameObject archObj = new GameObject("CastleTransitionArch");
            archObj.transform.position = new Vector3(-3.5f, groundTopY + 4.0f, 0f);
            SpriteRenderer archSr = archObj.AddComponent<SpriteRenderer>();
            archSr.sprite = castleArchSprite;
            archSr.sortingOrder = -2;
            BoxCollider2D archTopCol = archObj.AddComponent<BoxCollider2D>();
            archTopCol.offset = new Vector2(0f, 2.0f);
            archTopCol.size = new Vector2(2.8f, 4.0f);

            // 4. Kamera: CoopCameraController (Alt sınır zemini tam kapsar)
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.transform.position = new Vector3(-13.5f, groundTopY + 2.5f, -10f);
                mainCam.backgroundColor = new Color(0.05f, 0.06f, 0.09f, 1f);
                CoopCameraController camCtrl = mainCam.GetComponent<CoopCameraController>();
                if (camCtrl == null) camCtrl = mainCam.gameObject.AddComponent<CoopCameraController>();

                SerializedObject camSO = new SerializedObject(camCtrl);
                camSO.FindProperty("minZoom").floatValue = 4.2f;
                camSO.FindProperty("maxZoom").floatValue = 6.2f;
                camSO.FindProperty("clampToLevelBounds").boolValue = true;
                camSO.FindProperty("minLevelBounds").vector2Value = new Vector2(-17.5f, -4.4f);
                camSO.FindProperty("maxLevelBounds").vector2Value = new Vector2(17.0f, 7.2f);
                camSO.ApplyModifiedPropertiesWithoutUndo();
            }

            // 5. 2D URP Atmosfer Işığı (Detaylı arka plan net ama loş görünsün)
            Light2D globalLight = Object.FindFirstObjectByType<Light2D>();
            if (globalLight != null && globalLight.lightType == Light2D.LightType.Global)
            {
                globalLight.intensity = 0.55f;
                globalLight.color = new Color(0.85f, 0.88f, 0.98f, 1f);
            }

            SpawnPrefab(torchPrefab, "DungeonTorch_Entrance", new Vector3(-3.5f, groundTopY + 2.8f, 0f));
            SpawnPrefab(torchPrefab, "DungeonTorch_Crystal", new Vector3(0.5f, groundTopY + 2.5f, 0f));
            SpawnPrefab(torchPrefab, "DungeonTorch_Button", new Vector3(5.0f, groundTopY + 2.5f, 0f));
            SpawnPrefab(torchPrefab, "DungeonTorch_Exit", new Vector3(11.8f, groundTopY + 2.5f, 0f));

            // 6. Başlangıç Karakterleri (Orman tarafı - jenerik sonuyla uyumlu)
            SetPos("Princess", new Vector3(-14.5f, groundTopY + 0.9f, 0f));
            SetPos("BabyDragon", new Vector3(-14.5f, groundTopY + 2.4f, 0f));

            // 7. Engel 1: Avluda yüksek taş duvar (Ejderha Prenses'i taşıyıp geçirir)
            CreateStonePillarWall("HighCourtyardWall", new Vector3(-8.5f, groundTopY + 1.55f, 0f), new Vector3(1.15f, 1.05f, 1f), wallPillarSprite);

            // 8. Engel 2: Zindanda Büyülü Ateş Kristali
            SetPos("FireTriggerCrystal", new Vector3(0.5f, groundTopY + 2.85f, 0f));

            // 9. Engel 3: Oymalı Taş Buton (Ejderha tam üstüne inince basar, yeşil olmaz) + Yandan Demir Parmaklıklı Geçit
            GameObject plateObj = GameObject.Find("PressurePlate");
            if (plateObj != null)
            {
                plateObj.transform.position = new Vector3(4.8f, groundTopY + 0.12f, 0f);
                foreach (SpriteRenderer sr in plateObj.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    sr.sprite = plateSprite;
                    sr.color = Color.white;
                    sr.sortingOrder = 5;
                }
                if (plateObj.TryGetComponent(out BoxCollider2D pCol))
                {
                    pCol.offset = new Vector2(0f, 0.08f);
                    pCol.size = new Vector2(0.85f, 0.28f);
                }
                if (plateObj.TryGetComponent(out PressurePlate plate))
                {
                    SerializedObject pSO = new SerializedObject(plate);
                    pSO.FindProperty("onlyPrincess").boolValue = false;
                    pSO.FindProperty("allowDragon").boolValue = true;
                    pSO.FindProperty("releaseDelay").floatValue = 0f;
                    pSO.FindProperty("releasedColor").colorValue = Color.white;
                    pSO.FindProperty("pressedColor").colorValue = new Color(0.82f, 0.82f, 0.86f, 1f);
                    pSO.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            GameObject doorObj = GameObject.Find("Door");
            if (doorObj != null)
            {
                doorObj.transform.position = new Vector3(8.5f, groundTopY + 1.0f, 0f);
                Transform barsTr = doorObj.transform.Find("Door_Bars");
                Transform voidTr = doorObj.transform.Find("Door_Void");
                if (voidTr != null) voidTr.gameObject.SetActive(false);

                // Ana Door objesinin ön yüzlü kemer sprite'ını gizle, yerine yan profilli demir parmaklık koy
                if (doorObj.TryGetComponent(out SpriteRenderer doorArchSr))
                {
                    doorArchSr.enabled = false;
                }
                if (barsTr != null && barsTr.TryGetComponent(out SpriteRenderer barsSr))
                {
                    barsSr.sprite = sideGateSprite;
                    barsSr.color = Color.white;
                    barsSr.sortingOrder = 4;
                    barsTr.localPosition = Vector3.zero;
                    barsTr.localScale = Vector3.one;
                }

                if (doorObj.TryGetComponent(out DoorController doorCtrl))
                {
                    SerializedObject dSO = new SerializedObject(doorCtrl);
                    dSO.FindProperty("stayOpenOnceOpened").boolValue = false;
                    dSO.FindProperty("instantClose").boolValue = true;
                    dSO.FindProperty("openOffset").vector3Value = new Vector3(0f, 2.0f, 0f);
                    dSO.FindProperty("shrinkYOnOpen").boolValue = false;
                    dSO.FindProperty("clipBarsIntoArch").boolValue = false;
                    if (barsTr != null) dSO.FindProperty("doorTransform").objectReferenceValue = barsTr;
                    if (plateObj != null && plateObj.TryGetComponent(out PressurePlate linkedPlate))
                    {
                        SerializedProperty sourcesProp = dSO.FindProperty("triggerSources");
                        sourcesProp.arraySize = 1;
                        sourcesProp.GetArrayElementAtIndex(0).objectReferenceValue = linkedPlate;
                    }
                    dSO.ApplyModifiedPropertiesWithoutUndo();
                }

                // Kapının üst taş lentosu (demirler bunun arkasına çekilir) + üstte Ejderhanın rahatça uçabileceği 2.1 birimlik açık geçit
                CreateStonePillarWall("DoorLintel", new Vector3(8.5f, groundTopY + 2.65f, 0f), new Vector3(1.1f, 0.55f, 1f), wallPillarSprite, sortingOrder: 5);
                CreateStonePillarWall("DoorUpperCeiling", new Vector3(8.5f, groundTopY + 6.75f, 0f), new Vector3(1.1f, 0.80f, 1f), wallPillarSprite, sortingOrder: 5);
            }

            // 9.5 Toplanabilir Altınlar (Hem Prenses yerde hem Ejderha havada toplayabilir)
            Sprite coinSprite = ConfigureSingleSprite("Assets/Art/Props/GoldCoin.png", 64f, fullRect: false);
            SpawnCoin("Coin_Princess_1", new Vector3(-11.5f, groundTopY + 0.55f, 0f), coinSprite);
            SpawnCoin("Coin_Princess_2", new Vector3(-5.8f, groundTopY + 0.55f, 0f), coinSprite);
            SpawnCoin("Coin_Dragon_1", new Vector3(-8.5f, groundTopY + 4.0f, 0f), coinSprite);
            SpawnCoin("Coin_Dragon_2", new Vector3(2.2f, groundTopY + 3.6f, 0f), coinSprite);
            SpawnCoin("Coin_Dragon_Arch", new Vector3(8.5f, groundTopY + 4.45f, 0f), coinSprite);

            // 10. Bölüm 1 Sonu: Zindanın Derinliklerine Açılan Taş Kapı -> Level_02
            Sprite exitDoorSprite = ConfigureSingleSprite("Assets/Art/Props/DungeonExitDoor.png", 64f, fullRect: false);
            if (exitPrefab != null)
            {
                GameObject exitObj = (GameObject)PrefabUtility.InstantiatePrefab(exitPrefab);
                exitObj.name = "LevelExit";
                exitObj.transform.position = new Vector3(14.0f, groundTopY + 1.25f, 0f);
                exitObj.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
                if (exitObj.TryGetComponent(out SpriteRenderer exitSr) && exitDoorSprite != null)
                {
                    exitSr.sprite = exitDoorSprite;
                }
                Light2D doorLight = exitObj.GetComponentInChildren<Light2D>();
                if (doorLight != null)
                {
                    doorLight.color = new Color(1f, 0.58f, 0.22f, 1f);
                    doorLight.intensity = 1.25f;
                }
                if (exitObj.TryGetComponent(out LevelExitTrigger exitTrigger))
                {
                    SerializedObject eSO = new SerializedObject(exitTrigger);
                    eSO.FindProperty("nextSceneName").stringValue = "Level_02";
                    eSO.FindProperty("usePortalVortexEffect").boolValue = false;
                    eSO.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Canlı atmosfer toz/kor parçacıkları + Piksel Art HUD
            GameObject fxObj = new GameObject("DungeonAtmosphereFX");
            fxObj.AddComponent<KindFall.World.Effects.DungeonAtmosphereFX>();

            GameObject hudObj = new GameObject("CoopHudUI");
            KindFall.UI.CoopHudUI hud = hudObj.AddComponent<KindFall.UI.CoopHudUI>();
            SerializedObject hudSO = new SerializedObject(hud);
            hudSO.FindProperty("princessFrameSprite").objectReferenceValue = ConfigureSingleSprite("Assets/Art/UI/HudFrame_Princess.png", 100f, false);
            hudSO.FindProperty("dragonFrameSprite").objectReferenceValue = ConfigureSingleSprite("Assets/Art/UI/HudFrame_Dragon.png", 100f, false);
            hudSO.FindProperty("heartFullSprite").objectReferenceValue = ConfigureSingleSprite("Assets/Art/UI/HudHeart_Full.png", 100f, false);
            hudSO.FindProperty("heartEmptySprite").objectReferenceValue = ConfigureSingleSprite("Assets/Art/UI/HudHeart_Empty.png", 100f, false);
            hudSO.FindProperty("coinSprite").objectReferenceValue = coinSprite;
            hudSO.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(Level1Path)!);
            EditorSceneManager.SaveScene(level1, Level1Path);
            IntroSceneBuilder.EnsureSceneInBuildSettings(Level1Path, insertAtStart: false);
            AssetDatabase.Refresh();

            Debug.Log($"[KindFall] Yeni arka planlı ve tam zeminli Level_01 oluşturuldu: {Level1Path}");
        }

        public static GameObject EnsureLevelExitPrefab()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(LevelExitPrefabPath);
            if (existing != null) return existing;

            Sprite portalSprite = ConfigureSingleSprite(PortalSpritePath, 64f, fullRect: false);
            Directory.CreateDirectory(Path.GetDirectoryName(LevelExitPrefabPath)!);

            GameObject obj = new GameObject("LevelExit");
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = portalSprite;
            sr.sortingOrder = 3;

            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.55f, 2.3f);
            col.isTrigger = true;

            GameObject lightObj = new GameObject("PortalLight");
            lightObj.transform.SetParent(obj.transform, false);
            Light2D light2d = lightObj.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Point;
            light2d.color = new Color(0.45f, 1f, 0.72f, 1f);
            light2d.intensity = 1.05f;
            light2d.pointLightInnerRadius = 0.65f;
            light2d.pointLightOuterRadius = 4.2f;

            LevelExitTrigger trigger = obj.AddComponent<LevelExitTrigger>();
            SerializedObject so = new SerializedObject(trigger);
            so.FindProperty("portalRenderer").objectReferenceValue = sr;
            so.FindProperty("portalLight").objectReferenceValue = light2d;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(obj, LevelExitPrefabPath);
            Object.DestroyImmediate(obj);
            return saved;
        }

        public static GameObject EnsureTorchPrefab()
        {
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(TorchPrefabPath);
            if (existing != null) return existing;

            Sprite[] frames = SliceTorchSheet();
            AnimationClip clip = CreateTorchClip(frames);
            AnimatorController ctrl = CreateTorchController(clip);

            Directory.CreateDirectory(Path.GetDirectoryName(TorchPrefabPath)!);
            GameObject obj = new GameObject("DungeonTorch");
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = frames.Length > 0 ? frames[0] : null;
            sr.sortingOrder = -5;

            Animator anim = obj.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;

            GameObject lightObj = new GameObject("TorchLight");
            lightObj.transform.SetParent(obj.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            Light2D l = lightObj.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.color = new Color(1f, 0.58f, 0.18f, 1f);
            l.intensity = 1.25f;
            l.pointLightInnerRadius = 0.45f;
            l.pointLightOuterRadius = 4.8f;

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(obj, TorchPrefabPath);
            Object.DestroyImmediate(obj);
            return saved;
        }

        private static void CreateTiledBackdrop(string name, Sprite sprite, Vector3 pos, Vector2 size, int order)
        {
            GameObject obj = new GameObject(name);
            obj.transform.position = pos;
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = order;
        }

        private static void CreateTiledFloorVisual(Transform parent, string name, Sprite sprite, Vector3 localPos, Vector2 size)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = 1;
        }

        private static Sprite ConfigureSingleSprite(string path, float ppu, bool fullRect)
        {
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = ppu;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                if (fullRect)
                {
                    TextureImporterSettings tis = new TextureImporterSettings();
                    imp.ReadTextureSettings(tis);
                    tis.spriteMeshType = SpriteMeshType.FullRect;
                    imp.SetTextureSettings(tis);
                }
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite[] SliceTorchSheet()
        {
            TextureImporter imp = AssetImporter.GetAtPath(TorchSheetPath) as TextureImporter;
            if (imp == null) return System.Array.Empty<Sprite>();

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Multiple;
            imp.spritePixelsPerUnit = 32f;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dp = factory.GetSpriteEditorDataProviderFromObject(imp);
            dp.InitSpriteEditorDataProvider();

            List<SpriteRect> rects = new List<SpriteRect>(3);
            for (int i = 0; i < 3; i++)
            {
                rects.Add(new SpriteRect
                {
                    name = $"DungeonTorch_{i}",
                    spriteID = GUID.Generate(),
                    rect = new Rect(i * 32, 0, 32, 32),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f)
                });
            }
            dp.SetSpriteRects(rects.ToArray());
            dp.Apply();
            imp.SaveAndReimport();

            List<Sprite> list = new List<Sprite>();
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(TorchSheetPath))
            {
                if (o is Sprite sp) list.Add(sp);
            }
            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list.ToArray();
        }

        private static AnimationClip CreateTorchClip(Sprite[] frames)
        {
            AnimationClip clip = new AnimationClip { frameRate = 8f };
            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };
            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe { time = i / 8f, value = frames[i] };
            }
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (File.Exists(TorchAnimPath)) AssetDatabase.DeleteAsset(TorchAnimPath);
            AssetDatabase.CreateAsset(clip, TorchAnimPath);
            return clip;
        }

        private static AnimatorController CreateTorchController(AnimationClip clip)
        {
            if (File.Exists(TorchCtrlPath)) AssetDatabase.DeleteAsset(TorchCtrlPath);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(TorchCtrlPath);
            AnimatorState st = ctrl.layers[0].stateMachine.AddState("Burn");
            st.motion = clip;
            ctrl.layers[0].stateMachine.defaultState = st;
            return ctrl;
        }

        private static void ApplyPillarVisual(GameObject wallObj, Sprite pillarSprite, Vector3 pos, Vector3 scale)
        {
            wallObj.transform.position = pos;
            wallObj.transform.localScale = scale;
            if (wallObj.TryGetComponent(out SpriteRenderer sr))
            {
                sr.sprite = pillarSprite;
                sr.color = Color.white;
                sr.sortingOrder = 3;
            }
            if (wallObj.TryGetComponent(out BoxCollider2D box))
            {
                box.size = new Vector2(0.88f, 3.0f);
            }
        }

        private static void CreateStonePillarWall(string name, Vector3 pos, Vector3 scale, Sprite pillarSprite, int sortingOrder = 3)
        {
            GameObject wall = new GameObject(name);
            int wallLayer = LayerMask.NameToLayer("Wall");
            wall.layer = wallLayer >= 0 ? wallLayer : 0;
            wall.transform.position = pos;
            wall.transform.localScale = scale;

            SpriteRenderer sr = wall.AddComponent<SpriteRenderer>();
            sr.sprite = pillarSprite;
            sr.color = Color.white;
            sr.sortingOrder = sortingOrder;

            BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.88f, 3.0f);
        }

        private static void SpawnCoin(string coinName, Vector3 pos, Sprite coinSprite)
        {
            GameObject obj = new GameObject(coinName);
            obj.transform.position = pos;
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = coinSprite;
            sr.sortingOrder = 5;
            CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
            col.radius = 0.28f;
            col.isTrigger = true;
            obj.AddComponent<KindFall.World.Collectibles.CollectibleCoin>();
        }

        private static void SpawnPrefab(GameObject prefab, string objName, Vector3 pos)
        {
            if (prefab == null) return;
            GameObject obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            obj.name = objName;
            obj.transform.position = pos;
        }

        private static void DestroyIfFound(string name)
        {
            GameObject obj = GameObject.Find(name);
            if (obj != null) Object.DestroyImmediate(obj);
        }

        private static void SetPos(string name, Vector3 pos)
        {
            GameObject obj = GameObject.Find(name);
            if (obj != null) obj.transform.position = pos;
        }
    }
}
