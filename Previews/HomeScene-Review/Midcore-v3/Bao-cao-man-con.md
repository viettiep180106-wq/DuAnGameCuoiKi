# HomeScene · Báo cáo thiết kế màn con

[Mở bản duyệt tương tác](Duyet-man-con.html) · [Ảnh đã xuất](Man-hinh/)

## Vấn đề và bài học

- **Các màn đang giống bảng nổi trên Trang chủ.** Nền làng, bảng tên treo lớn và khoảng trống lặp lại làm Cửa hàng, Nâng cấp, Phó bản và Thành tích thiếu nhận diện riêng. Có màn Phó bản hoặc Thành tích vẫn sáng icon Trang chủ.
- **Capybara Go! phân cấp theo việc người chơi làm.** Ảnh màn thiết bị có cụm truy cập Pet, Skin và các hệ thống khác cạnh nhân vật. Ảnh màn thử thách gom Tháp và Đấu trường thành những lựa chọn có trạng thái riêng. Ảnh nâng thiên phú dùng sân khấu tím chuyên biệt và đặt các lựa chọn nâng cấp ngay bên dưới. Bài học cho HomeScene là ổn định điều hướng và dành phần nền, không gian, thẻ nội dung cho từng nhiệm vụ. [Ảnh màn thiết bị](https://minireview.io/common/uploads/review/screenshot-20241125-135054-capybarago-2523361.jpg) · [Ảnh màn thử thách](https://minireview.io/common/uploads/review/screenshot-20241125-135042-capybarago-2523360.jpg) · [Ảnh màn thiên phú](https://img.gamewith.jp/gamedb/gameimages/12051/babc25452f73b82fe2c17d824a6ec56e.PNG) · [HABBY trên App Store](https://apps.apple.com/us/app/capybara-go/id6596787726)
- **Áp dụng.** Dock chuyển nhóm chính, thanh ngay dưới tiêu đề chuyển màn con và chỉ nhóm Thú cưng có hàng thứ hai. Từng màn có nền riêng và vẫn dùng nét viền, nhân vật, gỗ, giấy da và màu nút của dự án. Các icon HUD và dock lấy từ cùng bộ sprite. Bản duyệt mô phỏng chuyển màn bằng dock và tab. Nút trong ảnh là minh họa.

## 11 ảnh chỉnh sửa

Có 11 tệp đính kèm, nên bộ duyệt bao gồm đủ 11. Trang chủ trong bản tương tác dùng để thử đường quay lại.

Các PNG đã xuất ở khổ 768 × 1376. Thẻ, số liệu và nhãn nhỏ được đối chiếu bằng ảnh gốc. Một số nét và chữ nhỏ có thể khác do ImageGen vẽ lại.

| Nhóm | Màn | Bố cục và nền |
| --- | --- | --- |
| Cửa hàng | [Tiền tệ](Man-hinh/shop-currency.png) | Quầy giao dịch màu hổ phách. Giữ quỹ, ba quà ngày, bốn gói ngọc và ba dòng đổi vàng. |
| Cửa hàng | [Gacha](Man-hinh/shop-gacha.png) | Gian vòng quay vải xanh. Giữ vòng quay cạnh bảng bảo đảm và tỷ lệ, bốn phần thưởng và hai nút quay. |
| Nâng cấp | [Nhân vật](Man-hinh/upgrade-character.png) | Phòng luyện tập. Giữ pháp sư cạnh bảng chỉ số, nút nâng cấp và banner sự kiện cuối màn. |
| Nâng cấp | [Trang phục](Man-hinh/upgrade-costume.png) | Phòng thử đồ tím. Giữ Vịt Hoàng Gia, sao, bốn công cụ và khối nâng cấp. Mở được từ lối tắt trong Cửa hàng. |
| Nâng cấp › Thú cưng | [Mua thú cưng](Man-hinh/upgrade-pet-buy.png) | Nhà thú cưng tông đất nung. Giữ lưới 4 × 2 và thẻ chi tiết Hồ Ly Lửa. |
| Nâng cấp › Thú cưng | [Vườn thú cưng](Man-hinh/upgrade-pet-garden.png) | Bãi nuôi có hàng rào và mép ao. Giữ ba ô xuất chiến, khu thả thú và thẻ đội hình dưới cùng. |
| Nâng cấp | [Đá kỹ năng](Man-hinh/upgrade-skill-stone.png) | Điện phù văn xanh đá. Giữ năm hệ, bệ đá Mộc và bốn dòng kỹ năng. |
| Phó bản | [Tháp Ngũ Hành](Man-hinh/dungeon-tower.png) | Phế tích đá lam. Giữ năm tháp, Mộc 35F, boss, điều kiện, ba rương và nút thách đấu. |
| Phó bản | [Đấu trường](Man-hinh/dungeon-arena.png) | Đấu trường vòm đá và cờ đỏ. Giữ hạng, ba đối thủ và Boss Thế Giới. |
| Thành tích | [Nhiệm vụ](Man-hinh/achievement-missions.png) | Sảnh hội có bản đồ. Giữ C/B/A/S và ba thẻ nhiệm vụ cùng tiến độ đã có. |
| Thành tích | [Xếp hạng khu vực](Man-hinh/achievement-ranking.png) | Sảnh vinh danh cờ xanh. Giữ vùng chọn, bục ba người, hạng 4–10 và dòng #28. |

<details>
<summary>Prompt ImageGen</summary>

ImageGen tích hợp nhận từng ảnh đính kèm làm ảnh chỉnh sửa. Bản xuất ráp thanh tab và dùng sprite dự án cho HUD và dock.

**Prompt chung**

> Edit the supplied project screenshot into its own full-height subpage within a cozy mobile RPG. The screenshot is the edit target and sole source for the original characters, item artwork, exact data, text and content layout. Make a tightly controlled, locally targeted edit: replace only the exposed outdoors/Home village image with the distinct full-bleed destination background specified below. Move the decorative wooden page title to a slim integrated local header beneath the existing global HUD; remove the wide empty gap around the title and any large enclosing outer board that feels like a modal, preserving each individual cream/wood card and the original interior arrangement. Use saved vertical space as small atmospheric gutters. Keep local navigation compact under header when it is already there. Keep existing HUD and five-slot global dock in original positions. Keep flat hand-inked 2D cartoon style, dark warm outlines, cell shadows, rounded silhouettes, gold amber buttons, warm cream card materials, all character/item forms and existing labels and numbers. Keep original Vietnamese copy letter-for-letter wherever possible and avoid inventing new items or UI. Full portrait screenshot approximately 9:16. Environment should be readable through margins and around the hero and in the local header zone, with low contrast under text and controls. Never overwrite data to fill space. No logos.

| Tệp | Destination và Background | Preserve in particular |
| --- | --- | --- |
| `achievement-missions.png` | Adventure guild quest hall. warm pine guild interior, pinned maps, muted warm olive plaster, soft window light. | C/B/A/S, exactly the three existing missions, their progress, rewards and claim state. |
| `achievement-ranking.png` | Regional champions gallery. stone gallery with navy/teal banners and warm gold lighting around its existing podium. | region selector, same three podium characters, ranks 4 through 10, pinned #28. |
| `dungeon-arena.png` | Arena coliseum. muted sunset ochre arena arches and plum banners behind opaque cards. | Gold II score panel, the exact three opponent cards, existing boss section, HP and controls. |
| `dungeon-tower.png` | Elemental tower entrance. cool blue-gray stone ruins with ivy, subdued carved pillars. | all five elemental tower illustrations in a single row, wood 35F selection, existing boss and condition, 3 chest rewards and challenge action. |
| `shop-currency.png` | Merchant trading counter. warm wooden indoor shop, amber-brown shelves, rust awning accent at the top edge only. | existing starter offer, 3 daily rewards, all four gem packs, and all 3 gold-exchange rows at original prices. |
| `shop-gacha.png` | Prize-wheel pavilion. deep teal canvas tent interior, subtle warm amber lantern light and muted vertical cloth stripes. | existing wheel left, guarantee and odds right, four preview rewards, two original actions. Preserve each percentage as shown. |
| `upgrade-character.png` | Character training room. warm timber training lodge, straw mat and a hint of practice targets with low contrast. | wizard capy on left with both arrows, stats and level panel on right, green upgrade button and original event banner across bottom. |
| `upgrade-costume.png` | Costume wardrobe. lavender drapery, walnut rails and softly lit fitting room stage. | same Royal Duck Capy on plinth with both arrows, 3 of 5 stars, row of 4 actions and lower purple upgrade card. |
| `upgrade-pet-buy.png` | Pet adoption lodge. muted warm terracotta wood interiors with soft olive decorative accents. | all 8 exact pet portraits in a 4 by 2 grid, preserve rarity colors, and original Fox detail with its ability, +340 and purchase action. |
| `upgrade-pet-garden.png` | Pet garden paddock. enclosed lush meadow, low wooden paddock fence, turquoise pond edge and warm greenery; no sandy Home village road. | three slots with exact states, all original roaming pets, existing dragon detail/action and six reserve slots. |
| `upgrade-skill-stone.png` | Rune sanctuary. deep blue-green stone sanctuary, original wood rune plinth, restrained moss and teal highlights. | all five existing element chips, central wood stone and existing four skill rows with their current states. |

</details>

