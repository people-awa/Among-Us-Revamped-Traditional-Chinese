using UnityEngine;

namespace AmongUsRevamped;

public static class InfectionOptions
{
    private static bool _loaded = false;

    public static OptionItem AssignDelay;
    public static OptionItem GameDuration;
    public static OptionItem InfectCooldown;
    public static OptionItem InfectTime;
    public static OptionItem InfectRange;
    public static OptionItem ShowInfectedHint;
    public static OptionItem EngineerVentTime;
    public static OptionItem EngineerVentCooldown;

    // ★ 感染體顏色
    public static OptionItem InfectColor;

    // ★ 顏色 ID → 英文名
    public static readonly string[] ColorNames =
    {
        "Red",        // 0
        "Blue",       // 1
        "Green",      // 2
        "Pink",       // 3
        "Orange",     // 4
        "Yellow",     // 5
        "Black",      // 6
        "White",      // 7
        "Purple",     // 8
        "Brown",      // 9
        "Cyan",       // 10
        "Lime",       // 11
        "Maroon",     // 12
        "Rose",       // 13
        "Banana",     // 14
        "Gray",       // 15
        "Tan",        // 16
        "Coral",      // 17
        "Fortegreen"  // 18
    };

    public static string GetColorName(int id)
    {
        if (id < 0 || id >= ColorNames.Length) return "Unknown";
        return ColorNames[id];
    }

    public static void Load()
    {
        if (_loaded) return;
        _loaded = true;

        Logger.Info("[InfectionOptions] 開始載入設定項", "Infection");

        const TabGroup Tab = TabGroup.GamemodeSettings;

        _ = TextOptionItem.Create(70300, "感染與搜尋（實驗性）", Tab)
            .SetColor(new Color32(139, 69, 19, byte.MaxValue));

        AssignDelay = IntegerOptionItem.Create(
            70301, "分配母體時間", new(5, 60, 5), 15, Tab, false
        )
        .SetValueFormat(OptionFormat.Seconds)
        .SetColor(Color.green);

        GameDuration = IntegerOptionItem.Create(
            70302, "倖存者自動獲勝需要", new(60, 600, 30), 180, Tab, false
        )
        .SetValueFormat(OptionFormat.Seconds)
        .SetColor(Color.yellow);

        InfectCooldown = FloatOptionItem.Create(
            70303, "感染冷卻（實驗性）", new(1f, 10f, 0.5f), 2f, Tab, false
        )
        .SetValueFormat(OptionFormat.Seconds)
        .SetColor(Color.magenta);

        InfectTime = FloatOptionItem.Create(
            70304, "貼近後感染時間", new(0.5f, 5f, 0.5f), 1.5f, Tab, false
        )
        .SetValueFormat(OptionFormat.Seconds)
        .SetColor(Color.cyan);

        InfectRange = FloatOptionItem.Create(
            70305, "貼近判定距離", new(0.5f, 3f, 0.25f), 1f, Tab, false
        )
        .SetColor(Color.cyan);

        ShowInfectedHint = BooleanOptionItem.Create(
            70306, "公佈感染體（實驗性）", false, Tab, false
        )
        .SetColor(Color.yellow);

        // ★ 感染體顏色（0–18，選項名附英文對照）
        InfectColor = IntegerOptionItem.Create(
            70307,
            "感染體顏色 (0=Red 1=Blue 2=Green 3=Pink 4=Orange 5=Yellow 6=Black 7=White 8=Purple 9=Brown 10=Cyan 11=Lime 12=Maroon 13=Rose 14=Banana 15=Gray 16=Tan 17=Coral 18=Fortegreen)",
            new(0, 18, 1), 2, Tab, false
        )
        .SetColor(Color.green);

        EngineerVentTime = FloatOptionItem.Create(
            70308, "工程師管道停留時間", new(1f, 30f, 0.5f), 10f, Tab, false
        )
        .SetValueFormat(OptionFormat.Seconds)
        .SetColor(Color.green);

        EngineerVentCooldown = FloatOptionItem.Create(
            70309, "工程師管道冷卻", new(1f, 60f, 0.5f), 15f, Tab, false
        )
        .SetValueFormat(OptionFormat.Seconds)
        .SetColor(Color.green);

        Logger.Info("[InfectionOptions] 設定項載入完成", "Infection");
    }
}