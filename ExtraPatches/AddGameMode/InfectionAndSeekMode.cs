using AmongUs.GameOptions;
using Hazel;
using InnerNet;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AmongUsRevamped;

[HarmonyPatch]
internal static class InfectionMode
{
    private const string Tag = "Infection";

    private static readonly HashSet<byte> InfectedPlayers = new();
    private static byte _motherId = byte.MaxValue;
    private static readonly Dictionary<byte, int> InfectCount = new();
    private static readonly Dictionary<byte, (byte targetId, float elapsed)> InfectProgress = new();
    private static readonly Dictionary<byte, float> LastInfectTime = new();
    private static readonly Dictionary<byte, (int colorId, string hatId, string visorId, string skinId, string petId)> OriginalOutfits = new();

    private static float _gameTimer = 0f;
    private static bool _gameEnded = false;
    private static bool _initialized = false;
    private static int _lastTimerFrame = -1;

    // ★ 快照：避免 Options.Gamemode 在結束時被 RestoreOptions 改掉
    private static bool _isInfectionModeSnapshot = false;

    internal static bool AllowEndGame = false;

    internal static bool IsInfectionMode()
    {
        if (_isInfectionModeSnapshot) return true;

        if (Options.Gamemode == null) return false;
        try
        {
            string name = Options.Gamemode.GetString();
            return !string.IsNullOrEmpty(name) && name.Contains("感染");
        }
        catch { return false; }
    }

    private static bool IsGameStarted()
    {
        return AmongUsClient.Instance != null
            && AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Started;
    }

    // ★ 聊天廣播輔助（主機專用）
    private static void ChatBroadcast(string message)
    {
        try
        {
            if (PlayerControl.LocalPlayer != null)
                PlayerControl.LocalPlayer.RpcSendChat(message);
        }
        catch (Exception e)
        {
            Logger.Warn($"[{Tag}] 聊天廣播失敗：{e.Message}", Tag);
        }
    }

    // ============================================================
    // 0. 攔截原版 CheckEndCriteria
    // ============================================================
    [HarmonyPatch(typeof(LogicGameFlowNormal), nameof(LogicGameFlowNormal.CheckEndCriteria))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool CheckEndCriteriaPrefix() => !IsInfectionMode();

    // ============================================================
    // 0-1. 攔截 GameManager.RpcEndGame
    // ============================================================
    [HarmonyPatch(typeof(GameManager), nameof(GameManager.RpcEndGame))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool RpcEndGamePrefix([HarmonyArgument(0)] GameOverReason endReason)
    {
        if (!IsInfectionMode()) return true;
        if (!AmongUsClient.Instance.AmHost) return true;

        if (endReason == GameOverReason.ImpostorDisconnect)
        {
            Logger.Info($"[{Tag}] 強制結束遊戲（/eg），放行 RpcEndGame", Tag);
            return true;
        }

        if (!AllowEndGame && !_gameEnded)
        {
            Logger.Info($"[{Tag}] 已攔截原版 RpcEndGame（reason={endReason}）", Tag);
            return false;
        }

        AllowEndGame = false;
        return true;
    }

    // ============================================================
    // 0-2. 攔截 IsGameOverDueToDeath
    // ============================================================
    [HarmonyPatch(typeof(LogicGameFlowNormal), nameof(LogicGameFlowNormal.IsGameOverDueToDeath))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool IsGameOverDueToDeathPrefix() => !IsInfectionMode();

    // ============================================================
    // 0-3. 禁用會議
    // ============================================================
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.ReportDeadBody))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool ReportDeadBodyPrefix(PlayerControl __instance, [HarmonyArgument(0)] NetworkedPlayerInfo target)
    {
        if (!AmongUsClient.Instance.AmHost) return true;
        if (!IsInfectionMode()) return true;
        if (!Utils.InGame) return true;
        if (Utils.IsMeeting) return true;

        if (target != null)
        {
            string reporter = __instance?.Data?.PlayerName ?? "未知玩家";
            Logger.Info($"[{Tag}] 已攔截 {reporter} 報告 {target.PlayerName} 的屍體", Tag);
            ChatBroadcast($"感染與搜尋 會議已被禁用，{reporter} 無法報告屍體");
            return false;
        }

        if (__instance != PlayerControl.LocalPlayer)
        {
            string reporter = __instance?.Data?.PlayerName ?? "未知玩家";
            Logger.Info($"[{Tag}] 已攔截 {reporter} 的緊急會議", Tag);
            ChatBroadcast($"感染與搜尋 會議已被禁用，{reporter} 無法召開緊急會議");
            return false;
        }

        Logger.Info($"[{Tag}] 允許主機召開局內聊天會議", Tag);
        return true;
    }

    // ============================================================
    // 0-4. RPC 層攔截
    // ============================================================
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleRpc))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool HandleRpcReportDeadBodyPrefix(PlayerControl __instance, [HarmonyArgument(0)] byte callId)
    {
        if (!AmongUsClient.Instance.AmHost) return true;
        if (!IsInfectionMode()) return true;
        if ((RpcCalls)callId != RpcCalls.ReportDeadBody) return true;
        if (!Utils.InGame) return true;
        if (Utils.IsMeeting) return true;

        if (__instance == PlayerControl.LocalPlayer)
        {
            Logger.Info($"[{Tag}] 允許主機召開局內聊天會議（RPC 層）", Tag);
            return true;
        }

        string reporter = __instance?.Data?.PlayerName ?? "未知玩家";
        Logger.Info($"[{Tag}] 已丟棄 {reporter} 的 ReportDeadBody RPC", Tag);
        return false;
    }

    // ============================================================
    // 1. 遊戲開始
    // ============================================================
    [HarmonyPatch(typeof(HudManager), nameof(HudManager.OnGameStart))]
    [HarmonyPostfix]
    private static void OnGameStartPostfix()
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (!IsInfectionMode()) return;
        if (_initialized) return;

        if (!IsGameStarted())
        {
            Logger.Warn($"[{Tag}] OnGameStart 但 GameState != Started，忽略", Tag);
            return;
        }

        _initialized = true;
        _isInfectionModeSnapshot = true;
        Logger.Info($"[{Tag}] 模式初始化", Tag);

        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == null || p.Data == null) continue;
            Utils.StoredRoleText[p.PlayerId] = Utils.GetRoleText(p);
        }

        OnGameStartPatch.PastStartScreen = true;

        int playerCount = 0;
        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p != null && p.Data != null && !p.Data.Disconnected)
                playerCount++;
        }

        Logger.Info($"[{Tag}] 當前玩家人數：{playerCount}", Tag);

        if (playerCount < 2)
        {
            Logger.Info($"[{Tag}] 玩家人數 {playerCount} < 2，強制結束遊戲", Tag);

            try
            {
                AllowEndGame = true;
                Utils.HandlingGameEnd = true;

                ChatBroadcast($"感染與搜尋：\n\n玩家人數不足 （當前 {playerCount} 人）\n遊戲強制結束！");

                new LateTask(() =>
                {
                    GameManager.Instance.RpcEndGame(GameOverReason.ImpostorDisconnect, false);
                }, 1.5f, "InfectionNotEnoughPlayers");
            }
            catch (Exception e) { Logger.Exception(e, Tag); }

            return;
        }

        try
        {
            var opts = Main.NormalOptions;
            if (opts != null)
            {
                float cd = InfectionOptions.EngineerVentCooldown.GetFloat();
                float maxTime = InfectionOptions.EngineerVentTime.GetFloat();

                opts.SetFloat(FloatOptionNames.EngineerCooldown, cd);
                opts.SetFloat(FloatOptionNames.EngineerInVentMaxTime, maxTime);

                OptionManager.SyncGameOptions();
                Logger.Info($"[{Tag}] 工程師管道停留時間={maxTime}s, CD={cd}s", Tag);
            }
        }
        catch (Exception e) { Logger.Exception(e, Tag); }

        InfectedPlayers.Clear();
        InfectCount.Clear();
        InfectProgress.Clear();
        LastInfectTime.Clear();
        OriginalOutfits.Clear();
        _motherId = byte.MaxValue;
        _gameTimer = 0f;
        _gameEnded = false;
        AllowEndGame = false;
        _lastTimerFrame = -1;

        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == null || p.Data == null) continue;
            byte id = p.Data.PlayerId;
            OriginalOutfits[id] = (
                p.Data.DefaultOutfit.ColorId,
                p.Data.DefaultOutfit.HatId,
                p.Data.DefaultOutfit.VisorId,
                p.Data.DefaultOutfit.SkinId,
                p.Data.DefaultOutfit.PetId
            );
        }

        float delay = InfectionOptions.AssignDelay.GetInt();
        Logger.Info($"[{Tag}] {delay} 秒後分配母體", Tag);

        // ★ 開場提示（聊天框），顯示英文顏色名
        int colorId = InfectionOptions.InfectColor?.GetInt() ?? 2;
        string colorName = InfectionOptions.GetColorName(colorId);
        ChatBroadcast($"感染與搜尋：\n\n遊戲開始！\n{delay} 秒後隨機選出母體。\n感染體顏色為 {colorName}，且無法使用管道！");

        new LateTask(() =>
        {
            if (!IsGameStarted() || !Utils.InGame)
            {
                Logger.Warn($"[{Tag}] 分配延遲到期但不在遊戲中，取消分配", Tag);
                return;
            }
            AssignMother();
        }, delay, "InfectionAssign");
    }

    // ============================================================
    // 2. 分配母體
    // ============================================================
    private static void AssignMother()
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (!IsInfectionMode()) return;
        if (!IsGameStarted() || !Utils.InGame) return;

        try
        {
            var players = PlayerControl.AllPlayerControls
                .ToArray()
                .Where(p => p != null && p.Data != null && !p.Data.IsDead && !p.Data.Disconnected)
                .ToList();

            if (players.Count == 0) return;

            int index = UnityEngine.Random.Range(0, players.Count);
            var mother = players[index];

            _motherId = mother.Data.PlayerId;
            InfectCount[_motherId] = 0;
            MakeInfected(mother, playAnim: true);

            Logger.Info($"[{Tag}] 母體：{mother.Data.PlayerName}（PlayerId={_motherId}）", Tag);

            ChatBroadcast("感染與搜尋：\n\n母體已出現！\n倖存者請注意躲避！");
        }
        catch (Exception e) { Logger.Exception(e, Tag); }
    }

    // ============================================================
    // 3. 標記玩家為感染者（只改顏色）
    // ============================================================
    private static void MakeInfected(PlayerControl target, bool playAnim = false)
    {
        if (target == null || target.Data == null) return;
        if (!IsGameStarted()) return;

        byte id = target.Data.PlayerId;
        if (InfectedPlayers.Contains(id)) return;

        InfectedPlayers.Add(id);
        if (!InfectCount.ContainsKey(id)) InfectCount[id] = 0;

        // ★ 只改顏色，使用設定中的顏色值（0–18，18 = Fortegreen）
        try
        {
            int colorId = InfectionOptions.InfectColor?.GetInt() ?? 2;
            if (colorId < 0) colorId = 0;
            if (colorId > 18) colorId = 18;

            string colorName = InfectionOptions.GetColorName(colorId);

            target.RpcSetColor((byte)colorId);
            Logger.Info($"[{Tag}] {target.Data.PlayerName} 被感染（顏色改為 {colorName}）", Tag);
        }
        catch (Exception e) { Logger.Exception(e, Tag); }

        // 若玩家在管道內，踢出管道
        try
        {
            if (target.inVent && target.MyPhysics != null)
            {
                var vents = UnityEngine.Object.FindObjectsOfType<Vent>();
                Vent nearest = null;
                float bestDist = float.MaxValue;
                Vector2 pos = target.GetTruePosition();

                foreach (var v in vents)
                {
                    if (v == null) continue;
                    float d = Vector2.Distance(pos, v.transform.position);
                    if (d < bestDist) { bestDist = d; nearest = v; }
                }

                if (nearest != null)
                {
                    target.MyPhysics.RpcBootFromVent(nearest.Id);
                    Logger.Info($"[{Tag}] 感染體 {target.Data.PlayerName} 已從管道踢出（Vent Id={nearest.Id}）", Tag);
                }
            }
        }
        catch (Exception e) { Logger.Warn($"[{Tag}] 踢出管道失敗：{e.Message}", Tag); }

        // 本地玩家被感染時通知（聊天框）
        try
        {
            if (target == PlayerControl.LocalPlayer)
            {
                ChatBroadcast("感染與搜尋：\n\n你被感染了！現在你是感染體，無法使用管道。\n請貼近倖存者傳播感染！");
            }
        }
        catch { }

        if (InfectionOptions.ShowInfectedHint.GetBool())
        {
            ChatBroadcast($"{target.Data.PlayerName} 已被感染");
        }
    }

    // ============================================================
    // 4. 擊殺鍵攔截
    // ============================================================
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.MurderPlayer))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool MurderPlayerPrefix(
        PlayerControl __instance,
        [HarmonyArgument(0)] PlayerControl target,
        [HarmonyArgument(1)] ref MurderResultFlags resultFlags)
    {
        if (!AmongUsClient.Instance.AmHost) return true;
        if (!IsInfectionMode()) return true;

        resultFlags = MurderResultFlags.FailedProtected;
        return false;
    }

    // ============================================================
    // 4-1. 感染者不可使用管道
    // ============================================================
    [HarmonyPatch(typeof(Vent), nameof(Vent.EnterVent))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool EnterVentPrefix(Vent __instance, [HarmonyArgument(0)] PlayerControl pc)
    {
        if (!AmongUsClient.Instance.AmHost) return true;
        if (!IsInfectionMode()) return true;
        if (pc == null || pc.Data == null) return true;

        if (InfectedPlayers.Contains(pc.Data.PlayerId))
        {
            Logger.Info($"[{Tag}] 感染體 {pc.Data.PlayerName} 嘗試進入管道，已攔截", Tag);

            try
            {
                if (__instance != null && pc.inVent)
                    pc.MyPhysics.RpcBootFromVent(__instance.Id);
            }
            catch { }

            return false;
        }

        return true;
    }

    // ============================================================
    // 5. 每幀更新
    // ============================================================
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.FixedUpdate))]
    [HarmonyPostfix]
    private static void PlayerFixedUpdatePostfix(PlayerControl __instance)
    {
        if (__instance == null || __instance.Data == null) return;
        if (!IsInfectionMode()) return;
        if (!AmongUsClient.Instance.AmHost) return;
        if (_gameEnded) return;
        if (!IsGameStarted()) return;

        if (_lastTimerFrame != Time.frameCount)
        {
            _lastTimerFrame = Time.frameCount;
            _gameTimer += Time.fixedDeltaTime;
        }

        byte id = __instance.Data.PlayerId;

        if (InfectedPlayers.Contains(id) && !__instance.Data.IsDead && !__instance.Data.Disconnected)
            TryInfectByProximity(__instance);
        else
            InfectProgress.Remove(id);

        CheckWinCondition();
    }

    // ============================================================
    // 5-1. 貼近感染
    // ============================================================
    private static void TryInfectByProximity(PlayerControl infector)
    {
        if (infector == null || infector.Data == null) return;
        if (!InfectedPlayers.Contains(infector.Data.PlayerId)) return;
        if (!IsGameStarted()) return;

        byte infectorId = infector.Data.PlayerId;

        float cd = InfectionOptions.InfectCooldown.GetFloat();
        if (LastInfectTime.TryGetValue(infectorId, out float lastTime) && Time.time - lastTime < cd)
            return;

        float range = InfectionOptions.InfectRange.GetFloat();
        float requiredTime = InfectionOptions.InfectTime.GetFloat();
        Vector2 infectorPos = infector.GetTruePosition();

        PlayerControl nearest = null;
        float nearestDist = float.MaxValue;

        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == null || p.Data == null) continue;
            if (p == infector) continue;
            if (p.Data.IsDead || p.Data.Disconnected) continue;
            if (InfectedPlayers.Contains(p.Data.PlayerId)) continue;

            float dist = Vector2.Distance(infectorPos, p.GetTruePosition());
            if (dist <= range && dist < nearestDist) { nearest = p; nearestDist = dist; }
        }

        if (nearest == null) { InfectProgress.Remove(infectorId); return; }

        byte targetId = nearest.Data.PlayerId;

        if (InfectProgress.TryGetValue(infectorId, out var progress))
        {
            if (progress.targetId != targetId)
            {
                InfectProgress[infectorId] = (targetId, 0f);
                return;
            }

            float elapsed = progress.elapsed + Time.fixedDeltaTime;
            InfectProgress[infectorId] = (targetId, elapsed);

            if (elapsed >= requiredTime)
            {
                if (!IsGameStarted()) { InfectProgress.Remove(infectorId); return; }

                Logger.Info($"[{Tag}] {infector.Data.PlayerName} 貼近 {nearest.Data.PlayerName} {elapsed:F1}s，感染成功", Tag);
                InfectProgress.Remove(infectorId);
                LastInfectTime[infectorId] = Time.time;

                if (!InfectCount.ContainsKey(infectorId)) InfectCount[infectorId] = 0;
                InfectCount[infectorId]++;

                MakeInfected(nearest, playAnim: true);

                ChatBroadcast($"感染與搜尋：\n\n {nearest.Data.PlayerName} 被 {infector.Data.PlayerName} 感染了！");
            }
        }
        else
        {
            InfectProgress[infectorId] = (targetId, 0f);
        }
    }

    // ============================================================
    // 6. 勝利判定
    // ============================================================
    private static void CheckWinCondition()
    {
        if (_gameEnded) return;
        if (!AmongUsClient.Instance.AmHost) return;
        if (!IsGameStarted()) return;

        if (Options.NoGameEnd.GetBool()) return;

        int aliveTotal = 0;
        int aliveSurvivors = 0;
        var survivors = new List<PlayerControl>();
        var infected = new List<PlayerControl>();

        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == null || p.Data == null) continue;
            if (p.Data.IsDead || p.Data.Disconnected) continue;

            aliveTotal++;
            if (InfectedPlayers.Contains(p.Data.PlayerId)) { infected.Add(p); }
            else { aliveSurvivors++; survivors.Add(p); }
        }

        if (aliveTotal > 0 && aliveSurvivors == 0)
        {
            _gameEnded = true;
            AllowEndGame = true;
            Logger.Info($"[{Tag}] 感染體勝利：所有玩家都被感染", Tag);

            string motherName = "（未知）";
            if (_motherId != byte.MaxValue)
            {
                foreach (var p in PlayerControl.AllPlayerControls)
                {
                    if (p != null && p.Data != null && p.PlayerId == _motherId)
                    { motherName = p.Data.PlayerName; break; }
                }
            }

            string bestInfectorName = "（無）";
            int bestCount = -1;
            foreach (var kv in InfectCount)
            {
                if (kv.Value > bestCount)
                {
                    bestCount = kv.Value;
                    foreach (var p in PlayerControl.AllPlayerControls)
                    {
                        if (p != null && p.Data != null && p.PlayerId == kv.Key)
                        { bestInfectorName = p.Data.PlayerName; break; }
                    }
                }
            }

            var bestSurvivors = GetBestSurvivors();

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("感染體陣營獲勝！\n");
            sb.AppendLine($"母體：{motherName}");
            sb.AppendLine($"最佳感染體：{bestInfectorName}\n（感染了{bestCount} 次）");

            if (bestSurvivors.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("最佳倖存者（完成所有任務）：");
                foreach (var n in bestSurvivors) sb.AppendLine(n);
            }

            string message = sb.ToString().TrimEnd();

            try
            {
                Utils.HandlingGameEnd = true;
                ChatBroadcast(message);

                NormalGameEndChecker.LastWinReason = message;
                NormalGameEndChecker.canUpdateWinnerText = false;

                foreach (var p in infected)
                {
                    try { p.RpcSetRole(RoleTypes.ImpostorGhost, false); } catch { }
                }
                foreach (var p in survivors)
                {
                    try { p.RpcSetRole(RoleTypes.CrewmateGhost, false); } catch { }
                }

                new LateTask(() =>
                {
                    Utils.ContinueEndGame(GameOverReason.ImpostorsByKill);
                }, 1.5f, "InfectionEndGame");
            }
            catch (Exception e) { Logger.Exception(e, Tag); }
        }
        else if (_gameTimer >= InfectionOptions.GameDuration.GetFloat())
        {
            _gameEnded = true;
            AllowEndGame = true;
            Logger.Info($"[{Tag}] 倖存者勝利：時間到仍有 {aliveSurvivors} 位倖存者（計時={_gameTimer:F1}s）", Tag);

            var bestSurvivors = GetBestSurvivors();

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("倖存者陣營獲勝！\n");

            if (bestSurvivors.Count > 0)
            {
                sb.AppendLine("最佳倖存者（完成所有任務）：");
                foreach (var n in bestSurvivors) sb.AppendLine(n);
            }

            string message = sb.ToString().TrimEnd();

            try
            {
                Utils.HandlingGameEnd = true;
                ChatBroadcast(message);

                NormalGameEndChecker.LastWinReason = message;
                NormalGameEndChecker.canUpdateWinnerText = false;

                foreach (var p in survivors)
                {
                    try { p.RpcSetRole(RoleTypes.ImpostorGhost, false); } catch { }
                }
                foreach (var p in infected)
                {
                    try { p.RpcSetRole(RoleTypes.CrewmateGhost, false); } catch { }
                }

                new LateTask(() =>
                {
                    Utils.ContinueEndGame(GameOverReason.ImpostorsByKill);
                }, 1.5f, "InfectionEndGame");
            }
            catch (Exception e) { Logger.Exception(e, Tag); }
        }
    }

    // ============================================================
    // 6-1. 最佳倖存者
    // ============================================================
    private static List<string> GetBestSurvivors()
    {
        var result = new List<string>();

        foreach (var p in PlayerControl.AllPlayerControls)
        {
            if (p == null || p.Data == null) continue;

            if (InfectedPlayers.Contains(p.Data.PlayerId)) continue;

            var tasks = p.Data.Tasks;
            if (tasks == null || tasks.Count == 0) continue;

            int total = tasks.Count;
            int done = 0;
            foreach (var t in tasks)
                if (t.Complete) done++;

            if (total > 0 && done >= total)
                result.Add(p.Data.PlayerName);
        }

        return result;
    }

    // ============================================================
    // 7. 角色分配：全員工程師
    // ============================================================
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSetRole))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool RpcSetRolePrefix(PlayerControl __instance, ref RoleTypes roleType)
    {
        if (!AmongUsClient.Instance.AmHost) return true;
        if (!IsInfectionMode()) return true;
        if (__instance == null || __instance.Data == null) return true;

        if (roleType == RoleTypes.ImpostorGhost || roleType == RoleTypes.CrewmateGhost) return true;

        roleType = RoleTypes.Engineer;
        Logger.Info($"[{Tag}] {__instance.Data.PlayerName} 強制角色為 Engineer", Tag);
        return true;
    }

    // ============================================================
    // 8. 禁止手動變形
    // ============================================================
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.Shapeshift))]
    [HarmonyPrefix]
    [HarmonyPriority(Priority.First)]
    private static bool ShapeshiftPrefix(PlayerControl __instance, PlayerControl targetPlayer)
    {
        if (!AmongUsClient.Instance.AmHost) return true;
        if (!IsInfectionMode()) return true;
        if (__instance == targetPlayer) return true;

        Logger.Info($"[{Tag}] {__instance.Data.PlayerName} 嘗試手動變形，攔截", Tag);
        return false;
    }

    // ============================================================
    // 9. 清理狀態
    // ============================================================
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    private static void OnGameJoinedPostfix() => ResetState("OnGameJoined");

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnDisconnected))]
    [HarmonyPostfix]
    private static void OnDisconnectedPostfix() => ResetState("OnDisconnected");

    internal static void ResetState(string source)
    {
        if (!_initialized && InfectedPlayers.Count == 0 && !AllowEndGame && !_isInfectionModeSnapshot) return;

        Logger.Info($"[{Tag}] {source}：重設狀態", Tag);

        InfectedPlayers.Clear();
        InfectCount.Clear();
        InfectProgress.Clear();
        LastInfectTime.Clear();
        OriginalOutfits.Clear();
        _motherId = byte.MaxValue;
        _gameTimer = 0f;
        _gameEnded = false;
        _initialized = false;
        AllowEndGame = false;
        _lastTimerFrame = -1;
        _isInfectionModeSnapshot = false;   // ★ 清理快照
    }
}