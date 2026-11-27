using Il2CppSystem.Collections;
using InnerNet;
using System;
using UnityEngine;

namespace AmongUsRevamped;

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
public class LobbyStartPatch_hi_qwq_0
{
    private static GameObject LobbyPaintObject;
    private static Sprite LobbyPaintSprite;

    public static void Prefix()
    {
        LobbyPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.hi_qwq_0.png", 290f);
    }

    public static void Postfix(LobbyBehaviour __instance)
    {
        _ = new LateTask(() =>
        {
            var LeftBox = GameObject.Find("Leftbox");
            if (LeftBox != null)
            {
                LobbyPaintObject = UnityEngine.Object.Instantiate(LeftBox, LeftBox.transform.parent);
                LobbyPaintObject.name = "Lobby Paint hi_qwq_0";
                LobbyPaintObject.transform.localPosition = new Vector3(-0.15f, -1.6f, -10.5f);

                SpriteRenderer renderer = LobbyPaintObject.GetComponent<SpriteRenderer>();
                renderer.sprite = LobbyPaintSprite;
            }
        }, 0.25f, "Co Load Dropship Decorations hi_qwq_0");
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
public class LobbyStartPatch_AURTC_Slogan_0
{
    private static GameObject LobbyPaintObject;
    private static Sprite LobbyPaintSprite;

    public static void Prefix()
    {
        LobbyPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.AURTC-Slogan.png", 800f);
    }

    public static void Postfix(LobbyBehaviour __instance)
    {
        _ = new LateTask(() =>
        {
            var LeftBox = GameObject.Find("Leftbox");
            if (LeftBox != null)
            {
                LobbyPaintObject = UnityEngine.Object.Instantiate(LeftBox, LeftBox.transform.parent);
                LobbyPaintObject.name = "Lobby Paint AURTC-Slogan_0";
                LobbyPaintObject.transform.localPosition = new Vector3(0.042f, 4.4f, -10.5f);

                SpriteRenderer renderer = LobbyPaintObject.GetComponent<SpriteRenderer>();
                renderer.sprite = LobbyPaintSprite;
            }
        }, 0.25f, "Co Load Dropship Decorations AURTC-Slogan_0");
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
public class LobbyStartPatch_hi_qwq_2
{
    private static GameObject LobbyPaintObject;
    private static Sprite LobbyPaintSprite;

    public static void Prefix()
    {
        LobbyPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.hi_qwq_2.png", 950f);
    }

    public static void Postfix(LobbyBehaviour __instance)
    {
        _ = new LateTask(() =>
        {
            var LeftBox = GameObject.Find("Leftbox");
            if (LeftBox != null)
            {
                LobbyPaintObject = UnityEngine.Object.Instantiate(LeftBox, LeftBox.transform.parent);
                LobbyPaintObject.name = "Lobby Paint Hiqwq2";
                LobbyPaintObject.transform.localPosition = new Vector3(-1.5f, 1.32f, -10.5f);

                SpriteRenderer renderer = LobbyPaintObject.GetComponent<SpriteRenderer>();
                renderer.sprite = LobbyPaintSprite;
            }
        }, 0.25f, "Co Load Dropship Decorations Hiqwq2");
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
public class LobbyStartPatch_Hiqwq3
{
    private static GameObject LobbyPaintObject;
    private static Sprite LobbyPaintSprite;

    public static void Prefix()
    {
        LobbyPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.hi_qwq_3.png", 540f);
    }

    public static void Postfix(LobbyBehaviour __instance)
    {
        _ = new LateTask(() =>
        {
            var LeftBox = GameObject.Find("Leftbox");
            if (LeftBox != null)
            {
                LobbyPaintObject = UnityEngine.Object.Instantiate(LeftBox, LeftBox.transform.parent);
                LobbyPaintObject.name = "Lobby Paint hi_qwq_3";
                LobbyPaintObject.transform.localPosition = new Vector3(1.8f, 1.7f, -10.5f);

                SpriteRenderer renderer = LobbyPaintObject.GetComponent<SpriteRenderer>();
                renderer.sprite = LobbyPaintSprite;
            }
        }, 0.25f, "Co Load Dropship Decorations hi_qwq_3");
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
public class LobbyStartPatch_Thanks
{
    private static GameObject LobbyPaintObject;
    private static Sprite LobbyPaintSprite;

    public static void Prefix()
    {
        LobbyPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.Thanks.png", 600f);
    }

    public static void Postfix(LobbyBehaviour __instance)
    {
        _ = new LateTask(() =>
        {
            var LeftBox = GameObject.Find("Leftbox");
            if (LeftBox != null)
            {
                LobbyPaintObject = UnityEngine.Object.Instantiate(LeftBox, LeftBox.transform.parent);
                LobbyPaintObject.name = "Lobby Paint Thanks";
                LobbyPaintObject.transform.localPosition = new Vector3(1.9f, -2.0f, -10.5f);

                SpriteRenderer renderer = LobbyPaintObject.GetComponent<SpriteRenderer>();
                renderer.sprite = LobbyPaintSprite;
            }
        }, 0.25f, "Co Load Dropship Decorations Thanks");
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
public class LobbyStartPatch_OVO
{
    private static GameObject LobbyPaintObject;
    private static Sprite LobbyPaintSprite;

    public static void Prefix()
    {
        LobbyPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.OVO.png", 850f);
    }

    public static void Postfix(LobbyBehaviour __instance)
    {
        _ = new LateTask(() =>
        {
            var LeftBox = GameObject.Find("Leftbox");
            if (LeftBox != null)
            {
                LobbyPaintObject = UnityEngine.Object.Instantiate(LeftBox, LeftBox.transform.parent);
                LobbyPaintObject.name = "Lobby Paint OVO";
                LobbyPaintObject.transform.localPosition = new Vector3(-1.5f, -2.0f, -10.5f);

                SpriteRenderer renderer = LobbyPaintObject.GetComponent<SpriteRenderer>();
                renderer.sprite = LobbyPaintSprite;
            }
        }, 0.25f, "Co Load Dropship Decorations OVO");
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
public class LobbyStartPatch_hyw
{
    private static GameObject LobbyPaintObject;
    private static Sprite LobbyPaintSprite;

    public static void Prefix()
    {
        LobbyPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.hyw.png", 400f);
    }

    public static void Postfix(LobbyBehaviour __instance)
    {
        _ = new LateTask(() =>
        {
            var LeftBox = GameObject.Find("Leftbox");
            if (LeftBox != null)
            {
                LobbyPaintObject = UnityEngine.Object.Instantiate(LeftBox, LeftBox.transform.parent);
                LobbyPaintObject.name = "Lobby Paint hyw";
                LobbyPaintObject.transform.localPosition = new Vector3(-5.0f, 4.3f, -10.5f);

                SpriteRenderer renderer = LobbyPaintObject.GetComponent<SpriteRenderer>();
                renderer.sprite = LobbyPaintSprite;
            }
        }, 0.25f, "Co Load Dropship Decorations hyw");
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
public class LobbyStartPatch_Neuro_0
{
    private static GameObject LobbyPaintObject;
    private static Sprite LobbyPaintSprite;

    public static void Prefix()
    {
        LobbyPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.Neuro_0.png", 600f);
    }

    public static void Postfix(LobbyBehaviour __instance)
    {
        _ = new LateTask(() =>
        {
            var LeftBox = GameObject.Find("Leftbox");
            if (LeftBox != null)
            {
                LobbyPaintObject = UnityEngine.Object.Instantiate(LeftBox, LeftBox.transform.parent);
                LobbyPaintObject.name = "Lobby Paint Neuro_0";
                LobbyPaintObject.transform.localPosition = new Vector3(5.0f, 2.4f, -10.5f);

                SpriteRenderer renderer = LobbyPaintObject.GetComponent<SpriteRenderer>();
                renderer.sprite = LobbyPaintSprite;
            }
        }, 0.25f, "Co Load Dropship Decorations Neuro_0");
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
public class LobbyStartPatch_Evil_0
{
    private static GameObject LobbyPaintObject;
    private static Sprite LobbyPaintSprite;

    public static void Prefix()
    {
        LobbyPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.Evil_0.png", 600f);
    }

    public static void Postfix(LobbyBehaviour __instance)
    {
        _ = new LateTask(() =>
        {
            var LeftBox = GameObject.Find("Leftbox");
            if (LeftBox != null)
            {
                LobbyPaintObject = UnityEngine.Object.Instantiate(LeftBox, LeftBox.transform.parent);
                LobbyPaintObject.name = "Lobby Paint Evil_0";
                LobbyPaintObject.transform.localPosition = new Vector3(6.8f, 2.4f, -10.5f);

                SpriteRenderer renderer = LobbyPaintObject.GetComponent<SpriteRenderer>();
                renderer.sprite = LobbyPaintSprite;
            }
        }, 0.25f, "Co Load Dropship Decorations Evil_0");
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
public class LobbyStartPatch_BOOM_0
{
    private static GameObject LobbyPaintObject;
    private static Sprite LobbyPaintSprite;

    public static void Prefix()
    {
        LobbyPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.BOOM_0.png", 200f);
    }

    public static void Postfix(LobbyBehaviour __instance)
    {
        _ = new LateTask(() =>
        {
            var LeftBox = GameObject.Find("Leftbox");
            if (LeftBox != null)
            {
                LobbyPaintObject = UnityEngine.Object.Instantiate(LeftBox, LeftBox.transform.parent);
                LobbyPaintObject.name = "Lobby Paint BOOM_0";
                LobbyPaintObject.transform.localPosition = new Vector3(-5.3f, 2.0f, -10.5f);

                SpriteRenderer renderer = LobbyPaintObject.GetComponent<SpriteRenderer>();
                renderer.sprite = LobbyPaintSprite;
            }
        }, 0.25f, "Co Load Dropship Decorations BOOM_0");
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
public class LobbyStartPatch_BOOM_1
{
    private static GameObject LobbyPaintObject;
    private static Sprite LobbyPaintSprite;

    public static void Prefix()
    {
        LobbyPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.BOOM_1.png", 300f);
    }

    public static void Postfix(LobbyBehaviour __instance)
    {
        _ = new LateTask(() =>
        {
            var LeftBox = GameObject.Find("Leftbox");
            if (LeftBox != null)
            {
                LobbyPaintObject = UnityEngine.Object.Instantiate(LeftBox, LeftBox.transform.parent);
                LobbyPaintObject.name = "Lobby Paint BOOM_1";
                LobbyPaintObject.transform.localPosition = new Vector3(5.3f, 4.0f, -10.5f);

                SpriteRenderer renderer = LobbyPaintObject.GetComponent<SpriteRenderer>();
                renderer.sprite = LobbyPaintSprite;
            }
        }, 0.25f, "Co Load Dropship Decorations BOOM_1");
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
public class LobbyStartPatch_DaFeiYu_0
{
    private static GameObject LobbyPaintObject;
    private static Sprite LobbyPaintSprite;

    public static void Prefix()
    {
        LobbyPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.DaFeiYu_0.png", 1000f);
    }

    public static void Postfix(LobbyBehaviour __instance)
    {
        _ = new LateTask(() =>
        {
            var LeftBox = GameObject.Find("Leftbox");
            if (LeftBox != null)
            {
                LobbyPaintObject = UnityEngine.Object.Instantiate(LeftBox, LeftBox.transform.parent);
                LobbyPaintObject.name = "Lobby Paint DaFeiYu_0";
                LobbyPaintObject.transform.localPosition = new Vector3(0.0f, 6.5f, -10.5f);

                SpriteRenderer renderer = LobbyPaintObject.GetComponent<SpriteRenderer>();
                renderer.sprite = LobbyPaintSprite;
            }
        }, 0.25f, "Co Load Dropship Decorations DaFeiYu_0");
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
public class LobbyStartPatch_DaFeiYu_1
{
    private static GameObject LobbyPaintObject;
    private static Sprite LobbyPaintSprite;

    public static void Prefix()
    {
        LobbyPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.DaFeiYu_1.png", 900f);
    }

    public static void Postfix(LobbyBehaviour __instance)
    {
        _ = new LateTask(() =>
        {
            var LeftBox = GameObject.Find("Leftbox");
            if (LeftBox != null)
            {
                LobbyPaintObject = UnityEngine.Object.Instantiate(LeftBox, LeftBox.transform.parent);
                LobbyPaintObject.name = "Lobby Paint DaFeiYu_1";
                LobbyPaintObject.transform.localPosition = new Vector3(-1.9f, 4.0f, -10.5f);

                SpriteRenderer renderer = LobbyPaintObject.GetComponent<SpriteRenderer>();
                renderer.sprite = LobbyPaintSprite;
            }
        }, 0.25f, "Co Load Dropship Decorations DaFeiYu_1");
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
public class LobbyStartPatch_DaFeiYu_2
{
    private static GameObject LobbyPaintObject;
    private static Sprite LobbyPaintSprite;

    public static void Prefix()
    {
        LobbyPaintSprite = Utils.LoadSprite("AmongUsRevamped.Resources.Images.DaFeiYu_2.png", 500f);
    }

    public static void Postfix(LobbyBehaviour __instance)
    {
        _ = new LateTask(() =>
        {
            var LeftBox = GameObject.Find("Leftbox");
            if (LeftBox != null)
            {
                LobbyPaintObject = UnityEngine.Object.Instantiate(LeftBox, LeftBox.transform.parent);
                LobbyPaintObject.name = "Lobby Paint DaFeiYu_2";
                LobbyPaintObject.transform.localPosition = new Vector3(1.9f, 4.0f, -10.5f);

                SpriteRenderer renderer = LobbyPaintObject.GetComponent<SpriteRenderer>();
                renderer.sprite = LobbyPaintSprite;
            }
        }, 0.25f, "Co Load Dropship Decorations DaFeiYu_2");
    }
}