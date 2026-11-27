using System;
using UnityEngine;
using HarmonyLib;

namespace AmongUsRevamped;

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_TheSkeld_Knife_0
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.Knife_0.png", 300f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 0) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_TheSkeld_Knife_0");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(1.0f, 3.0f, -10.5f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;
            
        }, 0.5f, "Load Map MapStartPatch_TheSkeld_Knife_0");
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_TheSkeld_body_0
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.body_1.png", 280f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 0) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_TheSkeld_body_1");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(1.4f, 3.2f, -10.5f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;
            
        }, 0.5f, "Load Map MapStartPatch_TheSkeld_body_1");
    }
}
