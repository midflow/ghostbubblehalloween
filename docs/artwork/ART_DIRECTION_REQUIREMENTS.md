# Ghost Bubble Adventure · GBA_ART_01

## Bắt đầu trong 5 phút

Đây là game puzzle Android miễn phí. Người chơi dùng súng bí ngô, đổi bóng, ngắm trực tiếp hoặc dội tường, phá cụm cùng màu và giải cứu ma. Bóng, đường ngắm, số lượt và nguy hiểm phải đọc được trước cảnh trang trí. Tên cửa hàng là **Ghost Bubble Adventure**. Không lấy chữ Halloween trên logo cũ làm tên chính.

1. Trong ZIP mở ContactSheets/Core-01.jpg và Core-02.jpg, sau đó Screens-01 đến 03 và Brand-01 đến 02. Inventory dùng số sheetIndex trong manifest. Tất cả đường dẫn ảnh tính từ gốc ZIP.
2. Xem References/Layout/approved_4_screen_concept.png để hiểu vật liệu và ánh sáng. Dùng References/Screens/R10 cho bố cục thật. R01 chỉ bổ sung góc nhìn lịch sử của map, shop, cài đặt, bộ sưu tập và pause. Không dùng concept làm UI. Victory trong concept là tham khảo, chưa có ảnh chụp xác nhận Victory R11.
3. Lọc ASSET_PRODUCTION_MATRIX.csv theo P0, sau đó P1. Đọc ASSET_INTEGRATION_CONTRACT.md trước khi vẽ. Các mục NEW là brief đề xuất, chưa có ảnh thành phẩm. KEEP giữ nhận diện và hình học hiện tại. KEEP_COMPAT bảo toàn liên kết cũ. REWORK cần bản thay thế riêng. REFERENCE chỉ dùng đối chiếu. Không xóa asset dựa trên bảng này.
4. Thư mục Artwork/SweetHalloween/Resources chứa V02, V03 và V04 dưới tên GlossyVxx. Dùng đúng phiên bản chỉ định. PNG trong gói là bản pixel tham chiếu đã bỏ metadata tệp. PSD có ảnh composite .psd.png, không có lớp gốc. Font trong Typography đi kèm OFL. Chỉ dùng nội bộ, không tái phân phối thư viện này.

## Hiện trạng đã kiểm tra

- Launcher Android R11 là bí ngô, có đủ các mật độ ở References/Launcher. File cửa hàng 512 ở References/Store là Boo. Feature graphic lưu trữ và logo menu còn chữ Halloween. File cửa hàng là nguồn bàn giao R01, chưa xác nhận đây chính là file đang hiển thị trên Play. Không thay icon đang phát hành.
- Boo chuẩn là GlossyV02/character_boo_happy.png. Giữ mắt bầu, má hồng, thân ma trắng tím, miệng cười, mũ phù thủy và nơ cam. V04 có candidate khác, không lấy nhầm. Shooter cũng thuộc V02. Giữ vòm miệng súng, tâm xoay và khoảng trống đặt đạn.
- Năm bóng V02 theo cặp xanh lam–trăng, xanh lá–lá, đỏ–tim, tím–sao, vàng–mặt trời. Giữ cặp biểu tượng và màu giữa mọi theme. Sáu phép dùng V04 gồm bí ngô nổ, tên lửa, sét, cầu vồng, ma và lửa. Giữ Rocket nằm ngang. Không phóng thân Rocket cho kín khung. Cốc, ray, sinh vật thưởng và hai nền là V04.
- Chất liệu bóng trong, màu bão hòa, viền tím lạnh, nguồn sáng chính ấm trên trái. Giữ tương phản ở cạnh bóng, giảm đốm sáng giữa sân. Nút chính cam, phụ tím, điểm nhấn vàng. Glyph phủ riêng, chữ và số do game dựng. Không vẽ lại phong cách phẳng. Không biến nền thành ảnh chụp màn hình.

## Phân phối công việc đề xuất

| Bộ | Mục tiêu và khác biệt | Tránh |
|---|---|---|
| Master Brand | Wordmark Ghost Bubble Adventure tách chữ, Boo và phụ kiện. Đề xuất Boo ôm viên ngọc cho icon thống nhất, thử cạnh launcher bí ngô hiện tại ở 48 px. Cung cấp icon nền, tiền cảnh, bản vuông và feature graphic tách lớp. Giữ nhận diện ngay khi tháo mọi đạo cụ mùa. | Chữ nhỏ trên icon, gắn cố định tên sự kiện, thay mặt Boo |
| Classic Adventure | Nền mặc định quanh năm. Thung lũng xanh chàm, vườn trăng, đồng ấm, lối mòn dẫn qua map. Giữ bí ngô ở súng và cốc làm dấu hiệu quen thuộc. | Tông cam phủ toàn bàn, biểu tượng sự kiện đè đường đi |
| Halloween Festival | Phát triển Pumpkin Village hiện có. Mái nhà cong, sương tím, đèn bí ngô, trăng vàng, ma thân thiện. Dùng nền V04 làm mốc bố cục. Tách huy hiệu Festival khỏi master logo. | Kinh dị máu me, đèn sáng trùng bóng vàng hoặc Flame |
| Lunar New Year | Đêm Tết, đèn lồng đỏ, hoa mai, ngọc bích, đường viền vàng. Phụ kiện Boo tháo được, không che mắt. Nền giữa dịu màu, pháo hoa chỉ ở viền lúc thắng. | Nền đỏ sau bóng tim, chữ trang trí cố định, đồng xu giả dễ nhầm phần thưởng |

Các theme là hướng sản xuất mới. Classic Adventure ở đây chỉ bộ mỹ thuật mặc định, không đổi luật của mode cùng tên. Ba study trong References/Studies là nghiên cứu chương cũ. Không coi chúng là theme đã tích hợp.

## Thứ tự giao và tiêu chí nhận

- P0 tập trung nhận diện, nền menu và gameplay dọc, biến thể rộng và panel Victory. Đề xuất ghép thử mỗi theme trong Menu và HUD trước khi làm hàng loạt. Menu cần hai trạng thái có và không có Resume. HUD thử Boss có máu và giáp, Rescue có Flame và Survival có hàng ép xuống.
- P1 bổ sung map, cốc, ray, súng, phụ kiện, badge, burst và Boo. Mỗi biểu cảm dùng cùng gốc. Giao key pose tách lớp để Unity làm chuyển động. Khi giảm chuyển động, trạng thái vẫn đọc được qua hình và màu.
- Giao nguồn PSD hoặc tương đương có layer và PNG sRGB tách rời. Không upscale ảnh nhỏ để giả nguồn lớn. Với mỗi ID ghi người tạo, nguồn, quyền thương mại, font, phiên bản, kích thước, pivot, vùng cắt, trạng thái và phụ thuộc. Ghi rõ nếu chỉ là thử nghiệm.
- Kiểm tra ở kích thước chơi, cả nền sáng và tối, EN/VI, thang xám, khóa/mở, 0–3 sao, số điểm dài và khung rộng. Ưu tiên khoảng trống cho đường ngắm, HUD, bóng kế và hai mép phản xạ. Không thay vùng chạm, bán kính, điểm neo, kết quả hoặc dữ liệu.
