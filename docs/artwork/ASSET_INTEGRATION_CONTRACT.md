# Hợp đồng tích hợp artwork · GBA_ART_01

## Bằng chứng hiện có

Unity 6000.3.28f1, Android Production 2.0.0 (11). SHA-256 AAB và commit nằm trong THEME_ASSET_MANIFEST.json. Chỉ đọc bản export đã có. Không chạy lại Unity. 241 PNG và 19 PSD dưới Assets trùng từng byte với bản staging R11, bao gồm từng .meta. 194 đường dẫn có trong danh sách Used Assets của export.log. 104 có entry GUID trong base/assets/bin/Data, 90 khớp Texture2D trong sharedassets theo tên và phân giải khi trùng tên. 189 có đối tượng Sprite đọc được. Năm texture còn lại thuộc hiệu ứng và TMP. 66 tệp ngoài danh sách được giữ làm đối chiếu. Tài nguyên hệ thống Unity, font raster sinh trong bộ nhớ và hiệu ứng dựng bằng code không tính thành bản vẽ nguồn.

Phạm vi xác minh là ảnh nguồn, reference, dữ liệu đóng gói và ảnh chụp đã lưu. Asset nằm trong Resources có thể được đóng gói ngay cả khi chưa vẽ lên màn hình. Không suy ra tần suất xuất hiện. Không có ảnh thực thi R11. Các ảnh R10 là từ máy ảo trước thay đổi AD_ID. Không dùng ảnh R01 làm bằng chứng R11.

## Theme Architecture hiện có

Chưa tìm thấy ThemeManager, catalog chuyển mùa hay tài liệu Theme Architecture độc lập trên nhánh này. Luồng đã xác minh như sau.

- Assets/SweetHalloween/Scripts/GUI/VillageScreen.cs, Install và Start gắn giao diện lên Canvas của menu, map và game. Yêu cầu shooter_pumpkin, button_primary_orange và logo_ghost_bubble ở menu. Không đổi tên hoặc đổi GUID. Layout và ScaleArt căn vùng an toàn. Picture tạo Image, Face lấy prefab. TMP dựng chữ từ Village/BeVietnamPro-ExtraBold. Màu RGB chuẩn hóa Gold (1,.78,.24), Mint (.29,.95,.77), Cream (1,.95,.84).
- VillageArt.cs dùng tên không đuôi, cache Sprite đến khi ReleaseSceneArt. Special và các key V04 được liệt kê trong Load dùng GlossyV04. Còn lại dùng GlossyV02. Không tự dò phiên bản cao nhất. Bubble ánh xạ centerball sang Boo. VillageHud.cs đặt cốc, súng, thanh trạng thái, slot và kết quả. Bubbles/creatorBall.cs dùng anchor_rail, Bug.cs dùng bonus_creature_blue.
- Editor/GlossySetup.cs và GUID nhị phân trong Resources/GlossyControls xác nhận Primary, Secondary, Capsule, Tile, Round, Ribbon, Parchment liên kết V02. Xem controls trong JSON để tra ID. Label dùng TMP, Glyph là ảnh phủ không nhận raycast. VillageScreen.Glyph tìm GlossyV03/glyph_{id}_{normal|disabled}. Có 17 cặp tệp, không suy ra mọi cặp đều được gọi. Nút còn có tint riêng. Tile khóa và hiện hành được thay sprite V04 khi chạy.
- Không có .spriteatlas hoặc .spriteatlasv2 dưới Assets. Không nhầm sprite sheet nhiều lát với Unity Sprite Atlas. Editor/VillageImport.cs kiểm tra manifest và hash. Nếu thay nội dung cần cập nhật manifest nguồn và kiểm tra importer trong nhánh tích hợp tương lai.

## Khung hình và thông số thật

| Thành phần | Ràng buộc hiện tại |
|---|---|
| Root | Khởi tạo 800×1280 đơn vị Canvas. Layout đặt rộng 800, cao safe.height / canvas.scaleFactor, dịch tâm theo safe.center. Background phủ kín rồi cắt hai bên hoặc trên dưới. |
| Menu | Band theo tỷ lệ từ đỉnh. Shop .068, logo .306 rộng 742 trước ScaleArt, Play .648 kích thước 520×170, Modes/Resume .773, Settings/Collection .893. Không gắn chữ vào mặt nút. |
| HUD | Pause x=337 rộng 102, thông tin x=224 rộng 96 theo parent. Hai slot 189×108, icon rộng 93. Cốc rộng 153. Điểm và số lượng là nhãn động. Không gộp cốc với nền. |
| Victory | VillageHud.Victory dùng dialog 792×1240, Parchment 795×643 tại (0,-89), Boo rộng 348 tại y=457, Ribbon 668×291 tại y=119. Ba medal rời. Panel dọc trong brief là đề xuất thay thế, cần adapter. |
| Bóng thường | 416×416, pivot giữa, 560 PPU. Vùng có alpha rộng 367–370 px. Guard của VillageImport yêu cầu đường kính hiển thị 0.65–0.67 đơn vị. Đừng trim khoảng trong suốt. |
| Boo, súng và phép | Boo 448×448 ở 590 PPU, súng 448×448 ở 100 PPU, sáu phép 512×512 ở 100 PPU. Giữ canvas kể cả khi silhouette bất đối xứng. |
| Slicing | Primary, Secondary, Capsule và nút xanh dự phòng đặt L/B/R/T = 90/0/90/0 px. Face chỉ bật Sliced nếu border trái dương và tỷ lệ đích rộng hơn gốc. Không tự đặt border cho panel hoặc ribbon. |
| Nền và logo | Nền 941×1672, logo 1289×1036. Mảng texture ghi format đọc từ AAB. ASTC_RGB_4x4 là tên enum decoder cho ASTC 4×4, đối chiếu alpha trên nguồn. Không suy alpha từ tên enum. |

## Đọc dữ liệu

- id là semantic ID bàn giao đề xuất. resource là đường dẫn tương đối thực của bộ Glossy. path và guid là khóa truy vết. sourceSha256 áp dụng tệp gốc, referenceSha256 áp dụng PNG bàn giao. bbox là [trái,trên,phải,dưới] pixel alpha khác 0 từ phía trên trái, cạnh cuối loại trừ. alphaRange là min/max 0–255.
- import là metadata Unity gốc. Metadata/{guid}.json giữ TextureImporter. android là dòng Android, chỉ ưu tiên khi overridden bật. texture là các bộ [tên, rộng, cao, format thực, số mip]. sprites chứa pivot chuẩn hóa, PPU, border L/B/R/T và rect pixel gốc dưới trái đọc từ player. fileID ở đây là path ID trong tệp build, không dùng thay ID editor. sourceSlices giữ 86 lát khai báo kèm alignment. Dùng pivot đã giải theo alignment, không lấy pivot thô của lát Center làm Custom. Rỗng hoặc null nghĩa là không có bằng chứng hoặc không áp dụng.
- staticReferences là các liên kết GUID trực tiếp trong prefab, scene, material, animation, controller hoặc asset. literalHits là vị trí chuỗi trong source, có cả kiểm tra và khai báo. route là phân loại từ resolver và tìm key, không phải trace runtime. Các cột classic/halloween/lunar là kế hoạch dùng chung, không phải cấu hình đã phát hành. Kích thước proposed_master_px là kích thước nguồn mới đề xuất, không phải kích thước import.

## Kiến trúc đề xuất cho Design Agent

Đóng gói theo thư mục master, classic, halloween, lunar. Mỗi file có ID trên ma trận, layer và trạng thái tách riêng. Đề xuất override theo slot của theme được chọn, sau đó Classic, sau đó asset tương thích. Master Brand quản lý wordmark, icon, Boo và form ngôn ngữ chung. Không đổi tên tệp cũ. Không đổi semantic màu hay hitbox. Nếu thiếu override vẫn dùng asset đã có. Không đăng ký theme mới trong R11.

Đề xuất tách atlas theo nhóm UI dùng chung, HUD và theme, chừa 4 px extrusion. Nền lớn đứng riêng. Giữ sRGB, alpha thẳng, không matte đen. Nguồn gấp đôi phải xuất bản game về kích thước gốc trước khi áp PPU và border cũ. Dùng canvas vuông, dọc 9:16 và 9:20, gập ngoài 10:16 và ngang 4:3 để duyệt crop. Giữ key art từng lớp, không tải đồng thời ba mùa. Chỉ tích hợp sau khi đối chiếu alpha, nén Android, layout, trạng thái và nguồn quyền.
