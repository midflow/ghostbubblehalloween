# Khóa tải lên · chỉ thực hiện tại Mac

## Ký Internal bằng Keychain trên Mac của Owner

Chỉ cài một lần trên Mac dùng Apple Silicon với dự án tại `~/Documents/Projects/ghostbubblehalloween`. Dùng khóa upload hiện có và JDK của Unity 6000.3.28f1. Mật khẩu alias phải giống mật khẩu kho. Không tạo lại khóa.

```bash
bash Tools/Signing/install-signer.sh
"$HOME/Library/Application Support/GhostBubble/GhostBubbleSigner" setup
```

Owner nhập mật khẩu trong hộp thoại của tiện ích. Mục Keychain cục bộ `com.midflow.ghostbubble.upload` dành cho alias `ghostbubble`. Không chọn cho phép mọi ứng dụng truy cập. Khi Keychain bị khóa hoặc chương trình thay đổi, macOS có thể yêu cầu xác nhận lại. Nếu cần thu hồi, Owner xóa riêng mục này trong Keychain Access và giữ nguyên JKS.

Với bản đã kiểm tra checksum, chạy trong thư mục dự án, thay R03 bằng thư mục build tương ứng.

```bash
bash Tools/Signing/sign-upload.sh Builds/R03/upload --keychain
```

Chỉ dùng với bản build đã kiểm tra trên máy tin cậy. Tiến trình cùng người dùng có thể gọi tiện ích ký trong thư mục Builds. Không cấp quyền cho runner PR. Script xác minh chứng chỉ upload và không tự tải lên Play. Bỏ đối số cuối để ký thủ công trong Terminal.

## Thiết lập ban đầu và ký thủ công

**Đã tạo ứng dụng, khóa tải lên và ký bản 2.0.0 (1).** Bỏ qua bước tạo và ký lại. Kiểm tra bản sao lưu riêng. Owner tải build/GhostBubble-Upload-Signed.aab lên Thử nghiệm nội bộ. Chỉ dùng chứng chỉ app signing của Play để thiết lập OAuth bản phân phối.

Tại thư mục dự án, chạy trong Terminal. Không bật ghi phiên hoặc gửi mật khẩu, JKS, khóa riêng tư qua chat. Để Terminal tự hỏi mật khẩu. Nếu đã tạo khóa, bỏ qua bước tạo.

```bash
bash Tools/Signing/create-upload-key.sh
```

Script dùng OpenJDK của Unity, tạo ghostbubble-upload.jks loại JKS, RSA 2048, alias ghostbubble, hiệu lực 10000 ngày, trong ~/Documents/SigningKeys/GhostBubble/. Dùng mật khẩu mạnh duy nhất, xác nhận lại. Khi được hỏi mật khẩu riêng cho alias, nhấn Return để dùng chung. Nhập lại mật khẩu khi xuất chứng chỉ. Cảnh báo định dạng JKS có thể xuất hiện. Kiểm tra public_certificate.pem và fingerprints.txt. Nếu lệnh bị ngắt sau khi tạo JKS, không tạo lại. Dùng keytool -exportcert -rfc với alias ghostbubble và kho hiện có, xuất sang tệp mới, đối chiếu bằng openssl x509 -fingerprint. Không đổi khóa tùy ý.

Sao lưu JKS vào hai nơi mã hóa độc lập ngoài Git, giữ mật khẩu trong trình quản lý riêng. Kiểm tra bản sao bằng keytool -list -v, so SHA-256. Chỉ chia sẻ PEM công khai khi Console yêu cầu. Khóa do Google giữ để ký bản cài từ Play khác với khóa tải lên.

Bản Internal trên máy dự án đã có đường dẫn dựng riêng. Chạy lệnh dưới khi đã tạo và sao lưu khóa, xác minh dự án và mã phiên bản chưa thay đổi. Nếu chưa có AAB đã kiểm tra ở vị trí này, chạy lại quy trình CheckPlay.sh --upload trong README trước, thay đối số bằng thư mục upload mà lệnh đó in ra.

```bash
bash Tools/Signing/sign-upload.sh Builds/R01/clean/upload
```

Nhập mật khẩu tại prompt jarsigner. Script kiểm tra đúng manifest, ABI, căn chỉnh ELF, AAB, chữ ký và fingerprint. Chỉ đưa GhostBubble-Upload-Signed.aab trong thư mục upload lên Internal testing sau khi tất cả lệnh thành công. Không dùng APK ký QA làm bản cập nhật cho bản cài từ Play.
