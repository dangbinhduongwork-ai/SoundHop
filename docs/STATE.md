# Bàn giao SoundHop · 15/12/2026

## Đọc trước khi tiếp tục

Mục tiêu của chủ dự án là nghe âm thanh PC không có Bluetooth qua tai nghe ghép với iPhone cùng Wi-Fi. Dùng tiếng Việt, ưu tiên chạy ngay, hạn chế bước cấu hình. Đọc AGENTS.md, README.md, docs/DECISIONS.md và git log -8. Không phụ thuộc vào lịch sử chat. Nếu thông tin này cũ hơn commit mới, kiểm tra mã và cập nhật sau khi thử lại.

## Hiện trạng 1.0.0

- Nhánh main. Ứng dụng Windows x64 viết bằng C# .NET 10 WPF. Kestrel phục vụ trang HTML/CSS/JS nhúng. Không có package NuGet bên thứ ba, không dùng các tệp LoopPair nằm ngoài repo.
- Có nút phát và dừng, chọn nguồn, chọn IPv4, mức tín hiệu, chế độ âm thử trái/phải, mã QR riêng theo phiên, khay hệ thống, hướng dẫn ngoại tuyến. Trình duyệt nhận WebSocket PCM 48 kHz 16-bit stereo, chỉnh âm lượng và bộ đệm, hiển thị sóng, kết nối lại sau gián đoạn ngắn.
- Chủ động chọn PCM WebSocket và WPF để chạy trên máy đã có runtime. WebRTC/Opus và WebView2/TypeScript mới là đề xuất trước khi viết, không phải các thành phần của bản này. Một chiều, không có ứng dụng iOS riêng và không hỗ trợ micro từ xa.
- Repo cục bộ được tạo trong thư mục SoundHop riêng. origin dự kiến là https://github.com/dangbinhduongwork-ai/SoundHop.git. Trong phiên tạo dự án, git clone, ls-remote và push qua cổng 443 bị chặn. Mở Git GUI hết thời gian chờ. Không giả định repo từ xa rỗng hoặc đã nhận commit. Lần sau kiểm tra ngay.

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

Bản ZIP nhẹ dùng chung Desktop Runtime 10 và ASP.NET Core Runtime 10 x64. Dùng tham số -Portable trên máy có NuGet để đóng gói cả runtime. Chế độ Portable và workflow GitHub chưa chạy trong môi trường này. Không dùng tệp out/ để phát hành. Bản ZIP chính thức nằm trong artifacts/. Sau khi giải nén chạy SoundHop.exe --self-test để kiểm tra trên loopback, mã thoát 0 là đạt.

## Bằng chứng kiểm thử tại máy

- Windows 10 x64, SDK 10.0.404, runtimes 10.0.15. Release build sạch, 0 lỗi và 0 cảnh báo.
- Đã kiểm tra địa chỉ riêng, Host, Origin, sai khóa, máy nghe thứ hai, PCM 10 ms, kết nối lại, đổi khóa, xóa QR khi dừng và nhiều lần mở lại cửa sổ phiên.
- OpenCV giải mã đúng QR độc lập và QR sau khi vẽ trên cửa sổ WPF. Ảnh kiểm thử trong out/ chỉ để kiểm tra cục bộ.
- Playwright với Chrome kiểm tra trang ở các chiều rộng 320, 375, 390, 430 và 844 px, hai kênh, âm lượng, bộ đệm, ngắt mạng và kết nối lại, thiếu khóa. Không dùng giả lập này làm bằng chứng Safari thật.
- Đã phát tín hiệu 440 Hz trái, 880 Hz phải qua đầu ra Windows VB-CABLE rồi đo lại từ WASAPI. Thử toàn bộ đường đi ở vòng cuối gồm Windows → WASAPI → Kestrel → trình duyệt → Web Audio trên cùng PC. Biên độ phổ đúng bên cao hơn bên chéo hơn 10 lần. Dữ liệu phát thử không ghi âm ra đĩa. Không đổi thiết bị mặc định.
- Đã giải nén gói Windows, mở đúng EXE bằng --self-test, tạo cửa sổ WPF, kiểm tra hướng dẫn, tải HTML/CSS/JS và nhận gói stereo có tín hiệu qua WebSocket nội bộ.
- Không có iPhone thật trong môi trường điều khiển. Chưa xác nhận tường lửa của phiên người dùng, Wi-Fi giữa hai máy, Bluetooth, độ trễ thực hoặc khóa màn hình.

## Việc kế tiếp theo thứ tự

1. Đối chiếu lịch sử Git từ xa. Nếu trống hoặc có thể fast-forward, đẩy main rồi so sánh git rev-parse HEAD với git ls-remote origin refs/heads/main. Nếu lịch sử khác, fetch, đọc nội dung và hợp nhất có kiểm tra. Không force push. Kiểm tra workflow Windows.
2. Kiểm thử iPhone thật bằng Âm thử rồi chuyển sang đầu ra Windows. Xác nhận QR, trình duyệt Safari, trái/phải, tai nghe, tắt loa bằng CABLE Input, dừng và quét lại. Thử mất Wi-Fi ngắn, đổi ứng dụng, cuộc gọi, khóa và mở màn hình. Ghi phiên bản iOS và kết quả, loại bỏ địa chỉ và token.
3. Đo độ trễ từ video đồng bộ hình và âm. Thử 40, 80 và 160 ms trước khi đổi giao thức. Đánh giá phát nền iOS nếu cần. Không tuyên bố đã giải quyết giới hạn chạy nền bằng trang web.
4. Sau mỗi mốc cập nhật tài liệu, kiểm tra diff, commit và push. Nếu lệnh push gặp lỗi, không xóa commit và không đưa mã QR hay dữ liệu máy vào Git.
