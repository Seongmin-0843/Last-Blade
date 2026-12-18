using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Sprites/ui_custom/UI_적용_방법.md 대로 GameScene의 Canvas UI와 TitleScene 전체를 만든다.
/// 메뉴 Last Blade > Build UI. 다시 실행하면 만든 패널을 지우고 새로 만든다(TouchControls는 그림·위치만 고친다).
/// TitleScene은 매번 통째로 새로 만들어 덮어쓴다. 두 씬을 Build Settings에 타이틀 → 게임 순서로 넣는다.
/// 좌표는 시안 기준 1280×720, 왼쪽 위 (0,0).
/// </summary>
public static class UIBuilder
{
    const float W = 1280f, H = 720f;
    const string Custom = "Assets/Sprites/ui_custom/";
    const string Pack = "Assets/Sprites/ui (new)/";
    const string GameScenePath = "Assets/Scenes/GameScene.unity";
    const string TitleScenePath = "Assets/Scenes/TitleScene.unity";

    static readonly Color White = Color.white;
    static readonly Color Gray = Hex("9BADB7");
    static readonly Color DarkGray = Hex("6E8896");
    static readonly Color Gold = Hex("F0B232");
    static readonly Color Sky = Hex("8FD0F5");
    static readonly Color Red = Hex("AC3232");
    static readonly Color Ink = Hex("10171D");

    static readonly string[] Rebuilt = { "HudPanel", "LevelUpPanel", "StartPanel", "PausePanel", "GameOverPanel", "TitlePanel", "RecordPanel", "SettingsPanel", "PortraitNotice" };

    static Font font;

    [MenuItem("Last Blade/Build UI")]
    public static void Build()
    {
        // 열려 있는 씬에 저장 안 한 변경이 있으면 먼저 물어본다(취소하면 아무것도 안 한다)
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        ConfigureImports();
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Font/NanumGothic.ttf");

        Scene game = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        BuildGameScene();
        EditorSceneManager.SaveScene(game);

        // GameScene을 닫고 만든다. 같이 열려 있으면 Global Light 2D가 두 개로 잡혀 경고가 뜬다.
        Scene title = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildTitleScene();
        EditorSceneManager.SaveScene(title, TitleScenePath);
        EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(TitleScenePath, true),
            new EditorBuildSettingsScene(GameScenePath, true),
        };

        Debug.Log("[UIBuilder] GameScene UI와 TitleScene을 만들고 저장했어요. Build Settings: TitleScene → GameScene.");
    }

    static void BuildGameScene()
    {
        Canvas canvas = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(c => c.isRootCanvas);
        Transform root = canvas.transform;
        SetupScaler(canvas.GetComponent<CanvasScaler>());

        foreach (string name in Rebuilt)
        {
            Transform old = root.Find(name);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }

        // 에디터의 GetComponent는 없을 때 가짜 null을 줘서 ??를 못 쓴다
        var ui = canvas.GetComponent<UIManager>();
        if (ui == null) ui = canvas.gameObject.AddComponent<UIManager>();
        var uiSo = new SerializedObject(ui);

        Transform hud = BuildHud(root, uiSo);
        Transform touch = RestyleTouchControls(root, uiSo);
        Transform levelUp = BuildLevelUp(root);
        Transform settings = BuildSettings(root);
        Transform pause = BuildPause(root, uiSo, settings.gameObject);
        Transform over = BuildGameOver(root, uiSo);
        Transform portrait = BuildPortrait(root);

        // 뒤에 있을수록 위에 그려진다
        Transform[] order = { hud, touch, levelUp, pause, settings, over, portrait };
        for (int i = 0; i < order.Length; i++) order[i].SetSiblingIndex(i);

        Set(uiSo, "player", Find<PlayerHealth>());
        Set(uiSo, "experience", Find<ExperienceManager>());
        Set(uiSo, "skills", Find<PlayerSkills>());
        Set(uiSo, "dash", Find<DashSkill>());
        Set(uiSo, "slotOn", Sprite(Custom + "ability_slot.png"));
        Set(uiSo, "slotOff", Sprite(Custom + "ability_slot_off.png"));
        Set(uiSo, "slotMax", Sprite(Custom + "ability_slot_max.png"));
        Set(uiSo, "pipOn", Sprite(Custom + "pip_on.png"));
        Set(uiSo, "pipOff", Sprite(Custom + "pip_off.png"));
        uiSo.ApplyModifiedPropertiesWithoutUndo();

        BuildAudio("Game");

        var gm = new SerializedObject(Find<GameManager>());
        Set(gm, "portraitNotice", portrait.gameObject);
        gm.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
    }

    static void SetupScaler(CanvasScaler scaler)
    {
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(W, H);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;
        scaler.referencePixelsPerUnit = 64f; // PPU 16 스프라이트가 정확히 4배
        EditorUtility.SetDirty(scaler);
    }

    // ───────────────────────── 타이틀 씬 ─────────────────────────

    /// <summary>지금 활성인 빈 씬에 카메라·조명·바닥·Canvas·EventSystem·타이틀 UI를 만든다.</summary>
    static void BuildTitleScene()
    {
        // 카메라: GameScene과 같은 Pixel Perfect 설정
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        camGo.transform.position = new Vector3(0, 0, -10);
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        var ppc = camGo.AddComponent<PixelPerfectCamera>();
        ppc.assetsPPU = 16;
        ppc.refResolutionX = 320;
        ppc.refResolutionY = 180;
        ppc.gridSnapping = PixelPerfectCamera.GridSnapping.None;
        ppc.cropFrame = PixelPerfectCamera.CropFrame.None;
        camGo.AddComponent<AudioListener>();

        var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;

        // 바닥: 게임 맵과 같은 랜덤 바닥 타일
        var grid = new GameObject("Grid").AddComponent<Grid>();
        var floorGo = new GameObject("floor");
        floorGo.transform.SetParent(grid.transform, false);
        var tilemap = floorGo.AddComponent<Tilemap>();
        floorGo.AddComponent<TilemapRenderer>().sortingOrder = -10;
        var floorTile = AssetDatabase.LoadAssetAtPath<TileBase>("Assets/Sprites/tiles/tilesmap/Floor_Random.asset");
        for (int x = -15; x < 15; x++)
            for (int y = -9; y < 9; y++)
                tilemap.SetTile(new Vector3Int(x, y, 0), floorTile);

        BuildTitleMonsters();
        BuildAudio("Title");

        var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        events.GetComponent<EventSystem>().sendNavigationEvents = false; // 게임 씬과 같게

        var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.layer = LayerMask.NameToLayer("UI");
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        SetupScaler(canvasGo.GetComponent<CanvasScaler>());
        Transform root = canvasGo.transform;

        var titleUi = new SerializedObject(canvasGo.AddComponent<TitleUI>());
        Transform title = BuildTitle(root, titleUi);
        BuildRecord(root, titleUi);
        GameObject settings = BuildSettings(root).gameObject;
        OpenOnClick(MenuButton(title, "SettingsButton", "SETTINGS", 496, 554), settings);
        Set(titleUi, "portraitNotice", BuildPortrait(root).gameObject);
    }

    /// <summary>
    /// 타이틀 바닥 위 장식 몬스터. 로고(위)·버튼(가운데 x ±2.25)을 피해 아래쪽과 양옆에 둔다.
    /// 그림+애니메이터만 붙인다(Enemy 스크립트 없음 → 움직이지 않음). 가운데를 보게 X flip.
    /// </summary>
    static void BuildTitleMonsters()
    {
        var types = new (string name, string sprite, string controller, Vector2[] at)[]
        {
            ("Slime", "Assets/Sprites/enemies/slime/slime_run_anim_f0.png", "Slime",
                new[] { new Vector2(-7.5f, -1.5f), new Vector2(5.5f, -3.8f), new Vector2(-3.8f, -4.2f) }),
            ("Goblin", "Assets/Sprites/enemies/goblin/goblin_run_anim_f0.png", "Goblin",
                new[] { new Vector2(-6f, -3.5f), new Vector2(7.5f, -1.2f), new Vector2(3.6f, -2.2f) }),
            ("FlyingCreature", "Assets/Sprites/enemies/flying creature/fly_anim_f0.png", "FlyingCreature",
                new[] { new Vector2(-9f, 0.2f), new Vector2(8.8f, -3f), new Vector2(-4f, -1f) }),
        };

        var parent = new GameObject("Monsters").transform;
        foreach (var t in types)
        {
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"Assets/Animations/{t.controller}.controller");
            Sprite sprite = Sprite(t.sprite);
            for (int i = 0; i < t.at.Length; i++)
            {
                var go = new GameObject($"{t.name}{i + 1}");
                go.transform.SetParent(parent, false);
                go.transform.position = t.at[i];
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.flipX = t.at[i].x > 0;
                go.AddComponent<Animator>().runtimeAnimatorController = controller;
                go.AddComponent<RandomAnimOffset>();
            }
        }
    }

    // ───────────────────────── 소리·페이드 ─────────────────────────

    const string Sounds = "Assets/Sounds/";

    static AudioClip Clip(string name)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Sounds + name + ".mp3");
        if (clip == null) Debug.LogError($"[UIBuilder] 소리가 없어요: {Sounds}{name}.mp3");
        return clip;
    }

    /// <summary>지금 씬에 SceneFader와 Sound(BGM + 효과음)를 만든다. 있던 것은 지우고 새로 만든다.</summary>
    static void BuildAudio(string bgmName)
    {
        foreach (string name in new[] { "Sound", "SceneFader" })
        {
            GameObject old = GameObject.Find(name);
            if (old != null) Object.DestroyImmediate(old);
        }

        new GameObject("SceneFader", typeof(RectTransform), typeof(SceneFader));

        var go = new GameObject("Sound");
        var bgm = go.AddComponent<AudioSource>();
        bgm.clip = Clip(bgmName);
        bgm.loop = true;
        bgm.playOnAwake = true;
        bgm.volume = 0.5f;
        var sfx = go.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        var so = new SerializedObject(go.AddComponent<Sound>());
        Set(so, "bgm", bgm);
        Set(so, "sfx", sfx);
        SetArray(so, "attack", new Object[] { Clip("Attack_1"), Clip("Attack_2"), Clip("Attack_3") });
        Set(so, "click", Clip("Click"));
        Set(so, "dash", Clip("Dash"));
        Set(so, "death", Clip("Death"));
        Set(so, "expPickUp", Clip("ExpPickUp"));
        Set(so, "playerHit", Clip("PlayerHit"));
        Set(so, "levelUp", Clip("LevelUp"));
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ───────────────────────── 임포트 설정 ─────────────────────────

    static void ConfigureImports()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Custom.TrimEnd('/') }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            bool smooth = path.EndsWith("title_logo.png") || path.EndsWith("vignette.png");

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = smooth ? 100 : 16;
            importer.filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            if (path.EndsWith("xp_bar_bg.png") || path.EndsWith("tag_bg.png"))
                importer.spriteBorder = new Vector4(1, 1, 1, 1);

            importer.SaveAndReimport();
        }

        // BGM은 길어서 통째로 풀어 두면 모바일 메모리를 많이 먹는다 → 스트리밍
        foreach (string name in new[] { "Title", "Game" })
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(Sounds + name + ".mp3");
            if (importer == null) continue;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (settings.loadType == AudioClipLoadType.Streaming) continue;
            settings.loadType = AudioClipLoadType.Streaming;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
    }

    // ───────────────────────── 화면들 ─────────────────────────

    static Transform BuildHud(Transform root, SerializedObject ui)
    {
        RectTransform hud = Panel(root, "HudPanel");
        Set(ui, "hud", hud.gameObject);

        // 경험치 바: 위쪽 전체 폭
        Image xpBg = Img(hud, "XpBar", Sprite(Custom + "xp_bar_bg.png"), Image.Type.Sliced);
        StretchTop(xpBg.rectTransform, 36);
        Image xpFill = Img(xpBg.transform, "Fill", Sprite(Custom + "xp_bar_fill.png"), Image.Type.Filled);
        StretchTop(xpFill.rectTransform, 32);
        xpFill.fillMethod = Image.FillMethod.Horizontal;
        xpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        xpFill.fillAmount = 0.5f;
        Set(ui, "xpFill", xpFill);

        // 체력 틀(3배) + 칸 4개
        Image frame = Img(hud, "HealthFrame", Sprite(Pack + "health_ui.png"));
        Place(frame.rectTransform, 0, 1, 20, 52, 240, 48);
        var segments = new Object[4];
        for (int i = 0; i < 4; i++)
        {
            Image seg = Img(frame.transform, "Hp" + (i + 1), Sprite(Custom + "hp_fill.png"), Image.Type.Filled);
            Place(seg.rectTransform, 0, 1, 57 + 45 * i, 12, 39, 21);
            seg.fillMethod = Image.FillMethod.Horizontal;
            seg.fillOrigin = (int)Image.OriginHorizontal.Left;
            segments[i] = seg;
        }
        SetArray(ui, "hpSegments", segments);

        Text hp = Label(hud, "HpText", "100<size=18><color=#9BADB7> / 100</color></size>", 24, White, TextAnchor.UpperLeft, 2);
        Place(hp.rectTransform, 0, 1, 272, 58, 240, 34);
        Set(ui, "hpText", hp);

        Text level = Label(hud, "LevelText", "Lv 0", 26, Sky, TextAnchor.UpperLeft, 2);
        Place(level.rectTransform, 0, 1, 20, 108, 400, 36);
        Set(ui, "levelText", level);

        Text time = Label(hud, "TimeText", "00:00", 64, White, TextAnchor.UpperCenter, 4);
        Place(time.rectTransform, 0.5f, 1, 440, 48, 400, 80);
        Set(ui, "timeText", time);

        Text record = Label(hud, "NewRecordNotice", "신기록!", 34, Gold, TextAnchor.UpperCenter, 3);
        Place(record.rectTransform, 0.5f, 1, 440, 124, 400, 44);
        record.gameObject.SetActive(false);
        Set(ui, "newRecordNotice", record.gameObject);

        Text kill = Label(hud, "KillText", "<size=20><color=#9BADB7>KILL</color></size> 0", 34, White, TextAnchor.UpperRight, 2);
        Place(kill.rectTransform, 1, 1, 940, 52, 240, 48);
        Set(ui, "killText", kill);

        Button pause = SpriteButton(hud, "PauseButton", Pack + "pause_button.png", Pack + "pause_button_press.png");
        Place((RectTransform)pause.transform, 1, 1, 1208, 52, 48, 48);
        Set(ui, "pauseButton", pause);

        BuildAbilityPanel(hud, ui);
        return hud;
    }

    static void BuildAbilityPanel(Transform hud, SerializedObject ui)
    {
        string[] assets = { "Dash", "SwordWave", "SpinSlash", "Frost", "MoveSpeed", "MaxHealth", "AttackSpeed", "AttackPower" };
        string[] names = { "대쉬", "검기", "회전", "냉기", "이속", "체력", "공속", "공격" };
        float[] xs = { 218, 322, 426, 530, 654, 758, 862, 966 };

        Text skillGroup = Label(hud, "SkillGroupLabel", "스킬", 20, Gray, TextAnchor.UpperCenter, 2);
        Place(skillGroup.rectTransform, 0.5f, 0, 218, 596, 408, 28);
        Text statGroup = Label(hud, "StatGroupLabel", "능력치", 20, Gray, TextAnchor.UpperCenter, 2);
        Place(statGroup.rectTransform, 0.5f, 0, 654, 596, 408, 28);

        SerializedProperty abilities = ui.FindProperty("abilities");
        SerializedProperty slots = ui.FindProperty("slots");
        abilities.arraySize = slots.arraySize = assets.Length;

        for (int i = 0; i < assets.Length; i++)
        {
            Image bg = Img(hud, "Slot_" + assets[i], Sprite(Custom + "ability_slot_off.png"));
            Place(bg.rectTransform, 0.5f, 0, xs[i], 628, 96, 76);

            Text label = Label(bg.transform, "Label", names[i], 26, DarkGray, TextAnchor.UpperCenter, 0);
            Place(label.rectTransform, 0, 1, 0, 6, 96, 32);

            var pips = new Object[3];
            for (int p = 0; p < 3; p++)
            {
                Image pip = Img(bg.transform, "Pip" + (p + 1), Sprite(Custom + "pip_off.png"));
                Place(pip.rectTransform, 0, 1, 14 + 24 * p, 40, 20, 16);
                pips[p] = pip;
            }

            abilities.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<AbilityData>($"Assets/Data/{assets[i]}.asset");
            SerializedProperty slot = slots.GetArrayElementAtIndex(i);
            slot.FindPropertyRelative("background").objectReferenceValue = bg;
            slot.FindPropertyRelative("label").objectReferenceValue = label;
            SerializedProperty pipArray = slot.FindPropertyRelative("pips");
            pipArray.arraySize = 3;
            for (int p = 0; p < 3; p++) pipArray.GetArrayElementAtIndex(p).objectReferenceValue = pips[p];
        }
    }

    static Transform RestyleTouchControls(Transform root, SerializedObject ui)
    {
        Transform touch = root.Find("TouchControls");
        Set(ui, "touchControls", touch.gameObject);
        var rt = (RectTransform)touch;
        Stretch(rt);
        var group = touch.GetComponent<CanvasGroup>();
        if (group == null) group = touch.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0.38f;

        RestyleStick(touch.Find("LeftStick"), 0, 24, 470);
        RestyleStick(touch.Find("RightStick"), 1, 1066, 490);

        Transform dashTr = touch.Find("DashButton");
        var dash = dashTr.GetComponent<Image>();
        dash.sprite = Sprite(Custom + "dash_ring.png");
        dash.type = Image.Type.Simple;
        dash.color = White;
        dash.raycastPadding = new Vector4(-20, -20, -20, -20); // 그림(112)보다 넓게 눌리게
        Place(dash.rectTransform, 1, 0, 1098, 342, 112, 112);

        Transform oldDisc = dashTr.Find("DashDisc");
        if (oldDisc != null) Object.DestroyImmediate(oldDisc.gameObject);
        Image disc = Img(dashTr, "DashDisc", Sprite(Custom + "dash_disc.png"), Image.Type.Filled);
        Center(disc.rectTransform, 96, 96);
        disc.fillMethod = Image.FillMethod.Radial360;
        disc.fillOrigin = (int)Image.Origin360.Top;
        disc.fillClockwise = true;
        disc.transform.SetAsFirstSibling(); // 글자 아래
        Set(ui, "dashDisc", disc);

        var label = dashTr.Find("Label").GetComponent<Text>();
        StyleText(label, "DASH", 22, White, TextAnchor.MiddleCenter, 3);
        Stretch(label.rectTransform);
        return touch;
    }

    static void RestyleStick(Transform stick, float anchorX, float x, float y)
    {
        var bg = stick.GetComponent<Image>();
        bg.sprite = Sprite(Custom + "stick_base.png");
        bg.type = Image.Type.Simple;
        bg.color = White;
        bg.raycastTarget = false;
        Place(bg.rectTransform, anchorX, 0, x, y, 192, 192);

        Transform knobTr = stick.Find("Knob");
        var knob = knobTr.GetComponent<Image>();
        knob.sprite = Sprite(Custom + "stick_knob.png");
        knob.type = Image.Type.Simple;
        knob.color = White;
        knob.raycastTarget = true;
        knob.raycastPadding = new Vector4(-40, -40, -40, -40); // 손잡이(84)보다 넓게 잡히게
        Center(knob.rectTransform, 84, 84);

        var onScreen = new SerializedObject(knobTr.GetComponent<OnScreenStick>());
        onScreen.FindProperty("m_MovementRange").floatValue = 64f;
        onScreen.ApplyModifiedPropertiesWithoutUndo();
    }

    static Transform BuildLevelUp(Transform root)
    {
        // 바탕은 투명(사용자 결정). 그래도 Image는 남겨서 창이 떠 있는 동안 뒤쪽 터치를 막는다.
        RectTransform panel = Panel(root, "LevelUpPanel", Color.clear);

        Text heading = Label(panel, "Heading", "LEVEL UP!", 84, Gold, TextAnchor.UpperCenter, 4);
        Place(heading.rectTransform, 0.5f, 1, 0, 44, W, 100);
        Text subtitle = Label(panel, "Subtitle", "Lv 0 → Lv 1 · 능력을 하나 고르세요", 30, Gray, TextAnchor.UpperCenter, 3);
        Place(subtitle.rectTransform, 0.5f, 1, 0, 140, W, 44);

        LevelUpUI levelUp = Find<LevelUpUI>();
        var so = new SerializedObject(levelUp);
        Set(so, "panel", panel.gameObject);
        Set(so, "subtitle", subtitle);
        SerializedProperty cards = so.FindProperty("cards");
        SerializedProperty chips = so.FindProperty("keyChips");
        cards.arraySize = chips.arraySize = 2;

        float[] xs = { 178, 682 };
        for (int i = 0; i < 2; i++)
        {
            Button card = SpriteButton(panel, "Card" + (i + 1), Pack + "menu_button.png", Pack + "menu_button_press.png");
            var cardImage = card.GetComponent<Image>();
            cardImage.type = Image.Type.Sliced;
            Place((RectTransform)card.transform, 0.5f, 1, xs[i], 236, 420, 420);

            Text title = Label(card.transform, "Title", "능력", 54, Color.black, TextAnchor.UpperCenter, 0);
            Place(title.rectTransform, 0, 1, 0, 60, 420, 70);

            // 태그: 글자 길이에 맞춰 늘어나는 tag_bg
            Image tag = Img(card.transform, "Tag", Sprite(Custom + "tag_bg.png"), Image.Type.Sliced);
            tag.color = Gold;
            var tagRt = tag.rectTransform;
            tagRt.anchorMin = tagRt.anchorMax = new Vector2(0.5f, 1);
            tagRt.pivot = new Vector2(0.5f, 1);
            tagRt.anchoredPosition = new Vector2(0, -155);
            var layout = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 4, 4);
            layout.childControlWidth = layout.childControlHeight = true;
            var fitter = tag.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Text level = Label(tag.transform, "Level", "NEW", 24, Color.black, TextAnchor.MiddleCenter, 0);

            Text desc = Label(card.transform, "Description", "설명", 27, Ink, TextAnchor.UpperCenter, 0);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.lineSpacing = 1.3f;
            Place(desc.rectTransform, 0, 1, 24, 217, 372, 130);

            Image chip = Img(card.transform, "KeyChip", Sprite(Custom + "key_chip.png"));
            Place(chip.rectTransform, 0, 1, 176, 356, 68, 44);
            Text key = Label(chip.transform, "Key", (i + 1).ToString(), 26, White, TextAnchor.MiddleCenter, 0);
            Stretch(key.rectTransform);

            SerializedProperty c = cards.GetArrayElementAtIndex(i);
            c.FindPropertyRelative("button").objectReferenceValue = card;
            c.FindPropertyRelative("title").objectReferenceValue = title;
            c.FindPropertyRelative("level").objectReferenceValue = level;
            c.FindPropertyRelative("description").objectReferenceValue = desc;
            c.FindPropertyRelative("tag").objectReferenceValue = tag;
            chips.GetArrayElementAtIndex(i).objectReferenceValue = chip.gameObject;
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        return panel;
    }

    static Transform BuildPause(Transform root, SerializedObject ui, GameObject settings)
    {
        RectTransform panel = Panel(root, "PausePanel", new Color(0.024f, 0.04f, 0.063f, 0.78f));
        panel.gameObject.SetActive(false);
        Set(ui, "pausePanel", panel.gameObject);

        Text heading = Label(panel, "Heading", "일시정지", 84, White, TextAnchor.UpperCenter, 4);
        Place(heading.rectTransform, 0.5f, 1, 0, 180, W, 110);

        Set(ui, "resumeButton", MenuButton(panel, "ResumeButton", "계속하기", 496, 330));
        Set(ui, "pauseTitleButton", MenuButton(panel, "TitleButton", "타이틀로", 496, 550));
        OpenOnClick(MenuButton(panel, "SettingsButton", "설정", 496, 440), settings);
        return panel;
    }

    static Transform BuildGameOver(Transform root, SerializedObject ui)
    {
        RectTransform panel = Panel(root, "GameOverPanel", new Color(0.07f, 0.03f, 0.04f, 0.88f));
        panel.gameObject.SetActive(false);
        Set(ui, "gameOverPanel", panel.gameObject);

        Image vignette = Img(panel, "Vignette", Sprite(Custom + "vignette.png"));
        Stretch(vignette.rectTransform);

        Text heading = Label(panel, "Heading", "GAME OVER", 110, Red, TextAnchor.UpperCenter, 6);
        Place(heading.rectTransform, 0.5f, 1, 0, 42, W, 130);

        string[] names = { "생존 시간", "처치 수", "도달 레벨" };
        string[] fields = { "overTimeText", "overKillText", "overLevelText" };
        float[] rows = { 255, 340, 428 };
        for (int i = 0; i < 3; i++)
        {
            Text name = Label(panel, "Name" + (i + 1), names[i], 42, Gray, TextAnchor.MiddleLeft, 3);
            Place(name.rectTransform, 0.5f, 1, 364, rows[i] - 32, 300, 64);
            Text value = Label(panel, "Value" + (i + 1), "0", 50, White, TextAnchor.MiddleRight, 3);
            Place(value.rectTransform, 0.5f, 1, 616, rows[i] - 36, 300, 72);
            Set(ui, fields[i], value);
        }

        Text newRecord = Label(panel, "NewRecord", "★ NEW RECORD ★", 44, Gold, TextAnchor.UpperCenter, 4);
        Place(newRecord.rectTransform, 0.5f, 1, 0, 490, W, 56);
        newRecord.gameObject.AddComponent<UIBlink>();
        Set(ui, "overNewRecord", newRecord.gameObject);

        Set(ui, "retryButton", MenuButton(panel, "RetryButton", "다시 하기", 286, 584));
        Set(ui, "overTitleButton", MenuButton(panel, "TitleButton", "타이틀로", 706, 584));

        Text hint = Label(panel, "RetryHint", "R 키로도 다시 시작", 18, DarkGray, TextAnchor.UpperCenter, 2);
        Place(hint.rectTransform, 0.5f, 1, 0, 690, W, 26);
        Set(ui, "retryHint", hint.gameObject);
        return panel;
    }

    static Transform BuildTitle(Transform root, SerializedObject ui)
    {
        RectTransform panel = Panel(root, "TitlePanel", new Color(0, 0, 0, 0.28f));

        // 위쪽 벽 두 줄(시안처럼). 바닥은 뒤에 깐 타일맵이 보인다.
        Image wallTop = Img(panel, "WallTop", Sprite("Assets/Sprites/tiles/wall/wall_top_1.png"), Image.Type.Tiled);
        StretchTop(wallTop.rectTransform, 64);
        Image wall = Img(panel, "Wall", Sprite("Assets/Sprites/tiles/wall/wall_1.png"), Image.Type.Tiled);
        StretchTop(wall.rectTransform, 64);
        wall.rectTransform.anchoredPosition = new Vector2(0, -64);

        Sprite[] torchFrames = Enumerable.Range(0, 6).Select(i => Sprite($"Assets/Sprites/props_itens/torch_anim_f{i}.png")).ToArray();
        float[] torchX = { 250, 934 };
        for (int i = 0; i < 2; i++)
        {
            Image torch = Img(panel, "Torch" + (i + 1), torchFrames[0]);
            Place(torch.rectTransform, 0.5f, 1, torchX[i], 30, 96, 96);
            var anim = torch.gameObject.AddComponent<UIFrameAnim>();
            var so = new SerializedObject(anim);
            SetArray(so, "frames", torchFrames.Cast<Object>().ToArray());
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        Image vignette = Img(panel, "Vignette", Sprite(Custom + "vignette.png"));
        Stretch(vignette.rectTransform);

        Image logo = Img(panel, "Logo", Sprite(Custom + "title_logo.png"));
        Place(logo.rectTransform, 0.5f, 1, 120, 100, 1040, 200);

        Text sub = Label(panel, "Subtitle", "칼 한 자루로 끝까지 살아남아라", 26, Gray, TextAnchor.UpperCenter, 3);
        Place(sub.rectTransform, 0.5f, 1, 0, 300, W, 36);

        Button start = MenuButton(panel, "StartButton", "START", 496, 350);
        Set(ui, "startButton", start);
        for (int side = -1; side <= 1; side += 2)
        {
            Text arrow = Label(start.transform, side < 0 ? "ArrowLeft" : "ArrowRight", side < 0 ? "▶" : "◀", 40, Gold, TextAnchor.MiddleCenter, 3);
            Place(arrow.rectTransform, 0, 1, side < 0 ? -60 : 300, 24, 48, 48);
            var blink = arrow.gameObject.AddComponent<UIBlink>();
            var so = new SerializedObject(blink);
            so.FindProperty("period").floatValue = 0.7f;
            so.FindProperty("move").vector2Value = new Vector2(side * 8, 0);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        Set(ui, "recordButton", MenuButton(panel, "RecordButton", "RECORD", 496, 452));

        Text best = Label(panel, "BestText", "BEST 00:00 · KILLS 0 · Lv 0", 24, Gray, TextAnchor.UpperCenter, 3);
        Place(best.rectTransform, 0.5f, 1, 0, 662, W, 34);
        Set(ui, "bestText", best);

        Text credit = Label(panel, "Credit", "Art · o_lobster", 16, DarkGray, TextAnchor.LowerRight, 2);
        Place(credit.rectTransform, 1, 0, 1056, 684, 200, 24);
        return panel;
    }

    static Transform BuildRecord(Transform root, SerializedObject ui)
    {
        RectTransform panel = Panel(root, "RecordPanel", new Color(0.024f, 0.04f, 0.063f, 0.88f));
        panel.gameObject.SetActive(false);
        Set(ui, "recordPanel", panel.gameObject);

        Text heading = Label(panel, "Heading", "최고 기록", 72, Gold, TextAnchor.UpperCenter, 4);
        Place(heading.rectTransform, 0.5f, 1, 0, 120, W, 96);

        Text text = Label(panel, "RecordText", "", 40, White, TextAnchor.UpperCenter, 3);
        text.lineSpacing = 1.4f;
        Place(text.rectTransform, 0.5f, 1, 0, 260, W, 220);
        Set(ui, "recordText", text);

        Set(ui, "recordCloseButton", MenuButton(panel, "CloseButton", "닫기", 496, 540));
        return panel;
    }

    /// <summary>
    /// 설정 창(두 씬 공통). 줄마다 "이름  ◀ 값 ▶". 안 보이는 줄(모바일·웹의 화면 설정)은 세로 정렬에서 빠진다.
    /// </summary>
    static Transform BuildSettings(Transform root)
    {
        RectTransform panel = Panel(root, "SettingsPanel", new Color(0.024f, 0.04f, 0.063f, 0.92f));
        var so = new SerializedObject(panel.gameObject.AddComponent<SettingsUI>());

        Text heading = Label(panel, "Heading", "설정", 72, Gold, TextAnchor.UpperCenter, 4);
        Place(heading.rectTransform, 0.5f, 1, 0, 90, W, 96);

        RectTransform rows = NewRect(panel, "Rows");
        Place(rows, 0.5f, 1, 300, 210, 680, 320);
        var layout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.spacing = 8;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        SettingsRow(rows, so, "screenMode", "화면");
        SettingsRow(rows, so, "resolution", "해상도");
        SettingsRow(rows, so, "bgm", "배경음악");
        SettingsRow(rows, so, "sfx", "효과음");

        Set(so, "closeButton", MenuButton(panel, "CloseButton", "닫기", 496, 560));
        panel.gameObject.SetActive(false);
        return panel;
    }

    static void SettingsRow(Transform parent, SerializedObject so, string field, string name)
    {
        RectTransform row = NewRect(parent, name);
        row.sizeDelta = new Vector2(680, 72);

        Text label = Label(row, "Name", name, 38, White, TextAnchor.MiddleLeft, 3);
        Place(label.rectTransform, 0, 1, 0, 0, 260, 72);
        Text value = Label(row, "Value", "", 38, White, TextAnchor.MiddleCenter, 3);
        Place(value.rectTransform, 0, 1, 360, 0, 240, 72);

        SerializedProperty p = so.FindProperty(field);
        p.FindPropertyRelative("root").objectReferenceValue = row.gameObject;
        p.FindPropertyRelative("value").objectReferenceValue = value;
        p.FindPropertyRelative("prev").objectReferenceValue = ArrowButton(row, "Prev", "◀", 290);
        p.FindPropertyRelative("next").objectReferenceValue = ArrowButton(row, "Next", "▶", 610);
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>글자 하나짜리 버튼. 누르면 회색으로 어두워진다.</summary>
    static Button ArrowButton(Transform row, string name, string glyph, float x)
    {
        Text label = Label(row, name, glyph, 40, Gold, TextAnchor.MiddleCenter, 3);
        label.raycastTarget = true;
        Place(label.rectTransform, 0, 1, x, 0, 70, 72);
        var button = label.gameObject.AddComponent<Button>();
        button.targetGraphic = label;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        return button;
    }

    /// <summary>버튼을 누르면 target을 켠다(씬에 저장되는 영구 리스너).</summary>
    static void OpenOnClick(Button button, GameObject target) =>
        UnityEventTools.AddBoolPersistentListener(button.onClick, new UnityAction<bool>(target.SetActive), true);

    static Transform BuildPortrait(Transform root)
    {
        RectTransform panel = Panel(root, "PortraitNotice", Color.black);
        panel.gameObject.SetActive(false);
        Text message = Label(panel, "Message", "화면을 가로로 돌려주세요", 40, White, TextAnchor.MiddleCenter, 0);
        message.horizontalOverflow = HorizontalWrapMode.Wrap;
        Stretch(message.rectTransform);
        return panel;
    }

    // ───────────────────────── 도우미 ─────────────────────────

    /// <summary>화면 전체를 덮는 패널. 색을 주면 그 뒤 터치를 막는 바탕 Image를 단다.</summary>
    static RectTransform Panel(Transform parent, string name, Color? color = null)
    {
        RectTransform rt = NewRect(parent, name);
        Stretch(rt);
        if (color.HasValue)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color.Value;
            image.raycastTarget = true;
        }
        return rt;
    }

    static RectTransform NewRect(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    static Image Img(Transform parent, string name, Sprite sprite, Image.Type type = Image.Type.Simple)
    {
        RectTransform rt = NewRect(parent, name);
        rt.gameObject.AddComponent<CanvasRenderer>();
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = type;
        image.preserveAspect = false;
        image.raycastTarget = false;
        return image;
    }

    static Text Label(Transform parent, string name, string text, int size, Color color, TextAnchor align, float outline)
    {
        RectTransform rt = NewRect(parent, name);
        rt.gameObject.AddComponent<CanvasRenderer>();
        var label = rt.gameObject.AddComponent<Text>();
        StyleText(label, text, size, color, align, outline);
        return label;
    }

    static void StyleText(Text label, string text, int size, Color color, TextAnchor align, float outline)
    {
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.fontStyle = FontStyle.Bold;
        label.color = color;
        label.alignment = align;
        label.supportRichText = true;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;

        var effect = label.GetComponent<Outline>();
        if (outline <= 0f)
        {
            if (effect != null) Object.DestroyImmediate(effect);
            return;
        }
        if (effect == null) effect = label.gameObject.AddComponent<Outline>();
        effect.effectColor = Color.black;
        effect.effectDistance = new Vector2(outline, -outline);
    }

    static Button SpriteButton(Transform parent, string name, string sprite, string pressed)
    {
        Image image = Img(parent, name, Sprite(sprite));
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.SpriteSwap;
        button.spriteState = new SpriteState { pressedSprite = Sprite(pressed) };
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        return button;
    }

    /// <summary>menu_button 288×96(정확히 3배). x, y는 시안 좌표, 가운데 정렬로 고정.</summary>
    static Button MenuButton(Transform parent, string name, string text, float x, float y)
    {
        Button button = SpriteButton(parent, name, Pack + "menu_button.png", Pack + "menu_button_press.png");
        Place((RectTransform)button.transform, 0.5f, 1, x, y, 288, 96);
        Text label = Label(button.transform, "Label", text, 38, Color.black, TextAnchor.MiddleCenter, 0);
        Stretch(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(0, 8); // 버튼 아래 그림자만큼 위로
        return button;
    }

    /// <summary>
    /// 시안 좌표(1280×720, 왼쪽 위 원점)의 사각형을 앵커 (ax, ay) 기준으로 놓는다. 피벗은 왼쪽 위.
    /// 앵커가 오른쪽·아래면 넓은 화면에서도 그쪽 가장자리에 붙는다. 부모가 화면 전체가 아니면 앵커 (0,1)만 쓸 것.
    /// </summary>
    static void Place(RectTransform rt, float ax, float ay, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(ax, ay);
        rt.pivot = new Vector2(0, 1);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x - ax * W, -(y - (1 - ay) * H));
    }

    static void Center(RectTransform rt, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = Vector2.zero;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    static void StretchTop(RectTransform rt, float height)
    {
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 1);
        rt.sizeDelta = new Vector2(0, height);
        rt.anchoredPosition = Vector2.zero;
    }

    static Sprite Sprite(string path)
    {
        Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (sprite == null) Debug.LogError($"[UIBuilder] 스프라이트가 없어요: {path}");
        return sprite;
    }

    static T Find<T>() where T : Object => Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);

    static void Set(SerializedObject so, string field, Object value)
    {
        SerializedProperty property = so.FindProperty(field);
        if (property == null) { Debug.LogError($"[UIBuilder] {so.targetObject.GetType().Name}에 {field} 필드가 없어요"); return; }
        property.objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void SetArray(SerializedObject so, string field, Object[] values)
    {
        SerializedProperty property = so.FindProperty(field);
        property.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString("#" + hex, out Color color);
        return color;
    }
}
