# SoundHop

Nghe âm thanh từ PC Windows bằng tai nghe Bluetooth đang ghép đôi với iPhone. Dùng chung mạng nội bộ. PC không cần Bluetooth. Không cần cài ứng dụng lên iPhone.

**[Tải SoundHop 1.0.0 Portable cho Windows x64](https://github.com/dangbinhduongwork-ai/SoundHop/releases/download/v1.0.0/SoundHop-1.0.0-Portable-x64.zip)** · [Ghi chú phát hành](https://github.com/dangbinhduongwork-ai/SoundHop/releases/tag/v1.0.0) · [SHA-256](https://github.com/dangbinhduongwork-ai/SoundHop/releases/download/v1.0.0/SoundHop-1.0.0-Portable-x64.zip.sha256)

## Dùng ngay

1. Giải nén toàn bộ ZIP. Mở **SoundHop.exe**. Bản Portable đã kèm .NET 10. Chỉ bản nhẹ mới cần cài .NET Desktop Runtime 10 và ASP.NET Core Runtime 10 x64.
2. Ghép tai nghe với iPhone. Kết nối iPhone vào Wi-Fi của cùng bộ phát với PC. Dây Ethernet trên PC cũng dùng được.
3. Chọn đầu ra mà PC đang phát nhạc, hoặc chọn **Âm thử • Trái rồi phải** để kiểm tra đường truyền. Chọn đúng mạng nhà. Nhấn **Bắt đầu phát**. Nếu Windows hỏi, chỉ cho phép trên mạng riêng đáng tin cậy.
4. Quét mã bằng Camera của iPhone. Mở trong Safari, chạm **Bắt đầu nghe**. Thử chỉnh âm lượng và chọn bộ đệm. Khi kết thúc, nhấn **Dừng phát** trên PC.
5. Muốn loa PC im lặng khi nghe, nếu máy có VB-CABLE, chọn **CABLE Input (VB-Audio Virtual Cable)** ở cả Windows và SoundHop. Khi nghe xong, chuyển đầu ra Windows về loa ban đầu. Sau mỗi lần bắt đầu phiên mới cần quét mã mới.

Mở **Hướng dẫn** trong ứng dụng hoặc mở [HUONG-DAN.html](docs/HUONG-DAN.html) bằng trình duyệt để đọc cách xử lý lỗi, mất tiếng và gián đoạn Safari.

## Phạm vi

- WASAPI loopback thu âm thanh của đầu ra Windows đã chọn. Một phiên phục vụ một trình duyệt. Các vạch mức âm cho biết máy đang thu được tín hiệu.
- PCM stereo 48 kHz, 16 bit, bộ đệm mục tiêu 40 / 80 / 160 ms. Độ trễ nghe thực tế còn tùy thuộc mạng, Safari và tai nghe.
- Hoạt động trên LAN riêng tin cậy. HTTP và WebSocket không mã hóa. QR chứa khóa có hiệu lực đến khi PC dừng phát. Không đăng QR hoặc mở cổng ra Internet. Âm thanh hệ thống bao gồm cả thông báo. Không lưu âm thanh ra tệp.
- Chỉ nghe một chiều. Không truyền micro ngược về PC. iOS có thể dừng âm thanh khi khóa màn hình. Trở lại Safari rồi chạm để nghe tiếp.
- Bản Windows thực tế đã được kiểm tra tới Web Audio trên Chrome tại máy. Xem giới hạn và checklist iPhone trong [trạng thái dự án](docs/STATE.md).

## Phát triển

Windows 10/11 x64, .NET SDK 10, PowerShell. Dự án sử dụng các framework .NET có sẵn, không cần thư viện của phần mềm khác.

```powershell
dotnet build -c Release
dotnet run --project src -c Release
./scripts/Build.ps1
```

- Bản nhẹ nằm trong `artifacts/SoundHop-1.0.0-Windows-x64/`, kèm ZIP và SHA-256 ở thư mục artifacts.
- Thêm `-Portable` để lấy runtime win-x64 từ NuGet và tạo bản tự chứa. GitHub Actions cũng có cấu hình tạo gói này.
- Thêm `-Browser` để thử bằng Python, Playwright, Chrome và OpenCV. Thêm `-Cable` nếu đã cài VB-CABLE và chấp nhận phát tín hiệu ngắn vào chính dây ảo. Các kiểm tra mặc định không thu tiếng hệ thống.
- Hướng dẫn xây dựng và dữ liệu thử nghiệm nằm trong [docs/STATE.md](docs/STATE.md). Đọc [AGENTS.md](AGENTS.md) và [quyết định kỹ thuật](docs/DECISIONS.md) trước khi sửa mã.

## Đồng bộ

Mỗi thay đổi nhỏ có một commit riêng. Trên máy có quyền với GitHub, chạy `git push -u origin main` hoặc mở **DONG-BO-GITHUB.cmd** tại thư mục gốc của bản Git. Tệp này chỉ đẩy các commit đã lưu trên main tới đúng repo SoundHop và đối chiếu mã commit ở hai phía. Không ép ghi đè. Không cần đồng bộ để mở ứng dụng.
