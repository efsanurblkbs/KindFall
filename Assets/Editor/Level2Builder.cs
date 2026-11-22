using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using KindFall.CameraSystem;
using KindFall.Mechanics.Puzzle;
using KindFall.World.Collectibles;
using KindFall.World.Hazards;
using KindFall.World.Puzzles;

namespace KindFall.Editor
{
    /// <summary>
    /// Bölüm 2 (Level_02 - Zindandan Kaçış) sahnesini kurar.
    /// Lav havuzu, BurnableVine, BurnableIce, Cage, basılı tutmalı kapı ve toplanabilir altınları birleştirir.
    /// </summary>
    public static class Level2Builder
    {
        private const string CoopScenePath = "Assets/Scenes/CoopTestScene.unity";
        private const string Level2Path = "Assets/Scenes/Level_02.unity";

        private const string DungeonBgSpritePath = "Assets/Art/Environment/DungeonBackground_Level2.png";
        private const string DungeonGroundSpritePath = "Assets/Art/Environment/DungeonGroundTile.png";
        private const string WallPillarSpritePath = "Assets/Art/Environment/DungeonWallPillar.png";
        private const string PlateSpritePath = "Assets/Art/Props/PressurePlate_Carved.png";
        private const string SideGateSpritePath = "Assets/Art/Props/SideDungeonGate.png";
        private const string CoinSpritePath = "Assets/Art/Props/GoldCoin.png";
        private const string LavaPoolSpritePath = "Assets/Art/Props/LavaPool.png";
        private const string LavaPoolFrame1Path = "Assets/Art/Props/LavaPool_1.png";
        private const string ThornyVineSpritePath = "Assets/Art/Props/ThornyVine.png";
        private const string IceBlockSpritePath = "Assets/Art/Props/IceBlock.png";
        private const string PrisonCageSpritePath = "Assets/Art/Props/PrisonCage.png";
        private const string EntryDoorSpritePath = "Assets/Art/Props/DungeonExitDoor.png";

        [MenuItem("KindFall/Build & Open Level_02 (Zindandan Kaçış)", false, 22)]
        public static void BuildAndOpenLevel2()
        {
            if (!File.Exists(CoopScenePath))
            {
                Debug.LogError("[Level2Builder] Assets/Scenes/CoopTestScene.unity bulunamadı!");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Sprite dungeonBgSprite = ConfigureSprite(DungeonBgSpritePath, 32f, true);
            Sprite dungeonGroundSprite = ConfigureSprite(DungeonGroundSpritePath, 64f, true);
            Sprite wallPillarSprite = ConfigureSprite(WallPillarSpritePath, 64f, false);
            Sprite plateSprite = ConfigureSprite(PlateSpritePath, 64f, false);
            Sprite sideGateSprite = ConfigureSprite(SideGateSpritePath, 64f, false);
            Sprite coinSprite = ConfigureSprite(CoinSpritePath, 64f, false);
            Sprite lavaSprite = ConfigureSprite(LavaPoolSpritePath, 48f, false);
            Sprite lavaSprite1 = ConfigureSprite(LavaPoolFrame1Path, 48f, false);
            Sprite vineSprite = ConfigureSprite(ThornyVineSpritePath, 48f, false);
            Sprite iceSprite = ConfigureSprite(IceBlockSpritePath, 48f, false);
            Sprite cageSprite = ConfigureSprite(PrisonCageSpritePath, 48f, false);
            Sprite entryDoorSprite = ConfigureSprite(EntryDoorSpritePath, 64f, false);

            GameObject exitPrefab = LevelBuilder.EnsureLevelExitPrefab();
            GameObject torchPrefab = LevelBuilder.EnsureTorchPrefab();

            Scene level2 = EditorSceneManager.OpenScene(CoopScenePath, OpenSceneMode.Single);

            // Level 1'e ait ateş kristalini kaldır (Level 2 kaçış parkuru lav + sarmaşık + buz + kafes odaklı)
            DestroyIfFound("FireTriggerCrystal");

            const float groundTopY = -1.7f;

            // 1. Derin Zindan Zemini
            GameObject ground = GameObject.Find("Ground");
            if (ground != null)
            {
                ground.transform.position = new Vector3(0f, groundTopY - 3.0f, 0f);
                ground.transform.localScale = Vector3.one;
                if (ground.TryGetComponent(out BoxCollider2D gBox)) gBox.size = new Vector2(42f, 6.0f);
                if (ground.TryGetComponent(out SpriteRenderer gSr)) gSr.enabled = false;
                CreateTiled(ground.transform, "DungeonGroundVisual", dungeonGroundSprite, Vector3.zero, new Vector2(42f, 6.0f), 1);
            }

            // 2. Zindan Arka Planı (Tam genişlik)
            CreateTiled(null, "DungeonBackground", dungeonBgSprite, new Vector3(0f, groundTopY + 4.5f, 5f), new Vector2(48f, 9f), -20);

            // 3. Sağ ve Sol Sınır Duvarları
            GameObject wallRight = GameObject.Find("WallRight");
            if (wallRight != null)
            {
                ApplyPillar(wallRight, wallPillarSprite, new Vector3(17.2f, groundTopY + 3.0f, 0f), new Vector3(1.5f, 4.0f, 1f));
                GameObject wallLeft = Object.Instantiate(wallRight);
                wallLeft.name = "WallLeft";
                wallLeft.transform.position = new Vector3(-18.2f, groundTopY + 3.0f, 0f);
            }

            // 4. Kamera
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.transform.position = new Vector3(-13.5f, groundTopY + 2.5f, -10f);
                mainCam.backgroundColor = new Color(0.04f, 0.05f, 0.08f, 1f);
                CoopCameraController camCtrl = mainCam.GetComponent<CoopCameraController>() ?? mainCam.gameObject.AddComponent<CoopCameraController>();
                SerializedObject camSO = new SerializedObject(camCtrl);
                camSO.FindProperty("minZoom").floatValue = 4.2f;
                camSO.FindProperty("maxZoom").floatValue = 6.2f;
                camSO.FindProperty("clampToLevelBounds").boolValue = true;
                camSO.FindProperty("minLevelBounds").vector2Value = new Vector2(-17.5f, -4.4f);
                camSO.FindProperty("maxLevelBounds").vector2Value = new Vector2(17.0f, 7.2f);
                camSO.ApplyModifiedPropertiesWithoutUndo();
            }

            // 5. 2D URP Zindan Işıklandırması & Meşaleler
            Light2D globalLight = Object.FindFirstObjectByType<Light2D>();
            if (globalLight != null && globalLight.lightType == Light2D.LightType.Global)
            {
                globalLight.intensity = 0.48f;
                globalLight.color = new Color(0.80f, 0.84f, 0.96f, 1f);
            }

            SpawnPrefab(torchPrefab, "DungeonTorch_Start", new Vector3(-14.0f, groundTopY + 2.7f, 0f));
            SpawnPrefab(torchPrefab, "DungeonTorch_Vine", new Vector3(-4.2f, groundTopY + 2.7f, 0f));
            SpawnPrefab(torchPrefab, "DungeonTorch_Ice", new Vector3(1.5f, groundTopY + 2.7f, 0f));
            SpawnPrefab(torchPrefab, "DungeonTorch_Button", new Vector3(5.6f, groundTopY + 2.7f, 0f));
            SpawnPrefab(torchPrefab, "DungeonTorch_Exit", new Vector3(12.2f, groundTopY + 2.7f, 0f));

            // 6. Level 1'den Geçilen Giriş Kapısı (Arkada) + Başlangıç Karakterleri (Tam Hizalı)
            if (entryDoorSprite != null)
            {
                GameObject entryDoor = new GameObject("Level1EntryDoor");
                entryDoor.transform.position = new Vector3(-16.1f, groundTopY + 1.25f, 0f);
                entryDoor.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
                SpriteRenderer edSr = entryDoor.AddComponent<SpriteRenderer>();
                edSr.sprite = entryDoorSprite;
                edSr.sortingOrder = -2;
            }
            SetPos("Princess", new Vector3(-14.5f, groundTopY + 0.9f, 0f));
            SetPos("BabyDragon", new Vector3(-14.5f, groundTopY + 2.3f, 0f));

            // 7. Engel 1: Canlı Kabarcıklı Erimiş Lav Havuzu (Ejderha Prenses'i üzerinden uçurur; Prenses düşerse kalp kaybeder)
            CreateLavaPool(new Vector3(-9.5f, groundTopY - 0.06f, 0f), lavaSprite, lavaSprite1);

            // 8. Engel 2: Zeminden Tavana Kadar Uzanan Görkemli Dikenli Sarmaşık (Ejderha üstünden uçuramaz, yakmak zorundadır!)
            GameObject vineObj = GameObject.Find("BurnableVine");
            if (vineObj != null)
            {
                vineObj.transform.localScale = new Vector3(1.15f, 3.4f, 1f);
                vineObj.transform.position = new Vector3(-4.2f, groundTopY + 4.48f, 0f);
                if (vineObj.TryGetComponent(out SpriteRenderer vSr) && vineSprite != null)
                {
                    vSr.sprite = vineSprite;
                    vSr.color = Color.white;
                    vSr.sortingOrder = 3;
                }
                if (vineObj.TryGetComponent(out BoxCollider2D vCol))
                {
                    vCol.size = new Vector2(0.95f, 2.62f);
                }
            }

            // 9. Engel 3: Üstü Taş Tavan Duvarıyla Kapalı Orijinal Buz Kristali (Üstünden uçulamaz, eritmek zorundadır!) & Büyülü Demir Kafes
            GameObject iceObj = GameObject.Find("BurnableIce");
            if (iceObj != null)
            {
                iceObj.transform.localScale = new Vector3(1.42f, 1.42f, 1f);
                iceObj.transform.position = new Vector3(0.8f, groundTopY + 1.1f, 0f);
                if (iceObj.TryGetComponent(out SpriteRenderer iSr) && iSr.sprite != null)
                {
                    float bottomOffset = iSr.bounds.min.y - iceObj.transform.position.y;
                    iceObj.transform.position = new Vector3(0.8f, groundTopY - bottomOffset - 0.04f, 0f);
                    float iceTopY = iSr.bounds.max.y;
                    // Buzun hemen üstünden tavana kadar taş duvar koy ki Ejderha üzerinden uçuramasın
                    CreateStonePillarWall("IceCeilingWall", new Vector3(0.8f, iceTopY + 2.85f, 0f), new Vector3(1.35f, 1.9f, 1f), wallPillarSprite, 4);
                }
            }

            Sprite cageBrokenSprite = ConfigureSprite("Assets/Art/Props/PrisonCage_Broken.png", 48f, false);
            GameObject cageObj = GameObject.Find("Cage");
            if (cageObj != null)
            {
                cageObj.transform.position = new Vector3(3.2f, groundTopY + 0.96f, 0f);
                cageObj.transform.localScale = Vector3.one;
                if (cageObj.TryGetComponent(out SpriteRenderer cSr) && cageSprite != null)
                {
                    cSr.sprite = cageSprite;
                    cSr.color = Color.white;
                    cSr.sortingOrder = 3;
                }
                if (cageObj.TryGetComponent(out BoxCollider2D cCol))
                {
                    cCol.size = new Vector2(1.75f, 1.85f);
                }
                if (cageObj.TryGetComponent(out CageController cageCtrl))
                {
                    SerializedObject cSO = new SerializedObject(cageCtrl);
                    cSO.FindProperty("intactSprite").objectReferenceValue = cageSprite;
                    cSO.FindProperty("brokenSprite").objectReferenceValue = cageBrokenSprite;
                    cSO.FindProperty("grantPrincessGoldOnBreak").boolValue = true;
                    cSO.FindProperty("goldReward").intValue = 2;
                    cSO.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // 10. Engel 4: Basılı Tutmalı Buton + Demir Parmaklıklı Geçit
            GameObject plateObj = GameObject.Find("PressurePlate");
            if (plateObj != null)
            {
                plateObj.transform.position = new Vector3(5.6f, groundTopY + 0.12f, 0f);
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
                doorObj.transform.position = new Vector3(9.0f, groundTopY + 1.0f, 0f);
                Transform barsTr = doorObj.transform.Find("Door_Bars");
                Transform voidTr = doorObj.transform.Find("Door_Void");
                if (voidTr != null) voidTr.gameObject.SetActive(false);

                if (doorObj.TryGetComponent(out SpriteRenderer doorArchSr)) doorArchSr.enabled = false;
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

                CreateStonePillarWall("DoorLintel", new Vector3(9.0f, groundTopY + 2.65f, 0f), new Vector3(1.1f, 0.55f, 1f), wallPillarSprite, 5);
                CreateStonePillarWall("DoorUpperCeiling", new Vector3(9.0f, groundTopY + 6.75f, 0f), new Vector3(1.1f, 0.80f, 1f), wallPillarSprite, 5);
            }

            // 11. Toplanabilir Altınlar (Yerde ve Havada)
            SpawnCoin("Coin_Floor_1", new Vector3(-6.2f, groundTopY + 0.55f, 0f), coinSprite);
            SpawnCoin("Coin_Floor_2", new Vector3(-1.8f, groundTopY + 0.55f, 0f), coinSprite);
            SpawnCoin("Coin_Floor_3", new Vector3(11.4f, groundTopY + 0.55f, 0f), coinSprite);
            SpawnCoin("Coin_Sky_Lava1", new Vector3(-10.2f, groundTopY + 2.8f, 0f), coinSprite);
            SpawnCoin("Coin_Sky_Lava2", new Vector3(-8.8f, groundTopY + 3.1f, 0f), coinSprite);
            SpawnCoin("Coin_Sky_Arch", new Vector3(9.0f, groundTopY + 4.45f, 0f), coinSprite);

            // 12. Zümrüt Çıkış Portalı -> Level_03
            if (exitPrefab != null)
            {
                GameObject exitObj = (GameObject)PrefabUtility.InstantiatePrefab(exitPrefab);
                exitObj.name = "LevelExit";
                exitObj.transform.position = new Vector3(14.2f, groundTopY + 1.5f, 0f);
                exitObj.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
                if (exitObj.TryGetComponent(out LevelExitTrigger exitTrigger))
                {
                    SerializedObject eSO = new SerializedObject(exitTrigger);
                    eSO.FindProperty("nextSceneName").stringValue = "Level_03";
                    eSO.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Canlı atmosfer toz/kor parçacıkları + Piksel Art HUD + Ejderha'ya doğru aniden gelen buzlu ok tuzağı
            GameObject fxObj = new GameObject("DungeonAtmosphereFX");
            fxObj.AddComponent<KindFall.World.Effects.DungeonAtmosphereFX>();

            GameObject hudObj = new GameObject("CoopHudUI");
            KindFall.UI.CoopHudUI hud = hudObj.AddComponent<KindFall.UI.CoopHudUI>();
            SerializedObject hudSO = new SerializedObject(hud);
            hudSO.FindProperty("princessFrameSprite").objectReferenceValue = ConfigureSprite("Assets/Art/UI/HudFrame_Princess.png", 100f, false);
            hudSO.FindProperty("dragonFrameSprite").objectReferenceValue = ConfigureSprite("Assets/Art/UI/HudFrame_Dragon.png", 100f, false);
            hudSO.FindProperty("heartFullSprite").objectReferenceValue = ConfigureSprite("Assets/Art/UI/HudHeart_Full.png", 100f, false);
            hudSO.FindProperty("heartEmptySprite").objectReferenceValue = ConfigureSprite("Assets/Art/UI/HudHeart_Empty.png", 100f, false);
            hudSO.FindProperty("coinSprite").objectReferenceValue = coinSprite;
            hudSO.ApplyModifiedPropertiesWithoutUndo();

            Sprite iceArrowSprite = ConfigureSprite("Assets/Art/Props/IceArrow.png", 48f, false);
            GameObject arrowTrapObj = new GameObject("IceArrowTrap");
            IceArrowTrap arrowTrap = arrowTrapObj.AddComponent<IceArrowTrap>();
            if (iceArrowSprite != null)
            {
                SerializedObject atSO = new SerializedObject(arrowTrap);
                atSO.FindProperty("arrowSprite").objectReferenceValue = iceArrowSprite;
                atSO.ApplyModifiedPropertiesWithoutUndo();
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Level2Path)!);
            EditorSceneManager.SaveScene(level2, Level2Path);
            IntroSceneBuilder.EnsureSceneInBuildSettings(Level2Path, insertAtStart: false);
            AssetDatabase.Refresh();

            Debug.Log($"[KindFall] Level_02 (Zindandan Kaçış) oluşturuldu: {Level2Path}");
        }

        private static void CreateLavaPool(Vector3 pos, Sprite lavaSprite, Sprite lavaSprite1)
        {
            GameObject lava = new GameObject("LavaPool");
            lava.transform.position = pos;

            SpriteRenderer sr = lava.AddComponent<SpriteRenderer>();
            sr.sprite = lavaSprite != null ? lavaSprite : CreateSolidSprite();
            sr.color = Color.white;
            sr.sortingOrder = 2;
            lava.transform.localScale = new Vector3(1.35f, 1.15f, 1f);

            BoxCollider2D col = lava.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.55f, 0.45f);

            LavaPoolHazard hazard = lava.AddComponent<LavaPoolHazard>();
            if (lavaSprite != null && lavaSprite1 != null)
            {
                SerializedObject hSO = new SerializedObject(hazard);
                SerializedProperty framesProp = hSO.FindProperty("lavaFrames");
                framesProp.arraySize = 2;
                framesProp.GetArrayElementAtIndex(0).objectReferenceValue = lavaSprite;
                framesProp.GetArrayElementAtIndex(1).objectReferenceValue = lavaSprite1;
                hSO.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject lightObj = new GameObject("LavaGlow");
            lightObj.transform.SetParent(lava.transform, false);
            Light2D light = lightObj.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1f, 0.40f, 0.08f, 1f);
            light.intensity = 1.5f;
            light.pointLightInnerRadius = 0.7f;
            light.pointLightOuterRadius = 4.2f;
        }

        private static Sprite CreateSolidSprite()
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color[] cols = new Color[16];
            for (int i = 0; i < 16; i++) cols[i] = i < 4 ? new Color(1f, 0.72f, 0.18f, 1f) : Color.white;
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        private static void CreateTiled(Transform parent, string name, Sprite sprite, Vector3 pos, Vector2 size, int order)
        {
            GameObject obj = new GameObject(name);
            if (parent != null) obj.transform.SetParent(parent, false);
            obj.transform.position = parent != null ? parent.TransformPoint(pos) : pos;
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = order;
        }

        private static void ApplyPillar(GameObject wallObj, Sprite pillarSprite, Vector3 pos, Vector3 scale)
        {
            wallObj.transform.position = pos;
            wallObj.transform.localScale = scale;
            if (wallObj.TryGetComponent(out SpriteRenderer sr))
            {
                sr.sprite = pillarSprite;
                sr.color = Color.white;
                sr.sortingOrder = 3;
            }
            if (wallObj.TryGetComponent(out BoxCollider2D box)) box.size = new Vector2(0.88f, 3.0f);
        }

        private static void CreateStonePillarWall(string name, Vector3 pos, Vector3 scale, Sprite pillarSprite, int sortingOrder)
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
            obj.AddComponent<CollectibleCoin>();
        }

        private static Sprite ConfigureSprite(string path, float ppu, bool fullRect)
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
