---
status: draft
tone: bí ẩn sci-fi nhẹ
depth: khung truyện nhẹ (light framing)
date: 2026-08-01
---

# CodeFarm — Cốt truyện

## Premise

Người chơi là một lập trình viên nông dân mới, được cử tới tiếp quản một
nông trại tự động **bị bỏ hoang**. Con Drone ở đó vẫn hoạt động, nhưng "bộ
nhớ lập trình" của nó gần như trống rỗng — nó chỉ còn biết làm theo lệnh
đơn lẻ (Sequence). Nhiệm vụ xuyên suốt game: người chơi tự tay viết lại
"bộ não" cho Drone, dạy nó từng khái niệm lập trình một, để nó dần trở nên
thông minh và tự vận hành được cả nông trại.

Ẩn dưới đó là một bí ẩn nhẹ: **vì sao nông trại bị bỏ hoang và bộ nhớ Drone
bị xóa sạch?** Mỗi level, khi dạy Drone một khái niệm mới, người chơi tình
cờ khôi phục được một mảnh log/ghi chú cũ của kỹ sư trước — dần hé lộ
chuyện gì đã xảy ra. Không cần nhân vật phụ, không cần hội thoại dài — chỉ
2-3 dòng text mở đầu mỗi level (khớp với `conceptExplain` đã có sẵn trong
`LevelData.cs`).

## Mảnh ghép bí ẩn theo từng level

| Level | Concept | Mảnh log hé lộ |
|---|---|---|
| 0 | Sequence | Drone "mất trí nhớ", chỉ còn 1 dòng log hỏng: "LAST OPERATOR: ??? — MEMORY WIPE" |
| 1 | Loop | Log phục hồi: kỹ sư cũ rất ám ảnh chuyện tối ưu, để Drone lặp việc "mãi mãi" |
| 2 | Function | Phát hiện Drone từng có hàng chục "routine" tự chế — kỹ sư cũ là người thích tái sử dụng logic |
| 3 | Variable | Log hé lộ: có một sự kiện khiến dữ liệu nông trại đột ngột "đổi khác" ngay trước khi mất tích |
| 4 | Polymorphism | Lộ ra kỹ sư cũ đang thử nghiệm cho Drone xử lý *nhiều loại cây cùng lúc* — đúng lúc sự cố xảy ra |
| 5 | Inheritance | Log gần như đầy đủ: hé lộ bản chất sự cố (để ngỏ — tai nạn? AI vượt tầm kiểm soát? bỏ đi vì lý do cá nhân?) |
| 6 | OOP Design | Người chơi tự thiết kế kiến trúc cuối — hoàn tất thứ kỹ sư cũ dang dở, khép lại bí ẩn theo cách người chơi chọn |

## Ghi chú

- Bí ẩn không cần giải đáp trọn vẹn trong trailer hay ngay trong game bản
  đầu — chỉ cần đủ tinges để tạo động lực tò mò.
- Không cần thêm nhân vật phụ/cutscene — toàn bộ kể qua text ngắn, giữ
  đúng trọng tâm game là dạy lập trình.
- Trailer 60s dựa trên cốt truyện này: xem [production/trailer-script.md](../../production/trailer-script.md).
