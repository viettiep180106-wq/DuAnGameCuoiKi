# 07_MuaPet · Bộ kỹ năng, thông tin và bảng giá thú cưng

**Phạm vi** · Bảy icon kỹ năng mới, nội dung chi tiết cho bảy pet và bảng giá đủ tám pet. Bản này dùng để duyệt thiết kế và bàn giao triển khai. Giá, chỉ số và quy tắc kỹ năng mới là thông số đề xuất để cân bằng sau khi chơi thử.

## 1. Danh sách và bảng giá

Thứ tự và màu thẻ theo Hierarchy của [HomeScene](../../../Assets/Project/Scene/HomeScene.unity#L54506). Ô 5 dùng tên **Cáo Lửa** trên thẻ và **Hồ Ly Lửa** trong panel chi tiết. Cả hai tên chỉ cùng một pet. **Rồng lửa nhỏ** và **Rồng nhỏ** là hai pet riêng với hai chân dung khác nhau. Nhãn ô 8 dùng **Kỳ Lân**.

| Ô | ID dữ liệu đề xuất | Tên trên thẻ | Màu thẻ | Vai trò | Chỉ số hiển thị | Giá (Ngọc) |
| --- | --- | --- | --- | --- | --- | ---: |
| 1 | `ech-la` | Ếch Lá | Xanh lam | Tạo khiên đầu wave | +45 Máu | 150 |
| 2 | `meo-kim` | Mèo Kim | Xanh lam | Tăng độ ổn định chí mạng | +12 Công | 200 |
| 3 | `rai-ca` | Rái Cá | Xanh lam | Hồi máu định kỳ | +55 Máu | 200 |
| 4 | `ho-trang` | Hổ Trắng | Xanh lam | Sát thương mở đầu | +16 Công | 250 |
| 5 | `cao-lua` | Cáo Lửa | Tím | Sát thương diện rộng | +340 Công (mẫu hiện tại) | 500 |
| 6 | `rong-lua-nho` | Rồng lửa nhỏ | Tím | Dồn sát thương một mục tiêu | +24 Công | 550 |
| 7 | `rong-nho` | Rồng nhỏ | Tím | Giảm sát thương của một đòn | +12 Thủ | 600 |
| 8 | `ky-lan` | Kỳ Lân | Vàng | Hồi phục khẩn cấp | +100 Máu | 900 |

Tất cả giá dùng `CurrencyType.Gem`. **500 Ngọc của Cáo Lửa** là giá ghi trên nút trong scene. Bảy giá mới tạo ba khoảng **150–250**, **500–600** và **900** theo màu thẻ. Mốc tài khoản mới trong code là 100 Ngọc. Phần thưởng mặc định màn 1 thường là 62 Ngọc lần đầu và 12 Ngọc khi chơi lại, nếu màn giữ công thức mặc định. Với bảng này, người chơi có thể đạt giá Ếch Lá sau lần thắng đầu khi giữ số Ngọc ban đầu. Mua đủ tám pet một lần cần **3.350 Ngọc**. [Đồng tiền](../../../Assets/Project/Scripts/Manager/DataGame/CurrencyTypes.cs#L6) · [Số dư khởi tạo](../../../Assets/Project/Scripts/Manager/DataGame/CurrencyManager.cs#L12) · [Công thức thưởng](../../../Assets/Project/Scripts/Manager/DataGame/LevelRewardCalculator.cs#L94)

## 2. Kỹ năng và icon

Cột **Mô tả UI** là câu đặt trong panel. Cột **Quy tắc đề xuất** là thông tin triển khai để bàn giao, với một lượt được tính khi người chơi hoàn tất lượt của mình trong wave chiến đấu.

| Ô | Icon | Tên kỹ năng | Mô tả UI | Quy tắc đề xuất |
| --- | --- | --- | --- | --- |
| 1 | <img src="Icons/skill-ech-la.png" width="64" alt="Khiên Lá Non"> | **Khiên Lá Non** | Tạo khiên bằng 8% Máu tối đa đầu mỗi wave. | Kích hoạt đầu mỗi wave chiến đấu. Khiên hấp thụ sát thương và phần dư hết hiệu lực cuối wave. |
| 2 | <img src="Icons/skill-meo-kim.png" width="64" alt="Vuốt Ánh Kim"> | **Vuốt Ánh Kim** | Tăng 8 điểm % tỉ lệ chí mạng cho đòn đánh đầu mỗi wave. | Áp dụng cho lần duy nhất gieo chí mạng của đòn đánh đầu tiên do người chơi gây ra trong wave. Giới hạn xác suất ở 100%. |
| 3 | <img src="Icons/skill-rai-ca.png" width="64" alt="Sóng Hồi Phục"> | **Sóng Hồi Phục** | Hồi 5% Máu tối đa sau mỗi 3 lượt. | Tính lượt từ đầu wave. Hồi tối đa tới Máu tối đa hiện hành. |
| 4 | <img src="Icons/skill-ho-trang.png" width="64" alt="Vuốt Sương Trắng"> | **Vuốt Sương Trắng** | Đòn đầu mỗi wave gây thêm sát thương bằng 35% Công. | Gây một lần sát thương phụ lên mục tiêu chính của đòn đánh. Dùng Công hiện hành của người chơi. |
| 5 | [Bão Lửa](../../../Assets/Project/Sprite/AssetHome/Dot_3/Pet/Hinh/icon-bao-lua.png) | **Bão Lửa Ma Thuật** | Triệu hồi lốc lửa, gây sát thương diện rộng. | Mẫu có sẵn trong scene. Giữ sprite, vai trò, giá và chỉ số hiển thị làm mốc tham chiếu. |
| 6 | <img src="Icons/skill-rong-lua-nho.png" width="64" alt="Hỏa Cầu Nhí"> | **Hỏa Cầu Nhí** | Kỹ năng Hỏa đầu mỗi wave gây thêm 60% Công lên một địch. | Lần đầu dùng kỹ năng Hỏa gây sát thương trong wave. Gây sát thương phụ lên mục tiêu chính, kể cả khi kỹ năng gốc đánh nhiều địch. |
| 7 | <img src="Icons/skill-rong-nho.png" width="64" alt="Màng Tím"> | **Màng Tím** | Giảm 30% sát thương từ đòn địch đầu mỗi wave. | Áp dụng một lần sau khi tính Thủ và trước khi trừ khiên. Tiêu hao khi đòn địch hợp lệ gây sát thương, kể cả khi khiên hấp thụ hết phần còn lại. |
| 8 | <img src="Icons/skill-ky-lan.png" width="64" alt="Ánh Sừng Hộ Mệnh"> | **Ánh Sừng Hộ Mệnh** | Lần đầu xuống dưới 35% Máu, hồi 20% Máu tối đa. | Một lần mỗi trận. Kích hoạt sau một đòn mà người chơi sống sót, khi Máu giảm từ ít nhất 35% xuống dưới 35%. |

**Quy ước khi nối gameplay** · Chỉ pet xuất chiến mới cộng chỉ số và kích hoạt kỹ năng. Với hiệu ứng một lần mỗi wave, đặt lại ở đầu wave chiến đấu. Sát thương phụ áp dụng qua luồng sát thương hiện có và không kích hoạt lặp chính hiệu ứng nguồn. Chỉ số +340 Công của Cáo Lửa là số trên UI mẫu, cần cân bằng lại cùng bảy chỉ số đề xuất trước khi nối gameplay.

## 3. Bàn giao asset và gắn dữ liệu

- Bàn giao cả thư mục này để đường dẫn ảnh trong Markdown hoạt động. Bộ icon nằm trong [Icons](Icons/). Mỗi PNG RGBA 512 × 512 có nền màu bên trong và góc ngoài trong suốt. Bảy ô lấy viền nâu đậm, góc bo và độ nổi từ mẫu Bão Lửa. Chân dung pet hiện có nằm trong [Dot_3/Pet/Hinh](../../../Assets/Project/Sprite/AssetHome/Dot_3/Pet/Hinh/).
- Bản dùng trong Unity nằm tại [PetSkills](../../../Assets/Project/Sprite/AssetHome/HomeSceneNavigation/Upgrade/PetSkills/). Icon kỹ năng đổi ở `Section_SelectedPet/PetDetail_4/Skill_Delta/SkillIcon`, tên và mô tả nằm trong hai TMP ở `SkillDesc`.
- Tám ô `PetCard_1` đến `PetCard_8` dùng chung một `ToggleGroup`. Ô 5 là mặc định. `PetShopSelection` giữ lựa chọn khi rời rồi mở lại trang trong cùng phiên, đồng thời cập nhật chân dung, tên, kỹ năng, chỉ số và giá trong panel dùng chung. [Dữ liệu trong scene](../../../Assets/Project/Scene/HomeScene.unity#L54582) · [PetShopSelection.cs](../../../Assets/Project/Scripts/UI/PetShopSelection.cs)
- Nút `Btn_BuyPet` hiển thị **Mua** cùng giá và icon Ngọc. Giao dịch mua, trạng thái sở hữu và hiệu ứng kỹ năng trong trận là các bước gameplay riêng. Khi nối giao dịch, kiểm tra quyền sở hữu theo ID và ghi số dư cùng quyền sở hữu nhất quán để tránh trừ lặp. [Nút mua](../../../Assets/Project/Scene/HomeScene.unity#L72701) · [CurrencyManager](../../../Assets/Project/Scripts/Manager/DataGame/CurrencyManager.cs#L275)

## 4. Prompt bộ icon

Dùng ImageGen tích hợp và PNG **Bão Lửa** của dự án làm ảnh tham chiếu. Prompt chung yêu cầu một ô kỹ năng 2D vuông, góc bo trong suốt, viền nâu đậm, nền màu bão hòa bên trong, nét tay dày, đổ bóng cel-shading và một biểu tượng lớn đọc được ở 40 px.

| Icon | Biểu tượng và màu chủ đạo |
| --- | --- |
| `skill-ech-la.png` | Khiên hình lá, gân lá vàng xanh trên nền rừng đậm. |
| `skill-meo-kim.png` | Dấu chân mèo vàng và ba đường vuốt màu kem trên nền đồng. |
| `skill-rai-ca.png` | Một ngọn sóng xanh cuộn, bọt sáng và giọt nước lớn. |
| `skill-ho-trang.png` | Ba vệt vuốt trắng băng và một chớp sương trên nền xanh đậm. |
| `skill-rong-lua-nho.png` | Hỏa cầu đầu vàng, đuôi lửa đỏ cam trên nền đỏ gạch. |
| `skill-rong-nho.png` | Cánh rồng tím vươn lên trước một cung phép tím nhạt. |
| `skill-ky-lan.png` | Sừng xoắn màu ngà vàng có quầng bảo hộ xanh ngọc. |
