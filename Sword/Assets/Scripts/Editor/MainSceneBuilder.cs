using System;
using System.IO;
using Sword.Data;
using Sword.Ui;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sword.EditorTools
{
    /// <summary>
    /// 메인 씬을 <b>코드로 짓는다.</b> 손으로 만들지 않는 이유는 <c>.unity</c> 가 git 병합이
    /// 안 되기 때문이다 — 빌더 스크립트는 병합도 diff 도 된다 (CLAUDE.md).
    ///
    /// 배치는 <c>검키우기_웹판.html</c> 시안 그대로다. 웹판의 기기 화면은 358×652 였고
    /// 여기는 1080×1920 이라 <see cref="S"/>(≈3배)로 키워 옮겼다.
    ///
    /// <b>다시 돌리면 씬을 통째로 새로 만든다.</b> 씬에서 손으로 고친 것은 날아간다 —
    /// 고칠 것이 있으면 이 파일을 고치고 다시 돌린다.
    /// </summary>
    public static class MainSceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/Main.unity";

        /// <summary>웹판(358px 폭) → Unity(1080px 폭) 배율.</summary>
        const float S = 3f;

        // 웹판에서 잰 값에 S 를 곱한 것
        const float TopInset = 62 * S;      // 상단 칩이 차지하는 높이
        const float ChipH = 26 * S;
        const float AdH = 21 * S;
        const float StatRowH = 22 * S;
        const float ChallengeH = 35 * S;
        const float PanelPad = 6 * S;
        const float PanelGap = 3 * S;
        const float SwordW = 118 * S;
        const float MonsterW = 150 * S;
        const float Pad = 8 * S;

        // 웹판의 색 그대로
        static readonly Color Ash = new Color(0.078f, 0.063f, 0.055f);
        static readonly Color Soot = new Color(0.110f, 0.090f, 0.082f);
        static readonly Color Iron = new Color(0.200f, 0.165f, 0.145f);
        static readonly Color Ember = new Color(0.886f, 0.384f, 0.165f);
        static readonly Color Gold = new Color(0.851f, 0.643f, 0.255f);
        static readonly Color Paper = new Color(0.929f, 0.894f, 0.839f);
        static readonly Color Muted = new Color(0.541f, 0.486f, 0.447f);
        static readonly Color BladeDim = new Color(0.486f, 0.545f, 0.588f);
        static readonly Color Blood = new Color(0.784f, 0.271f, 0.184f);
        static readonly Color Ghost = new Color(0.27f, 0.22f, 0.20f);
        static readonly Color Glass = new Color(0.039f, 0.027f, 0.024f, 0.34f);

        static Sprite _frame, _glow, _ring, _slash, _vignette, _solid;
        static TMP_FontAsset _font, _fontBold;

        [MenuItem("검 키우기/메인 씬 만들기")]
        public static void Build()
        {
            GeneratedArt.BuildAll();
            LoadSharedAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildCamera();
            BuildEventSystem();
            var screen = BuildCanvas(out var canvasGo);

            var main = canvasGo.AddComponent<MainScreen>();

            BuildStage(screen, main);
            var safe = BuildSafeArea(screen);
            BuildTopBar(safe, main);
            BuildStageLabels(safe, main);
            BuildCombat(safe, main);
            BuildBottomPanel(safe, main);
            BuildDialog(safe, main);
            BuildToast(safe, main);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterInBuildSettings();

            AssetDatabase.SaveAssets();
            Debug.Log($"[씬] 만들었다: {ScenePath}  ·  빌드 설정 첫 번째 씬으로 등록");
        }

        static void LoadSharedAssets()
        {
            _frame = LoadSprite(ResourcePaths.AssetsRoot + ResourcePaths.Ui(UiSprites.Frame) + ".png");
            _glow = LoadSprite(GeneratedArt.Glow);
            _ring = LoadSprite(GeneratedArt.Ring);
            _slash = LoadSprite(GeneratedArt.Slash);
            _vignette = LoadSprite(GeneratedArt.Vignette);
            _solid = LoadSprite(GeneratedArt.Solid);

            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontBuilder.RegularAssetPath);
            _fontBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontBuilder.BoldAssetPath) ?? _font;
            if (_font == null)
                Debug.LogWarning("[씬] 한글 TMP 폰트가 없다 — «폰트 · 2단계 SDF 만들기» 를 먼저 돌릴 것. " +
                                 "지금은 TMP 기본 폰트로 세운다(한글이 네모로 나온다)");
        }

        static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning($"[씬] 스프라이트가 없다: {path}");
            return sprite;
        }

        // ────────────────────────────────────────────── 뼈대

        static void BuildCamera()
        {
            var go = new GameObject("Main Camera", typeof(Camera));
            go.tag = "MainCamera";
            var cam = go.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Ash;
            cam.orthographic = true;
            go.transform.position = new Vector3(0, 0, -10);
        }

        static void BuildEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));

            // 이 프로젝트는 새 Input System 이 켜져 있다(activeInputHandler = Both).
            // 하드 참조를 만들지 않으려고 타입 이름으로 찾는다 — 없으면 옛 모듈로 떨어진다.
            var type = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (type != null) go.AddComponent(type);
            else go.AddComponent<StandaloneInputModule>();
        }

        static RectTransform BuildCanvas(out GameObject canvasGo)
        {
            canvasGo = new GameObject("Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));

            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;    // 기술 사양 §8

            return canvasGo.GetComponent<RectTransform>();
        }

        // ────────────────────────────────────────────── 무대

        static void BuildStage(RectTransform parent, MainScreen main)
        {
            // 흔들림은 이 노드를 움직여 준다. 배경까지 같이 흔들려야 타격이 무겁게 보인다.
            var stage = Rect("StageRoot", parent);
            Stretch(stage);
            main.stageRoot = stage;

            var bg = Img("Background", stage, null, Color.white);
            Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            bg.preserveAspect = false;
            // 웹판은 배경을 흐리고 어둡게 깔아 검을 앞으로 냈다.
            // 진짜 블러는 URP 렌더러 기능이 필요해서, 지금은 곱연산 색으로 어둡게만 한다.
            bg.color = new Color(0.62f, 0.60f, 0.62f);
            main.background = bg;
            main.backgroundTap = bg.gameObject.AddComponent<PointerRelay>();

            var vignette = Img("Vignette", stage, _vignette, Color.white);
            Stretch(vignette.rectTransform);
            vignette.raycastTarget = false;

            var glow = Img("SwordGlow", stage, _glow, new Color(0.89f, 0.55f, 0.22f, 0.30f));
            Center(glow.rectTransform, 270 * S, 270 * S, new Vector2(0, 125));
            glow.raycastTarget = false;
            main.swordGlow = glow;

            var swordPivot = Rect("SwordPivot", stage);
            Center(swordPivot, SwordW, SwordW * 2f, new Vector2(0, 125));
            main.swordPivot = swordPivot;

            var sword = Img("Sword", swordPivot, null, Color.white);
            Stretch(sword.rectTransform);
            sword.raycastTarget = false;
            sword.preserveAspect = true;
            main.swordImage = sword;

            var monsterPivot = Rect("MonsterPivot", stage);
            Center(monsterPivot, MonsterW, MonsterW, new Vector2(0, 125));
            main.monsterPivot = monsterPivot;

            var monster = Img("Monster", monsterPivot, null, Color.white);
            Stretch(monster.rectTransform);
            monster.raycastTarget = false;
            monster.preserveAspect = true;
            monster.enabled = false;
            main.monsterImage = monster;

            var effects = Rect("EffectLayer", stage);
            Stretch(effects);
            main.effectLayer = effects;

            // ── 연출 템플릿. 꺼 둔 원본을 복제해서 쓴다 ──
            var ripple = Img("RippleTemplate", effects, _ring, new Color(1f, 1f, 1f, 0.85f));
            Center(ripple.rectTransform, 42 * S, 42 * S, Vector2.zero);
            ripple.raycastTarget = false;
            ripple.gameObject.AddComponent<CanvasGroup>();
            ripple.gameObject.SetActive(false);
            main.rippleTemplate = ripple.rectTransform;

            var critRing = Img("CritRingTemplate", effects, _ring, new Color(1f, 0.54f, 0.36f, 0.95f));
            Center(critRing.rectTransform, 120 * S, 120 * S, new Vector2(0, 125));
            critRing.raycastTarget = false;
            critRing.gameObject.AddComponent<CanvasGroup>();
            critRing.gameObject.SetActive(false);
            main.critRing = critRing;

            var slash = Img("SlashTemplate", effects, _slash, Color.white);
            Center(slash.rectTransform, 1400, 40, Vector2.zero);
            slash.raycastTarget = false;
            slash.gameObject.AddComponent<CanvasGroup>();
            slash.gameObject.SetActive(false);
            main.slash = slash.rectTransform;

            var damage = Rect("DamageTemplate", effects);
            Center(damage, 600, 90, Vector2.zero);
            var damageLabel = Label("Label", damage, "0", 30, Paper, TextAlignmentOptions.Center);
            Stretch(damageLabel.rectTransform);
            damage.gameObject.AddComponent<CanvasGroup>();
            damage.gameObject.SetActive(false);
            main.damageTemplate = damage;
        }

        static RectTransform BuildSafeArea(RectTransform parent)
        {
            // 배경은 SafeArea 밖이다 — 안에 넣으면 노치 옆에 검은 띠가 생긴다.
            var safe = Rect("SafeArea", parent);
            Stretch(safe);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            return safe;
        }

        // ────────────────────────────────────────────── 상단

        static void BuildTopBar(RectTransform parent, MainScreen main)
        {
            var bar = Rect("TopBar", parent);
            Top(bar, TopInset, Pad);

            // ⚠ 폭을 손으로 나누면 안 된다. 씬을 짓는 시점에는 부모의 rect.width 가 아직 0 이라
            //    계산이 어긋나 칩이 서로 겹친다(2026-08-31에 두 번 겪었다).
            //    Unity 레이아웃 그룹에 맡기면 화면 폭이 얼마든 알아서 나뉜다.
            var row1 = Rect("Chips", bar);
            Top(row1, ChipH, 0);
            Row(row1, 5 * S);

            var scroll = Chip(row1, "ScrollChip", UiSprites.Scroll, "주문서", "0", out var scrollValue);
            var best = Chip(row1, "BestChip", null, "최고", "0", out var bestValue);
            var fail = Chip(row1, "FailChip", UiSprites.Fail, null, "0 / 5", out var failValue);
            Flexible(scroll, 1f);              // 주문서는 남는 자리를 다 먹는다
            Fixed(best, 96 * S);
            Fixed(fail, 80 * S);
            main.scrollText = scrollValue;
            main.bestText = bestValue;
            main.failText = failValue;

            var row2 = Rect("Ads", bar);
            Top(row2, AdH, ChipH + 4 * S);
            Row(row2, 5 * S);

            var adDown = AdButton(row2, "AdDown", "광고 · 하락", "−5%p", out var adDownValue);
            var adX2 = AdButton(row2, "AdX2", "광고 · 주문서", "×2", out var adX2Value);
            Flexible(adDown.GetComponent<RectTransform>(), 1f);
            Flexible(adX2.GetComponent<RectTransform>(), 1f);
            main.adDownButton = adDown;
            main.adX2Button = adX2;
            main.adDownValue = adDownValue;
            main.adX2Value = adX2Value;
        }

        static RectTransform Chip(RectTransform parent, string name, string icon,
                                  string key, string value, out TMP_Text valueText)
        {
            var chip = Rect(name, parent);

            // 유리판 — 웹판의 «투명 형태로 배경이 보이게». Frame 을 깔지 않고 반투명 색만 준다.
            var plate = Img("Plate", chip, _solid, Glass);
            Stretch(plate.rectTransform);
            plate.raycastTarget = false;

            var edge = Img("Edge", chip, _frame, new Color(0.929f, 0.894f, 0.839f, 0.18f));
            Stretch(edge.rectTransform);
            Slice(edge, ThinSlice);
            edge.raycastTarget = false;

            float x = 10 * S;
            if (icon != null)
            {
                var img = Img("Icon", chip, SpriteBank.Ui(icon), new Color(1, 1, 1, 0.9f));
                Left(img.rectTransform, 15 * S, 15 * S, x);
                img.raycastTarget = false;
                img.preserveAspect = true;
                x += 19 * S;
            }
            if (key != null)
            {
                var label = Label("Key", chip, key, 9.5f * S, Muted, TextAlignmentOptions.Left);
                Left(label.rectTransform, 33 * S, ChipH, x);
                label.enableWordWrapping = false;
                x += 35 * S;
            }

            // ⚠ 고정 폭을 주면 안 된다. 값이 칩 밖으로 넘쳐 옆 칩을 덮는다(2026-08-31).
            //    남은 자리를 채우고 오른쪽 정렬한다.
            valueText = Label("Value", chip, value, 11.5f * S, Paper, TextAlignmentOptions.Right);
            Anchor(valueText.rectTransform, new Vector2(0, 0), new Vector2(1, 1),
                   new Vector2(x, 0), new Vector2(-9 * S, 0));
            valueText.enableWordWrapping = false;

            return chip;
        }

        static Button AdButton(RectTransform parent, string name, string title,
                               string value, out TMP_Text valueText)
        {
            var go = Rect(name, parent);

            var plate = Img("Plate", go, _solid, new Color(0.039f, 0.027f, 0.024f, 0.30f));
            Stretch(plate.rectTransform);
            plate.raycastTarget = true;        // 이걸 안 켜면 버튼이 눌리지 않는다

            var edge = Img("Edge", go, _frame, new Color(0.851f, 0.643f, 0.255f, 0.24f));
            Stretch(edge.rectTransform);
            Slice(edge, ThinSlice);
            edge.raycastTarget = false;

            var label = Label("Title", go, title, 8.5f * S, Gold, TextAlignmentOptions.Right);
            Anchor(label.rectTransform, new Vector2(0, 0), new Vector2(0.68f, 1),
                   new Vector2(6 * S, 0), new Vector2(-3 * S, 0));
            label.enableWordWrapping = false;      // 좁으면 줄여서라도 한 줄로

            valueText = Label("Value", go, value, 8.5f * S, Muted, TextAlignmentOptions.Left);
            Anchor(valueText.rectTransform, new Vector2(0.68f, 0), new Vector2(1, 1),
                   new Vector2(3 * S, 0), new Vector2(-6 * S, 0));
            valueText.enableWordWrapping = false;

            var button = go.gameObject.AddComponent<Button>();
            button.targetGraphic = plate;
            return button;
        }

        static void BuildStageLabels(RectTransform parent, MainScreen main)
        {
            var tag = Label("StageTag", parent, "1 스테이지", 10.5f * S, Paper, TextAlignmentOptions.Left);
            Anchor(tag.rectTransform, new Vector2(0, 1), new Vector2(0, 1),
                   new Vector2(Pad, -(TopInset + 34 * S)), new Vector2(Pad + 300 * S, -(TopInset + 2 * S)));
            main.stageTagText = tag;

            var sword = Label("SwordName", parent, "", 9.5f * S, Gold, TextAlignmentOptions.Right);
            Anchor(sword.rectTransform, new Vector2(1, 1), new Vector2(1, 1),
                   new Vector2(-(Pad + 400 * S), -(TopInset + 34 * S)), new Vector2(-Pad, -(TopInset + 2 * S)));
            main.swordNameText = sword;
        }

        // ────────────────────────────────────────────── 전투

        static void BuildCombat(RectTransform parent, MainScreen main)
        {
            var group = Rect("Combat", parent);
            // 스테이지 라벨(TopInset+2 … +34)과 겹치지 않게 한 칸 띄운다.
            Anchor(group, new Vector2(0, 1), new Vector2(1, 1),
                   new Vector2(Pad + 2 * S, -(TopInset + 84 * S)),
                   new Vector2(-(Pad + 2 * S), -(TopInset + 44 * S)));
            main.combatGroup = group.gameObject;

            var name = Label("MonsterName", group, "", 12.5f * S, Paper, TextAlignmentOptions.Left);
            Anchor(name, name.rectTransform, 0f, 0.5f, 0.42f, 1f);
            name.enableWordWrapping = false;
            main.monsterNameText = name;

            var count = Label("Count", group, "", 10 * S, BladeDim, TextAlignmentOptions.Center);
            Anchor(count, count.rectTransform, 0.5f, 0.72f, 0.42f, 1f);
            main.monsterCountText = count;

            var timer = Label("Timer", group, "", 10.5f * S, BladeDim, TextAlignmentOptions.Right);
            Anchor(timer, timer.rectTransform, 0.74f, 1f, 0.42f, 1f);
            main.timerText = timer;

            var track = Img("HpTrack", group, _solid, new Color(0, 0, 0, 0.66f));
            Anchor(track.rectTransform, new Vector2(0, 0), new Vector2(1, 0),
                   new Vector2(0, 0), new Vector2(0, 9 * S));

            var fill = Img("HpFill", track.rectTransform, _solid, Blood);
            Stretch(fill.rectTransform);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 1f;
            main.hpFill = fill;

            var hp = Label("HpText", track.rectTransform, "", 8 * S, Paper, TextAlignmentOptions.Right);
            Anchor(hp.rectTransform, new Vector2(0, 0), new Vector2(1, 1),
                   new Vector2(0, 0), new Vector2(-4 * S, 0));
            main.hpText = hp;

            group.gameObject.SetActive(false);
        }

        static void Anchor(TMP_Text text, RectTransform rect, float xMin, float xMax, float yMin, float yMax)
        {
            Anchor(rect, new Vector2(xMin, yMin), new Vector2(xMax, yMax), Vector2.zero, Vector2.zero);
        }

        // ────────────────────────────────────────────── 하단

        static void BuildBottomPanel(RectTransform parent, MainScreen main)
        {
            float height = PanelPad * 2 + StatRowH * 4 + PanelGap * 4 + ChallengeH;

            var panel = Rect("BottomPanel", parent);
            Bottom(panel, height, 0);

            var plate = Img("Plate", panel, _solid, Soot);
            Stretch(plate.rectTransform);

            var top = Img("Edge", panel, _solid, Iron);
            Anchor(top.rectTransform, new Vector2(0, 1), new Vector2(1, 1),
                   new Vector2(0, -2), Vector2.zero);
            top.raycastTarget = false;

            main.statRows = new MainScreen.StatRow[Stat.Count];
            for (int i = 0; i < Stat.Count; i++)
            {
                float y = -(PanelPad + i * (StatRowH + PanelGap));
                main.statRows[i] = StatRowUi(panel, (StatType)i, y);
            }

            var challenge = Rect("Challenge", panel);
            Anchor(challenge, new Vector2(0, 0), new Vector2(1, 0),
                   new Vector2(PanelPad, PanelPad), new Vector2(-PanelPad, PanelPad + ChallengeH));

            var frame = Img("Frame", challenge, _frame, Ember);
            Stretch(frame.rectTransform);
            Slice(frame);
            frame.raycastTarget = true;
            main.challengeFrame = frame;

            var label = Label("Label", challenge, "1 스테이지 도전", 15 * S, Paper, TextAlignmentOptions.Center);
            Stretch(label.rectTransform);
            label.font = _fontBold;
            main.challengeLabel = label;

            var button = challenge.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            main.challengeButton = button;
        }

        static MainScreen.StatRow StatRowUi(RectTransform parent, StatType stat, float y)
        {
            var row = Rect("Stat_" + stat, parent);
            Anchor(row, new Vector2(0, 1), new Vector2(1, 1),
                   new Vector2(PanelPad, y - StatRowH), new Vector2(-PanelPad, y));

            var frame = Img("Frame", row, _frame, new Color(0.145f, 0.118f, 0.106f));
            Stretch(frame.rectTransform);
            Slice(frame, ThinSlice);
            frame.raycastTarget = false;

            var icon = Img("Icon", row, null, Color.white);
            Left(icon.rectTransform, 16 * S, 16 * S, 6 * S);
            icon.raycastTarget = false;
            icon.preserveAspect = true;

            var name = Label("Name", row, "", 10 * S, BladeDim, TextAlignmentOptions.Left);
            Left(name.rectTransform, 100 * S, StatRowH, 26 * S);

            var level = Label("Level", row, "+0", 10 * S, Gold, TextAlignmentOptions.Left);
            Left(level.rectTransform, 70 * S, StatRowH, 128 * S);

            // 수치는 강화 버튼 왼쪽에 붙여 오른쪽 정렬한다
            var value = Label("Value", row, "—", 11 * S, Paper, TextAlignmentOptions.Right);
            Anchor(value.rectTransform, new Vector2(0, 0), new Vector2(1, 1),
                   new Vector2(200 * S, 0), new Vector2(-(62 * S), 0));

            var button = Rect("Enchant", row);
            Anchor(button, new Vector2(1, 0.5f), new Vector2(1, 0.5f),
                   new Vector2(-(60 * S), -(10.5f * S)), new Vector2(-(2 * S), 10.5f * S));

            var buttonFrame = Img("Frame", button, _frame, Gold);
            Stretch(buttonFrame.rectTransform);
            Slice(buttonFrame, ThinSlice);
            buttonFrame.raycastTarget = true;  // 길게 누르기를 받는 곳

            var caption = Label("Caption", button, "강화", 8.5f * S, Ash, TextAlignmentOptions.Center);
            Anchor(caption.rectTransform, new Vector2(0, 0.44f), new Vector2(1, 1),
                   Vector2.zero, Vector2.zero);
            caption.enableWordWrapping = false;

            var cost = Label("Cost", button, "0", 7f * S, new Color(0.078f, 0.063f, 0.055f, 0.8f),
                             TextAlignmentOptions.Center);
            Anchor(cost.rectTransform, new Vector2(0, 0), new Vector2(1, 0.46f),
                   Vector2.zero, Vector2.zero);
            cost.enableWordWrapping = false;

            return new MainScreen.StatRow
            {
                icon = icon,
                nameText = name,
                levelText = level,
                valueText = value,
                button = button.gameObject.AddComponent<HoldButton>(),
                buttonFrame = buttonFrame,
                costText = cost,
            };
        }

        // ────────────────────────────────────────────── 팝업 · 토스트

        static void BuildDialog(RectTransform parent, MainScreen main)
        {
            var dialog = Rect("Dialog", parent);
            Stretch(dialog);

            var dim = Img("Dim", dialog, _solid, new Color(0.024f, 0.016f, 0.016f, 0.72f));
            Stretch(dim.rectTransform);
            dim.raycastTarget = true;          // 팝업 뒤로 터치가 새지 않게 막는다

            var box = Rect("Box", dialog);
            Center(box, 860, 620, Vector2.zero);

            var frame = Img("Frame", box, _frame, Soot);
            Stretch(frame.rectTransform);
            Slice(frame);

            var title = Label("Title", box, "검이 부서졌다", 17 * S, Paper, TextAlignmentOptions.Center);
            Anchor(title.rectTransform, new Vector2(0, 1), new Vector2(1, 1),
                   new Vector2(30, -110), new Vector2(-30, -30));
            title.font = _fontBold;

            var body = Label("Body", box, "", 12 * S, BladeDim, TextAlignmentOptions.Center);
            Anchor(body.rectTransform, new Vector2(0, 1), new Vector2(1, 1),
                   new Vector2(30, -240), new Vector2(-30, -110));
            main.dialogBody = body;

            var score = Label("Score", box, "0", 30 * S, Gold, TextAlignmentOptions.Center);
            Anchor(score.rectTransform, new Vector2(0, 1), new Vector2(1, 1),
                   new Vector2(30, -400), new Vector2(-30, -250));
            score.font = _fontBold;
            main.dialogScore = score;

            var note = Label("Note", box, "등록을 취소해도 초기화는 진행된다.\n아이디와 런 횟수만 남는다.",
                             10.5f * S, Muted, TextAlignmentOptions.Center);
            Anchor(note.rectTransform, new Vector2(0, 0), new Vector2(1, 0),
                   new Vector2(30, 150), new Vector2(-30, 260));

            main.dialogCancel = DialogButton(box, "Cancel", "취소", Ghost, -0.5f);
            main.dialogRegister = DialogButton(box, "Register", "랭킹 등록", Gold, 0.5f);

            dialog.gameObject.SetActive(false);
            main.dialog = dialog.gameObject;
        }

        static Button DialogButton(RectTransform parent, string name, string text, Color color, float side)
        {
            var go = Rect(name, parent);
            Anchor(go, new Vector2(side < 0 ? 0f : 0.5f, 0), new Vector2(side < 0 ? 0.5f : 1f, 0),
                   new Vector2(side < 0 ? 30 : 10, 40), new Vector2(side < 0 ? -10 : -30, 130));

            var frame = Img("Frame", go, _frame, color);
            Stretch(frame.rectTransform);
            Slice(frame);
            frame.raycastTarget = true;

            var label = Label("Label", go, text, 12.5f * S,
                              new Color(0.078f, 0.063f, 0.055f), TextAlignmentOptions.Center);
            Stretch(label.rectTransform);

            var button = go.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            return button;
        }

        static void BuildToast(RectTransform parent, MainScreen main)
        {
            var toast = Rect("Toast", parent);
            Anchor(toast, new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                   new Vector2(-420, 520), new Vector2(420, 620));

            var plate = Img("Plate", toast, _solid, new Color(0.031f, 0.024f, 0.020f, 0.92f));
            Stretch(plate.rectTransform);
            plate.raycastTarget = false;

            var text = Label("Text", toast, "", 11.5f * S, Paper, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            main.toastText = text;

            toast.gameObject.SetActive(false);
            main.toast = toast.gameObject;
        }

        // ────────────────────────────────────────────── 만들기 도우미

        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        static Image Img(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static TMP_Text Label(string name, Transform parent, string text, float size,
                              Color color, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);

            var label = go.AddComponent<TextMeshProUGUI>();
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = align;
            label.raycastTarget = false;
            label.enableWordWrapping = true;
            if (_font != null) label.font = _font;
            return label;
        }

        /// <summary>
        /// 9-slice 로 세운다. <c>Frame_b14</c> 는 64px 그림에 경계 14 다.
        /// 화면에 찍히는 경계 두께 = 14 ÷ <paramref name="multiplier"/> 픽셀.
        ///
        /// ⚠ <b>작은 버튼에 두꺼운 경계를 주면 안쪽이 사라진다.</b> 60px 짜리 강화 버튼에
        /// 40px 경계를 줬더니 위아래 경계만으로 80px 이 되어 글자가 뭉갰다(2026-08-31).
        /// 그래서 큰 판과 작은 버튼이 서로 다른 값을 쓴다.
        /// </summary>
        static void Slice(Image image, float multiplier = 0.35f)
        {
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = multiplier;
        }

        /// <summary>작은 버튼·줄용. 경계 14px.</summary>
        const float ThinSlice = 1f;

        // ── 앵커 ──

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
        }

        static void Anchor(RectTransform r, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            r.anchorMin = min;
            r.anchorMax = max;
            r.offsetMin = offsetMin;
            r.offsetMax = offsetMax;
        }

        static void Center(RectTransform r, float w, float h, Vector2 offset)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = new Vector2(0.5f, 0.5f);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = offset;
        }

        static void Top(RectTransform r, float height, float inset)
        {
            Anchor(r, new Vector2(0, 1), new Vector2(1, 1),
                   new Vector2(Pad, -(inset + height)), new Vector2(-Pad, -inset));
        }

        static void Bottom(RectTransform r, float height, float inset)
        {
            Anchor(r, new Vector2(0, 0), new Vector2(1, 0),
                   new Vector2(0, inset), new Vector2(0, inset + height));
        }

        static void Left(RectTransform r, float w, float h, float x)
        {
            r.anchorMin = new Vector2(0, 0.5f);
            r.anchorMax = new Vector2(0, 0.5f);
            r.pivot = new Vector2(0, 0.5f);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, 0);
        }

        /// <summary>가로 한 줄로 늘어놓게 한다. 폭 계산은 Unity 가 한다.</summary>
        static void Row(RectTransform rect, float spacing)
        {
            var group = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            group.spacing = spacing;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = true;
            group.childAlignment = TextAnchor.MiddleLeft;
        }

        /// <summary>남는 자리를 <paramref name="weight"/> 비율로 먹는다.</summary>
        static void Flexible(RectTransform rect, float weight)
        {
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.flexibleWidth = weight;
            element.minWidth = 0;
        }

        /// <summary>폭을 못 박는다.</summary>
        static void Fixed(RectTransform rect, float width)
        {
            var element = rect.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.minWidth = width;
            element.flexibleWidth = 0;
        }

        static void RegisterInBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes)
                if (s.path == ScenePath) { Reorder(); return; }

            var list = new EditorBuildSettingsScene[scenes.Length + 1];
            list[0] = new EditorBuildSettingsScene(ScenePath, true);
            Array.Copy(scenes, 0, list, 1, scenes.Length);
            EditorBuildSettings.scenes = list;
        }

        /// <summary>메인 씬이 0번이어야 앱이 이걸로 뜬다.</summary>
        static void Reorder()
        {
            var scenes = EditorBuildSettings.scenes;
            int at = Array.FindIndex(scenes, s => s.path == ScenePath);
            if (at <= 0) return;

            var moved = scenes[at];
            for (int i = at; i > 0; i--) scenes[i] = scenes[i - 1];
            scenes[0] = moved;
            EditorBuildSettings.scenes = scenes;
        }
    }
}
