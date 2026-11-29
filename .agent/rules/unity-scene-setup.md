---
alwaysApply: true
---

# Quy Tắc Bắt Buộc: Set Up UI, Anchor & GameObject Trong Unity Scene / Prefab

> **Áp dụng vĩnh viễn cho mọi cuộc hội thoại (mới và cũ) làm việc trên dự án Unity này.**

## 1. Nghiêm Cấm Tuyệt Đối
- **NGHIÊM CẤM** viết code C# (cả script Runtime lẫn logic tự sinh UI) để thiết lập `anchorMin`, `anchorMax`, `pivot`, `sizeDelta`, `anchoredPosition` nhằm dàn layout UI cho `GameObject`/`RectTransform` khi Unity đã hỗ trợ chỉnh trực tiếp trong **Scene** hoặc **Prefab**.
- **NGHIÊM CẤM** dùng `new GameObject(...)` + `AddComponent<Image/TextMeshProUGUI/Button/LayoutGroup>()` tại runtime để dựng panel, banner, popup, toast hay cây UI con thay cho việc đặt sẵn trong `.unity` / `.prefab`.

## 2. Quy Trình Chuẩn Bắt Buộc (Tận Dụng Tối Đa Công Cụ Unity)
1. **Dựng và căn chỉnh giao diện trực tiếp trong Unity Scene / Prefab**:
   - Tạo GameObject UI, cấu trúc con, `RectTransform` (Anchor Presets, Pivot, Pos X/Y, Width/Height), `Image`, `TMP_Text`, `CanvasGroup`, `LayoutGroup` trực tiếp trên Scene (`.unity`) hoặc Prefab (`.prefab`).
   - Để sẵn ở trạng thái ẩn (`m_IsActive: 0` hoặc `alpha = 0`) nếu UI chỉ hiện theo sự kiện, để developer có thể bật xem trước, kéo vị trí và chỉnh anchor trực tiếp trong Scene View / Inspector bất cứ lúc nào.
2. **Gắn tham chiếu qua Inspector (`[SerializeField]`)**:
   - Script UI chỉ khai báo `[SerializeField]` và bind sẵn tham chiếu trong Scene/Prefab.
   - Code C# runtime chỉ làm nhiệm vụ:
     - `FindFirstObjectByType<T>(FindObjectsInactive.Include)` (khi cần singleton/lookup từ object đã đặt sẵn trong Scene).
     - Bật/tắt (`SetActive`), cập nhật nội dung text/sprite/fill, xử lý logic và chạy animation tương đối (`DOFade`, `DOScale`, tween hiệu ứng).
3. **Ngoại lệ duy nhất**:
   - Chỉ được tạo/đặt tọa độ động trong code đối với các **hạt VFX/object động nhất thời** sinh ra theo sự kiện combat theo tọa độ thế giới/màn hình biến thiên (như số sát thương bay lên, hạt lõi năng lượng bay theo đường cong Bezier từ quái chết về thanh HUD), và vẫn ưu tiên sử dụng **Prefab/Template gắn sẵn** thay vì `new GameObject` thủ công nếu có thể; không lạm dụng để thiết lập anchor layout UI cố định.
