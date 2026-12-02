# Nghiên cứu nền Phó bản và Thành tựu

Hai page hiện giống Shop vì dùng cùng cách dựng **một bức tường nội thất phủ màn hình**, với kệ ngang, dây leo, đèn lồng và các vật nhỏ treo tường. Đổi ván xanh sang gạch xanh vẫn giữ nguyên hình khối và cảm giác không gian. Nền mới cần phân biệt được bằng địa hình, ánh sáng và hình dáng chủ đạo ngay cả khi ẩn các thẻ.

| Page | Hướng nền đề xuất | Dấu hiệu nhận diện |
| --- | --- | --- |
| **Shop · Chợ phiên** | Gian hàng gần người xem, tông gỗ ấm và ván xanh | Quầy, kệ hàng và các vật phẩm trưng bày |
| **Phó bản · Cổng ải chiều muộn** | Không gian ngoài trời. Cầu đá bắc qua khe dẫn tới cổng thành, phía sau là lớp núi và sương | Vòm lớn, chiều sâu, xanh đá pha tím chàm, vài điểm đèn hổ phách |
| **Thành tựu · Sân vinh danh** | Sân nghi lễ thoáng, nền đá ngà và ánh sáng ban mai | Cột thấp, cờ dọc xanh lam sẫm, biểu tượng nguyệt quế và bậc đá rộng. Lớp dưới ít chi tiết để đọc danh sách |

## Cách áp dụng

- **Dùng hình khối và ánh sáng để phân biệt nơi chốn.** Cổng và cầu tạo điểm nhận diện cho Phó bản. Sân sáng và cờ dọc tạo cảm giác ghi nhận thành tích. Giữ nét viền tròn, mảng màu phẳng và bóng hai tông theo art của dự án. Cổng nằm ở phần trên, phần sau thẻ ưu tiên các mảng đá và sương lớn có độ tương phản thấp. [Unity · Dẫn mắt bằng tương phản và dấu mốc](https://unity.com/blog/level-design-basics) · [Unity · Tính nhất quán của phong cách game](https://unity.com/blog/game-art-styles-guide)
- **Một nền gốc cho mỗi page lớn.** Tháp Ngũ Hành và Đấu trường dùng cùng ảnh nền, vị trí cổng và tỷ lệ. Nhiệm vụ và Xếp hạng sẽ dùng cùng sân vinh danh. Hai tab tiếp tục dùng chung đầu trang và thanh chuyển. Tách nội dung ra khỏi ảnh nền để chỉnh bố cục và art độc lập.
- **Mẫu thử cho cả hai page.** Mỗi bản duyệt đặt thẻ từ mockup hiện có lên nền mới để so sánh độ đọc. Có thể ẩn thẻ để xem toàn bộ cảnh.

[Ảnh nền Cổng ải chiều muộn](cong-ai-chieu-muong.png) · [Bản duyệt nền với hai tab Phó bản](Duyet-background.html)

ImageGen dùng `BackGroundHome.png` làm mẫu nét vẽ. Prompt yêu cầu một cảnh ngoài trời dọc 3:4, cầu đá và cổng cổ ở phần trên, núi và sương tạo chiều sâu, tông chàm pha ánh đèn hổ phách, phần dưới tiết chế chi tiết. Tệp nền chứa cảnh quan để dùng dưới lớp giao diện.

[Ảnh nền Sân vinh danh](../../Thanh-Tuu/Background/san-vinh-danh.png) · [Bản duyệt nền với hai tab Thành tựu](../../Thanh-Tuu/Background/Duyet-background.html)

ImageGen dùng cùng ảnh làng làm mẫu nét vẽ và tạo sân nghi lễ ngoài trời khổ dọc 3:4. Vòm đá ngà, vòng nguyệt quế, hai lá cờ lam và ánh ban mai nhận diện Thành tựu. Nền sân phía dưới dùng mảng đá lớn và bóng nhẹ để đặt thẻ.

