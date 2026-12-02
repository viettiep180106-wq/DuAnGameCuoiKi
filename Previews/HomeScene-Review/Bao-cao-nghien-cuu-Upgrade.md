# Nghiên cứu Upgrade · Quy chuẩn thanh tab từ Shop

**Phạm vi** Báo cáo để duyệt luồng và quy chuẩn. Căn cứ là bản Shop Chợ phiên có thanh **Tiền Tệ / Gacha** và năm ảnh Upgrade hiện có. [Bản Shop dùng làm mẫu](Shop-Cho-Phien/Duyet-shop.html) · [Báo cáo điều hướng 5 page](Bao-cao-dieu-huong-5-page.md)

## 1. Phân cấp điều hướng

Capybara Go! đặt lối vào Pet và Skin trong khu quản lý nhân vật, gần trang bị và chỉ số. Cách gom này cho người chơi một điểm bắt đầu ổn định cho nhiều hệ thống nâng cấp. Hướng dẫn Material phân biệt tab chuyển giữa các màn liên quan với tab cấp phụ dùng để chia nhỏ một khu vực nội dung. Áp dụng vào dự án, **Thú cưng là một trong bốn mục ngang cấp**, và **Mua Pet / Vườn Pet** là hai màn con của riêng mục Thú cưng. Đây là đề xuất cho HomeScene dựa trên nội dung hiện có. [Ảnh màn trang bị Capybara Go!](https://minireview.io/common/uploads/review/screenshot-20241125-135054-capybarago-2523361.jpg) · [Material Tabs trên Android Developers](https://developer.android.com/develop/ui/compose/components/tabs)

```text
Dock › Nâng cấp
       Nhân vật · Trang phục · Thú cưng · Đá kỹ năng
                                  │
                      Mua Pet  ↔  Vườn Pet
                                     └─ Chọn slot › Đổi pet
```

- Lần đầu mở Nâng cấp vào **Nhân vật**. Lần đầu mở Thú cưng vào **Mua Pet**. Khi quay lại trong cùng phiên, đề xuất khôi phục tab đã chọn và vị trí cuộn của màn đó.
- Thanh chính luôn giữ bốn ô. **Chỉ khi chọn Thú cưng** mới hiện hàng hai ô ngay dưới thanh chính, cùng vị trí ở Mua và Vườn. Tab Thú cưng vẫn sáng khi đổi giữa hai màn này.
- Mũi tên đổi nhân vật và trang phục, các mục nhuộm màu/phụ kiện, lưới pet, slot đội hình và năm hệ đá là điều khiển trong nội dung. Mở chi tiết hoặc đổi pet xong quay về đúng màn đã mở, giữ lựa chọn. Bộ chọn hệ đá nằm cạnh đá đang xem.

## 2. Quy chuẩn dùng chung với Shop

Thông số Shop lấy trực tiếp từ bản HTML đã duyệt. Số px được quy đổi theo canvas **768 × 1376**. Cột Upgrade là đề xuất để duyệt. [Mã bố cục và màu của Shop](Shop-Cho-Phien/Duyet-shop.html)

| Thuộc tính | Mẫu Shop | Áp dụng vào Upgrade |
| --- | --- | --- |
| Trang và vùng dành chỗ | Nền trải sát hai mép. HUD trên khoảng 96 px, dock dưới khoảng 130 px. | Cùng mốc đầu/cuối, nền phủ kín phần giữa. PNG duyệt để hai vùng HUD/dock đen. Viền và bóng chỉ dùng ở thẻ nội dung. |
| Đầu trang | Cao 9% chiều rộng, khoảng 69 px. Nền xanh `#335E58`, chữ kem. | Cùng chiều cao, vị trí và màu. Tiêu đề **Nâng cấp** cố định ở cả năm màn. |
| Hàng tab chính | Cao 9,8% chiều rộng, khoảng 75 px. Hai ô bằng nhau, sát hai mép, nằm ngay dưới đầu trang. | Giữ cùng hàng, chiều cao, chất liệu và viền. Chia thành bốn ô đều, mỗi ô khoảng 192 px. Nội dung thường bắt đầu khoảng y=241 px. |
| Trạng thái | Chọn vàng `#FFCE63`, chữ nâu `#4C3025`. Chưa chọn nâu `#8A573D`, chữ kem `#FFF0CE`. Nét phân cách nâu `#4C3025`. | Giữ đúng màu, nét và độ nổi của Shop. Toàn bộ ô nhận thao tác. Khi chuyển, chỉ trạng thái chọn đổi. |
| Icon và nhãn | Nunito Black. Icon bên trái khoảng 45 px, chữ khoảng 29 px. | Cùng font và cách đặt icon bên trái. Đề xuất icon khoảng 36 px, chữ khoảng 24 px để vừa bốn ô. Kiểm tra đủ dấu tiếng Việt ở màn hẹp. |
| Hàng tab Thú cưng | Shop dùng một cấp. | Hai ô bằng nhau, bố trí liền dưới hàng chính. Đề xuất cao 52 px, dùng cùng bảng màu với mức nhấn nhẹ hơn. Cả Mua và Vườn bắt đầu nội dung khoảng y=293 px. |

**Quy ước nền của bản mới** Mỗi màn con có nền riêng. Các màn giữ chung đầu trang, vị trí thanh tab, lề và độ rộng vùng nội dung. Mua Pet và Vườn Pet vẫn dùng chung cả hai hàng tab.

## 3. Bố cục từng màn

| Màn | Thứ tự khối đề xuất | Trạng thái cần làm rõ |
| --- | --- | --- |
| **Nhân vật** | Khối xem nhân vật và chỉ số đặt cạnh nhau khi đủ chỗ. Ở chiều ngang hẹp, nhân vật lên trên, chỉ số xuống dưới. Nút nâng cấp gắn với chỉ số, banner sự kiện ở cuối. | Nhân vật đang xem, cấp hiện tại, chỉ số tăng thêm và chi phí. Mũi tên đổi nhân vật chỉ cập nhật khối xem và số liệu liên quan. [Ảnh gốc](HomeScene/upgrade-character.png) |
| **Trang phục** | Bệ thử đồ, tên bộ và sao. Các công cụ Nâng cấp / Nhuộm màu / Phụ kiện / Bộ trang phục thuộc khu thử đồ. Chi phí và nút nâng sao đặt chung thẻ. | Bộ đang xem và bộ đang mặc phân biệt được. Giữ vị trí bệ và các nút khi đổi preview. [Ảnh gốc](HomeScene/upgrade-costume.png) |
| **Thú cưng › Mua Pet** | Thanh phụ, lưới 4 × 2, chi tiết pet đang chọn, hành động mua. Đặt tên và phẩm cấp cùng thẻ. | Viền chọn nhất quán. Đổi pet cập nhật chi tiết, giữ lưới và vị trí cuộn. [Ảnh gốc](HomeScene/upgrade-pet-buy.png) |
| **Thú cưng › Vườn Pet** | Thanh phụ, đội hình ba slot, vùng vườn, chi tiết pet và hàng dự bị. Khối đổi pet mở từ slot hợp lệ. | Phân biệt có pet, trống và khóa bằng icon lẫn nhãn. Đóng khối đổi giữ đúng slot. Dùng cùng chân dung cho cùng một pet ở lưới và đội hình. [Ảnh gốc](HomeScene/upgrade-pet-garden.png) |
| **Đá kỹ năng** | Năm hệ, đá đang xem trên bệ, danh sách kỹ năng. Mỗi dòng có tên, cấp hoặc trạng thái và hành động nếu có. | Hệ đang xem, đá đang trang bị và kỹ năng bị khóa đọc được riêng. Chuyển hệ giữ vị trí bộ chọn và vùng danh sách. [Ảnh gốc](HomeScene/upgrade-skill-stone.png) |

## 4. Tiêu chí duyệt trước khi dựng

- **Thanh chuyển tab phải xuất hiện trong mọi ảnh của một nhóm có nhiều màn.** Hiển thị đủ các ô, icon, nhãn và trạng thái chọn trong bản HTML lẫn PNG. Mua Pet và Vườn Pet luôn có cả hai hàng. Khi bốn nhãn cần thêm chỗ, xếp icon trên nhãn và tăng chiều cao đồng đều cho cả nhóm, giữ màu và nét phân cách theo Shop.

- **Shop ↔ Upgrade** có cùng cao độ bắt đầu, màu và kiểu phân cách của hàng tab chính. Shop dùng hai ô ngang cao khoảng 75 px. Upgrade dùng bốn ô cao khoảng 104 px với icon trên nhãn. Hàng phụ Pet cao khoảng 65 px.
- **Nhân vật ↔ Trang phục ↔ Đá kỹ năng** có cùng vị trí đầu nội dung. **Mua Pet ↔ Vườn Pet** có cùng vị trí cả hai hàng tab và đầu nội dung.
- Quan sát ở cỡ màn hẹp, bốn nhãn vẫn đủ chữ, cả ô bấm được, cuộn nội dung không kéo theo thanh tab hoặc che dock.
- So sánh hai màn bất kỳ trong Upgrade. Tiêu đề, vị trí hàng chính và mép trang trùng nhau. Kiểm tra nền mới tạo nhận diện riêng và giữ độ đọc của các thẻ.

## 5. Bản thử nền riêng cho từng màn

| Màn | Dấu hiệu nhận diện nền |
| --- | --- |
| Nhân vật | Sân luyện tập ngoài trời, bia rơm, cờ đỏ đất và nền sân ấm. |
| Trang phục | Phòng thử đồ có gương đứng, rèm tím và ánh cửa sổ. |
| Mua Pet | Nhà đón pet thoáng, vòm đá sáng và cờ dấu chân. |
| Vườn Pet | Vườn ngoài trời có ao, hàng rào và thảm cỏ. |
| Đá kỹ năng | Điện phù văn dưới vách đá, cổng đá và ánh tím. |

ImageGen dùng `BackGroundHome.png` làm mẫu nét 2D và tạo năm cảnh dọc 3:4. Mỗi cảnh có điểm nhận diện ở phía trên, mảng nền tiết chế phía sau nội dung và ảnh nền độc lập với giao diện. Bản duyệt đặt lại các thẻ hiện có để kiểm tra độ đọc. [Thử chuyển tab và ẩn thẻ](Upgrade-Xuong/Background/Duyet-background.html)

