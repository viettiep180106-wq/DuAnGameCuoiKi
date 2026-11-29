# Báo cáo nghiên cứu bố cục nội dung HomeScene

Mẫu triển khai là `Canvas/Page/ShopBG/MIddle/03_TienTe` trong HomeScene. Cách làm đáng giữ là chia page thành các khối có vai trò rõ, dùng hàng hoặc cột để canh các phần tử lặp, rồi ghép nền, icon, chữ và nút thành các lớp riêng. Khi áp dụng sang page khác, giữ cách tổ chức đó và lấy ảnh của từng page để quyết định thứ tự, tỷ lệ và điểm nhấn.

Phạm vi gồm phần nội dung bên trong page, kể cả bộ lọc hoặc lựa chọn làm thay đổi dữ liệu tại chỗ. HomeHUD, thanh chuyển page và liên kết điều hướng nằm ngoài phạm vi. Báo cáo dựa trên cây đối tượng đọc từ Unity Editor, cấu hình trong scene đã lưu, sprite trong dự án và ảnh tham chiếu. Các số đo bên dưới là giá trị Inspector đã lưu, chưa qua kiểm tra Game View hoặc Play Mode ở nhiều tỷ lệ màn hình. [HomeScene](../../Assets/Project/Scene/HomeScene.unity#L93060) · [Ảnh Tiền tệ tìm thấy trong dự án](HomeScene/shop-currency.png)

## 1. Những gì học được từ 03_TienTe

| Cấu trúc đã kiểm tra | Cách tổ chức nên dùng lại |
| --- | --- |
| Page có năm con trực tiếp theo thứ tự `Nd_1 → p1 → Nd_2 → p2 → Nd_3`. `p1` và `p2` dùng cùng sprite thanh gỗ. | Chia theo nhóm việc người chơi thực hiện. Dùng thanh phân cách khi chuyển nhóm và giữ lề chung để nhìn ra đây là một page. |
| `Nd_1/Main_Nd` dùng hàng ngang gồm `Chracter`, `Reward_Pack` và `Price`. Cụm giữa xếp dọc tên gói và hàng thưởng. Mỗi icon thưởng có nhãn số lượng bên dưới. | Banner có ba vai trò rõ là minh họa, nội dung và hành động. Khi thay hình, giữ khung và tỷ lệ riêng của từng vai trò. |
| `Nd_2/Main_Nd` xếp ba hàng. `Flow_1` có ba thẻ quà 220 × 150. `Flow_2` và `Flow_3` có hai thẻ gói mỗi hàng, kích thước 325 × 140. `Header` là anh em với `Main_Nd`, có icon và chữ riêng. | Dùng chung mẫu thẻ trong cùng một nhóm. Cho mỗi nhóm kích thước thẻ riêng theo mật độ và giữ tiêu đề độc lập để canh theo khung. |
| `Nd_3/Main_Nd` có hai dòng. Mỗi dòng có nhóm đầu vào, mũi tên, nhóm đầu ra và nút. Tiêu đề Đổi Vàng dùng lại nền tiêu đề của Quà mỗi ngày. | Tách từng cột theo nghĩa. Các dòng cần chung trục icon, số liệu và nút để dễ so sánh. |
| Layout Group trong mẫu chủ yếu căn giữa, padding 0, `Child Control Width/Height` tắt. Có nhóm dùng spacing 0 và nhóm dùng −30. Page root stretch hai trục nhưng có `sizeDelta.y ≈ 729,54` và `anchoredPosition.y ≈ 127,97`. | Học cách dùng Layout Group để xếp các item có kích thước chủ động. Đo lại khoảng trống nhìn thấy vì sprite có thể có viền trong suốt. Kiểm tra anchors theo parent của page đích trước khi chọn offset và spacing. |

### Chữ trong mẫu và cách áp dụng

Các nhãn kiểm tra trong nhánh dùng TextMeshPro với `Nunito_Black_SDF`, căn ngang giữa và tắt Auto Size. Tiêu đề banner và một số nhãn gói có bật Bold trên font Black. Dùng font đã có để giữ nét chữ của HomeScene, sau đó chọn cỡ và màu theo vai trò. [Font dự án](../../Assets/Project/Fonts/Nunito_Black_SDF.asset)

| Vai trò | Giá trị đã thấy | Quy tắc áp dụng |
| --- | --- | --- |
| Tiêu đề banner | 40, Bold, nâu `#5B2B19` | Là chữ lớn nhất trong cụm. Chừa chỗ cho dấu tiếng Việt và tên dài. |
| Tiêu đề phân mục trên nền gỗ | 30, trắng `#FFFFFF` | Gom icon và tiêu đề thành một cụm cân giữa. Dùng chữ sáng trên gỗ tối. |
| Tên, mô tả ngắn, số lượng | Tên và dòng phụ thường 25, số lượng nổi bật 30, nhãn dưới icon thưởng 20. Màu chủ đạo `#5B2B19` | Nền kem dùng chữ nâu. Với thẻ và nút thì căn giữa, với mô tả nhiều dòng thì căn trái, với cột điểm hoặc giá cần so sánh thì căn phải. |
| Nút hành động | Nhận 24 trắng trên xanh. Nút vàng có chữ 24–30, nâu hoặc xám đậm `#323232` | Ưu tiên nâu đậm trên vàng và trắng trên xanh nếu đủ tương phản. Giữ chữ và icon nút cùng trục. Trạng thái khóa hoặc thiếu điều kiện có thêm nhãn hay icon. |

Trước khi lấy một thẻ làm khuôn, rà nội dung của nó. Hiện thẻ có icon thể lực ghi `Gem` và `x50`, bốn gói ngọc cùng ghi `80 Ngọc` và `22000đ`. Ảnh Tiền tệ có bốn phần thưởng trong banner và ba hàng đổi, trong khi scene lưu ba phần thưởng và hai hàng đổi. Đây là các chênh lệch cần ghi riêng khi duyệt hình. Dùng format hiển thị thống nhất như `1.200`, `99.000đ`, `48,5%` và lấy giá trị từ dữ liệu đã chốt. Ở bước nghiên cứu, các giá và tỷ lệ trong ảnh chỉ dùng để kiểm tra độ dài nhãn và bố cục.

## 2. Quy tắc dựng nội dung page

1. **Chia khối theo luồng đọc.** Xác định tiêu đề nội dung, hình hoặc dữ liệu chính, danh sách/thông tin hỗ trợ và hành động. Đặt khối chính trước, dùng mép chung cho các panel cùng cấp. Giữ vị trí tương đối giữa các khối theo ảnh, rồi điều chỉnh theo vùng trống thực tế giữa các phần UI đã có.
2. **Đặt cha–con theo vai trò.** Mỗi section có một root. `Background`, `Header` và `Body` có thể là anh em để di chuyển độc lập bên trong section. Mỗi item tự chứa nền, icon, tên, giá trị và hành động của nó. `Label` và `Badge` là con của nút khi chúng đi theo nút. Giữ các đường dẫn hoặc tham chiếu đang được dùng khi áp dụng vào scene hiện hữu.
3. **Cho layout quản lý phần lặp.** Dùng Horizontal/Vertical Layout Group cho hàng hoặc cột, Grid Layout Group cho lưới ô đồng kích thước. Chọn một nơi quản lý chiều rộng và chiều cao của item, bằng kích thước cố định hoặc `LayoutElement` khi parent điều khiển. Dùng anchors cục bộ cho nền phủ, badge góc và title chồng viền. Căn theo phần hình nhìn thấy, kiểm tra khoảng cách và vùng bấm khi dùng spacing âm.
4. **Giữ asset và dữ liệu thành các lớp riêng.** Giữ tỷ lệ icon và hình minh họa bằng Preserve Aspect khi phù hợp. Dùng Image Sliced cho panel cần co giãn nếu sprite có border và nhìn ổn ở kích thước đích. Sắp xếp nền → nội dung → nhãn/badge; ảnh trang trí và nhãn tắt Raycast Target khi chúng chỉ hiển thị. Gắn vùng bấm lên nút hoặc cả thẻ cần chọn.
5. **Giữ thứ bậc khi thay sprite.** Tìm sprite đúng vai trò trong thư mục của màn trước, rồi tìm sprite dùng chung. Nếu thiếu, ghép nền + icon + TMP hoặc dùng hình thay thế cùng vai trò và ghi lại phần chênh. Ưu tiên đúng khối, trạng thái và khả năng đọc trước họa tiết. Giữ chữ và số rời khỏi ảnh tham chiếu để sửa và cập nhật trong Unity.

Cây dưới đây minh họa cách đặt tên cho nội dung mới dựa trên cách chia nhóm của mẫu.

```text
<Page>
  Content
    Section_DailyRewards
      Background
      Header
        Icon
        Title
      Body
        RewardRow
          Reward_Coin
            Background
            Icon
            Name
            Amount
            Button_Claim
              Label
              Badge
```

Các sprite đã xác nhận từ scene gồm `Dot_1/nen-nut-xanh.png`, `Dot_4/Cua_hang/Tien_te/o-goi-ngoc-ngang.png`, và `thanh-go-phan-muc.png`, `bien-phan-muc-go.png`, `nut-gia-vang.png` trong `Dot-07-Tung-man/03-Cua-hang-Tien-te`. Mẫu còn dùng `o-ruong-thuong.png` từ nhóm Phó bản Tháp làm nền thẻ quà. Đây là ví dụ có thể tái sử dụng sprite theo hình dáng và vai trò ngay cả khi thư mục gốc thuộc màn khác. [Kho sprite AssetHome](../../Assets/Project/Sprite/AssetHome)

## 3. Chuyển quy tắc sang các ảnh đính kèm

| Page tham chiếu | Cách chia nội dung và điểm cần đối chiếu |
| --- | --- |
| Trang chủ | Cột lối tắt hai bên, Capy và rương ở trung tâm, panel chương ở dưới gồm tiến độ, mốc thưởng và Xuất phát. Dùng ảnh Unity để xem cách lắp sprite hiện có và `start-main` để đối chiếu tỷ lệ các cụm. |
| Gói Tân Thủ | Lớp tối và panel popup, tiêu đề/nút đóng, hình gói, hàng ba phần thưởng theo ảnh đính kèm, thời gian và nút giá. Nền tối và panel cần được kiểm tra thao tác bấm khi triển khai. |
| Gacha | Cụm vòng quay lớn bên trái, cam kết và tỷ lệ bên phải, hàng thưởng nổi bật rồi hai nút dưới. Dựng vòng, kim, bảng và thẻ thành các cụm độc lập. Dự án có `GachaWheel_Base`, `GachaWheel_Pointer`, `panel-thuong-noi-bat` và `nut-quay-gacha` để thử ghép. |
| Nhân vật | Minh họa và tên bên trái, cấp/chỉ số/nút bên phải, banner sự kiện bên dưới theo ảnh đính kèm. Dùng cùng mẫu dòng cho bốn chỉ số. |
| Trang phục | Khung thử đồ nổi bật, tên và hàng sao, panel chi tiết với sao hiện tại → sao đích, nguyên liệu và nút. Kiểm tra icon sao đủ/rỗng có cùng khung. |
| Mua Pet | Lưới 4 × 2, mỗi ô cùng kích thước; panel chi tiết bên dưới chia hình pet và kỹ năng/chỉ số/nút. Viền chọn và màu phẩm cấp có nhiệm vụ riêng. |
| Vườn Pet | Hàng ba slot với trạng thái có pet, trống và khóa; vùng minh họa khu vườn; panel phía dưới gồm pet chọn, chỉ số và hàng dự bị. |
| Đá Kỹ Năng | Hàng năm hệ, bệ đá làm điểm nhấn, bốn hàng kỹ năng. Mỗi hàng chứa icon, tên, mô tả, cấp và nút hoặc nhãn khóa. |
| Tháp | Hàng năm lựa chọn, tháp/tầng đang chọn, boss và hiệu ứng, phần thưởng rồi nút thách đấu. Giữ boss là hình lớn nhất trong panel. |
| Đấu Trường | Thẻ hạng/điểm, ba dòng đối thủ cùng mẫu, khối boss riêng có hình, thanh máu và hành động. |
| Nhiệm vụ | Bộ lọc C/B/A/S trong nội dung, danh sách thẻ với mục tiêu, tiến độ và thưởng hoặc Nhận. Giữ phần thưởng và nút nhận chung một cột. |
| Xếp hạng | Bộ chọn khu vực, cụm bục 2–1–3, bảng ba cột và thẻ hạng cá nhân. Khi cần cuộn, giữ thẻ cá nhân ngoài viewport của bảng. |

Nguồn bố cục là từng ảnh đính kèm. Ảnh dựng trong Unity cho biết cách ghép asset hiện có. Tên màn và dữ liệu lấy theo dự án hoặc nội dung đã chốt. Khi các nguồn khác nhau, ghi rõ trong bảng duyệt theo màn. [Ảnh tham chiếu](HomeScene) · [Sprite Gacha](../../Assets/Project/Sprite/AssetHome/Dot-07-Tung-man/04-Cua-hang-Gacha)

## 4. Kế hoạch triển khai sau báo cáo

1. **Dùng Gacha làm page thử đầu tiên.** Cùng nhóm Shop nên dễ đối chiếu với mẫu. Chốt các khối chính theo ảnh, rà sprite đã import cho từng khối, lắp vòng quay, bảng phụ, thẻ thưởng và nút. Ghi lại các sprite thay thế ngay trên bảng đối chiếu.
2. **Duyệt hai dạng page trước khi nhân rộng.** Dùng Gacha để kiểm tra bố cục có minh họa lớn và Nhiệm vụ để kiểm tra danh sách lặp. Chốt font, vai trò màu, lề và cách chia object. Sau đó áp dụng cho Phó bản, Thành tích, Nâng cấp, Trang chủ và popup theo bảng trên.
3. **Duyệt bằng Game View.** Chụp riêng phần nội dung ở 9:16 và một khổ dọc dài như 9:19,5. Kiểm tra tiêu đề có dấu, tên dài, số lớn, biên trên/dưới, icon đúng tỷ lệ, các hàng thẳng cột và action còn chạm được. Thử trạng thái chọn, khóa hoặc nhận nếu page đã có hành vi tương ứng. So ảnh theo thứ tự khối → tỷ lệ → chữ → sprite và ghi chỗ chênh còn lại theo từng màn.

## 5. Quy trình xử lý sau test và kiểm tra hồi quy

### 5.1. Chốt trạng thái trước khi sửa

1. Ghi page, trạng thái mở mặc định, đường thao tác từ UI thật, dữ liệu cần để tái hiện, kích thước Game View, kết quả mong đợi và kết quả thực tế. Kèm ảnh hoặc log đúng thời điểm phát sinh. Đánh dấu rõ phần nào dùng dữ liệu mẫu.
2. Xác định bản gốc để đối chiếu. Nếu scene trên đĩa khác bản Editor đang mở hoặc Editor có thay đổi chưa lưu, xác định bản nào chứa thay đổi cần giữ trước khi ghi đè, lưu hoặc tải lại. Kiểm tra diff của nhánh cần sửa và lưu mốc có thể khôi phục phần thay đổi của lượt đó.
3. Xếp ưu tiên theo tác động. Lỗi chặn thao tác, mở sai page, bấm xuyên popup hoặc thay đổi dữ liệu ngoài dự kiến cần xử lý trước. Lỗi chữ tràn, thiếu trạng thái và chênh lệch hình ảnh được ghi riêng để chọn cách kiểm tra tương ứng.

### 5.2. Sửa theo nguyên nhân và giới hạn phạm vi

| Dấu hiệu sau test | Kiểm tra trước khi sửa | Kiểm tra lại sau khi sửa |
| --- | --- | --- |
| Chữ tràn, cắt dấu hoặc chạm icon | Kiểm tra khung TMP, cỡ chữ, xuống dòng, sprite có viền trong suốt và RectTransform tại khổ lỗi. | Dùng nhãn dài, số lớn và chữ có dấu ở 9:16 và 9:19,5. Nếu chỉnh font hoặc material dùng chung, rà thêm các page dùng cùng asset. |
| Hàng lệch hoặc panel đè lên nút | Xác định Layout Group hay RectTransform đang quyết định kích thước. Kiểm tra phần tử nào cùng chịu tác động từ parent, mask hoặc prefab. | So ảnh trước/sau ở hai khổ, kiểm tra item đầu và cuối, vùng cuộn nếu có và thao tác bấm nút bên cạnh. |
| Nút không bấm được hoặc popup bấm xuyên | Kiểm tra Graphic Raycaster, Raycast Target, CanvasGroup, thứ tự lớp, Button và đích OnClick. | Bấm cả icon lẫn nhãn từ Game View, xác nhận mở đúng panel, đóng được, mất tương tác nền khi popup hiện và lấy lại tương tác khi đóng. |
| Chọn thẻ nhưng viền hoặc nội dung sai | Kiểm tra đích OnClick, trạng thái các object đang bật, dữ liệu của item và logic dùng chung. | Chọn A → B → A, rời page rồi quay lại, xác nhận viền, nội dung và hành động khớp với item đang chọn. |
| Editor timeout hoặc reload khi đang ghi | Kiểm tra trạng thái công việc, scene và diff để biết thay đổi đã được áp dụng đến đâu. | Xác nhận kết quả trên đúng bản scene trước khi thử lại. Ghi `Chưa xác minh` nếu chưa lấy được bằng chứng. |

- Khoanh đường dẫn object cần sửa và các phụ thuộc trực tiếp, gồm prefab, script, sprite, font, popup và Button. Với lỗi chỉ xuất hiện ở một page, thử chỉnh tại object của page trước. Nếu nguyên nhân nằm ở thành phần dùng chung, liệt kê các nơi sử dụng để mở rộng phạm vi kiểm tra trước khi sửa.
- Mỗi lượt sửa xử lý một nguyên nhân hoặc một nhóm lỗi có cùng nguyên nhân. Đọc diff sau lượt sửa để phát hiện thay đổi ngoài dự kiến, đặc biệt là reference, OnClick, trạng thái mặc định và hierarchy. HomeHUD và thanh chuyển page dùng để đi qua luồng kiểm tra, còn phần sửa nội dung giới hạn trong nhánh đã giao.
- Nếu phát sinh lỗi mới, ghi lại thao tác và xác định nó đã có ở bản gốc hay xuất hiện sau lượt sửa. Khi lỗi mới do bản sửa gây ra và nguyên nhân chưa rõ, khôi phục phần thay đổi của lượt sửa đó từ mốc đã lưu, giữ các chỉnh sửa khác, rồi tái hiện lại trước khi thử hướng tiếp theo.

### 5.3. Kiểm tra hồi quy và chốt kết quả

Chạy lại ca lỗi gốc trước, sau đó kiểm tra các luồng dùng chung mà bản sửa có thể ảnh hưởng. Kết quả mong đợi cần quan sát được, ví dụ bấm thẻ B thì chỉ viền B sáng, chi tiết đổi sang B và nút hành động hiển thị đúng giá của B.

| Vùng vừa sửa | Kiểm tra tối thiểu |
| --- | --- |
| Shop · Gacha | Đi từ Shop vào Gacha, mở và đóng popup tỷ lệ, quay về Tiền tệ rồi vào lại Gacha. Rà bảng tỷ lệ và nút ở cả hai khổ. |
| Upgrade · Nhân vật / Trang phục | Vào đúng page bằng tab hiện có, bấm mũi tên qua lại nếu đã nối, kiểm tra hình, tên và panel đi kèm. Đổi sang page bên cạnh rồi quay lại. |
| Upgrade · Mua Pet / Vườn Pet | Chọn hai pet khác nhau, đối chiếu viền và panel. Mở và đóng popup đổi pet từ slot trống, kiểm tra luồng chọn dự bị nếu đã nối và rà slot khóa. |
| Upgrade · Đá Kỹ Năng | Chuyển Mộc → một hệ khác → Mộc. Xác nhận đúng đá, tên, trạng thái được chọn và danh sách kỹ năng tương ứng. |
| Tài nguyên hoặc logic dùng chung | Kiểm tra từng nhóm page bị tác động trực tiếp, gồm một trạng thái bình thường và một trạng thái biên phù hợp, như tên dài, item khóa hoặc popup mở. |

Ghi kết quả theo mẫu ngắn này sau mỗi lượt sửa.

```text
Page / object | Tỷ lệ màn hình | Trạng thái đầu
Thao tác | Mong đợi | Thực tế trước/sau
Nguyên nhân đã xác nhận | Phạm vi sửa | Ca hồi quy đã chạy
Bằng chứng | Đạt / Chưa đạt / Chưa xác minh
```

Chốt **Đạt** khi ca lỗi gốc và các ca hồi quy liên quan đều đạt, diff đúng phạm vi và không có lỗi Console mới liên quan trong lúc chạy. Ảnh dựng từ dữ liệu scene hỗ trợ duyệt bố cục. Game View xác nhận hiển thị thực tế, còn thao tác trong Play Mode xác nhận đường bấm và trạng thái. Với phần chưa chạy được, ghi rõ bằng chứng đã có và ca nào còn thiếu. [Quy trình xác minh runtime của Unity Skills](../../.agents/skills/unity-skills/references/protocol-runtime-verification.md)
