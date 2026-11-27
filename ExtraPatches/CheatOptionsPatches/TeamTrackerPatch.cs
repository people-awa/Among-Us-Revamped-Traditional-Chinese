using AmongUs.GameOptions;
using HarmonyLib;
using InnerNet;
using System.Collections.Generic;
using UnityEngine;

namespace AmongUsRevamped;

[HarmonyPatch]
internal static class TeamTracker
{
    private static readonly Dictionary<byte, SpriteRenderer> Markers = new();
    private static bool _active;

    [HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.ShowNormalMap))]
    [HarmonyPostfix]
    private static void ShowNormalMapPostfix(MapBehaviour __instance)
    {
        DestroyAll();

        if (!Main.ShowTeamOnMap.Value) { _active = false; return; }
        if (!Utils.InGame) { _active = false; return; }
        if (PlayerControl.LocalPlayer?.Data == null) { _active = false; return; }
        if (__instance.HerePoint == null) { _active = false; return; }

        _active = true;

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player == null || player.Data == null) continue;
            if (player.AmOwner) continue;
            if (!ShouldShow(player)) continue;

            var clone = Object.Instantiate(__instance.HerePoint, __instance.HerePoint.transform.parent);
            Markers[player.PlayerId] = clone;
        }

        Logger.Info($"[TeamTracker] created {Markers.Count} markers", "TeamTracker");
    }

    [HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.FixedUpdate))]
    [HarmonyPostfix]
    private static void FixedUpdatePostfix(MapBehaviour __instance)
    {
        if (!Main.ShowTeamOnMap.Value)
        {
            if (_active) { DestroyAll(); _active = false; }
            return;
        }

        if (!Utils.InGame) return;
        if (PlayerControl.LocalPlayer?.Data == null) return;
        if (__instance.HerePoint == null) return;

        var ship = ShipStatus.Instance;
        if (ship == null) return;

        _active = true;

        // 1) 更新 / 移除已存在的標記
        var toRemove = new List<byte>();
        foreach (var kvp in Markers)
        {
            var pid = kvp.Key;
            var sprite = kvp.Value;

            if (sprite == null) { toRemove.Add(pid); continue; }

            var player = FindPlayer(pid);
            if (player == null || player.Data == null || !ShouldShow(player))
            {
                Object.Destroy(sprite.gameObject);
                toRemove.Add(pid);
                continue;
            }

            ApplyMarker(sprite, player, ship);
        }
        foreach (var pid in toRemove) Markers.Remove(pid);

        // 2) 補建（intro 期間 Role/TeamType 尚未同步時，之後會補上）
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player == null || player.Data == null) continue;
            if (player.AmOwner) continue;
            if (Markers.ContainsKey(player.PlayerId)) continue;
            if (!ShouldShow(player)) continue;

            var clone = Object.Instantiate(__instance.HerePoint, __instance.HerePoint.transform.parent);
            Markers[player.PlayerId] = clone;
            ApplyMarker(clone, player, ship);

            Logger.Info($"[TeamTracker] late-created marker for {player.Data.PlayerName}", "TeamTracker");
        }
    }

    [HarmonyPatch(typeof(MapBehaviour), nameof(MapBehaviour.Close))]
    [HarmonyPostfix]
    private static void ClosePostfix() { DestroyAll(); _active = false; }

    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
    [HarmonyPostfix]
    private static void OnGameJoinedPostfix() { DestroyAll(); _active = false; }

    internal static void ClearMarkersPublic() => DestroyAll();

    internal static void RefreshPublic(MapBehaviour map)
    {
        if (!Main.ShowTeamOnMap.Value) { DestroyAll(); return; }
        if (map == null || map.HerePoint == null) return;
        if (!Utils.InGame) return;
        if (PlayerControl.LocalPlayer?.Data == null) return;

        _active = true;

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player == null || player.Data == null) continue;
            if (player.AmOwner) continue;
            if (!ShouldShow(player)) continue;
            if (Markers.ContainsKey(player.PlayerId)) continue;

            var clone = Object.Instantiate(map.HerePoint, map.HerePoint.transform.parent);
            Markers[player.PlayerId] = clone;
        }
    }

    // ============================================================
    // 核心判定：只看「陣營（TeamType）」與「對方是否存活」
    // 自己是否死亡不影響，所以死後仍看得到活著的隊友
    // ============================================================
    private static bool ShouldShow(PlayerControl player)
    {
        if (player == null || player.Data == null) return false;
        if (player.AmOwner) return false;                 // 自己用原生 HerePoint
        if (player.Data.Disconnected) return false;
        if (player.Data.IsDead) return false;             // 對方是靈魂 → 不顯示

        var local = PlayerControl.LocalPlayer;
        if (local?.Data?.Role == null) return false;
        if (player.Data.Role == null) return false;

        // 以 TeamType 判定陣營（對 Shapeshifter / Phantom / Viper 等也正確）
        return player.Data.Role.TeamType == local.Data.Role.TeamType;
    }

    private static void ApplyMarker(SpriteRenderer sprite, PlayerControl player, ShipStatus ship)
    {
        Color color = player.Data.Color;
        sprite.material.SetColor(PlayerMaterial.BackColor, color);
        sprite.material.SetColor(PlayerMaterial.BodyColor, color);
        sprite.material.SetColor(PlayerMaterial.VisorColor, Palette.VisorColor);

        var vector = player.transform.position;
        vector /= ship.MapScale;
        vector.x *= Mathf.Sign(ship.transform.localScale.x);
        vector.z = -1f;
        sprite.transform.localPosition = vector;

        sprite.gameObject.SetActive(true);
    }

    private static PlayerControl FindPlayer(byte id)
    {
        var all = PlayerControl.AllPlayerControls;
        for (int i = 0; i < all.Count; i++)
        {
            var p = all[i];
            if (p != null && p.PlayerId == id) return p;
        }
        return null;
    }

    private static void DestroyAll()
    {
        foreach (var sprite in Markers.Values)
            if (sprite != null) Object.Destroy(sprite.gameObject);
        Markers.Clear();
    }
}