# Bàn giao SoundHop · 16/12/2026

## Đọc trước khi tiếp tục

Mục tiêu của chủ dự án là nghe âm thanh PC không có Bluetooth qua tai nghe ghép với iPhone cùng Wi-Fi. Dùng tiếng Việt, ưu tiên chạy ngay, hạn chế bước cấu hình. Đọc AGENTS.md, README.md, docs/DECISIONS.md và git log -8. Không phụ thuộc vào lịch sử chat. Nếu thông tin này cũ hơn commit mới, kiểm tra mã và cập nhật sau khi thử lại.

## Hiện trạng 1.0.0

- Nhánh main. Ứng dụng Windows x64 viết bằng C# .NET 10 WPF. Kestrel phục vụ trang HTML/CSS/JS nhúng. Không có package NuGet bên thứ ba, không dùng các tệp LoopPair nằm ngoài repo.
- Có nút phát và dừng, chọn nguồn, chọn IPv4, mức tín hiệu, chế độ âm thử trái/phải, mã QR riêng theo phiên, khay hệ thống, hướng dẫn ngoại tuyến. Trình duyệt nhận WebSocket PCM 48 kHz 16-bit stereo, chỉnh âm lượng và bộ đệm, hiển thị sóng, kết nối lại sau gián đoạn ngắn.
- Chủ động chọn PCM WebSocket và WPF để chạy trên máy đã có runtime. WebRTC/Opus và WebView2/TypeScript mới là đề xuất trước khi viết, không phải các thành phần của bản này. Một chiều, không có ứng dụng iOS riêng và không hỗ trợ micro từ xa.
- Đã đồng bộ nhánh main với [GitHub SoundHop](https://github.com/dangbinhduongwork-ai/SoundHop). Git trong môi trường giới hạn đọc được repo bằng `git -c http.sslBackend=openssl fetch origin` nhưng không dùng được Windows Credential Manager. Đã xuất bản qua kết nối GitHub được người dùng cấp quyền.
- GitHub có thêm commit khởi tạo .gitattributes. Đã xác minh 13 mốc sau đó có cây tệp trùng khớp từng mốc gốc. Bản gốc 9a8233a và bản trên GitHub 347a487 có cùng mã cây `3dfe64d5117b24228a983fe34ebe3e3c5f9fd5e6`. Nhánh dự phòng `archive/pre-github-9a8233a` chỉ nằm trên máy. Tiếp tục phát triển từ main, không hợp nhất lại lịch sử dự phòng.

## Bản phát hành công khai

- [SoundHop v1.0.0](https://github.com/dangbinhduongwork-ai/SoundHop/releases/tag/v1.0.0) phát hành ngày 16/12/2026 theo giờ Việt Nam. Thẻ v1.0.0 trỏ tới commit `231b3272dd37bc580c4c4460a6f12b2fef02a7b2`.
- Gói [SoundHop-1.0.0-Portable-x64.zip](https://github.com/dangbinhduongwork-ai/SoundHop/releases/download/v1.0.0/SoundHop-1.0.0-Portable-x64.zip) có 83.920.044 byte. SHA-256 `ff3a8da3f19359acd0215454796b6805e98b238743783652b87b10bb03c28bca` khớp với [bản đã kiểm thử](https://github.com/dangbinhduongwork-ai/SoundHop/actions/runs/49605181955). Gói tải nằm trong mục Releases, độc lập với thời hạn lưu trên Actions.
- [Lượt phát hành](https://github.com/dangbinhduongwork-ai/SoundHop/actions/runs/49608701583) dùng quy trình một lần đã được gỡ sau khi xác minh. Các lần push thông thường chỉ kiểm thử và đóng gói. Bản tiếp theo cần tăng phiên bản, kiểm tra tệp ZIP và công bố bằng thẻ mới. Không thay thế tệp đã phát hành.

## Lệnh tái lập

Chạy tại thư mục gốc bằng PowerShell trên Windows x64 với SDK .NET 10. global.json chọn bản 10.0 mới nhất đã cài.

```powershell
git status --short --branch
git log -8 --oneline
git remote -v
git ls-remote --symref origin HEAD refs/heads/main
./scripts/Build.ps1
```

Bộ kiểm thử mở rộng dùng Python 3.11, Playwright cho Python với Chrome cài sẵn, NumPy và OpenCV. Các gói có trên máy dùng để phát triển. Chỉ thêm -Cable trên máy có đúng đầu ra CABLE Input (VB-Audio Virtual Cable) và khi không có cuộc gọi hoặc ứng dụng khác đang lấy tín hiệu từ dây ảo.

```powershell
./scripts/Build.ps1 -Browser -Cable
dotnet tests/bin/Release/net10.0-windows/Checks.dll --devices
```

Bản ZIP nhẹ dùng chung Desktop Runtime 10 và ASP.NET Core Runtime 10 x64. Dùng tham số -Portable trên máy có NuGet để đóng gói cả runtime. GitHub Actions đã [kiểm thử và đóng gói bản Portable](https://github.com/dangbinhduongwork-ai/SoundHop/actions/runs/49604718123) thành công ở commit 347a487. Gói SoundHop-Windows-x64 có ZIP và mã SHA-256. Tệp do Actions lưu có hạn sử dụng. Có thể chạy lại workflow SoundHop Windows để tạo tệp mới. Không dùng tệp out/ để phát hành. Bản ZIP chính thức nằm trong artifacts/. Sau khi giải nén chạy SoundHop.exe --self-test để kiểm tra trên loopback, mã thoát 0 là đạt.

## Bằng chứng kiểm thử tại máy

- Windows 10 x64, SDK 10.0.404, runtimes 10.0.15. Release build sạch, 0 lỗi và 0 cảnh báo.
- Đã kiểm tra địa chỉ riêng, Host, Origin, sai khóa, máy nghe thứ hai, PCM 10 ms, kết nối lại, đổi khóa, xóa QR khi dừng và nhiều lần mở lại cửa sổ phiên.
- OpenCV giải mã đúng QR độc lập và QR sau khi vẽ trên cửa sổ WPF. Ảnh kiểm thử trong out/ chỉ để kiểm tra cục bộ.
- Playwright với Chrome kiểm tra trang ở các chiều rộng 320, 375, 390, 430 và 844 px, hai kênh, âm lượng, bộ đệm, ngắt mạng và kết nối lại, thiếu khóa. Không dùng giả lập này làm bằng chứng Safari thật.
- Đã phát tín hiệu 440 Hz trái, 880 Hz phải qua đầu ra Windows VB-CABLE rồi đo lại từ WASAPI. Thử toàn bộ đường đi ở vòng cuối gồm Windows → WASAPI → Kestrel → trình duyệt → Web Audio trên cùng PC. Biên độ phổ đúng bên cao hơn bên chéo hơn 10 lần. Dữ liệu phát thử không ghi âm ra đĩa. Không đổi thiết bị mặc định.
- Đã giải nén gói Windows, mở đúng EXE bằng --self-test, tạo cửa sổ WPF, kiểm tra hướng dẫn, tải HTML/CSS/JS và nhận gói stereo có tín hiệu qua WebSocket nội bộ.
- Không có iPhone thật trong môi trường điều khiển. Chưa xác nhận tường lửa của phiên người dùng, Wi-Fi giữa hai máy, Bluetooth, độ trễ thực hoặc khóa màn hình.

## Việc kế tiếp theo thứ tự

1. Kiểm tra trạng thái main với origin/main trước khi sửa. Nếu kết nối GitHub ghi thay cho Git trên máy, xác minh nội dung rồi đồng bộ bằng `git merge --ff-only origin/main`. Không force push.
2. Kiểm thử iPhone thật bằng Âm thử rồi chuyển sang đầu ra Windows. Xác nhận QR, trình duyệt Safari, trái/phải, tai nghe, tắt loa bằng CABLE Input, dừng và quét lại. Thử mất Wi-Fi ngắn, đổi ứng dụng, cuộc gọi, khóa và mở màn hình. Ghi phiên bản iOS và kết quả, loại bỏ địa chỉ và token.
3. Đo độ trễ từ video đồng bộ hình và âm. Thử 40, 80 và 160 ms trước khi đổi giao thức. Đánh giá phát nền iOS nếu cần. Không tuyên bố đã giải quyết giới hạn chạy nền bằng trang web.
4. Sau mỗi mốc cập nhật tài liệu, kiểm tra diff, commit và push. Nếu lệnh push gặp lỗi, không xóa commit và không đưa mã QR hay dữ liệu máy vào Git.
