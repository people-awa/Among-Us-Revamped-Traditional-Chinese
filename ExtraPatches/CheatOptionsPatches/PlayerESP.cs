using HarmonyLib;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace AmongUsRevamped;

[HarmonyPatch]
internal static class PlayerESP
{
    private const string Tag = "PlayerESP";

    internal static BepInEx.Configuration.ConfigEntry<bool> Enabled;
    private static bool _attached;

    // 方框世界單位
    private const float HalfW = 0.28f;
    private const float HalfH = 0.48f;
    private const float LineWidth = 0.009f;
    private const float HeadOffsetY = 0.08f;

    // 文字參數（相對玩家，X 永遠 0 = 玩家中心）
    private const float TextLocalY = -0.6f;
    private const float TextFontSize = 3f;
    private const float TextScale = 0.5f;
    private const float LineSpacing = 8f;

    private static readonly Color CrewColor = new Color32(0x00, 0xFF, 0xFF, 0xFF);
    private static readonly Color ImpColor  = new Color32(0xFF, 0x45, 0x00, 0xFF);

    internal static void Init()
    {
        if (Enabled != null) return;
        try
        {
            Enabled = Main.PlayerESPEnabled;
            Logger.Info($"[{Tag}] 已取得 ConfigEntry PlayerESP（目前值={Enabled?.Value}）", Tag);
        }
        catch (Exception e)
        {
            Logger.Warn($"[{Tag}] 取得 ConfigEntry 失敗：{e.Message}", Tag);
        }
    }

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Start))]
    [HarmonyPostfix]
    private static void HudManagerStartPostfix()
    {
        if (_attached) return;
        _attached = true;
        Init();
        try
        {
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<PlayerESPBehaviour>();
        }
        catch (Exception e)
        {
            Logger.Warn($"[{Tag}] RegisterTypeInIl2Cpp 失敗（可能已註冊）：{e.Message}", Tag);
        }

        var go = new GameObject("AUR_PlayerESP");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<PlayerESPBehaviour>();
        Logger.Info($"[{Tag}] 已掛載 PlayerESPBehaviour", Tag);
    }

    [HarmonyPatch(typeof(EndGameManager), nameof(EndGameManager.ShowButtons))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void EndGameManagerShowButtonsPrefix() => PlayerESPBehaviour.ClearAll();

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    private static void OnGameJoinedPostfix() => PlayerESPBehaviour.ClearAll();

    [HarmonyPatch(typeof(InnerNet.InnerNetClient), nameof(InnerNet.InnerNetClient.DisconnectInternal))]
    [HarmonyPrefix]
    private static void DisconnectInternalPrefix() => PlayerESPBehaviour.ClearAll();

    private static bool IsImpostorTeam(PlayerControl pc)
    {
        if (pc == null || pc.Data == null) return false;

        return pc.Data.RoleType == AmongUs.GameOptions.RoleTypes.Impostor ||
               pc.Data.RoleType == AmongUs.GameOptions.RoleTypes.Shapeshifter ||
               pc.Data.RoleType == AmongUs.GameOptions.RoleTypes.Phantom ||
               pc.Data.RoleType == AmongUs.GameOptions.RoleTypes.Viper ||
               pc.Data.RoleType == AmongUs.GameOptions.RoleTypes.ImpostorGhost;
    }

    private static string GetRoleName(AmongUs.GameOptions.RoleTypes role)
    {
        return role switch
        {
            AmongUs.GameOptions.RoleTypes.Crewmate      => "船員",
            AmongUs.GameOptions.RoleTypes.Engineer      => "工程師",
            AmongUs.GameOptions.RoleTypes.Scientist     => "科學家",
            AmongUs.GameOptions.RoleTypes.GuardianAngel => "守護天使",
            AmongUs.GameOptions.RoleTypes.Noisemaker    => "警示者",
            AmongUs.GameOptions.RoleTypes.Tracker       => "追蹤者",
            AmongUs.GameOptions.RoleTypes.Detective     => "偵探",
            AmongUs.GameOptions.RoleTypes.Judge         => "法官",

            AmongUs.GameOptions.RoleTypes.Impostor      => "偽裝者",
            AmongUs.GameOptions.RoleTypes.Shapeshifter  => "變形者",
            AmongUs.GameOptions.RoleTypes.Phantom       => "魅影",
            AmongUs.GameOptions.RoleTypes.Viper         => "毒蛇",

            AmongUs.GameOptions.RoleTypes.CrewmateGhost => "船員（幽靈）",
            AmongUs.GameOptions.RoleTypes.ImpostorGhost => "偽裝者（幽靈）",

            _ => role.ToString()
        };
    }

    private static (int done, int total) GetTaskProgress(PlayerControl pc)
    {
        if (pc?.Data?.Tasks == null) return (0, 0);

        int total = 0;
        int done = 0;
        foreach (var t in pc.Data.Tasks)
        {
            total++;
            if (t.Complete) done++;
        }
        return (done, total);
    }

    private static int GetKillCount(PlayerControl pc)
    {
        try
        {
            var field = typeof(MurderPlayerPatch).GetField(
                "killCount",
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Static);

            if (field != null)
            {
                var dict = field.GetValue(null) as Dictionary<byte, int>;
                if (dict != null && dict.TryGetValue(pc.PlayerId, out int count))
                    return count;
            }
        }
        catch { }
        return 0;
    }

    private static string BuildInfoText(PlayerControl pc)
    {
        if (pc == null || pc.Data == null) return "";

        var sb = new System.Text.StringBuilder();
        bool isImp = IsImpostorTeam(pc);

        sb.AppendLine($"陣營：{(isImp ? "偽裝者" : "船員")}");
        sb.AppendLine($"職業：{GetRoleName(pc.Data.RoleType)}");

        if (isImp)
            sb.AppendLine($"擊殺：{GetKillCount(pc)}");
        else
        {
            var (done, total) = GetTaskProgress(pc);
            sb.AppendLine($"任務：({done}/{total})");
        }

        return sb.ToString().TrimEnd();
    }

    internal class PlayerESPBehaviour : MonoBehaviour
    {
        private static readonly Dictionary<byte, ESPBox> _boxes = new();

        private class ESPBox
        {
            public GameObject BoxRoot;
            public LineRenderer Line;
            public GameObject TextRoot;
            public TextMeshPro Text;
        }

        private void Update()
        {
            try { UpdateAll(); }
            catch (Exception e)
            {
                if (Time.frameCount % 300 == 0)
                    Logger.Warn($"[{Tag}] Update 例外：{e.Message}", Tag);
            }
        }

        private static void UpdateAll()
        {
            var client = AmongUsClient.Instance;
            if (client == null) { ClearAll(); return; }

            var state = client.GameState;
            bool inGameOrLobby = state == InnerNet.InnerNetClient.GameStates.Joined ||
                                 state == InnerNet.InnerNetClient.GameStates.Started;

            if (!inGameOrLobby || Enabled == null || !Enabled.Value) { ClearAll(); return; }

            var local = PlayerControl.LocalPlayer;
            if (local == null || local.Data == null) { ClearAll(); return; }

            var cam = Camera.main;
            if (cam == null) { ClearAll(); return; }

            var alive = new HashSet<byte>();

            foreach (var pc in PlayerControl.AllPlayerControls)
            {
                if (pc == null || pc.Data == null) continue;
                if (pc.Data.Disconnected) continue;
                if (pc.Data.IsDead) continue;
                if (pc.transform == null) continue;

                byte id = pc.PlayerId;
                alive.Add(id);

                if (!_boxes.TryGetValue(id, out var esp) || esp.BoxRoot == null || esp.TextRoot == null)
                {
                    esp = CreateBox(pc);
                    _boxes[id] = esp;
                }
                if (esp.BoxRoot == null) continue;

                // 直接用世界座標，不用螢幕座標投影
                Vector3 headWorld = pc.transform.position + new Vector3(0f, HeadOffsetY, 0f);

                // 方框位置（世界座標）
                esp.BoxRoot.transform.position = headWorld;

                // 文字位置（相對玩家，X 永遠 0 = 玩家中心）
                if (esp.TextRoot != null)
                {
                    esp.TextRoot.transform.SetParent(pc.transform, false);
                    esp.TextRoot.transform.localPosition = new Vector3(0f, TextLocalY, 0f);
                }

                Color c = IsImpostorTeam(pc) ? ImpColor : CrewColor;

                if (esp.Line != null)
                {
                    esp.Line.startColor = c;
                    esp.Line.endColor = c;
                }

                if (esp.Text != null)
                {
                    esp.Text.text = BuildInfoText(pc);
                    esp.Text.color = c;
                }

                if (!esp.BoxRoot.activeSelf) esp.BoxRoot.SetActive(true);
                if (esp.TextRoot != null && !esp.TextRoot.activeSelf) esp.TextRoot.SetActive(true);
            }

            var toRemove = new List<byte>();
            foreach (var kv in _boxes)
                if (!alive.Contains(kv.Key)) toRemove.Add(kv.Key);

            foreach (var id in toRemove)
            {
                if (_boxes.TryGetValue(id, out var esp))
                {
                    if (esp.BoxRoot != null) Destroy(esp.BoxRoot);
                    if (esp.TextRoot != null) Destroy(esp.TextRoot);
                }
                _boxes.Remove(id);
            }
        }

        private static ESPBox CreateBox(PlayerControl pc)
        {
            // ---------- 方框（世界物件） ----------
            var boxRoot = new GameObject("AUR_ESP_Box");
            UnityEngine.Object.DontDestroyOnLoad(boxRoot);

            var lr = boxRoot.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = 5;
            lr.loop = false;
            lr.startWidth = LineWidth;
            lr.endWidth = LineWidth;
            lr.startColor = Color.white;
            lr.endColor = Color.white;

            lr.SetPosition(0, new Vector3(-HalfW, -HalfH, 0f));
            lr.SetPosition(1, new Vector3(-HalfW,  HalfH, 0f));
            lr.SetPosition(2, new Vector3( HalfW,  HalfH, 0f));
            lr.SetPosition(3, new Vector3( HalfW, -HalfH, 0f));
            lr.SetPosition(4, new Vector3(-HalfW, -HalfH, 0f));

            try { lr.material = DestroyableSingleton<HatManager>.Instance.PlayerMaterial; }
            catch { }

            // ---------- 文字（掛在玩家底下） ----------
            TextMeshPro text = null;
            GameObject textRoot = null;
            try
            {
                textRoot = new GameObject("AUR_ESP_Text");
                textRoot.transform.SetParent(pc.transform, false);
                textRoot.transform.localPosition = new Vector3(0f, TextLocalY, 0f);
                textRoot.transform.localScale = Vector3.one * TextScale;

                text = textRoot.AddComponent<TextMeshPro>();
                text.fontSize = TextFontSize;
                text.alignment = TextAlignmentOptions.Top;
                text.lineSpacing = LineSpacing;
                text.color = Color.white;
                text.text = "";
                text.enableWordWrapping = false;
                text.overflowMode = TextOverflowModes.Overflow;
                text.rectTransform.sizeDelta = Vector2.zero;

                try
                {
                    var source = PlayerControl.LocalPlayer?.cosmetics?.nameText;
                    if (source != null && source.font != null)
                        text.font = source.font;
                }
                catch { }

                // ★ 關鍵：讓文字與方框在同一圖層，並受黑暗遮罩影響
                var mr = textRoot.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    // 移除 sortingOrder，讓文字使用預設圖層，受黑暗遮罩影響
                    mr.sortingOrder = 0;
                    mr.sortingLayerID = 0;
                }
            }
            catch (Exception e)
            {
                Logger.Warn($"[{Tag}] 建立 TextMeshPro 失敗：{e.Message}", Tag);
            }

            boxRoot.SetActive(false);
            if (textRoot != null) textRoot.SetActive(false);

            return new ESPBox { BoxRoot = boxRoot, Line = lr, TextRoot = textRoot, Text = text };
        }

        internal static void ClearAll()
        {
            foreach (var kv in _boxes)
            {
                if (kv.Value?.BoxRoot != null) Destroy(kv.Value.BoxRoot);
                if (kv.Value?.TextRoot != null) Destroy(kv.Value.TextRoot);
            }
            _boxes.Clear();
        }
    }
}