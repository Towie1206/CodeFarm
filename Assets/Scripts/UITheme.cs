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

public static class UITheme
{
    private static UIThemeConfig _config;
    private static bool _loaded;
    private static bool _warned;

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

    /// <summary>Áp dụng font theme cho 1 TMP_Text. Gọi ngay sau khi tạo text bằng code.</summary>
    public static void Apply(TMP_Text text)
    {
        if (text == null) return;
        if (Font != null) text.font = Font;
        if (Material != null) text.fontMaterial = Material;
    }
}