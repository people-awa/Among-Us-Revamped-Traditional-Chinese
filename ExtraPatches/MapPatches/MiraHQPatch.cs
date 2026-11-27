using System;
using UnityEngine;
using HarmonyLib;

namespace AmongUsRevamped;

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_MiraHQ_Sit_0
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.sit_1.png", 320f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 1) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_MiraHQ_sit_0");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(17.4f, 26.8f, -5.0f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;
            
        }, 0.5f, "Load Map MapStartPatch_MiraHQ_sit_0");
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_MiraHQ_Gun_0
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.Gun_1.png", 560f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 1) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_MiraHQ_Gun_0");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(17.1f, 27.0f, -4.0f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;
            
        }, 0.5f, "Load Map MapStartPatch_MiraHQ_Gun_0");
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_MiraHQ_Knife_0
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.Knife_0.png", 300f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 1) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_MiraHQ_Knife_0");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(27.1f, 3.2f, -3.0f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;
            
        }, 0.5f, "Load Map MapStartPatch_MiraHQ_Knife_0");
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.Start))]
public class MapStartPatch_MiraHQ_body_0
{
    private static GameObject MapPaintObject;
    private static Sprite MapPaintSprite;

    public static void Prefix()
    {
        MapPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.body_1.png", 280f);
    }

    public static void Postfix(ShipStatus __instance)
    {
        if (GameManager.Instance.LogicOptions.currentGameOptions.MapId != 1) return;

        _ = new LateTask(() =>
        {
            MapPaintObject = new GameObject("Map Paint MapStartPatch_MiraHQ_body_1");
            MapPaintObject.transform.parent = __instance.transform;
            
            MapPaintObject.transform.localPosition = new Vector3(26.7f, 3.5f, -2.0f);

            var renderer = MapPaintObject.AddComponent<SpriteRenderer>();
            renderer.sprite = MapPaintSprite;
            
        }, 0.5f, "Load Map MapStartPatch_MiraHQ_body_1");
    }
}
