// ═══════════════════════════════════════════════════════════════
// UITheme.cs  –  Font dùng chung cho toàn bộ UI tự tạo bằng code
// ═══════════════════════════════════════════════════════════════
// v2 – REDESIGN: chuyển từ MonoBehaviour (đặt trong MainMenu scene,
// DontDestroyOnLoad) sang static class tự nạp qua Resources.Load().
//
// LÝ DO ĐỔI: nếu bạn test 1 scene bất kỳ trực tiếp trong Editor
// (bấm Play khi đang mở Tutorial/GameScene/LevelSelect, KHÔNG đi
// qua MainMenu trước), UITheme kiểu MonoBehaviour cũ sẽ KHÔNG BAO
// GIỜ được tạo ra, vì GameObject chứa nó chỉ tồn tại trong MainMenu.
// Cách mới này hoạt động bất kể bạn bấm Play từ scene nào.
//
// SETUP: xem hướng dẫn trong UIThemeConfig.cs
// KHÔNG cần đặt GameObject nào trong bất kỳ scene nào nữa.
// ═══════════════════════════════════════════════════════════════
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public enum UITypeStyle
{
    Display,
    Heading,
    Body,
    Caption,
    Code
}

public static class UITheme
{
    private static UIThemeConfig _config;
    private static bool _loaded;
    private static bool _warned;
    private static TMP_FontAsset _regularFont;
    private static TMP_FontAsset _semiboldFont;

    // Nạp lười (lazy) – chỉ đọc từ Resources 1 lần duy nhất,
    // cache lại cho các lần gọi sau, hoạt động ngay từ frame đầu
    // tiên bất kể scene nào chạy trước.
    private static UIThemeConfig Config
    {
        get
        {
            if (!_loaded)
            {
                _config = Resources.Load<UIThemeConfig>("UIThemeConfig");
                _loaded = true;

                if (_config == null && !_warned)
                {
                    _warned = true;
                    Debug.LogWarning(
                        "[UITheme] Không tìm thấy Assets/Resources/UIThemeConfig.asset. " +
                        "UI sẽ dùng font mặc định (thiếu dấu tiếng Việt). " +
                        "Xem hướng dẫn setup trong UIThemeConfig.cs.");
                }
            }
            return _config;
        }
    }

    public static TMP_FontAsset Font => Config != null ? Config.font : null;
    public static Material Material => Config != null ? Config.fontMaterial : null;

    public static Color Canvas => Config != null ? Config.canvas : new Color32(14, 15, 22, 255);
    public static Color Panel => Config != null ? Config.panel : new Color32(21, 24, 35, 246);
    public static Color Surface => Config != null ? Config.surface : new Color32(28, 33, 48, 255);
    public static Color Editor => Config != null ? Config.editor : new Color32(12, 16, 24, 255);
    public static Color Border => Config != null ? Config.border : new Color32(43, 52, 71, 255);
    public static Color TextPrimary => Config != null ? Config.textPrimary : new Color32(242, 241, 236, 255);
    public static Color TextSecondary => Config != null ? Config.textSecondary : new Color32(139, 147, 166, 255);
    public static Color DroneCyan => Config != null ? Config.droneCyan : new Color32(63, 203, 224, 255);
    public static Color Success => Config != null ? Config.success : new Color32(95, 224, 107, 255);
    public static Color MysteryAmber => Config != null ? Config.mysteryAmber : new Color32(224, 168, 60, 255);
    public static Color Danger => Config != null ? Config.danger : new Color32(240, 91, 97, 255);

    public static Color CodeWindowBody => Config != null
        ? Config.codeWindowBody : new Color32(47, 47, 47, 255);
    public static Color CodeWindowHeader => Config != null
        ? Config.codeWindowHeader : new Color32(86, 86, 86, 255);
    public static Color CodeWindowControl => Config != null
        ? Config.codeWindowControl : new Color32(100, 119, 17, 255);
    public static Color CodeWindowCode => Config != null
        ? Config.codeWindowCode : new Color32(246, 235, 164, 255);
    public static Color CodeWindowTitle => Config != null
        ? Config.codeWindowTitle : new Color32(248, 247, 232, 255);
    public static Color CodeWindowMuted => Config != null
        ? Config.codeWindowMuted : new Color32(185, 184, 164, 255);
    public static Color CodeWindowBorder => Config != null
        ? Config.codeWindowBorder : new Color32(41, 45, 46, 255);
    public static Color CodeWindowStop => Config != null
        ? Config.codeWindowStop : new Color32(126, 78, 44, 255);

    public static int SpaceXs => Config != null ? Config.spaceXs : 4;
    public static int SpaceSm => Config != null ? Config.spaceSm : 8;
    public static int SpaceMd => Config != null ? Config.spaceMd : 16;
    public static int SpaceLg => Config != null ? Config.spaceLg : 24;
    public static int ControlHeight => Config != null ? Config.controlHeight : 40;

    /// <summary>Áp dụng font theme cho 1 TMP_Text. Gọi ngay sau khi tạo text bằng code.</summary>
    public static void Apply(TMP_Text text)
    {
        if (text == null) return;
        if (Font != null) text.font = Font;
        if (Material != null) text.fontMaterial = Material;
    }

    /// <summary>Applies the vertical-slice typography hierarchy without changing legacy screens.</summary>
    public static void Apply(TMP_Text text, UITypeStyle style)
    {
        if (text == null) return;

        TMP_FontAsset selectedFont = style == UITypeStyle.Display
            ? Font
            : style == UITypeStyle.Heading ? SemiboldFont : RegularFont;
        if (selectedFont != null) text.font = selectedFont;

        text.fontSize = style switch
        {
            UITypeStyle.Display => Config != null ? Config.displaySize : 28f,
            UITypeStyle.Heading => Config != null ? Config.headingSize : 18f,
            UITypeStyle.Caption => Config != null ? Config.captionSize : 10.5f,
            UITypeStyle.Code => Config != null ? Config.codeSize : 13f,
            _ => Config != null ? Config.bodySize : 13f
        };
        text.fontStyle = style == UITypeStyle.Display ? FontStyles.Bold : FontStyles.Normal;
        text.color = style == UITypeStyle.Caption ? TextSecondary : TextPrimary;
        text.raycastTarget = false;
    }

    public static void StyleButton(Button button, Color normal, Color textColor)
    {
        if (button == null) return;
        Image image = button.targetGraphic as Image ?? button.GetComponent<Image>();
        if (image != null)
        {
            image.color = normal;
            button.targetGraphic = image;
        }

        ColorBlock colors = button.colors;
        colors.normalColor = normal;
        colors.highlightedColor = Color.Lerp(normal, Color.white, 0.16f);
        colors.pressedColor = Color.Lerp(normal, Color.black, 0.22f);
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color(normal.r, normal.g, normal.b, 0.32f);
        colors.fadeDuration = 0.1f;
        button.colors = colors;

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            Apply(label, UITypeStyle.Body);
            label.fontStyle = FontStyles.Bold;
            label.color = textColor;
            label.alignment = TextAlignmentOptions.Center;
        }
    }

    /// <summary>
    /// Uses the Image as the authored fill and keeps ColorTint as a neutral
    /// interaction multiplier. This avoids squaring dark palette colors
    /// (Image olive * ColorBlock olive) on compact code-window controls.
    /// </summary>
    public static void StyleFlatButton(Button button, Color fill, Color textColor)
    {
        if (button == null) return;
        Image image = button.targetGraphic as Image ?? button.GetComponent<Image>();
        if (image != null)
        {
            image.color = fill;
            button.targetGraphic = image;
        }

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(0.74f, 0.74f, 0.74f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(1f, 1f, 1f, 0.38f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            Apply(label, UITypeStyle.Caption);
            label.fontStyle = FontStyles.Bold;
            label.color = textColor;
            label.alignment = TextAlignmentOptions.Center;
        }
    }

    public static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    private static TMP_FontAsset RegularFont
    {
        get
        {
            if (Config != null && Config.regularFont != null)
                return Config.regularFont;
            if (_regularFont == null && Config != null && Config.regularFontSource != null)
            {
                _regularFont = TMP_FontAsset.CreateFontAsset(Config.regularFontSource);
                if (_regularFont != null) _regularFont.name = "CodeFarm UI Regular (Runtime)";
            }
            return _regularFont != null ? _regularFont : Font;
        }
    }

    private static TMP_FontAsset SemiboldFont
    {
        get
        {
            if (Config != null && Config.semiboldFont != null)
                return Config.semiboldFont;
            if (_semiboldFont == null && Config != null && Config.semiboldFontSource != null)
            {
                _semiboldFont = TMP_FontAsset.CreateFontAsset(Config.semiboldFontSource);
                if (_semiboldFont != null) _semiboldFont.name = "CodeFarm UI SemiBold (Runtime)";
            }
            return _semiboldFont != null ? _semiboldFont : Font;
        }
    }
}
