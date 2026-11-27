using System;
using System.Text;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine.SceneManagement;
using BepInEx.Unity.IL2CPP;
using UnityEngine;
using HarmonyLib;
using AmongUsRevamped;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using BepInEx.Unity.IL2CPP.Utils.Collections;

namespace AmongUsRevamped
{
    [HarmonyPatch]
    internal static class ModManagerPatch
    {
    #nullable enable
        private static SpriteRenderer? modStamp;
    #nullable disable

        [HarmonyPatch(typeof(ModManager), nameof(ModManager.LateUpdate))]
        [HarmonyPostfix]
        private static void LateUpdate_Postfix(ModManager __instance)
        {
            if (__instance.ModStamp.gameObject.active == true)
            {
                if (modStamp == null)
                {
                    modStamp = __instance.ModStamp.GetComponent<SpriteRenderer>();
                }
                else
                {
                    modStamp.sprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.hi_qwq_Mod.png", 180f);
                }
            }
        }
    }
}

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
public static class MainMenuManagerStartPriorityPatch_hi_qwq_1
{
    private static SpriteRenderer AUR_Logo;

    public static void Postfix(MainMenuManager __instance)
    {
        var rightpanel = __instance.gameModeButtons.transform.parent;
        var logoObject = new GameObject("titleLogo_AUR");
        var logoTransform = logoObject.transform;
        AUR_Logo = logoObject.AddComponent<SpriteRenderer>();
        logoTransform.parent = rightpanel;
        logoTransform.localPosition = new(0.335f, -0.16f, -4f);
        logoTransform.localScale *= 1.2f;
        AUR_Logo.sprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.hi_qwq_1.png", 410f);
    }
}

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
public static class MainMenuManagerStartPriorityPatch_AmongUsRevamped_Background
{
    private static SpriteRenderer AUR_Logo;

    public static void Postfix(MainMenuManager __instance)
    {
        var rightpanel = __instance.gameModeButtons.transform.parent;
        var logoObject = new GameObject("titleLogo_AUR");
        var logoTransform = logoObject.transform;
        AUR_Logo = logoObject.AddComponent<SpriteRenderer>();
        logoTransform.parent = rightpanel;
        logoTransform.localPosition = new(-0.3f, 0.06f, 1.2f);
        logoTransform.localScale *= 1.2f;
        AUR_Logo.sprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.AmongUsRevamped_Background.png", 10f);
    }
}

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
public static class MainMenuManagerStartPriorityPatch_AmongUsRevamped_Background_1
{
    private struct Entry
    {
        public string Path;
        public float PixelsPerUnit;
        public Vector3 LocalPosition;

        public Entry(string path, float ppu, Vector3 pos)
        {
            Path = path;
            PixelsPerUnit = ppu;
            LocalPosition = pos;
        }
    }

    private static readonly Entry[] Entries =
    {
        new Entry("AmongUsRevamped.Resources.Images.AmongUsRevamped_Background_0.png", 90f, new Vector3(-0.3f, 0.06f, 1f)),
        new Entry("AmongUsRevamped.Resources.Images.AmongUsRevamped_Background_1.png", 110f, new Vector3(-0.3f, 0.06f, 1f)),
        new Entry("AmongUsRevamped.Resources.Images.AmongUsRevamped_Background_2.png", 110f, new Vector3(-0.3f, 0.06f, 1f)),
        new Entry("AmongUsRevamped.Resources.Images.AmongUsRevamped_Background_3.png", 600f, new Vector3(-0.3f, 0.06f, 1f)),
        new Entry("AmongUsRevamped.Resources.Images.AmongUsRevamped_Background_4.png", 70f, new Vector3(-0.3f, 0.3f, 1f)),
        new Entry("AmongUsRevamped.Resources.Images.AmongUsRevamped_Background_5.png", 80f, new Vector3(-0.3f, 0.1f, 1f)),
        new Entry("AmongUsRevamped.Resources.Images.AmongUsRevamped_Background_6.png", 80f, new Vector3(-0.3f, 0.1f, 1f)),
    };

    private static SpriteRenderer _srA;
    private static SpriteRenderer _srB;
    private static Sprite[] _sprites;
    private static int _index;
    private const float SwitchInterval = 10f;
    private const float FadeDuration  = 1.5f;

    public static void Postfix(MainMenuManager __instance)
    {
        var parent = __instance.gameModeButtons.transform.parent;

        _srA = CreateRenderer("titleLogo_AUR_A", parent);
        _srB = CreateRenderer("titleLogo_AUR_B", parent);

        _sprites = new Sprite[Entries.Length];
        for (int i = 0; i < Entries.Length; i++)
            _sprites[i] = Utils.LoadSprite(Entries[i].Path, Entries[i].PixelsPerUnit);

        _index = 0;
        SetRenderer(_srA, _index);
        SetAlpha(_srA, 1f);

        SetRenderer(_srB, 0);
        SetAlpha(_srB, 0f);

        __instance.StartCoroutine(SwitchImages().WrapToIl2Cpp());
    }

    private static SpriteRenderer CreateRenderer(string name, Transform parent)
    {
        var go = new GameObject(name);
        var sr = go.AddComponent<SpriteRenderer>();
        go.transform.parent = parent;
        go.transform.localScale *= 1.2f;
        return sr;
    }

    private static void SetRenderer(SpriteRenderer sr, int idx)
    {
        sr.sprite = _sprites[idx];
        sr.transform.localPosition = Entries[idx].LocalPosition;
    }

    private static void SetAlpha(SpriteRenderer sr, float a)
    {
        var c = sr.color;
        c.a = a;
        sr.color = c;
    }

    private static IEnumerator SwitchImages()
    {
        while (true)
        {
            yield return new WaitForSeconds(SwitchInterval);

            if (_srA == null || _srB == null) yield break;

            int next = (_index + 1) % Entries.Length;

            SetRenderer(_srB, next);
            SetAlpha(_srB, 0f);

            float t = 0f;
            while (t < FadeDuration)
            {
                t += Time.deltaTime;
                float a = Mathf.Clamp01(t / FadeDuration);
                SetAlpha(_srB, a);
                SetAlpha(_srA, 1f - a);
                yield return null;
            }

            SetAlpha(_srB, 1f);
            SetRenderer(_srA, next);
            SetAlpha(_srA, 1f);
            SetAlpha(_srB, 0f);

            _index = next;
        }
    }
}

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
public static class MainMenuManagerStartPatch
{
    private static PassiveButton template;
    private static PassiveButton discordButton;
    private static PassiveButton gitHubButton;
    private static PassiveButton latestButton;
    private static PassiveButton animationSceneButton;
    private static Transform buttonParent;
    private static PassiveButton biliBiliButton;
    private static PassiveButton AttentionButton;
    private static PassiveButton WarningButton;
    private static PassiveButton StaffListButton;
    private static GameObject _scrollPopupRoot;
    private static TextMeshProUGUI _scrollPopupTitleText;
    private static TextMeshProUGUI _scrollPopupContentText;
    private static string _currentPopupTitle;
    private static string _currentPopupBody;
    private static float _currentPopupBodyFontSize = -1f;
    private static float _currentPopupTitleFontSize = -1f;

    public static void Postfix(MainMenuManager __instance)
    {
        var bg = GameObject.Find("BackgroundTexture");
        if (bg != null) bg.SetActive(false);

        var leftPanel = GameObject.Find("LeftPanel");
        if (leftPanel != null) leftPanel.gameObject.GetComponent<SpriteRenderer>().enabled = false;

        var div = GameObject.Find("MainUI/AspectScaler/LeftPanel/Main Buttons/Divider");
        if (div != null) div.SetActive(false);

        var logo = GameObject.Find("MainUI/AspectScaler/LeftPanel/Sizer/LOGO-AU");
        if (logo != null) logo.SetActive(false);

        var h1 = GameObject.Find("AccountManager/AccountTab/GameHeader/BarSprite/FriendsButton/Highlight/NewRequestActive/Text_TMP");
        if (h1 != null) Object.Destroy(h1);

        var h2 = GameObject.Find("AccountManager/AccountTab/GameHeader/BarSprite/FriendsButton/Highlight/NewRequestActive/Background");
        if (h2 != null) Object.Destroy(h2);

        if (__instance == null) return;
        if (template == null) template = __instance.quitButton;
        if (template == null) return;

        if (buttonParent == null) buttonParent = template.transform.parent;

        if (animationSceneButton == null)
        {
            animationSceneButton = CreateButton(
                __instance,
                "AnimationTestSceneButton",
                new(0f, 2.65f, 1f),
                new(139, 0, 0, byte.MaxValue),
                new(255, 127, 127, byte.MaxValue),
                () => SceneChanger.ChangeScene("AnimationTestScene"),
                "Animation Tester");
        }

        if (AttentionButton == null)
        {
            AttentionButton = CreateButton(
                __instance,
                "AttentionButton",
                new(2.7f, -2.0f, 1f),
                new(160, 82, 45, byte.MaxValue),
                new(139, 69, 19, byte.MaxValue),
                () => ShowCustomPopup(),
                "點我qwq");
        }

        DisableObject("WindowShine");
        DisableComponent("RightPanel");
        DisableComponent("MaskedBlackScreen");

        Transform playTransform = __instance.transform.Find("MainUI/AspectScaler/LeftPanel/Main Buttons/PlayButton/FontPlacer/Text_TMP");
        if (playTransform != null)
        {
            var playbutton = playTransform.gameObject;
            if (playbutton != null)
            {
                if (playbutton.TryGetComponent<TextTranslatorTMP>(out var tmp))
                    tmp.enabled = false;
                if (playbutton.TryGetComponent<TextMeshPro>(out var text))
                    text.text = "立即使用";
            }
        }
    }

    static void DisableObject(string name)
    {
        var obj = GameObject.Find(name);
        if (obj != null) obj.SetActive(false);
    }

    static void DisableComponent(string name)
    {
        var obj = GameObject.Find(name);
        if (obj != null)
        {
            if (obj.TryGetComponent<SpriteRenderer>(out var renderer))
                renderer.enabled = false;
        }
    }

    private static MainMenuManager cachedMenu;

    private static void ShowCustomPopup()
    {
        if (cachedMenu == null)
            cachedMenu = Object.FindObjectOfType<MainMenuManager>();
        if (cachedMenu == null) return;

        if (StaffListButton != null && WarningButton != null)
        {
            bool show = !StaffListButton.gameObject.activeSelf;
            StaffListButton.gameObject.SetActive(show);
            WarningButton.gameObject.SetActive(show);
            if (biliBiliButton != null) biliBiliButton.gameObject.SetActive(show);
            if (discordButton  != null) discordButton.gameObject.SetActive(show);
            if (gitHubButton   != null) gitHubButton.gameObject.SetActive(show);
            if (latestButton   != null) latestButton.gameObject.SetActive(show);
            return;
        }

        // ---------- 子按鈕 1：StaffListButton（致謝名單，可滾輪滑動） ----------
        StaffListButton = CreateButton(
            cachedMenu, "StaffListButton",
            new Vector3(2.7f, 0.5f, 1f),
            new Color32(160, 82, 45, byte.MaxValue),
            new Color32(139, 69, 19, byte.MaxValue),
            () => ShowScrollablePopup(
                "<color=#00FFFF>【人員名單】</color>",
                "<color=#00FFFF>以下是提供了幫助，或參與過製作的人員！</color>\n\n" +
                "<color=#FF8C00>代碼部分：</color><color=#FF4500>微生貓</color>\n" +
                "<color=#FF8C00>代碼部分：</color><color=#00BFFF>芙醬</color>\n\n" +
                "<color=#FF8C00>翻譯以及部分代碼：</color><color=#8B4513>驅蚊器</color>\n",
                22f),
            "人員名單");
        if (StaffListButton != null) StaffListButton.transform.localScale = new Vector3(0.8f, 1f, 1f);

        // ---------- 子按鈕 2：WarningButton（注意事項，可滾輪滑動） ----------
        WarningButton = CreateButton(
            cachedMenu, "WarningButton",
            new Vector3(2.7f, 1.0f, 1f),
            new Color32(200, 50, 50, byte.MaxValue),
            new Color32(255, 100, 100, byte.MaxValue),
            () => ShowScrollablePopup(
                "<color=#FF0000>【注意事項】</color>",
                "<color=#FFFF00>作弊功能：</color>\n" +
                "<color=#FFFF00>1、在【AUR設定】裏面新增【可見幽靈聊天】。</color>\n" +
                "<color=#FFFF00>如果不想看到可以關閉幽靈聊天內容。</color>\n\n" +

                "<color=#FFFF00>2、在【AUR設定】裏面新增【地圖上顯示同陣營玩家】。</color>\n" +
                "<color=#FFFF00>如果不想看到可以關閉地圖顯示。</color>\n\n" +

                "<color=#00FF00>3、在【AUR設定】裏面新增【解鎖所有裝扮】。</color>\n" +
                "<color=#00FF00>正常顯示商店內沒解鎖的裝扮。</color>\n\n" +

                "<color=#00FF00>4、在【AUR設定】裏面新增【顯示任務箭頭】。</color>\n" +
                "<color=#00FF00>開啟後，所有未完成的任務會顯示黃色箭頭指引。</color>\n" +
                "<color=#00FF00>如果不想看到可以關閉任務箭頭顯示。</color>\n\n" +

                "<color=#FFFF00>5、在【AUR設定】裏面新增【玩家IFF】。</color>\n" +
                "<color=#FFFF00>如果不想看到可以關閉敵我識別顯示。</color>\n\n" +

                "<color=#FFFF00>6、進入大廳後按下F3鍵，可查看擴展資訊。</color>\n\n" +

                "<color=#FFFF00>7、進入大廳後按下TAB鍵，可查看玩家資訊。</color>\n" +
                "<color=#FFFF00>登錄遊戲後自動將地圖快捷鍵設為J鍵（無法更改）。</color>\n\n" +

                "<color=#00FF00>新增功能：</color>\n" +
                "<color=#00FF00>1、在【AUR設定】裏面新增【自動翻譯聊天】。</color>\n" +
                "<color=#00FF00>如果不想看到可以關閉自動翻譯。</color>\n\n" +

                "<color=#00FF00>2、新增10條指令，可自行輸入/help查看。</color>\n\n" +

                "<color=#00FF00>3、大廳【遊戲設定】和【衣櫃】中增加預設位。</color>\n\n" +

                "<color=#00FF00>4、新增自動歡迎資訊，有權限者進入大廳時自動發送特殊訊息。</color>\n\n" +

                "<color=#00FF00>5、新增【感染與搜尋】模式！可在大廳設定內調出！</color>\n\n",
                20f),
            "注意事項");
        if (WarningButton != null) WarningButton.transform.localScale = new Vector3(0.8f, 1f, 1f);

        // ---------- 子按鈕 3：BiliBili ----------
        biliBiliButton = CreateButton(
            cachedMenu, "BiliBiliButton",
            new Vector3(2.7f, 0f, 1f),
            new Color32(255, 102, 178, byte.MaxValue),
            new Color32(255, 153, 204, byte.MaxValue),
            () => Application.OpenURL("https://space.bilibili.com/3461580597496423?spm_id_from=333.1007.0.0"),
            "BiliBili");
        if (biliBiliButton != null) biliBiliButton.transform.localScale = new Vector3(0.8f, 1f, 1f);

        // ---------- 子按鈕 4：Discord ----------
        discordButton = CreateButton(
            cachedMenu, "DiscordButton",
            new Vector3(2.7f, -1.0f, 1f),
            new Color32(88, 101, 242, byte.MaxValue),
            new Color32(148, 161, 255, byte.MaxValue),
            () => Application.OpenURL("https://discord.gg/83Zhzhyhya"),
            "Discord");
        if (discordButton != null) discordButton.transform.localScale = new Vector3(0.8f, 1f, 1f);

        // ---------- 子按鈕 5：GitHub ----------
        gitHubButton = CreateButton(
            cachedMenu, "GitHubButton",
            new Vector3(2.7f, -1.5f, 1f),
            new Color32(153, 153, 153, byte.MaxValue),
            new Color32(209, 209, 209, byte.MaxValue),
            () => Application.OpenURL("https://github.com/ApeMV/AmongUsRevamped"),
            "GitHub");
        if (gitHubButton != null) gitHubButton.transform.localScale = new Vector3(0.8f, 1f, 1f);

        // ---------- 子按鈕 6：Latest ----------
        latestButton = CreateButton(
            cachedMenu, "LatestButton",
            new Vector3(2.7f, -0.5f, 1f),
            new Color32(255, 215, 0, byte.MaxValue),
            new Color32(255, 255, 30, byte.MaxValue),
            () => Application.OpenURL("https://github.com/ApeMV/AmongUsRevamped/releases/latest"),
            "Latest");
        if (latestButton != null) latestButton.transform.localScale = new Vector3(0.8f, 1f, 1f);
    }

    private static void ShowScrollablePopup(string title, string body, float bodyFontSize = 20f, float titleFontSize = 24f)
    {
        if (_scrollPopupRoot != null)
        {
            if (_currentPopupTitle != title || _currentPopupBody != body ||
                _currentPopupBodyFontSize != bodyFontSize || _currentPopupTitleFontSize != titleFontSize)
            {
                _currentPopupTitle = title;
                _currentPopupBody = body;
                _currentPopupBodyFontSize = bodyFontSize;
                _currentPopupTitleFontSize = titleFontSize;

                if (_scrollPopupTitleText != null)
                {
                    _scrollPopupTitleText.text = title;
                    _scrollPopupTitleText.fontSize = titleFontSize;
                }
                if (_scrollPopupContentText != null)
                {
                    _scrollPopupContentText.text = body;
                    _scrollPopupContentText.fontSize = bodyFontSize;
                }
            }

            if (!_scrollPopupRoot.activeSelf)
                _scrollPopupRoot.SetActive(true);

            return;
        }

        _currentPopupTitle = title;
        _currentPopupBody = body;
        _currentPopupBodyFontSize = bodyFontSize;
        _currentPopupTitleFontSize = titleFontSize;

        var canvasObj = new GameObject("AUR_ScrollPopup_Canvas");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        canvasObj.AddComponent<GraphicRaycaster>();

        var scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var canvasRect = canvasObj.GetComponent<RectTransform>();
        canvasRect.anchorMin = Vector2.zero;
        canvasRect.anchorMax = Vector2.one;
        canvasRect.offsetMin = Vector2.zero;
        canvasRect.offsetMax = Vector2.zero;

        _scrollPopupRoot = canvasObj;

        var root = new GameObject("Root");
        root.transform.SetParent(canvasObj.transform, false);
        var rootRect = root.AddComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.one;
        rootRect.offsetMin = Vector2.zero;
        rootRect.offsetMax = Vector2.zero;

        var bg = new GameObject("Bg");
        bg.transform.SetParent(root.transform, false);
        var bgRect = bg.AddComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;
        var bgImg = bg.AddComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.6f);
        var bgBtn = bg.AddComponent<Button>();
        bgBtn.onClick.AddListener((Action)(() => _scrollPopupRoot.SetActive(false)));

        var window = new GameObject("Window");
        window.transform.SetParent(root.transform, false);
        var winRect = window.AddComponent<RectTransform>();
        winRect.anchorMin = new Vector2(0.5f, 0.5f);
        winRect.anchorMax = new Vector2(0.5f, 0.5f);
        winRect.pivot = new Vector2(0.5f, 0.5f);
        winRect.sizeDelta = new Vector2(900f, 700f);
        winRect.anchoredPosition = Vector2.zero;
        var winImg = window.AddComponent<Image>();
        winImg.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);

        var titleObj = new GameObject("Title");
        titleObj.transform.SetParent(window.transform, false);
        var titleRect = titleObj.AddComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0f, 1f);
        titleRect.anchorMax = new Vector2(1f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(0f, 40f);
        titleRect.anchoredPosition = new Vector2(0f, -10f);
        _scrollPopupTitleText = titleObj.AddComponent<TextMeshProUGUI>();
        _scrollPopupTitleText.text = title;
        _scrollPopupTitleText.fontSize = titleFontSize;
        _scrollPopupTitleText.alignment = TextAlignmentOptions.Center;
        _scrollPopupTitleText.color = Color.white;

        var scrollObj = new GameObject("ScrollView");
        scrollObj.transform.SetParent(window.transform, false);
        var scrollRect = scrollObj.AddComponent<RectTransform>();
        scrollRect.anchorMin = new Vector2(0f, 0f);
        scrollRect.anchorMax = new Vector2(1f, 1f);
        scrollRect.offsetMin = new Vector2(15f, 15f);
        scrollRect.offsetMax = new Vector2(-15f, -60f);

        var scroll = scrollObj.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 50f; // 滑鼠滾輪每格滾 50 像素

        var viewport = new GameObject("Viewport");
        viewport.transform.SetParent(scrollObj.transform, false);
        var vpRect = viewport.AddComponent<RectTransform>();
        vpRect.anchorMin = Vector2.zero;
        vpRect.anchorMax = Vector2.one;
        vpRect.offsetMin = Vector2.zero;
        vpRect.offsetMax = Vector2.zero;
        viewport.AddComponent<RectMask2D>();

        var content = new GameObject("Content");
        content.transform.SetParent(viewport.transform, false);
        var contentRect = content.AddComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = new Vector2(0f, 0f);

        _scrollPopupContentText = content.AddComponent<TextMeshProUGUI>();
        _scrollPopupContentText.text = body;
        _scrollPopupContentText.fontSize = bodyFontSize;
        _scrollPopupContentText.enableWordWrapping = true;
        _scrollPopupContentText.alignment = TextAlignmentOptions.TopLeft;
        _scrollPopupContentText.color = Color.white;
        _scrollPopupContentText.margin = new Vector4(10f, 10f, 10f, 10f);

        var fitter = content.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = vpRect;
        scroll.content = contentRect;

        var closeObj = new GameObject("CloseButton");
        closeObj.transform.SetParent(window.transform, false);
        var closeRect = closeObj.AddComponent<RectTransform>();
        closeRect.anchorMin = new Vector2(1f, 1f);
        closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.sizeDelta = new Vector2(40f, 40f);
        closeRect.anchoredPosition = new Vector2(-5f, -5f);
        var closeImg = closeObj.AddComponent<Image>();
        closeImg.color = new Color(0.8f, 0.2f, 0.2f, 1f);
        var closeBtn = closeObj.AddComponent<Button>();
        closeBtn.onClick.AddListener((Action)(() => _scrollPopupRoot.SetActive(false)));

        var closeTextObj = new GameObject("X");
        closeTextObj.transform.SetParent(closeObj.transform, false);
        var closeTextRect = closeTextObj.AddComponent<RectTransform>();
        closeTextRect.anchorMin = Vector2.zero;
        closeTextRect.anchorMax = Vector2.one;
        closeTextRect.offsetMin = Vector2.zero;
        closeTextRect.offsetMax = Vector2.zero;
        var closeText = closeTextObj.AddComponent<TextMeshProUGUI>();
        closeText.text = "X";
        closeText.fontSize = 24f;
        closeText.alignment = TextAlignmentOptions.Center;
        closeText.color = Color.white;
    }

    private static PassiveButton CreateButton(MainMenuManager menu, string name, Vector3 localPosition, Color32 normalColor, Color32 hoverColor, Action action, string label)
    {
        var parent = menu.transform.Find("MainUI/AspectScaler/LeftPanel/Main Buttons");
        if (parent == null) return null;

        var button = Object.Instantiate(menu.quitButton, parent);
        button.name = name;

        button.transform.localPosition = localPosition;
        if (name == "BiliBiliButton" ||
            name == "GitHubButton" ||
            name == "DiscordButton" ||
            name == "LatestButton" ||
            name == "AttentionButton" ||
            name == "StaffListButton")
        {
            button.transform.localScale = new Vector3(0.8f, 1f, 1f);
        }
        else
        {
            button.transform.localScale = new Vector3(1.8f, 1.6f, 1f);
        }

        var aspect = button.GetComponent<AspectPosition>();
        if (aspect != null) aspect.enabled = false;

        button.OnClick = new();
        button.OnClick.AddListener(action);

        var buttonText = button.transform.Find("FontPlacer/Text_TMP").GetComponent<TMP_Text>();
        Utils.DestroyTranslator(buttonText);
        buttonText.text = label;
        buttonText.fontSize = buttonText.fontSizeMax = buttonText.fontSizeMin = 3.5f;
        buttonText.enableWordWrapping = false;
        buttonText.horizontalAlignment = HorizontalAlignmentOptions.Center;

        var normalSprite = button.inactiveSprites.GetComponent<SpriteRenderer>();
        var hoverSprite = button.activeSprites.GetComponent<SpriteRenderer>();
        normalSprite.color = normalColor;
        hoverSprite.color = hoverColor;

        button.gameObject.SetActive(true);
        return button;
    }
}

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
internal static class MainMenuButtonRecolorPatch
{
    private const float NormalAlpha = 0.5f;
    private const float HoverAlpha  = 1f;

    public static void Postfix(MainMenuManager __instance)
    {
        if (__instance == null) return;

        foreach (var button in __instance.GetComponentsInChildren<PassiveButton>(true))
        {
            if (button == null) continue;

            var normalSprite = button.inactiveSprites != null
                ? button.inactiveSprites.GetComponent<SpriteRenderer>()
                : null;
            var hoverSprite = button.activeSprites != null
                ? button.activeSprites.GetComponent<SpriteRenderer>()
                : null;

            if (normalSprite != null)
            {
                var c = normalSprite.color;
                c.a = NormalAlpha;
                normalSprite.color = c;
            }

            if (hoverSprite != null)
            {
                var c = hoverSprite.color;
                c.a = HoverAlpha;
                hoverSprite.color = c;
            }
        }
    }
}