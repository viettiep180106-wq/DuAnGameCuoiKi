# HomeScene · Báo cáo điều hướng 5 page lớn

**Trạng thái** Đề xuất chờ duyệt.

## Lỗi của bản trước

Bản trước đổi cả nền, tên nổi bật và khối nội dung khi bấm tab. Tuy thanh tab đã nằm trên vùng nội dung trong HTML, nó vẫn đọc như một cụm nút đi kèm từng ảnh. Khi cả tiêu đề lẫn bối cảnh quanh thanh cùng thay đổi, Tháp và Đấu trường trông như hai scene độc lập. Mục **Trang phục ↗** trên thanh Cửa hàng còn chuyển người chơi sang Nâng cấp, khiến một nút trên hàng tab trông ngang cấp với Tiền tệ và Gacha dù đích thuộc nhóm khác. [Bản duyệt trước](Midcore-v3/Duyet-man-con.html)

## Học từ Capybara Go!

- **Một nơi để chọn các chế độ liên quan.** Màn thử thách đặt Tháp và Đấu trường trong cùng danh sách, với tiến độ và trạng thái riêng của mỗi chế độ. Màn thiết bị cũng đặt lối vào Pet và Skin cạnh cụm quản lý nhân vật. Có thể học cách gom các tính năng liên quan dưới một nơi truy cập ổn định. Các ảnh này cho thấy cách **gom nhóm**. Quyết định dùng thanh tab gắn liền khung nội dung là đề xuất cho HomeScene. [Ảnh màn thử thách](https://minireview.io/common/uploads/review/screenshot-20241125-135042-capybarago-2523360.jpg) · [Ảnh màn thiết bị](https://minireview.io/common/uploads/review/screenshot-20241125-135054-capybarago-2523361.jpg)
- **Mỗi cấp điều hướng có phạm vi rõ ràng.** Hướng dẫn tab bar của Apple dùng thanh chính cho các đích cấp cao nhất. Material dùng tab để đổi giữa các nội dung liên quan cùng cấp và cho phép thêm một hàng tab khi phân cấp sâu hơn. Với HomeScene, dock đổi page lớn, còn thanh tab trên khung của page lớn đổi page nhỏ. [Apple HIG](https://developer.apple.com/design/human-interface-guidelines/tab-bars?changes=_5) · [Material Tabs](https://m2.material.io/components/tabs)

## Bố cục đề xuất để duyệt

```text
HUD dùng chung
──────────────────────────────────────────────────────
                  PHÓ BẢN                             Đầu trang liền nền
           THÁP NGŨ HÀNH  |  ĐẤU TRƯỜNG                Thanh tab toàn chiều ngang
──────────────────────────────────────────────────────
   Vùng nội dung cuộn dùng chung lề và điểm bắt đầu
   Minh họa thay theo từng mô-đun nội dung
──────────────────────────────────────────────────────
Dock · Cửa hàng | Nâng cấp | Trang chủ | Phó bản | Thành tích
```

### Quy tắc thiết kế khuôn chung

1. **Trang trải sát mép.** Nền page lớn chạm cả hai mép màn hình và phủ từ HUD đến dock. Đầu trang và thanh tab nối trực tiếp với nền. Bỏ viền bao toàn trang, bốn góc bo lớn, bóng đổ ngoài và khoảng hở làm trang trông như bảng nổi. Vật liệu gỗ, giấy da và góc bo tiếp tục dùng ở các thẻ, nút và mô-đun.
2. **Một khuôn cho cả nhóm tab.** Dùng chung tài sản nền, đầu trang, kích thước và vị trí thanh tab, lề, điểm bắt đầu vùng cuộn và mép giáp dock. Thanh tab chạy hết chiều ngang, nằm ngoài vùng cuộn. Các ô cùng kích thước, icon và nhãn giữ nguyên vị trí khi chuyển. Màu và dấu chỉ báo xác định tab được chọn.
3. **Minh họa riêng nằm trong mô-đun.** Ví dụ cảnh vòng quay thuộc khối Gacha và dùng chung lề nội dung với thẻ của Tiền Tệ. Nền minh họa kết thúc ở mép mô-đun. Lớp nền của page lớn vẫn liền mạch quanh đó.
4. **Cửa hàng dùng chung một nền quầy.** Tiền Tệ và Gacha dùng cùng nền và cùng mái bạt nếu chọn giữ mái bạt. Mái bạt nối vào đầu trang với cùng kích thước và cao độ. Giữ thứ tự các khối và art hiện có. Hai ảnh xuất chừa dải đen đầu và cuối cùng kích thước cho HUD và dock. Nền Cửa hàng phủ kín phần giữa hai dải.
5. **Viền nổi dành cho popup tạm thời.** Gói Tân Thủ có thể dùng viền bao, lớp phủ và nút đóng. Cặp Tiền Tệ và Gacha hiển thị trực tiếp trong page Cửa hàng.

- **Luồng quay lại.** Chuyển giữa hai tab ngang cấp bằng chính thanh tab. Màn chi tiết hoặc popup mở từ một tab quay lại tab đã mở nó, giữ lựa chọn và vị trí cuộn. Dock đưa người chơi sang page lớn khác. Đề xuất lần đầu vào dùng tab mặc định, các lần quay lại trong cùng phiên giữ tab đã chọn.

## Luồng của 5 page lớn

| Page lớn theo thứ tự dock | Màn nhỏ và lối vào mặc định | Khuôn chung và phần thay đổi |
| --- | --- | --- |
| **Cửa hàng** | **Tiền tệ** ↔ Gacha | Cùng đầu trang Cửa hàng, cùng thanh hai ô và khung quầy. Bên trong đổi khu quỹ, quà ngày, gói ngọc và đổi vàng ↔ vòng quay, bảo đảm, tỷ lệ và thưởng. Nếu giữ lối tắt Trang phục, đặt nó trong nội dung và dẫn sang **Nâng cấp › Trang phục**. |
| **Nâng cấp** | **Nhân vật** ↔ Trang phục ↔ Thú cưng ↔ Đá kỹ năng. Trong Thú cưng, **Mua thú cưng** ↔ Vườn thú cưng | Dùng một thanh bốn ô cho toàn nhóm. Khi chọn Thú cưng, thanh hai ô xuất hiện ở mép trên của khung Thú cưng, với cùng vị trí trên cả Mua và Vườn. Vùng nội dung đổi chỉ số / thử đồ / pet / đá. Giữ lưới pet, đội hình và các thẻ hiện có. |
| **Trang chủ** | **Trang chủ** → Gói Tân Thủ → đóng để về Trang chủ | Giữ nền làng, nhân vật, lối tắt, tiến trình và nút Xuất Phát. Gói Tân Thủ là popup mở từ lối tắt. Trang chủ dùng trực tiếp vùng nội dung dưới HUD. |
| **Phó bản** | **Tháp Ngũ Hành** ↔ Đấu trường | Dùng một khung Phó bản và thanh hai ô. Bên trong đổi dãy năm tháp, tầng, boss và quà ↔ hạng, danh sách đối thủ và Boss Thế Giới. |
| **Thành tích** | **Nhiệm vụ** ↔ Xếp hạng | Dùng một khung Thành tích và thanh hai ô. Bên trong đổi bộ lọc C/B/A/S và thẻ tiến độ ↔ bộ chọn vùng, bục, danh sách và dòng hạng cá nhân. Bộ lọc và bộ chọn vùng thuộc nội dung. |

**Tiêu chí duyệt** Chồng hai ảnh cùng nhóm để kiểm tra tiêu đề, hình học thanh tab, lớp nền chung, lề nội dung và mép giáp dock trùng tọa độ. Khi chuyển tab, chỉ dấu chọn và nội dung thay đổi. Xem từng ảnh riêng để kiểm tra nền chạm hai mép và nối liền từ đầu trang xuống dock. Giữ art, thứ tự khối và số liệu hiện có.

