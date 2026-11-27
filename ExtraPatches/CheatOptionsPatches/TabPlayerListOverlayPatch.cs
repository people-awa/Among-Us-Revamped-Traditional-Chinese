using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace AmongUsRevamped;

[HarmonyPatch]
internal static class TabPlayerListOverlay
{
    internal static bool Enabled;
    private static bool _attached;

    private static readonly HashSet<string> _loggedKeys = new();

    private static void LogOnce(string key, string msg, bool warn = false)
    {
        if (!_loggedKeys.Add(key)) return;
        if (warn) Logger.Warn(msg, "TabPlayerList");
        else Logger.Info(msg, "TabPlayerList");
    }

    private static void LogAlways(string msg, bool warn = false)
    {
        if (warn) Logger.Warn(msg, "TabPlayerList");
        else Logger.Info(msg, "TabPlayerList");
    }

    private static GUIStyle _titleStyle;
    private static GUIStyle _nameCrewStyle;
    private static GUIStyle _nameImpStyle;
    private static GUIStyle _nameLocalStyle;
    private static GUIStyle _nameVipStyle;
    private static GUIStyle _nameModStyle;
    private static GUIStyle _nameAdminStyle;
    private static GUIStyle _lobbySelfStyle;
    private static GUIStyle _statusAliveStyle;
    private static GUIStyle _statusDeadStyle;
    private static GUIStyle _taskDoneStyle;
    private static GUIStyle _taskPendingStyle;
    private static GUIStyle _taskImpStyle;

    // 職業欄位用的樣式
    private static GUIStyle _roleCrewStyle;
    private static GUIStyle _roleImpStyle;
    private static GUIStyle _roleNeutralStyle;

    private static readonly Dictionary<int, GUIStyle> _colorStyles = new();

    private static readonly string[] ColorNames =
    {
        "Red", "Blue", "Green", "Pink", "Orange", "Yellow", "Black", "White",
        "Purple", "Brown", "Cyan", "Lime", "Maroon", "Rose", "Banana",
        "Gray", "Tan", "Coral", "Fortegreen"
    };

    [HarmonyPatch(typeof(HudManager), nameof(HudManager.Start))]
    [HarmonyPostfix]
    private static void HudManagerStartPostfix()
    {
        if (_attached) return;
        _attached = true;

        LogAlways("[TAB] HudManager.Start，準備掛載 TabPlayerListBehaviour");

        try
        {
            Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<TabPlayerListBehaviour>();
            LogAlways("[TAB] RegisterTypeInIl2Cpp 成功");
        }
        catch (Exception e)
        {
            LogAlways($"[TAB] RegisterTypeInIl2Cpp 失敗（可能已註冊）：{e.Message}", true);
        }

        var go = new GameObject("AUR_TabPlayerListOverlay");
        UnityEngine.Object.DontDestroyOnLoad(go);
        var comp = go.AddComponent<TabPlayerListBehaviour>();
        LogAlways($"[TAB] AddComponent 結果：{(comp != null ? "成功" : "null")}");
    }

    // 送出 EndGame RPC 之前就先關閉 TAB，避免反作弊判定主機 Hacking
    [HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.StartEndGame))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void StartEndGamePrefix()
    {
        LogAlways("[TAB] InnerNetClient.StartEndGame Prefix，強制關閉 TAB 面板");
        Enabled = false;
    }

    // 遊戲結束：在 ShowButtons 最前面就關閉 TAB（非主機端的主要路徑）
    [HarmonyPatch(typeof(EndGameManager), nameof(EndGameManager.ShowButtons))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static void EndGameManagerShowButtonsPrefix()
    {
        LogAlways("[TAB] EndGameManager.ShowButtons Prefix，強制關閉 TAB 面板");
        Enabled = false;
    }

    // 回到大廳：重置 TAB 狀態
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    private static void OnGameJoinedResetTab()
    {
        LogAlways("[TAB] OnGameJoined，重設 TAB 面板狀態");
        Enabled = false;
    }

    // 斷線：強制關閉
    [HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.DisconnectInternal))]
    [HarmonyPrefix]
    private static void DisconnectInternalPrefix()
    {
        LogAlways("[TAB] DisconnectInternal，強制關閉 TAB 面板");
        Enabled = false;
    }

    internal static bool IsImpostorTeam(PlayerControl pc)
    {
        if (pc == null || pc.Data == null) return false;

        return pc.Data.RoleType == RoleTypes.Impostor ||
               pc.Data.RoleType == RoleTypes.Shapeshifter ||
               pc.Data.RoleType == RoleTypes.Phantom ||
               pc.Data.RoleType == RoleTypes.Viper ||
               pc.Data.RoleType == RoleTypes.ImpostorGhost;
    }

    internal static (int completed, int total) GetTaskProgress(PlayerControl pc)
    {
        if (pc == null || pc.Data == null) return (0, 0);
        if (IsImpostorTeam(pc)) return (0, 0);
        if (pc.Data.Tasks == null) return (0, 0);

        int total = 0;
        int completed = 0;

        foreach (var task in pc.Data.Tasks)
        {
            total++;
            if (task.Complete) completed++;
        }

        if (total == 0 &&
            PlayerControlCompleteTaskPatch.tasksPerPlayer.TryGetValue(pc.PlayerId, out int aurTotal) &&
            PlayerControlCompleteTaskPatch.playerTasksCompleted.TryGetValue(pc.PlayerId, out int aurDone))
        {
            total = aurTotal;
            completed = aurDone;
        }

        return (completed, total);
    }

    private static int GetAccessLevel(PlayerControl pc)
    {
        try
        {
            if (pc == null || pc.Data == null) return 0;
            return Utils.CheckAccessLevel(pc.Data.FriendCode);
        }
        catch
        {
            return 0;
        }
    }

    private static Color GetPlayerColor(PlayerControl pc)
    {
        try
        {
            if (pc == null || pc.Data == null) return Color.white;
            return pc.Data.Color;
        }
        catch
        {
            return Color.white;
        }
    }

    private static int GetColorId(PlayerControl pc)
    {
        try
        {
            if (pc == null || pc.Data == null) return -1;
            int id = pc.Data.DefaultOutfit.ColorId;
            if (id < 0 || id >= ColorNames.Length) return -1;
            return id;
        }
        catch
        {
            return -1;
        }
    }

    private static Color GetColorById(int colorId)
    {
        try
        {
            if (colorId >= 0 && colorId < Palette.PlayerColors.Count)
                return Palette.PlayerColors[colorId];
        }
        catch { }
        return Color.white;
    }

    private static GUIStyle GetColorStyle(int colorId)
    {
        if (colorId < 0)
        {
            if (!_colorStyles.TryGetValue(-1, out var unknownStyle))
            {
                unknownStyle = MakeStyle(16, Color.white);
                _colorStyles[-1] = unknownStyle;
            }
            return unknownStyle;
        }

        if (_colorStyles.TryGetValue(colorId, out var style))
            return style;

        Color c = GetColorById(colorId);
        style = MakeStyle(16, c);
        _colorStyles[colorId] = style;
        return style;
    }

    private static GUIStyle MakeStyle(int size, Color c, TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        var s = new GUIStyle(GUI.skin.label)
        {
            fontSize = size,
            fontStyle = FontStyle.Bold,
            alignment = anchor,
            richText = true,
            clipping = TextClipping.Overflow,
            wordWrap = false
        };
        s.normal.textColor = c;
        return s;
    }

    // ============================================================
    // 職業名稱與顏色
    // ============================================================
    private static string GetRoleName(PlayerControl pc)
    {
        if (pc == null || pc.Data == null) return "未知";

        return pc.Data.RoleType switch
        {
            RoleTypes.Crewmate       => "船員",
            RoleTypes.Engineer       => "工程師",
            RoleTypes.Scientist      => "科學家",
            RoleTypes.GuardianAngel  => "守護天使",
            RoleTypes.Noisemaker     => "警示者",
            RoleTypes.Tracker        => "追蹤者",
            RoleTypes.Detective      => "偵探",
            RoleTypes.Judge          => "法官",
            /*
            RoleTypes.Psychic        => "靈能者",
            */

            RoleTypes.Impostor       => "偽裝者",
            RoleTypes.Shapeshifter   => "變形者",
            RoleTypes.Phantom        => "魅影",
            RoleTypes.Viper          => "毒蛇",

            RoleTypes.CrewmateGhost  => "船員（幽靈）",
            RoleTypes.ImpostorGhost  => "偽裝者（幽靈）",

            _ => pc.Data.RoleType.ToString()
        };
    }

    private static GUIStyle GetRoleStyle(PlayerControl pc)
    {
        if (pc == null || pc.Data == null) return _roleNeutralStyle;

        if (IsImpostorTeam(pc))
            return _roleImpStyle;

        return _roleCrewStyle;
    }

    internal class TabPlayerListBehaviour : MonoBehaviour
    {
        private void Start()
        {
            LogAlways("[TAB] TabPlayerListBehaviour.Start() 被呼叫");
        }

        private void Update()
        {
            try
            {
                if (AmongUsClient.Instance == null)
                {
                    if (Enabled) Enabled = false;
                    return;
                }

                var state = AmongUsClient.Instance.GameState;

                if (state != InnerNetClient.GameStates.Joined &&
                    state != InnerNetClient.GameStates.Started)
                {
                    if (Enabled)
                    {
                        Enabled = false;
                        LogAlways($"[TAB] GameState={state}，強制關閉面板");
                    }
                    _loggedKeys.Clear();
                    return;
                }

                if (Input.GetKeyDown(KeyCode.Tab))
                {
                    Enabled = !Enabled;
                    LogAlways($"[TAB] TAB 按下，Enabled={Enabled}");
                    _loggedKeys.Clear();
                }
            }
            catch (Exception e)
            {
                LogOnce("update_ex", $"[TAB] Update 例外：{e}", true);
            }
        }

        private void OnGUI()
        {
            GUI.depth = -1000;

            if (!Enabled) return;

            if (AmongUsClient.Instance == null)
            {
                Enabled = false;
                return;
            }

            var state = AmongUsClient.Instance.GameState;
            if (state != InnerNetClient.GameStates.Joined &&
                state != InnerNetClient.GameStates.Started)
            {
                Enabled = false;
                return;
            }

            LogOnce("ongui_enter", "[TAB] OnGUI 進入，Enabled=true");

            EnsureStyles();

            bool isLobby = state == InnerNetClient.GameStates.Joined;

            var players = new List<PlayerControl>();
            foreach (var p in PlayerControl.AllPlayerControls)
            {
                if (p == null || p.Data == null) continue;
                if (p.Data.Disconnected) continue;
                players.Add(p);
            }

            if (players.Count == 0)
            {
                LogOnce("ongui_noplayers", "[TAB] OnGUI: 玩家列表為空", true);
                return;
            }

            LogOnce("ongui_players", $"[TAB] OnGUI: 收集到 {players.Count} 位玩家");

            players.Sort((a, b) =>
            {
                bool aLocal = a == PlayerControl.LocalPlayer;
                bool bLocal = b == PlayerControl.LocalPlayer;
                if (aLocal != bLocal) return aLocal ? -1 : 1;
                return string.Compare(a.Data.PlayerName, b.Data.PlayerName, StringComparison.OrdinalIgnoreCase);
            });

            const float rowHeight = 22f;
            const float panelPadding = 12f;
            const float titleHeight = 28f;
            const float width = 670f;

            const float panelY = 10f;

            float height = titleHeight + panelPadding * 2f + rowHeight * players.Count;

            float scale = 1f;
            if (panelY + height > Screen.height - 10f)
            {
                float available = Screen.height - panelY - 20f;
                scale = available / height;
                if (scale < 0.4f) scale = 0.4f;

                LogOnce("ongui_scaled",
                    $"[TAB] 面板過高({height:F0})，整體縮放 {scale:F2}");

                GUI.matrix = Matrix4x4.TRS(
                    Vector3.zero,
                    Quaternion.identity,
                    new Vector3(scale, scale, 1f));
            }

            float screenW = Screen.width / scale;
            float drawX = (screenW - width) / 2f;
            float drawY = panelY / scale;

            var rect = new Rect(drawX, drawY, width, height);

            GUI.Box(rect, GUIContent.none);

            var titleRect = new Rect(drawX, drawY + 3f, width, titleHeight);
            try { GUI.Label(titleRect, "【TAB  在綫玩家資訊】", _titleStyle); }
            catch (Exception e) { LogOnce("title_label", $"[TAB] 標題 Label 失敗：{e.Message}", true); }

            float rowY = drawY + titleHeight + panelPadding;
            int drawn = 0;
            foreach (var pc in players)
            {
                DrawPlayerRow(new Rect(drawX + panelPadding, rowY, width - panelPadding * 2f, rowHeight), pc, isLobby);
                rowY += rowHeight;
                drawn++;
            }

            LogOnce("ongui_drawn", $"[TAB] OnGUI: 已繪製 {drawn} 行");

            GUI.matrix = Matrix4x4.identity;
        }

        private static void DrawPlayerRow(Rect rect, PlayerControl pc, bool isLobby)
        {
            bool isLocal = pc == PlayerControl.LocalPlayer;
            bool isImp = IsImpostorTeam(pc);
            bool isDead = pc.Data.IsDead;
            string name = pc.Data.PlayerName;

            int colorId = GetColorId(pc);
            string colorName = colorId >= 0 ? ColorNames[colorId] : "Unknown";
            GUIStyle colorStyle = GetColorStyle(colorId);

            string roleName = GetRoleName(pc);
            GUIStyle roleStyle = GetRoleStyle(pc);

            // 欄位配置：名字 150 / 顏色 100 / 職業 150 / 狀態 80 / 任務 180
            const float nameW = 150f;
            const float colorW = 100f;
            const float roleW = 150f;
            const float statusW = 80f;
            const float taskW = 180f;
            const float gap = 15f;

            var nameRect = new Rect(rect.x, rect.y, nameW, rect.height);

            string nameText = name;
            GUIStyle nameStyle;

            // 主機自己（本地玩家）在大廳與遊戲內都用自身顏色
            if (isLocal)
            {
                _lobbySelfStyle.normal.textColor = GetPlayerColor(pc);
                nameStyle = _lobbySelfStyle;
            }
            else if (isLobby)
            {
                int access = GetAccessLevel(pc);
                nameStyle = access switch
                {
                    3 => _nameAdminStyle,
                    2 => _nameModStyle,
                    1 => _nameVipStyle,
                    _ => isImp ? _nameImpStyle : _nameCrewStyle
                };
            }
            else
            {
                nameStyle = isImp ? _nameImpStyle : _nameCrewStyle;
            }

            try { GUI.Label(nameRect, nameText, nameStyle); }
            catch (Exception e) { LogOnce($"row_{pc.PlayerId}_label1", $"[TAB] 名字 Label 失敗：{e.Message}", true); }

            // 顏色欄位
            var colorRect = new Rect(nameRect.xMax + gap, rect.y, colorW, rect.height);
            try
            {
                colorStyle.wordWrap = false;
                colorStyle.clipping = TextClipping.Overflow;
                GUI.Label(colorRect, $"顏色：{colorName}", colorStyle);
            }
            catch (Exception e) { LogOnce($"row_{pc.PlayerId}_color", $"[TAB] 顏色 Label 失敗：{e.Message}", true); }

            // 職業欄位
            var roleRect = new Rect(colorRect.xMax + gap, rect.y, roleW, rect.height);
            try
            {
                roleStyle.wordWrap = false;
                roleStyle.clipping = TextClipping.Overflow;
                GUI.Label(roleRect, $"職業：{roleName}", roleStyle);
            }
            catch (Exception e) { LogOnce($"row_{pc.PlayerId}_role", $"[TAB] 職業 Label 失敗：{e.Message}", true); }

            // 狀態欄位
            var statusRect = new Rect(roleRect.xMax + gap, rect.y, statusW, rect.height);
            GUIStyle statusStyle = isDead ? _statusDeadStyle : _statusAliveStyle;
            string statusText = isDead ? "狀態：死亡" : "狀態：存活";

            try { GUI.Label(statusRect, statusText, statusStyle); }
            catch (Exception e) { LogOnce($"row_{pc.PlayerId}_label2", $"[TAB] 狀態 Label 失敗：{e.Message}", true); }

            // 任務欄位
            var (completed, total) = GetTaskProgress(pc);
            string progress = $"({completed}/{total})";
            var taskRect = new Rect(statusRect.xMax + gap, rect.y, taskW, rect.height);

            GUIStyle taskStyle;
            if (isImp)
                taskStyle = _taskImpStyle;
            else if (total > 0 && completed >= total)
                taskStyle = _taskDoneStyle;
            else
                taskStyle = _taskPendingStyle;

            try { GUI.Label(taskRect, $"任務進度：{progress}", taskStyle); }
            catch (Exception e) { LogOnce($"row_{pc.PlayerId}_label3", $"[TAB] 任務 Label 失敗：{e.Message}", true); }

            LogOnce($"row_{pc.PlayerId}_drawn",
                $"[TAB] 行：{name} | 顏色={colorName}({colorId}) | 職業={roleName} | 本地={isLocal} 偽裝={isImp} 死亡={isDead} | 任務={progress}");
        }

        private static void EnsureStyles()
        {
            if (_titleStyle != null) return;

            GUIStyle Make(int size, Color c, TextAnchor anchor = TextAnchor.MiddleLeft)
            {
                return MakeStyle(size, c, anchor);
            }

            _titleStyle = Make(20, new Color32(0xFF, 0x8C, 0x00, 0xFF), TextAnchor.MiddleCenter);

            _nameCrewStyle  = Make(16, new Color32(0x00, 0xFF, 0xFF, 0xFF));
            _nameImpStyle   = Make(16, new Color32(0xFF, 0x45, 0x00, 0xFF));
            _nameLocalStyle = Make(16, new Color32(0x00, 0xFF, 0xFF, 0xFF));

            _nameVipStyle   = Make(16, new Color32(0xFF, 0xFF, 0x00, 0xFF));
            _nameModStyle   = Make(16, new Color32(0x8A, 0x2B, 0xE2, 0xFF));
            _nameAdminStyle = Make(16, new Color32(0xFF, 0x00, 0x00, 0xFF));

            _lobbySelfStyle = Make(16, Color.white);

            _statusAliveStyle = Make(15, new Color32(0x00, 0xFF, 0x00, 0xFF));
            _statusDeadStyle  = Make(15, new Color32(0xFF, 0x00, 0x00, 0xFF));

            _taskDoneStyle    = Make(15, new Color32(0x00, 0xFF, 0x00, 0xFF));
            _taskPendingStyle = Make(15, new Color32(0xFF, 0xFF, 0x00, 0xFF));
            _taskImpStyle     = Make(15, new Color32(0xFF, 0x45, 0x00, 0xFF));

            // 職業顏色：船員陣營青色、偽裝者陣營紅色、其他（幽靈等）白色
            _roleCrewStyle    = Make(16, new Color32(0x00, 0xFF, 0xFF, 0xFF));
            _roleImpStyle     = Make(16, new Color32(0xFF, 0x45, 0x00, 0xFF));
            _roleNeutralStyle = Make(16, Color.white);

            LogAlways("[TAB] GUIStyle 初始化完成");
        }
    }
}