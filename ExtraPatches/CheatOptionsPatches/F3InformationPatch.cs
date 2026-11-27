using System;
using AmongUs.GameOptions;
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace AmongUsRevamped;

[HarmonyPatch]
internal static class F3DebugOverlay
{
    internal static bool Enabled;
    internal static DateTime? RoomStartTime;
    private static bool _attached;

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Start))]
    [HarmonyPostfix]
    private static void HudManagerStartPostfix()
    {
        if (_attached) return;
        _attached = true;

        Main.Logger?.LogInfo("[F3] HudManager.Start，準備掛上 F3DebugOverlayBehaviour");

        try
        {
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<F3DebugOverlayBehaviour>();
            Main.Logger?.LogInfo("[F3] RegisterTypeInIl2Cpp 成功");
        }
        catch (Exception e)
        {
            Main.Logger?.LogWarning($"[F3] RegisterTypeInIl2Cpp 失敗（可能已註冊）：{e.Message}");
        }

        var go = new GameObject("AUR_F3DebugOverlay");
        UnityEngine.Object.DontDestroyOnLoad(go);
        var comp = go.AddComponent<F3DebugOverlayBehaviour>();
        Main.Logger?.LogInfo($"[F3] AddComponent 結果：{(comp != null ? "成功" : "null")}");
    }

    // ============================================================
    // 進入房間：只有「自己開的線上房」才計時
    // 其他情況（進別人房、FreePlay、非線上）一律清空 RoomStartTime
    //
    // 重點：遊戲結束回大廳時 AmHost 仍為 true、NetworkMode 仍為 OnlineGame，
    // 因此會走「已在計時中 → 保留」分支，不會重置。
    // ============================================================
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    [HarmonyPriority(Priority.First)]
    private static void OnGameJoinedPostfix()
    {
        var client = AmongUsClient.Instance;
        if (client == null)
        {
            RoomStartTime = null;
            return;
        }

        bool isSelfHostedOnline =
            client.AmHost &&
            client.NetworkMode == NetworkModes.OnlineGame;

        if (!isSelfHostedOnline)
        {
            // 進別人房 / FreePlay / 非線上房 → 不計時，並清掉舊計時
            if (RoomStartTime.HasValue)
                Main.Logger?.LogInfo("[F3] 非自建線上房間，清除計時");

            RoomStartTime = null;
            return;
        }

        // 自建線上房：若已在計時中（回大廳重進、局內結束回大廳），保留原計時
        if (RoomStartTime.HasValue)
        {
            Main.Logger?.LogInfo("[F3] 已在計時中，保留原計時（不重置）");
            return;
        }

        RoomStartTime = DateTime.Now;
        Main.Logger?.LogInfo("[F3] 自建線上房間，開始計時");
    }

    // 送出 EndGame RPC 之前就先關閉 F3，避免反作弊判定主機 Hacking
    [HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.StartEndGame))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void StartEndGamePrefix()
    {
        Main.Logger?.LogInfo("[F3] InnerNetClient.StartEndGame Prefix，強制關閉 F3 面板");
        Enabled = false;
    }

    // 遊戲結束：在 ShowButtons 最前面就關閉 F3（非主機端的主要路徑）
    [HarmonyPatch(typeof(EndGameManager), nameof(EndGameManager.ShowButtons))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void EndGameManagerShowButtonsPrefix()
    {
        Main.Logger?.LogInfo("[F3] EndGameManager.ShowButtons Prefix，強制關閉 F3 面板");
        Enabled = false;
    }

    // 回到大廳：重置 F3 面板狀態（但不清 RoomStartTime）
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    private static void OnGameJoinedResetF3()
    {
        Main.Logger?.LogInfo("[F3] OnGameJoined，重設 F3 面板狀態（保留房間計時）");
        Enabled = false;
    }

    // 斷線：真正離開房間 → 強制關閉並清除計時
    [HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.DisconnectInternal))]
    [HarmonyPrefix]
    private static void DisconnectInternalPrefix()
    {
        Main.Logger?.LogInfo("[F3] DisconnectInternal，強制關閉 F3 面板並清除房間計時");
        Enabled = false;
        RoomStartTime = null;
    }

    internal static void Reset()
    {
        Enabled = false;
        RoomStartTime = null;
    }
}

internal class F3DebugOverlayBehaviour : MonoBehaviour
{
    private GUIStyle _labelOrange;
    private GUIStyle _labelGreen;
    private GUIStyle _labelYellow;
    private GUIStyle _labelRed;
    private GUIStyle _labelCyan;

    private void Start()
    {
        Main.Logger?.LogInfo("[F3] Start() 被呼叫");
    }

    private void Update()
    {
        if (AmongUsClient.Instance == null)
        {
            F3DebugOverlay.Enabled = false;
            F3DebugOverlay.RoomStartTime = null;
            return;
        }

        var state = AmongUsClient.Instance.GameState;

        // 非 Joined / Started 一律強制關閉面板。
        // 注意：這裡「不清 RoomStartTime」。
        // 遊戲結束 → 點繼續 → GameState 會短暫變成 NotJoined，
        // 若在此清計時，回到大廳 OnGameJoined 就會重新開始計時，導致計時被重置。
        if (state != InnerNetClient.GameStates.Joined &&
            state != InnerNetClient.GameStates.Started)
        {
            if (F3DebugOverlay.Enabled)
            {
                F3DebugOverlay.Enabled = false;
                Main.Logger?.LogInfo($"[F3] GameState={state}，強制關閉面板（保留房間計時）");
            }
            return;
        }

        if (Input.GetKeyDown(KeyCode.F3))
        {
            F3DebugOverlay.Enabled = !F3DebugOverlay.Enabled;
            Main.Logger?.LogInfo($"[F3] F3 按下，Enabled={F3DebugOverlay.Enabled}");
        }
    }

    private void EnsureStyles()
    {
        if (_labelOrange != null) return;

        GUIStyle Make(Color c)
        {
            var s = new GUIStyle(GUI.skin.label)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperLeft
            };
            s.normal.textColor = c;
            return s;
        }

        _labelOrange = Make(new Color32(0xFF, 0x8C, 0x00, 0xFF));
        _labelGreen  = Make(new Color32(0x00, 0xFF, 0x00, 0xFF));
        _labelYellow = Make(new Color32(0xFF, 0xFF, 0x00, 0xFF));
        _labelRed    = Make(new Color32(0xFF, 0x45, 0x00, 0xFF));
        _labelCyan   = Make(new Color32(0x00, 0xFF, 0xFF, 0xFF));
    }

    private void OnGUI()
    {
        GUI.depth = -1000;

        if (!F3DebugOverlay.Enabled) return;

        if (AmongUsClient.Instance == null)
        {
            F3DebugOverlay.Enabled = false;
            F3DebugOverlay.RoomStartTime = null;
            return;
        }

        var state = AmongUsClient.Instance.GameState;
        if (state != InnerNetClient.GameStates.Joined &&
            state != InnerNetClient.GameStates.Started)
        {
            // 同樣只關面板，不清計時
            F3DebugOverlay.Enabled = false;
            return;
        }

        EnsureStyles();

        var rect = new Rect(10f, 10f, 290f, 230f);
        GUI.Box(rect, "");

        GUILayout.BeginArea(new Rect(rect.x + 8f, rect.y + 8f, rect.width - 16f, rect.height - 16f));

        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        GUILayout.Label("【F3  擴展資訊】", _labelOrange);
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

        GUILayout.Label($"當前遊戲版本：{Application.version}", _labelGreen);

        var client = AmongUsClient.Instance;
        bool inRoom = client != null && client.GameState != InnerNetClient.GameStates.NotJoined;

        // 目前遊戲模式（捉迷藏優先顯示）
        if (!inRoom)
        {
            GUILayout.Label("當前遊戲模式：不在遊戲中", _labelYellow);
        }
        else if (!client.AmHost)
        {
            GUILayout.Label("當前遊戲模式：非該房間主機", _labelYellow);
        }
        else
        {
            string gamemode = "未知";
            try
            {
                gamemode = Utils.isHideNSeek ? "捉迷藏" : Options.Gamemode.GetString();
            }
            catch { }
            GUILayout.Label($"當前遊戲模式：{gamemode}", _labelGreen);
        }

        // 座標
        if (PlayerControl.LocalPlayer != null && PlayerControl.LocalPlayer.transform != null)
        {
            Vector3 pos = PlayerControl.LocalPlayer.transform.position;
            GUILayout.Label($"座標：X {pos.x:F2}  Y {pos.y:F2}", _labelGreen);
        }
        else
        {
            GUILayout.Label("座標：不在遊戲中", _labelYellow);
        }

        // 房間時長：只有「自己開的線上房」才顯示
        bool selfHostedOnline = client != null && client.AmHost &&
                                client.NetworkMode == NetworkModes.OnlineGame;

        if (selfHostedOnline && F3DebugOverlay.RoomStartTime.HasValue)
        {
            TimeSpan elapsed = DateTime.Now - F3DebugOverlay.RoomStartTime.Value;
            GUILayout.Label($"房間存在時長：{FormatDuration(elapsed)}", _labelGreen);
        }
        else
        {
            GUILayout.Label("房間存在時長：未計時", _labelYellow);
        }

        // 當前地圖
        if (!inRoom)
        {
            GUILayout.Label("當前地圖：不在遊戲中", _labelYellow);
        }
        else
        {
            string mapName = GetMapDisplayName();
            if (mapName == null)
            {
                GUILayout.Label("當前地圖：等待遊戲開始後確認", _labelYellow);
            }
            else
            {
                GUILayout.Label($"當前地圖：{mapName}", _labelGreen);
            }
        }

        // 存活人數
        int impAlive = 0;
        int crewAlive = 0;

        foreach (var pc in PlayerControl.AllPlayerControls)
        {
            if (pc == null || pc.Data == null || pc.Data.Role == null) continue;
            if (pc.Data.Disconnected) continue;
            if (pc.Data.IsDead) continue;

            if (pc.Data.Role.TeamType == RoleTeamTypes.Impostor) impAlive++;
            else crewAlive++;
        }

        GUILayout.Label($"偽裝者剩餘：{impAlive}名", _labelRed);
        GUILayout.Label($"船員剩餘：{crewAlive}名", _labelCyan);

        GUILayout.EndArea();
    }

    private static string GetMapDisplayName()
    {
        int mapId = -1;
        try { mapId = GameOptionsManager.Instance.CurrentGameOptions.MapId; } catch { }

        bool isHost = AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost;
        bool inGame = ShipStatus.Instance != null;

        bool isDleks = false;

        if (inGame)
        {
            isDleks = mapId == 0 && ShipStatus.Instance.transform != null
                      && ShipStatus.Instance.transform.localScale.x < 0f;
        }
        else
        {
            if (!isHost)
            {
                return null;
            }

            try { isDleks = CreateOptionsPickerPatch.SetDleks; }
            catch { isDleks = false; }
        }

        switch (mapId)
        {
            case 0: return isDleks ? "Eht Dleks" : "The Skeld";
            case 1: return "Mira HQ";
            case 2: return "Polus";
            case 3: return "Eht Dleks";
            case 4: return "Airship";
            case 5: return "The Fungle";
            default: return "未知";
        }
    }

    private static string FormatDuration(TimeSpan t)
    {
        if (t.TotalHours >= 1)
            return $"{(int)t.TotalHours} 小時 {t.Minutes} 分 {t.Seconds} 秒";
        if (t.TotalMinutes >= 1)
            return $"{t.Minutes} 分 {t.Seconds} 秒";
        return $"{t.Seconds} 秒";
    }
}