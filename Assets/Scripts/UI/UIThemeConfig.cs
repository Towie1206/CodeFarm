// ═══════════════════════════════════════════════════════════════
// UIThemeConfig.cs  –  ScriptableObject chứa font tùy chỉnh
// ═══════════════════════════════════════════════════════════════
// SETUP (chỉ 1 lần, không phụ thuộc scene nào):
//   1. Project → chuột phải Assets → New Folder → đặt tên đúng "Resources"
//      (PHẢI đúng chính tả "Resources", Unity chỉ nhận diện tên này)
//   2. Chuột phải trong Resources → Create → CodeFarm → UI Theme Config
//   3. Đặt tên file ĐÚNG "UIThemeConfig" (không đổi tên khác)
//   4. Inspector: kéo font TMP của bạn vào slot "Font"
//
// Nếu chưa có TMP Font Asset từ .ttf/.otf:
//   Window → TextMeshPro → Font Asset Creator
//   Source Font File → chọn .ttf → Generate Font Atlas → Save
//   Kéo file .asset vừa tạo vào slot Font ở đây
// ═══════════════════════════════════════════════════════════════
using UnityEngine;
using TMPro;

[CreateAssetMenu(fileName = "UIThemeConfig", menuName = "CodeFarm/UI Theme Config")]
public class UIThemeConfig : ScriptableObject
{
    [Tooltip("Font TMP dùng cho toàn bộ UI tự tạo bằng code")]
    public TMP_FontAsset font;

    [Tooltip("Tùy chọn - để trống nếu không cần đổi outline/màu riêng")]
    public Material fontMaterial;
}