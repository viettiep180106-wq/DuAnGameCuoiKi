# Quy Tắc Chung Toàn Dự Án (Áp Dụng Mọi Cuộc Hội Thoại Mới & Cũ)

1. **Nghiêm cấm dùng code để set up anchor / layout GameObject UI trong Unity**:
   - Không viết code thiết lập `anchorMin`, `anchorMax`, `pivot`, `sizeDelta`, `anchoredPosition` hay dùng `new GameObject(...)` để dựng cây UI (banner, popup, panel, HUD, nút bấm) bằng code.
   - Mọi GameObject UI, anchor, kích thước, vị trí và tham chiếu `[SerializeField]` **bắt buộc phải set up trực tiếp trong Unity Scene (`.unity`) hoặc Prefab (`.prefab`)** để tận dụng tối đa công cụ trực quan của Unity Editor/Inspector.
   - Code C# runtime chỉ đảm nhiệm bật/tắt UI, gán dữ liệu/text/sprite, xử lý logic và hiệu ứng.
   - Xem chi tiết tại `.agent/rules/unity-scene-setup.md`.
