---
status: draft
purpose: 1-minute pitch trailer for mentor review
date: 2026-08-01
---

# CodeFarm — Trailer Script (60s)

## Premise (khung truyện nhẹ)

Người chơi là một lập trình viên nông dân mới, được cử tới tiếp quản một nông
trại tự động bị bỏ hoang. Con Drone ở đó vẫn hoạt động, nhưng "bộ nhớ lập
trình" của nó gần như trống rỗng — nó chỉ còn biết làm theo lệnh đơn lẻ
(Sequence). Người chơi viết lại "bộ não" cho Drone, dạy nó từng khái niệm
lập trình một, để nó dần trở nên thông minh và tự vận hành được cả nông
trại. Ẩn dưới đó là một bí ẩn nhẹ: vì sao nông trại bị bỏ hoang và bộ nhớ
Drone bị xóa sạch — hé lộ dần qua các mảnh log ở mỗi level, không cần giải
đáp trong trailer.

## Shot list

| Beat | Thời gian | Cảnh quay (quay thật trong Unity) | Text on-screen | Voice-over |
|---|---|---|---|---|
| 1. Cold open | 0:00–0:07 | Farm tĩnh lặng, camera pan chậm qua ô đất trống, Drone đứng im không hoạt động | "Một nông trại." → "Bị bỏ hoang." | "Có một nông trại... đã im lặng rất lâu." |
| 2. Vấn đề | 0:07–0:15 | Zoom cận Drone, mở `ObjectiveUI` trống trơn / console không phản hồi lệnh | "Và một con Drone... đã quên mất cách làm việc." | (tiếp câu trên, giọng chậm, tò mò) |
| 3. Core mechanic | 0:15–0:25 | Mở code editor (ScriptingEngine), gõ vài dòng lệnh Sequence đơn giản, Drone thực thi từng bước | "Bạn không điều khiển nó trực tiếp." | "Bạn dạy nó suy nghĩ — bằng chính đoạn code của bạn." |
| 4. Payoff #1 | 0:25–0:35 | Gõ `while True:`, Drone tự động cày/gieo/thu hoạch liên tục nhiều ô | "Một dòng lệnh." → "Một vòng lặp." → "Cả nông trại sống dậy." | "Một khái niệm. Một khả năng mới." |
| 5. Tiến trình | 0:35–0:45 | Cắt nhanh: `LevelSelectUI` mở khóa level mới → `ResearchUI` mở khóa Carrot/Sunflower/Pumpkin/Cactus → `InventorySystem` đầy dần | "Function. Variable. Polymorphism. Inheritance..." | "Từng khái niệm lập trình — một mảnh ký ức được phục hồi." |
| 6. Bẻ lái bí ẩn | 0:45–0:53 | Cắt sang tối, hiện một đoạn "log" ngắn (chữ nhiễu/glitch) rồi tắt | "Nhưng vì sao nông trại này... bị bỏ lại?" | (giọng nhỏ lại, treo lửng — không trả lời) |
| 7. Logo/CTA | 0:53–1:00 | Title card "CODEFARM" trên nền farm đã hồi sinh (nhiều cây, Drone bận rộn) | "CODEFARM" → "Viết code. Hồi sinh nông trại. Tìm ra sự thật." | (nhạc lên, không lời) |

## Production notes

- Quay bằng **Unity Recorder** (Window → General → Recorder) để capture đúng
  khung hình từ Game view, tránh lệch tỉ lệ khi edit.
- Beat 4 và 5 là "money shot" chứng minh gameplay chạy thật — nên quay nhiều
  take nhất.
- VO tiếng Việt cho cả 7 beat gộp lại chỉ tầm 50-60 tiếng — đọc chậm, có
  khoảng lặng ở beat 6 là vừa 60s, không cần nhồi thêm chữ.
- Text on-screen và voice-over chạy song song (đã chốt: cả hai cùng lúc,
  không chỉ một trong hai).
