using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using KindFall.CameraSystem;
using KindFall.Mechanics.Puzzle;
using KindFall.UI;
using KindFall.World.Collectibles;
using KindFall.World.Effects;
using KindFall.World.Hazards;
using KindFall.World.Platforms;
using KindFall.World.Puzzles;

namespace KindFall.Editor
{
    /// <summary>
    /// Level_02 ("Zindandan Kaçış — Genişletilmiş İşbirliği Parkuru"):
    /// 5 farklı zindan bölgesine yayılan uzun platform parkurları, hareketli/işbirlikçi asansörler,
    /// yıkılan çatlak taşlar, tavandan düşen dikenli engeller, tuzak plakalarına ve işbirliği
    /// butonlarına bağlı ok fırlatıcılar, çift kilitli geçit ve zümrüt portal kurar.
    /// </summary>
    public static class Level2Builder
    {
        private const string CoopScenePath = "Assets/Scenes/CoopTestScene.unity";
        private const string Level2Path = "Assets/Scenes/Level_02.unity";
        private const string DungeonBgSpritePath = "Assets/Art/Environment/DungeonBackground_Level2.png";
        private const string DungeonGroundSpritePath = "Assets/Art/Environment/DungeonGroundTile.png";
        private const string WallPillarSpritePath = "Assets/Art/Environment/DungeonWallPillar.png";
        private const string StonePlatformSpritePath = "Assets/Art/Environment/GothicStonePlatform.png";
        private const string CrumblingPlatformSpritePath = "Assets/Art/Environment/CrumblingStonePlatform.png";
        private const string MovingPlatformSpritePath = "Assets/Art/Environment/MovingRunicPlatform.png";
        private const string CrouchTunnelSpritePath = "Assets/Art/Environment/CrouchTunnelBlock.png";
        private const string PlateSpritePath = "Assets/Art/Props/PressurePlate_Carved.png";
        private const string TrapPlateSpritePath = "Assets/Art/Props/TrapPressurePlate.png";
        private const string SideGateSpritePath = "Assets/Art/Props/SideDungeonGate.png";
        private const string CoinSpritePath = "Assets/Art/Props/GoldCoin.png";
        private const string LavaPoolSpritePath = "Assets/Art/Props/LavaPool.png";
        private const string LavaPoolFrame1Path = "Assets/Art/Props/LavaPool_1.png";
        private const string ThornyVineSpritePath = "Assets/Art/Props/ThornyVine.png";
        private const string ThornyVineShortSpritePath = "Assets/Art/Props/ThornyVine_Short.png";
        private const string IceBlockSpritePath = "Assets/Art/Props/IceBlock.png";
        private const string PrisonCageSpritePath = "Assets/Art/Props/PrisonCage.png";
        private const string EntryDoorSpritePath = "Assets/Art/Props/DungeonExitDoor.png";
        private const string FallingSpikeSpritePath = "Assets/Art/Props/FallingSpike.png";
        private const string ArrowDispenserSpritePath = "Assets/Art/Props/ArrowDispenser.png";
        private const string DungeonArrowSpritePath = "Assets/Art/Props/DungeonArrow.png";
        private const string TutorialPlaquePath = "Assets/Art/UI/TutorialPlaque.png";
        private const string TutorialKeyBadgePath = "Assets/Art/UI/TutorialKeyBadge.png";

        [MenuItem("KindFall/Build & Open Level_02 (Zindandan Kaçış)", false, 22)]
        public static void BuildAndOpenLevel2()
        {
            BuildLevel2(promptToSave: true);
        }

        public static void BuildLevel2(bool promptToSave)
        {
            if (!File.Exists(CoopScenePath))
            {
                Debug.LogError("[Level2Builder] Assets/Scenes/CoopTestScene.unity bulunamadı!");
                return;
            }

            if (promptToSave && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // Tüm sprite'ları doğru PPU ve filtre ile yapılandır
            Sprite dungeonBgSprite = ConfigureSprite(DungeonBgSpritePath, 32f, fullRect: true);
            Sprite dungeonGroundSprite = ConfigureSprite(DungeonGroundSpritePath, 64f, fullRect: true);
            Sprite wallPillarSprite = ConfigureSprite(WallPillarSpritePath, 64f, fullRect: false);
            Sprite stonePlatformSprite = ConfigureSprite(StonePlatformSpritePath, 48f, fullRect: false);
            Sprite crumblingPlatformSprite = ConfigureSprite(CrumblingPlatformSpritePath, 48f, fullRect: false);
            Sprite movingPlatformSprite = ConfigureSprite(MovingPlatformSpritePath, 48f, fullRect: false);
            Sprite crouchTunnelSprite = ConfigureSprite(CrouchTunnelSpritePath, 48f, fullRect: false);
            Sprite plateSprite = ConfigureSprite(PlateSpritePath, 64f, fullRect: false);
            Sprite trapPlateSprite = ConfigureSprite(TrapPlateSpritePath, 48f, fullRect: false);
            Sprite sideGateSprite = ConfigureSprite(SideGateSpritePath, 64f, fullRect: false);
            Sprite coinSprite = ConfigureSprite(CoinSpritePath, 64f, fullRect: false);
            Sprite lavaSprite = ConfigureSprite(LavaPoolSpritePath, 48f, fullRect: false);
            Sprite lavaSprite1 = ConfigureSprite(LavaPoolFrame1Path, 48f, fullRect: false);
            Sprite vineSprite = ConfigureSprite(ThornyVineSpritePath, 48f, fullRect: false);
            Sprite vineShortSprite = ConfigureSprite(ThornyVineShortSpritePath, 48f, fullRect: false);
            Sprite iceSprite = ConfigureSprite(IceBlockSpritePath, 48f, fullRect: false);
            Sprite cageSprite = ConfigureSprite(PrisonCageSpritePath, 48f, false);
            Sprite cageBrokenSprite = ConfigureSprite("Assets/Art/Props/PrisonCage_Broken.png", 48f, false);
            Sprite entryDoorSprite = ConfigureSprite(EntryDoorSpritePath, 64f, false);
            Sprite fallingSpikeSprite = ConfigureSprite(FallingSpikeSpritePath, 48f, false);
            Sprite arrowDispenserSprite = ConfigureSprite(ArrowDispenserSpritePath, 48f, false);
            Sprite dungeonArrowSprite = ConfigureSprite(DungeonArrowSpritePath, 48f, false);
            Sprite tutPlaqueSprite = ConfigureSprite(TutorialPlaquePath, 100f, false, smoothUi: true, spriteBorder: new Vector4(20f, 20f, 20f, 20f));
            Sprite tutKeyBadgeSprite = ConfigureSprite(TutorialKeyBadgePath, 100f, false, smoothUi: true);

            TMP_FontAsset sdfFont = LevelBuilder.EnsureKindFallSdfFont();
            GameObject exitPrefab = LevelBuilder.EnsureLevelExitPrefab();
            GameObject torchPrefab = LevelBuilder.EnsureTorchPrefab();

            Scene level2 = EditorSceneManager.OpenScene(CoopScenePath, OpenSceneMode.Single);

            // Level 1'e ait ateş kristalini kaldır (Level 2 tuzak/platform/çift kilit odaklı)
            DestroyIfFound("FireTriggerCrystal");

            const float groundTopY = -1.7f;
            const float ceilingY = groundTopY + 6.35f;

            // 1. Uzatılmış Derin Zindan Zemini (x = -21 .. +63 -> 84 birim genişlik!)
            GameObject ground = GameObject.Find("Ground");
            if (ground != null)
            {
                ground.transform.position = new Vector3(21.0f, groundTopY - 3.0f, 0f);
                ground.transform.localScale = Vector3.one;
                if (ground.TryGetComponent(out BoxCollider2D gBox)) gBox.size = new Vector2(84f, 6.0f);
                if (ground.TryGetComponent(out SpriteRenderer gSr)) gSr.enabled = false;
                CreateTiled(ground.transform, "DungeonGroundVisual", dungeonGroundSprite, Vector3.zero, new Vector2(84f, 6.0f), 1);
            }

            // 2. Uzatılmış Zindan Arka Planı + Üst Tavan Taş Şeridi
            CreateTiled(null, "DungeonBackground", dungeonBgSprite, new Vector3(21.0f, groundTopY + 4.8f, 5f), new Vector2(92f, 10.2f), -20);
            CreateCeilingBeamStrip("DungeonCeilingBeam", new Vector3(21.0f, ceilingY + 1.15f, 0f), new Vector2(84f, 1.5f), dungeonGroundSprite);

            // 3. Sol ve Sağ Sınır Duvarları (x = -18.2 .. +60.5)
            GameObject wallRight = GameObject.Find("WallRight");
            if (wallRight != null)
            {
                ApplyPillar(wallRight, wallPillarSprite, new Vector3(60.5f, groundTopY + 3.2f, 0f), new Vector3(1.5f, 4.4f, 1f));
                GameObject wallLeft = Object.Instantiate(wallRight);
                wallLeft.name = "WallLeft";
                wallLeft.transform.position = new Vector3(-18.2f, groundTopY + 3.2f, 0f);
            }

            // 4. Genişletilmiş Co-Op Kamera Sınırları
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.transform.position = new Vector3(-13.5f, groundTopY + 2.6f, -10f);
                mainCam.backgroundColor = new Color(0.04f, 0.05f, 0.08f, 1f);
                CoopCameraController camCtrl = mainCam.GetComponent<CoopCameraController>() ?? mainCam.gameObject.AddComponent<CoopCameraController>();
                SerializedObject camSO = new SerializedObject(camCtrl);
                camSO.FindProperty("minZoom").floatValue = 4.4f;
                camSO.FindProperty("maxZoom").floatValue = 6.6f;
                camSO.FindProperty("clampToLevelBounds").boolValue = true;
                camSO.FindProperty("minLevelBounds").vector2Value = new Vector2(-17.5f, -4.4f);
                camSO.FindProperty("maxLevelBounds").vector2Value = new Vector2(59.8f, 8.4f);
                camSO.ApplyModifiedPropertiesWithoutUndo();
            }

            // 5. 2D URP Zindan Işıklandırması & Tüm Bölüme Yayılan Meşaleler
            Light2D globalLight = Object.FindFirstObjectByType<Light2D>();
            if (globalLight != null && globalLight.lightType == Light2D.LightType.Global)
            {
                globalLight.intensity = 0.50f;
                globalLight.color = new Color(0.80f, 0.84f, 0.96f, 1f);
            }

            float[] torchXs = { -14.5f, -5.0f, 2.4f, 9.6f, 16.5f, 24.5f, 31.2f, 38.5f, 45.8f, 55.2f, 58.6f };
            for (int i = 0; i < torchXs.Length; i++)
            {
                SpawnPrefab(torchPrefab, $"DungeonTorch_{i + 1}", new Vector3(torchXs[i], groundTopY + 2.85f, 0f));
            }

            // 6. Giriş Kapısı & Başlangıç Pozisyonları
            if (entryDoorSprite != null)
            {
                GameObject entryDoor = new GameObject("Level1EntryDoor");
                entryDoor.transform.position = new Vector3(-16.2f, groundTopY + 1.25f, 0f);
                entryDoor.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
                SpriteRenderer edSr = entryDoor.AddComponent<SpriteRenderer>();
                edSr.sprite = entryDoorSprite;
                edSr.sortingOrder = -2;
            }
            SetPos("Princess", new Vector3(-14.5f, groundTopY + 0.9f, 0f));
            SetPos("BabyDragon", new Vector3(-14.5f, groundTopY + 2.35f, 0f));

            // =========================================================================
            // BÖLGE 1 (x = -14 .. -3): Lav Çukuru, Yıkılan Platformlar, Düşen Dikenler & Dikenli Sarmaşık
            // =========================================================================
            CreateLavaPool("LavaPool_Z1_A", new Vector3(-10.4f, groundTopY - 0.06f, 0f), lavaSprite, lavaSprite1);
            CreateLavaPool("LavaPool_Z1_B", new Vector3(-7.3f, groundTopY - 0.06f, 0f), lavaSprite, lavaSprite1);

            CreateCrumblingPlatform("Crumble_Z1_1", new Vector3(-10.3f, groundTopY + 0.98f, 0f), crumblingPlatformSprite);
            CreateCrumblingPlatform("Crumble_Z1_2", new Vector3(-7.3f, groundTopY + 1.56f, 0f), crumblingPlatformSprite);

            CreateFallingSpike("FallingSpike_Z1_Lava", new Vector3(-7.3f, ceilingY - 0.15f, 0f), fallingSpikeSprite,
                triggerHalfWidth: 1.55f, periodicInterval: 0f, phaseOffset: 0f, disableTrigger: null);
            CreateFallingSpike("FallingSpike_Z1_Vine", new Vector3(-5.1f, ceilingY - 0.15f, 0f), fallingSpikeSprite,
                triggerHalfWidth: 1.45f, periodicInterval: 0f, phaseOffset: 0f, disableTrigger: null);

            // Zeminden tavana 1:1 piksel oranında uzanan gotik dikenli sarmaşık (96x304 @ 48 PPU -> 2.0 x 6.33 birim, sıfır uzatma!)
            GameObject vineObj = GameObject.Find("BurnableVine");
            if (vineObj != null)
            {
                vineObj.transform.localScale = new Vector3(1.0f, 1.02f, 1f);
                vineObj.transform.position = new Vector3(-3.6f, groundTopY + 3.20f, 0f);
                if (vineObj.TryGetComponent(out SpriteRenderer vSr) && vineSprite != null)
                {
                    vSr.sprite = vineSprite;
                    vSr.color = Color.white;
                    vSr.sortingOrder = 3;
                }
                if (vineObj.TryGetComponent(out BoxCollider2D vCol))
                {
                    vCol.offset = Vector2.zero;
                    vCol.size = new Vector2(1.18f, 6.28f);
                }
            }

            // =========================================================================
            // BÖLGE 2 (x = -3 .. +15): Katlı Platformlar, Lanetli Tuzak Plakası -> Tavan Okları,
            // Buz Duvarı, Kafes & Ejderha İşbirliği ile Kapatılan Duvar Ok Tuzağı
            // =========================================================================
            CreateStonePlatform("Platform_Z2_Low", new Vector3(-0.7f, groundTopY + 1.05f, 0f), stonePlatformSprite);
            CreateStonePlatform("Platform_Z2_High", new Vector3(2.4f, groundTopY + 2.15f, 0f), stonePlatformSprite);
            CreateStonePlatform("Platform_Z2_Mid", new Vector3(5.6f, groundTopY + 1.25f, 0f), stonePlatformSprite);

            // Lanetli Kırmızı Tuzak Plakası: Üstüne basılınca tavandaki 3 ok fırlatıcı aşağı ok yağdırır!
            PressurePlate z2TrapPlate = CreateCustomPlate(
                "TrapPlate_Z2_CeilingArrows", new Vector3(2.4f, groundTopY + 0.12f, 0f),
                trapPlateSprite, onlyPrincess: false, allowDragon: true, releaseDelay: 0.15f,
                releasedColor: Color.white, pressedColor: new Color(1f, 0.35f, 0.35f, 1f),
                isCursedTrap: true);

            CreateLinkedArrowTrap("CeilingArrow_Z2_1", new Vector3(0.9f, ceilingY - 0.10f, 0f),
                arrowDispenserSprite, dungeonArrowSprite, Vector2.down, fireOnTrigger: true,
                triggers: new MonoBehaviour[] { z2TrapPlate }, arrowSpeed: 8.8f, burstCount: 2, burstDelay: 0.22f);
            CreateLinkedArrowTrap("CeilingArrow_Z2_2", new Vector3(2.4f, ceilingY - 0.10f, 0f),
                arrowDispenserSprite, dungeonArrowSprite, Vector2.down, fireOnTrigger: true,
                triggers: new MonoBehaviour[] { z2TrapPlate }, arrowSpeed: 9.2f, burstCount: 2, burstDelay: 0.22f);
            CreateLinkedArrowTrap("CeilingArrow_Z2_3", new Vector3(3.9f, ceilingY - 0.10f, 0f),
                arrowDispenserSprite, dungeonArrowSprite, Vector2.down, fireOnTrigger: true,
                triggers: new MonoBehaviour[] { z2TrapPlate }, arrowSpeed: 8.8f, burstCount: 2, burstDelay: 0.22f);

            // Platformlar arası düşen dikenli engeller
            CreateFallingSpike("FallingSpike_Z2_Mid", new Vector3(5.6f, ceilingY - 0.15f, 0f), fallingSpikeSprite,
                triggerHalfWidth: 1.55f, periodicInterval: 0f, phaseOffset: 0f, disableTrigger: null);
            CreateFallingSpike("FallingSpike_Z2_Ice", new Vector3(7.4f, ceilingY - 0.15f, 0f), fallingSpikeSprite,
                triggerHalfWidth: 1.40f, periodicInterval: 2.8f, phaseOffset: 0.9f, disableTrigger: null);

            // Üstü taş duvarla kapalı Buz Kristali (Ejderha eritmeli)
            GameObject iceObj = GameObject.Find("BurnableIce");
            if (iceObj != null)
            {
                iceObj.transform.localScale = new Vector3(1.42f, 1.42f, 1f);
                iceObj.transform.position = new Vector3(9.2f, groundTopY + 1.1f, 0f);
                if (iceObj.TryGetComponent(out SpriteRenderer iSr))
                {
                    if (iSr.sprite == null && iceSprite != null) iSr.sprite = iceSprite;
                    float bottomOffset = iSr.bounds.min.y - iceObj.transform.position.y;
                    iceObj.transform.position = new Vector3(9.2f, groundTopY - bottomOffset - 0.04f, 0f);
                    float iceTopY = iSr.bounds.max.y;
                    CreateStonePillarWall("IceCeilingWall", new Vector3(9.2f, iceTopY + 2.85f, 0f), new Vector3(1.35f, 1.95f, 1f), wallPillarSprite, 4);
                }
            }

            // Büyülü Demir Kafes (+2 Altın)
            GameObject cageObj = GameObject.Find("Cage");
            if (cageObj != null)
            {
                cageObj.transform.position = new Vector3(11.8f, groundTopY + 0.96f, 0f);
                cageObj.transform.localScale = Vector3.one;
                if (cageObj.TryGetComponent(out SpriteRenderer cSr) && cageSprite != null)
                {
                    cSr.sprite = cageSprite;
                    cSr.color = Color.white;
                    cSr.sortingOrder = 3;
                }
                if (cageObj.TryGetComponent(out BoxCollider2D cCol)) cCol.size = new Vector2(1.75f, 1.85f);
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

            // Yüksek İşbirliği Balkonu + Ejderha Butonu -> Kafes koridorundaki Duvar Ok Tuzağını durdurur!
            CreateStonePlatform("Platform_Z2_DragonSwitch", new Vector3(11.8f, groundTopY + 3.55f, 0f), stonePlatformSprite);
            PressurePlate z2DisarmPlate = CreateCustomPlate(
                "Plate_Z2_DisarmWallArrow", new Vector3(11.8f, groundTopY + 3.92f, 0f),
                plateSprite, onlyPrincess: false, allowDragon: true, releaseDelay: 0.25f,
                releasedColor: Color.white, pressedColor: new Color(0.45f, 1f, 0.65f, 1f),
                isCursedTrap: false);

            // =========================================================================
            // BÖLGE 3 (x = +14.8 .. +31.5): Eğilme Tüneli + Yatay Ok, Lav Uçurumu,
            // Hareketli Köprü & Ejderha Kontrollü İşbirlikçi Asansör Platformu
            // =========================================================================
            CreateCrouchTunnel("CrouchTunnel_Z3", new Vector3(15.6f, groundTopY, 0f), crouchTunnelSprite, wallPillarSprite);

            // Tünelin sol yüzüne monteli Yatay Ok Fırlatıcı (Ejderha üst butona basınca durur; Prenses eğilerek veya kalkanla da geçebilir!)
            CreateLinkedArrowTrap("WallArrow_Z2_CageLane", new Vector3(14.35f, groundTopY + 1.15f, 0f),
                arrowDispenserSprite, dungeonArrowSprite, Vector2.left, fireOnTrigger: false,
                triggers: new MonoBehaviour[] { z2DisarmPlate }, arrowSpeed: 7.4f, burstCount: 1,
                fireInterval: 2.0f, initialDelay: 0.9f);

            // Dev Lav Uçurumu (3 lav havuzu: x = +17.5 .. +27.4)
            CreateLavaPool("LavaPool_Z3_A", new Vector3(19.2f, groundTopY - 0.06f, 0f), lavaSprite, lavaSprite1);
            CreateLavaPool("LavaPool_Z3_B", new Vector3(22.4f, groundTopY - 0.06f, 0f), lavaSprite, lavaSprite1);
            CreateLavaPool("LavaPool_Z3_C", new Vector3(25.6f, groundTopY - 0.06f, 0f), lavaSprite, lavaSprite1);

            // Otomatik Yatay Hareketli Köprü
            CreateMovingPlatform("MovingBridge_Z3_Auto", new Vector3(18.4f, groundTopY + 1.05f, 0f),
                movingPlatformSprite, moveOffset: new Vector3(2.8f, 0f, 0f), speed: 2.1f,
                requireTrigger: false, triggerSource: null);

            CreateFallingSpike("FallingSpike_Z3_Bridge", new Vector3(19.9f, ceilingY - 0.15f, 0f), fallingSpikeSprite,
                triggerHalfWidth: 1.50f, periodicInterval: 2.7f, phaseOffset: 0.3f, disableTrigger: null);

            // Yüksek Ejderha Asansör Butonu -> İşbirlikçi Platformu yukarı kaldırır!
            CreateStonePlatform("Platform_Z3_DragonLiftLedge", new Vector3(24.6f, groundTopY + 4.15f, 0f), stonePlatformSprite, widthScale: 0.85f);
            PressurePlate z3LiftPlate = CreateCustomPlate(
                "Plate_Z3_CoopLift", new Vector3(24.6f, groundTopY + 4.52f, 0f),
                plateSprite, onlyPrincess: false, allowDragon: true, releaseDelay: 0.65f,
                releasedColor: Color.white, pressedColor: new Color(0.45f, 0.95f, 1f, 1f),
                isCursedTrap: false);

            CreateMovingPlatform("MovingLift_Z3_Coop", new Vector3(23.6f, groundTopY + 1.05f, 0f),
                movingPlatformSprite, moveOffset: new Vector3(1.5f, 1.55f, 0f), speed: 2.6f,
                requireTrigger: true, triggerSource: z3LiftPlate);

            // Çıkış kırılan taşı + güvenli yüksek taş balkonu
            CreateCrumblingPlatform("Crumble_Z3_Exit", new Vector3(27.5f, groundTopY + 2.40f, 0f), crumblingPlatformSprite);
            CreateFallingSpike("FallingSpike_Z3_Crumble", new Vector3(27.5f, ceilingY - 0.15f, 0f), fallingSpikeSprite,
                triggerHalfWidth: 1.45f, periodicInterval: 0f, phaseOffset: 0f, disableTrigger: z3LiftPlate);
            CreateStonePlatform("Platform_Z3_Balcony", new Vector3(30.3f, groundTopY + 2.05f, 0f), stonePlatformSprite);

            // =========================================================================
            // BÖLGE 4 (x = +32.5 .. +47.6): İki Katlı Asimetrik İşbirliği Koridoru & Çift Kilitli Geçit!
            // Alt Kat: Prenses (Lav, Kırılan Taşlar, Ejderha'ya Yardım Butonu, Lanetli Tuzak Plakası)
            // Üst Galeri: Ejderha (Üst Sarmaşık, Prenses'in Durdurduğu Ok Yağmuru, Üst Çift Kilit Butonu)
            // =========================================================================
            // Orta Ayırıcı Taş Kat (x = +33.0 .. +45.6, y = groundTopY + 3.45 -> alt katta 2.05+ birim zıplama boşluğu, üstte 2.58 birim uçuş alanı!)
            float[] deckXs = { 34.3f, 36.9f, 39.5f, 42.1f, 44.5f };
            for (int i = 0; i < deckXs.Length; i++)
            {
                CreateStonePlatform($"DividerDeck_Z4_{i + 1}", new Vector3(deckXs[i], groundTopY + 3.45f, 0f), stonePlatformSprite);
            }

            // Alt Kat Lav Çukuru & Kırılan Platformlar
            CreateLavaPool("LavaPool_Z4_Lower", new Vector3(36.3f, groundTopY - 0.06f, 0f), lavaSprite, lavaSprite1);
            CreateCrumblingPlatform("Crumble_Z4_1", new Vector3(35.0f, groundTopY + 0.85f, 0f), crumblingPlatformSprite, widthScale: 0.85f);
            CreateCrumblingPlatform("Crumble_Z4_2", new Vector3(37.6f, groundTopY + 0.85f, 0f), crumblingPlatformSprite, widthScale: 0.85f);

            // Üst Galeri Dikenli Sarmaşığı (96x136 @ 48 PPU -> 1:1 piksel oranı, Ejderha ateş topuyla yakar)
            if (vineObj != null)
            {
                GameObject upperVine = Object.Instantiate(vineObj);
                upperVine.name = "BurnableVine_Z4_Upper";
                upperVine.transform.position = new Vector3(36.5f, groundTopY + 5.05f, 0f);
                upperVine.transform.localScale = new Vector3(0.96f, 0.96f, 1f);
                if (upperVine.TryGetComponent(out SpriteRenderer uvSr) && vineShortSprite != null)
                {
                    uvSr.sprite = vineShortSprite;
                    uvSr.color = Color.white;
                    uvSr.sortingOrder = 3;
                }
                if (upperVine.TryGetComponent(out BoxCollider2D uvCol))
                {
                    uvCol.offset = Vector2.zero;
                    uvCol.size = new Vector2(1.15f, 2.75f);
                }
            }

            // Prenses'in Alt Kat Yardım Butonu -> Üst Galerideki 2 Ok Yağmuru Tuzağını Ejderha için durdurur!
            PressurePlate z4HelpDragonPlate = CreateCustomPlate(
                "Plate_Z4_HelpDragon", new Vector3(39.7f, groundTopY + 0.12f, 0f),
                plateSprite, onlyPrincess: true, allowDragon: false, releaseDelay: 0.35f,
                releasedColor: Color.white, pressedColor: new Color(0.45f, 1f, 0.65f, 1f),
                isCursedTrap: false);

            CreateLinkedArrowTrap("UpperArrow_Z4_1", new Vector3(40.5f, ceilingY - 0.10f, 0f),
                arrowDispenserSprite, dungeonArrowSprite, Vector2.down, fireOnTrigger: false,
                triggers: new MonoBehaviour[] { z4HelpDragonPlate }, arrowSpeed: 7.8f, burstCount: 1,
                fireInterval: 1.75f, initialDelay: 0.4f);
            CreateLinkedArrowTrap("UpperArrow_Z4_2", new Vector3(42.2f, ceilingY - 0.10f, 0f),
                arrowDispenserSprite, dungeonArrowSprite, Vector2.down, fireOnTrigger: false,
                triggers: new MonoBehaviour[] { z4HelpDragonPlate }, arrowSpeed: 7.8f, burstCount: 1,
                fireInterval: 1.75f, initialDelay: 1.25f);

            // Alt Kat Lanetli Tuzak Plakası -> Kapı yanından yatay ok yaylımı fırlatır!
            PressurePlate z4TrapPlate = CreateCustomPlate(
                "TrapPlate_Z4_CorridorArrow", new Vector3(41.8f, groundTopY + 0.12f, 0f),
                trapPlateSprite, onlyPrincess: true, allowDragon: false, releaseDelay: 0.15f,
                releasedColor: Color.white, pressedColor: new Color(1f, 0.35f, 0.35f, 1f),
                isCursedTrap: true);

            CreateLinkedArrowTrap("WallArrow_Z4_LowerTrap", new Vector3(46.85f, groundTopY + 0.92f, 0f),
                arrowDispenserSprite, dungeonArrowSprite, Vector2.left, fireOnTrigger: true,
                triggers: new MonoBehaviour[] { z4TrapPlate }, arrowSpeed: 9.0f, burstCount: 2, burstDelay: 0.24f);

            // Çift Kilitli Geçit Butonları (Alt: Prenses, Üst: Ejderha -> Aynı anda basılınca kapı kalıcı açılır!)
            PressurePlate z4DualPrincessPlate = ConfigureExistingPlate(
                GameObject.Find("PressurePlate"), new Vector3(44.2f, groundTopY + 0.12f, 0f),
                plateSprite, onlyPrincess: true, allowDragon: false, releaseDelay: 0.25f);

            PressurePlate z4DualDragonPlate = CreateCustomPlate(
                "Plate_Z4_DualDragon", new Vector3(44.2f, groundTopY + 3.84f, 0f),
                plateSprite, onlyPrincess: false, allowDragon: true, releaseDelay: 0.25f,
                releasedColor: Color.white, pressedColor: new Color(1f, 0.85f, 0.38f, 1f),
                isCursedTrap: false);

            // Çift Kilitli Demir Parmaklıklı Geçit (x = +47.4 -> Ejderha'nın üst kattan aşağı süzülmesi için rahat 1.6 birim boşluk!)
            ConfigureDualLockGate(
                GameObject.Find("Door"), new Vector3(47.4f, groundTopY + 1.0f, 0f),
                sideGateSprite, wallPillarSprite, groundTopY,
                new MonoBehaviour[] { z4DualPrincessPlate, z4DualDragonPlate });

            // =========================================================================
            // BÖLGE 5 (x = +48.5 .. +59.5): Final Diken & Ok Kaçış Sprinti -> Zümrüt Çıkış Portalı!
            // =========================================================================
            CreateLavaPool("LavaPool_Z5_A", new Vector3(50.7f, groundTopY - 0.06f, 0f), lavaSprite, lavaSprite1);
            CreateLavaPool("LavaPool_Z5_B", new Vector3(53.5f, groundTopY - 0.06f, 0f), lavaSprite, lavaSprite1);

            CreateStonePlatform("Platform_Z5_Step1", new Vector3(49.2f, groundTopY + 1.12f, 0f), stonePlatformSprite, widthScale: 0.88f);
            CreateMovingPlatform("MovingBridge_Z5_Final", new Vector3(51.4f, groundTopY + 1.65f, 0f),
                movingPlatformSprite, moveOffset: new Vector3(1.85f, 0.45f, 0f), speed: 2.3f,
                requireTrigger: false, triggerSource: null);
            CreateCrumblingPlatform("Crumble_Z5_Last", new Vector3(55.0f, groundTopY + 1.35f, 0f), crumblingPlatformSprite, widthScale: 0.90f);

            // Final Ejderha Kurtarma Butonu -> Final ok yağmurunu & 2. düşen dikeni kilitler!
            CreateStonePlatform("Platform_Z5_DragonSave", new Vector3(52.2f, groundTopY + 3.95f, 0f), stonePlatformSprite, widthScale: 0.82f);
            PressurePlate z5SavePlate = CreateCustomPlate(
                "Plate_Z5_DragonSave", new Vector3(52.2f, groundTopY + 4.32f, 0f),
                plateSprite, onlyPrincess: false, allowDragon: true, releaseDelay: 0.40f,
                releasedColor: Color.white, pressedColor: new Color(0.45f, 1f, 0.65f, 1f),
                isCursedTrap: false);

            CreateFallingSpike("FallingSpike_Z5_1", new Vector3(50.7f, ceilingY - 0.15f, 0f), fallingSpikeSprite,
                triggerHalfWidth: 1.45f, periodicInterval: 2.5f, phaseOffset: 0.0f, disableTrigger: null);
            CreateFallingSpike("FallingSpike_Z5_2", new Vector3(53.7f, ceilingY - 0.15f, 0f), fallingSpikeSprite,
                triggerHalfWidth: 1.45f, periodicInterval: 2.5f, phaseOffset: 1.25f, disableTrigger: z5SavePlate);

            CreateLinkedArrowTrap("CeilingArrow_Z5_Final", new Vector3(52.2f, ceilingY - 0.10f, 0f),
                arrowDispenserSprite, dungeonArrowSprite, Vector2.down, fireOnTrigger: false,
                triggers: new MonoBehaviour[] { z5SavePlate }, arrowSpeed: 8.2f, burstCount: 1,
                fireInterval: 2.1f, initialDelay: 0.7f);

            // =========================================================================
            // ÖĞRETİCİ İŞBİRLİĞİ TABELALARI (Keskin SDF ScreenSpaceOverlay)
            // =========================================================================
            CreateHintSign("Hint_L2_Shield", new Vector3(-0.7f, groundTopY + 3.45f, 0f), "tut_l2_shield_key", "tut_l2_shield_desc", tutPlaqueSprite, tutKeyBadgeSprite, sdfFont);
            CreateHintSign("Hint_L2_Disarm", new Vector3(11.8f, groundTopY + 5.15f, 0f), "tut_l2_disarm_key", "tut_l2_disarm_desc", tutPlaqueSprite, tutKeyBadgeSprite, sdfFont);
            CreateHintSign("Hint_L2_Lift", new Vector3(24.6f, groundTopY + 3.05f, 0f), "tut_l2_lift_key", "tut_l2_lift_desc", tutPlaqueSprite, tutKeyBadgeSprite, sdfFont);
            CreateHintSign("Hint_L2_Dual", new Vector3(44.2f, groundTopY + 1.80f, 0f), "tut_l2_dual_key", "tut_l2_dual_desc", tutPlaqueSprite, tutKeyBadgeSprite, sdfFont);

            // =========================================================================
            // TOPLANABİLİR ALTINLAR (14 Altın — Platform, Hava ve Riskli Rotalarda!)
            // =========================================================================
            SpawnCoin("Coin_Z1_Crumble1", new Vector3(-10.3f, groundTopY + 1.72f, 0f), coinSprite);
            SpawnCoin("Coin_Z1_Sky", new Vector3(-8.8f, groundTopY + 3.45f, 0f), coinSprite);
            SpawnCoin("Coin_Z2_HighPlat", new Vector3(2.4f, groundTopY + 2.95f, 0f), coinSprite);
            SpawnCoin("Coin_Z2_MidPlat", new Vector3(5.6f, groundTopY + 2.05f, 0f), coinSprite);
            SpawnCoin("Coin_Z2_DragonLedge", new Vector3(10.8f, groundTopY + 4.35f, 0f), coinSprite);
            SpawnCoin("Coin_Z3_Bridge", new Vector3(19.9f, groundTopY + 2.10f, 0f), coinSprite);
            SpawnCoin("Coin_Z3_LiftTop", new Vector3(25.1f, groundTopY + 3.35f, 0f), coinSprite);
            SpawnCoin("Coin_Z3_Balcony", new Vector3(30.3f, groundTopY + 2.85f, 0f), coinSprite);
            SpawnCoin("Coin_Z4_Lower", new Vector3(36.3f, groundTopY + 1.65f, 0f), coinSprite);
            SpawnCoin("Coin_Z4_Upper1", new Vector3(38.2f, groundTopY + 4.85f, 0f), coinSprite);
            SpawnCoin("Coin_Z4_Upper2", new Vector3(41.4f, groundTopY + 4.85f, 0f), coinSprite);
            SpawnCoin("Coin_Z5_FinalBridge", new Vector3(52.3f, groundTopY + 2.75f, 0f), coinSprite);
            SpawnCoin("Coin_Z5_Victory1", new Vector3(56.0f, groundTopY + 0.85f, 0f), coinSprite);
            SpawnCoin("Coin_Z5_Victory2", new Vector3(56.6f, groundTopY + 1.55f, 0f), coinSprite);

            // =========================================================================
            // ZÜMRÜT ÇIKIŞ PORTALI -> Level_03 (x = +57.8)
            // =========================================================================
            if (exitPrefab != null)
            {
                GameObject exitObj = (GameObject)PrefabUtility.InstantiatePrefab(exitPrefab);
                exitObj.name = "LevelExit";
                exitObj.transform.position = new Vector3(57.8f, groundTopY + 1.5f, 0f);
                exitObj.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
                if (exitObj.TryGetComponent(out LevelExitTrigger exitTrigger))
                {
                    SerializedObject eSO = new SerializedObject(exitTrigger);
                    eSO.FindProperty("nextSceneName").stringValue = "Level_03";
                    eSO.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Atmosfer Parçacıkları (tüm 78 birimlik genişlik) + Ortak SDF HUD + Buzlu Ok Tuzağı
            GameObject fxObj = new GameObject("DungeonAtmosphereFX");
            DungeonAtmosphereFX fx = fxObj.AddComponent<DungeonAtmosphereFX>();
            SerializedObject fxSO = new SerializedObject(fx);
            fxSO.FindProperty("areaMin").vector2Value = new Vector2(-17f, -1.4f);
            fxSO.FindProperty("areaMax").vector2Value = new Vector2(59f, 6.4f);
            fxSO.FindProperty("moteCount").intValue = 72;
            fxSO.ApplyModifiedPropertiesWithoutUndo();

            GameObject hudObj = new GameObject("CoopHudUI");
            CoopHudUI hud = hudObj.AddComponent<CoopHudUI>();
            LevelBuilder.ApplyUnifiedHudTheme(hud);

            Sprite iceArrowSprite = ConfigureSprite("Assets/Art/Props/IceArrow.png", 48f, false);
            GameObject arrowTrapObj = new GameObject("IceArrowTrap");
            IceArrowTrap arrowTrap = arrowTrapObj.AddComponent<IceArrowTrap>();
            SerializedObject atSO = new SerializedObject(arrowTrap);
            if (iceArrowSprite != null) atSO.FindProperty("arrowSprite").objectReferenceValue = iceArrowSprite;
            atSO.FindProperty("minInterval").floatValue = 3.8f;
            atSO.FindProperty("maxInterval").floatValue = 5.6f;
            atSO.FindProperty("spawnRelativeToDragon").boolValue = true;
            atSO.FindProperty("spawnOffsetAhead").floatValue = 11.5f;
            atSO.FindProperty("maxSpawnX").floatValue = 59.0f;
            atSO.FindProperty("minTargetX").floatValue = -11.0f;
            atSO.FindProperty("maxTargetX").floatValue = 54.0f;
            atSO.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(Level2Path)!);
            EditorSceneManager.SaveScene(level2, Level2Path);
            IntroSceneBuilder.EnsureSceneInBuildSettings(Level2Path, insertAtStart: false);
            AssetDatabase.Refresh();

            Debug.Log($"[KindFall] Genişletilmiş 5 Bölgeli Level_02 (Zindandan Kaçış) oluşturuldu: {Level2Path}");
        }

        // =========================================================================
        // YARDIMCI KURUCU METODLAR
        // =========================================================================

        private static void CreateStonePlatform(string name, Vector3 pos, Sprite sprite, float widthScale = 1f)
        {
            GameObject obj = new GameObject(name);
            int groundLayer = LayerMask.NameToLayer("Ground");
            obj.layer = groundLayer >= 0 ? groundLayer : 0;
            obj.transform.position = pos;
            obj.transform.localScale = new Vector3(widthScale, 1f, 1f);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite != null ? sprite : CreateSolidSprite();
            sr.color = Color.white;
            sr.sortingOrder = 2;

            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.58f, 0.56f);
            col.offset = new Vector2(0f, 0.04f);
        }

        private static void CreateCrumblingPlatform(string name, Vector3 pos, Sprite sprite, float widthScale = 1f)
        {
            GameObject obj = new GameObject(name);
            int groundLayer = LayerMask.NameToLayer("Ground");
            obj.layer = groundLayer >= 0 ? groundLayer : 0;
            obj.transform.position = pos;
            obj.transform.localScale = new Vector3(widthScale, 1f, 1f);

            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.52f, 0.54f);
            col.offset = new Vector2(0f, 0.04f);

            GameObject vis = new GameObject("Visual");
            vis.transform.SetParent(obj.transform, false);
            SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = sprite != null ? sprite : CreateSolidSprite();
            sr.color = Color.white;
            sr.sortingOrder = 2;

            CrumblingPlatform crumble = obj.AddComponent<CrumblingPlatform>();
            SerializedObject so = new SerializedObject(crumble);
            so.FindProperty("visualRenderer").objectReferenceValue = sr;
            so.FindProperty("shakeDuration").floatValue = 0.72f;
            so.FindProperty("respawnDelay").floatValue = 2.8f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateMovingPlatform(string name, Vector3 pos, Sprite sprite, Vector3 moveOffset, float speed, bool requireTrigger, MonoBehaviour triggerSource)
        {
            GameObject obj = new GameObject(name);
            int groundLayer = LayerMask.NameToLayer("Ground");
            obj.layer = groundLayer >= 0 ? groundLayer : 0;
            obj.transform.position = pos;

            Rigidbody2D rb = obj.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.56f, 0.56f);
            col.offset = new Vector2(0f, 0.04f);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite != null ? sprite : CreateSolidSprite();
            sr.color = Color.white;
            sr.sortingOrder = 3;

            GameObject lightObj = new GameObject("RuneGlow");
            lightObj.transform.SetParent(obj.transform, false);
            Light2D light2d = lightObj.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Point;
            light2d.color = requireTrigger ? new Color(1f, 0.62f, 0.25f, 1f) : new Color(0.45f, 0.92f, 1f, 1f);
            light2d.intensity = 0.75f;
            light2d.pointLightInnerRadius = 0.35f;
            light2d.pointLightOuterRadius = 2.2f;

            MovingPlatform mp = obj.AddComponent<MovingPlatform>();
            SerializedObject so = new SerializedObject(mp);
            so.FindProperty("moveOffset").vector3Value = moveOffset;
            so.FindProperty("moveSpeed").floatValue = speed;
            so.FindProperty("endpointWait").floatValue = 0.45f;
            so.FindProperty("requireTrigger").boolValue = requireTrigger;
            so.FindProperty("triggerSource").objectReferenceValue = triggerSource;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("runeLight").objectReferenceValue = light2d;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateCrouchTunnel(string name, Vector3 groundAnchorPos, Sprite tunnelSprite, Sprite pillarSprite)
        {
            const float clearance = 1.24f;
            const float blockHeight = 2.60f;
            const float tunnelWidth = 2.40f;

            GameObject root = new GameObject(name);
            root.transform.position = groundAnchorPos;

            GameObject roof = new GameObject($"{name}_Roof");
            roof.transform.SetParent(root.transform, false);
            int wallLayer = LayerMask.NameToLayer("Wall");
            roof.layer = wallLayer >= 0 ? wallLayer : 0;
            roof.transform.localPosition = new Vector3(0f, clearance + blockHeight * 0.5f, 0f);

            SpriteRenderer sr = roof.AddComponent<SpriteRenderer>();
            sr.sprite = tunnelSprite != null ? tunnelSprite : CreateSolidSprite();
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(tunnelWidth, blockHeight);
            sr.sortingOrder = 4;

            BoxCollider2D col = roof.AddComponent<BoxCollider2D>();
            col.size = new Vector2(tunnelWidth - 0.08f, blockHeight - 0.06f);

            // Arka derinlik sütunları (görsel çerçeve)
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject bgCol = new GameObject($"{name}_Support_{(side < 0 ? "L" : "R")}");
                bgCol.transform.SetParent(root.transform, false);
                bgCol.transform.localPosition = new Vector3(side * (tunnelWidth * 0.44f), 0.72f, 0f);
                bgCol.transform.localScale = new Vector3(0.45f, 0.56f, 1f);
                SpriteRenderer bSr = bgCol.AddComponent<SpriteRenderer>();
                bSr.sprite = pillarSprite;
                bSr.color = new Color(0.52f, 0.56f, 0.62f, 1f);
                bSr.sortingOrder = -2;
            }
        }

        private static void CreateFallingSpike(string name, Vector3 pos, Sprite spikeSprite, float triggerHalfWidth, float periodicInterval, float phaseOffset, MonoBehaviour disableTrigger)
        {
            GameObject obj = new GameObject(name);
            obj.transform.position = pos;

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = spikeSprite != null ? spikeSprite : CreateSolidSprite();
            sr.color = Color.white;
            sr.sortingOrder = 6;

            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.76f, 1.12f);

            GameObject lightObj = new GameObject("SpikeWarningLight");
            lightObj.transform.SetParent(obj.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            Light2D light2d = lightObj.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Point;
            light2d.color = new Color(1f, 0.28f, 0.32f, 1f);
            light2d.intensity = 0.55f;
            light2d.pointLightInnerRadius = 0.2f;
            light2d.pointLightOuterRadius = 1.9f;

            FallingSpikeHazard hazard = obj.AddComponent<FallingSpikeHazard>();
            SerializedObject so = new SerializedObject(hazard);
            so.FindProperty("triggerHalfWidth").floatValue = triggerHalfWidth;
            so.FindProperty("triggerDepth").floatValue = 7.0f;
            so.FindProperty("periodicInterval").floatValue = periodicInterval;
            so.FindProperty("phaseOffset").floatValue = phaseOffset;
            so.FindProperty("warningDuration").floatValue = 0.45f;
            so.FindProperty("disableTriggerSource").objectReferenceValue = disableTrigger;
            so.FindProperty("visualRenderer").objectReferenceValue = sr;
            so.FindProperty("warningLight").objectReferenceValue = light2d;
            so.FindProperty("stopLayers").intValue = LayerMask.GetMask("Ground");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateLinkedArrowTrap(
            string name, Vector3 pos, Sprite dispenserSprite, Sprite arrowSprite,
            Vector2 fireDir, bool fireOnTrigger, MonoBehaviour[] triggers,
            float arrowSpeed = 8.4f, int burstCount = 1, float burstDelay = 0.22f,
            float fireInterval = 2.0f, float initialDelay = 0.6f)
        {
            GameObject obj = new GameObject(name);
            obj.transform.position = pos;

            // ArrowDispenser.png ağız kısmı varsayılan olarak AŞAĞI (Vector2.down) bakar -> yöne çevir
            float rotZ = Vector2.SignedAngle(Vector2.down, fireDir.normalized);
            obj.transform.rotation = Quaternion.Euler(0f, 0f, rotZ);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = dispenserSprite != null ? dispenserSprite : CreateSolidSprite();
            sr.color = Color.white;
            sr.sortingOrder = 6;

            GameObject lightObj = new GameObject("TrapStatusLight");
            lightObj.transform.SetParent(obj.transform, false);
            Light2D light2d = lightObj.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Point;
            light2d.color = new Color(1f, 0.26f, 0.28f, 1f);
            light2d.intensity = 0.9f;
            light2d.pointLightInnerRadius = 0.2f;
            light2d.pointLightOuterRadius = 1.9f;

            LinkedArrowTrap trap = obj.AddComponent<LinkedArrowTrap>();
            SerializedObject so = new SerializedObject(trap);
            so.FindProperty("fireOnTrigger").boolValue = fireOnTrigger;
            so.FindProperty("arrowSprite").objectReferenceValue = arrowSprite;
            so.FindProperty("fireDirection").vector2Value = fireDir.normalized;
            so.FindProperty("arrowSpeed").floatValue = arrowSpeed;
            so.FindProperty("burstCount").intValue = burstCount;
            so.FindProperty("burstDelay").floatValue = burstDelay;
            so.FindProperty("fireInterval").floatValue = fireInterval;
            so.FindProperty("initialDelay").floatValue = initialDelay;
            so.FindProperty("dispenserRenderer").objectReferenceValue = sr;
            so.FindProperty("statusLight").objectReferenceValue = light2d;

            if (triggers != null && triggers.Length > 0)
            {
                SerializedProperty listProp = so.FindProperty("triggerSources");
                listProp.arraySize = triggers.Length;
                for (int i = 0; i < triggers.Length; i++)
                {
                    listProp.GetArrayElementAtIndex(i).objectReferenceValue = triggers[i];
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static PressurePlate CreateCustomPlate(
            string name, Vector3 pos, Sprite sprite, bool onlyPrincess, bool allowDragon,
            float releaseDelay, Color releasedColor, Color pressedColor, bool isCursedTrap)
        {
            GameObject obj = new GameObject(name);
            obj.transform.position = pos;

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite != null ? sprite : CreateSolidSprite();
            sr.color = releasedColor;
            sr.sortingOrder = 5;

            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.offset = new Vector2(0f, 0.08f);
            col.size = new Vector2(isCursedTrap ? 1.12f : 0.92f, 0.30f);

            // Görsel parıltı (lanetli tuzak: kırmızı, işbirliği butonu: altın/zümrüt)
            GameObject glowObj = new GameObject("PlateGlow");
            glowObj.transform.SetParent(obj.transform, false);
            Light2D glow = glowObj.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = isCursedTrap ? new Color(1f, 0.22f, 0.28f, 1f) : new Color(0.95f, 0.82f, 0.38f, 1f);
            glow.intensity = isCursedTrap ? 0.85f : 0.65f;
            glow.pointLightInnerRadius = 0.2f;
            glow.pointLightOuterRadius = 1.6f;

            PressurePlate plate = obj.AddComponent<PressurePlate>();
            SerializedObject so = new SerializedObject(plate);
            so.FindProperty("onlyPrincess").boolValue = onlyPrincess;
            so.FindProperty("allowDragon").boolValue = allowDragon;
            so.FindProperty("releaseDelay").floatValue = releaseDelay;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("releasedColor").colorValue = releasedColor;
            so.FindProperty("pressedColor").colorValue = pressedColor;
            so.ApplyModifiedPropertiesWithoutUndo();
            return plate;
        }

        private static PressurePlate ConfigureExistingPlate(GameObject plateObj, Vector3 pos, Sprite sprite, bool onlyPrincess, bool allowDragon, float releaseDelay)
        {
            if (plateObj == null)
            {
                return CreateCustomPlate("Plate_Z4_DualPrincess", pos, sprite, onlyPrincess, allowDragon, releaseDelay, Color.white, new Color(1f, 0.85f, 0.38f, 1f), false);
            }

            plateObj.name = "Plate_Z4_DualPrincess";
            plateObj.transform.position = pos;
            foreach (SpriteRenderer sr in plateObj.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.sprite = sprite;
                sr.color = Color.white;
                sr.sortingOrder = 5;
            }
            if (plateObj.TryGetComponent(out BoxCollider2D pCol))
            {
                pCol.offset = new Vector2(0f, 0.08f);
                pCol.size = new Vector2(0.92f, 0.30f);
            }
            if (plateObj.TryGetComponent(out PressurePlate plate))
            {
                SerializedObject pSO = new SerializedObject(plate);
                pSO.FindProperty("onlyPrincess").boolValue = onlyPrincess;
                pSO.FindProperty("allowDragon").boolValue = allowDragon;
                pSO.FindProperty("releaseDelay").floatValue = releaseDelay;
                pSO.FindProperty("releasedColor").colorValue = Color.white;
                pSO.FindProperty("pressedColor").colorValue = new Color(1f, 0.85f, 0.38f, 1f);
                pSO.ApplyModifiedPropertiesWithoutUndo();
                return plate;
            }
            return null;
        }

        private static void ConfigureDualLockGate(GameObject doorObj, Vector3 pos, Sprite sideGateSprite, Sprite wallPillarSprite, float groundTopY, MonoBehaviour[] triggers)
        {
            if (doorObj == null) return;

            doorObj.transform.position = pos;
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
                dSO.FindProperty("stayOpenOnceOpened").boolValue = true;
                dSO.FindProperty("instantClose").boolValue = false;
                dSO.FindProperty("openOffset").vector3Value = new Vector3(0f, 2.25f, 0f);
                dSO.FindProperty("shrinkYOnOpen").boolValue = false;
                dSO.FindProperty("clipBarsIntoArch").boolValue = false;
                if (barsTr != null) dSO.FindProperty("doorTransform").objectReferenceValue = barsTr;

                SerializedProperty sourcesProp = dSO.FindProperty("triggerSources");
                sourcesProp.arraySize = triggers.Length;
                for (int i = 0; i < triggers.Length; i++)
                {
                    sourcesProp.GetArrayElementAtIndex(i).objectReferenceValue = triggers[i];
                }
                dSO.ApplyModifiedPropertiesWithoutUndo();
            }

            // Çift kilitli kapı üstü duvar engeli (tavana kadar tam kapalı, birlikte açmak şart!)
            CreateStonePillarWall("DoorLintel_Z4", new Vector3(pos.x, groundTopY + 4.45f, 0f), new Vector3(1.15f, 1.55f, 1f), wallPillarSprite, 5);
        }

        private static void CreateHintSign(string name, Vector3 pos, string keyId, string descId, Sprite plaqueSprite, Sprite keyBadgeSprite, TMP_FontAsset sdfFont)
        {
            GameObject obj = new GameObject(name);
            obj.transform.position = pos;
            TutorialPromptZone prompt = obj.AddComponent<TutorialPromptZone>();
            SerializedObject so = new SerializedObject(prompt);
            so.FindProperty("keyLocalizationId").stringValue = keyId;
            so.FindProperty("descLocalizationId").stringValue = descId;
            so.FindProperty("plaqueSprite").objectReferenceValue = plaqueSprite;
            so.FindProperty("keyBadgeSprite").objectReferenceValue = keyBadgeSprite;
            so.FindProperty("sdfFont").objectReferenceValue = sdfFont;
            so.FindProperty("triggerRadius").floatValue = 4.6f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateCeilingBeamStrip(string name, Vector3 pos, Vector2 size, Sprite tileSprite)
        {
            GameObject beam = new GameObject(name);
            int wallLayer = LayerMask.NameToLayer("Wall");
            beam.layer = wallLayer >= 0 ? wallLayer : 0;
            beam.transform.position = pos;

            SpriteRenderer sr = beam.AddComponent<SpriteRenderer>();
            sr.sprite = tileSprite != null ? tileSprite : CreateSolidSprite();
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.color = new Color(0.55f, 0.58f, 0.66f, 1f);
            sr.sortingOrder = 5;

            BoxCollider2D col = beam.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void CreateLavaPool(string name, Vector3 pos, Sprite lavaSprite, Sprite lavaSprite1)
        {
            GameObject lava = new GameObject(name);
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
            lightObj.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            Light2D light2d = lightObj.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Point;
            light2d.color = new Color(1f, 0.38f, 0.08f, 1f);
            light2d.intensity = 1.35f;
            light2d.pointLightInnerRadius = 0.6f;
            light2d.pointLightOuterRadius = 4.2f;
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

        private static void ApplyPillar(GameObject obj, Sprite pillarSprite, Vector3 pos, Vector3 scale)
        {
            obj.transform.position = pos;
            obj.transform.localScale = scale;
            if (obj.TryGetComponent(out SpriteRenderer sr) && pillarSprite != null)
            {
                sr.sprite = pillarSprite;
                sr.color = Color.white;
                sr.sortingOrder = 2;
            }
            if (obj.TryGetComponent(out BoxCollider2D col)) col.size = new Vector2(0.88f, 3.0f);
        }

        private static void CreateTiled(Transform parent, string name, Sprite sprite, Vector3 pos, Vector2 size, int order)
        {
            GameObject obj = new GameObject(name);
            if (parent != null)
            {
                obj.transform.SetParent(parent, false);
                obj.transform.localPosition = pos;
            }
            else
            {
                obj.transform.position = pos;
            }
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = order;
        }

        private static Sprite ConfigureSprite(string path, float ppu, bool fullRect, bool smoothUi = false, Vector4 spriteBorder = default)
        {
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = ppu;
                imp.filterMode = smoothUi ? FilterMode.Bilinear : FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                if (spriteBorder != Vector4.zero) imp.spriteBorder = spriteBorder;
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

        private static Sprite CreateSolidSprite()
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color[] cols = new Color[16];
            for (int i = 0; i < cols.Length; i++) cols[i] = new Color(0.95f, 0.35f, 0.1f, 1f);
            tex.SetPixels(cols);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }
    }
}
