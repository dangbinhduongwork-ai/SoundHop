# Quyết định kỹ thuật · 15/12/2026

## So sánh trước khi triển khai

| Sản phẩm | Điều học được từ tài liệu | Áp dụng |
| --- | --- | --- |
| [LoopPair](https://looppair.com/vi/stream-pc-audio-to-iphone) | Quét QR, bấm nghe trong Safari, kiểm tra đầu ra ở Trung tâm điều khiển. Chạy nền tùy iOS. | Hai thao tác, hướng dẫn tiếp tục sau gián đoạn. |
| [iPhone Audio Bridge](https://github.com/darknezzze/iphone-audio-bridge) | Truyền âm thanh bằng WASAPI và WebSocket. Micro ngược cần thêm thiết bị ảo. | Chỉ truyền một chiều để không xin quyền micro. |
| [PC Audio Relay](https://github.com/m1qk/pc-audio-relay) | WebRTC, Opus, QR, khóa ghép nối. Tác giả tách bạch thử nghiệm trình duyệt và thiết bị thật. | Khóa ngẫu nhiên theo phiên, giới hạn bộ đệm và kiểm thử theo từng lớp. |
| [AudioBridge](https://github.com/uzi-090/AudioBridge) | Ứng dụng SwiftUI và UDP cần bước ký, cài app iOS. | Ưu tiên Safari cho người có Windows và iPhone. |

## Lựa chọn

Dùng C# .NET 10, WPF, Core Audio trực tiếp và Kestrel. Tất cả dùng framework có sẵn. Không sao chép phần mềm khác. Truyền stereo PCM 16 bit qua WebSocket, Web Audio trên Safari. 48.000 mẫu/giây tiêu tốn khoảng 1,54 Mbit/s trước overhead. Không nén lại trước chặng Bluetooth. Một cổng TCP, dễ kiểm tra tường lửa. Khi mạng nghẽn, TCP có thể tăng trễ. Bỏ gói cũ ở hai đầu. Cân nhắc WebRTC + Opus khi có kết quả đo cho thấy cần xử lý mạng yếu hoặc cần mã hóa đường truyền.

HTTP và WS không mã hóa. Chỉ phù hợp LAN riêng tin cậy. Dùng địa chỉ IPv4 riêng được chọn, khóa 128 bit trong fragment, kiểm tra Host, Origin và khóa trước khi gửi âm thanh. Giới hạn một máy nghe. Khi dừng phải hủy kết nối và đổi khóa ở lần sau. Không ghi âm ra đĩa.

## Tài liệu nền

- [Microsoft WASAPI loopback](https://learn.microsoft.com/windows/win32/coreaudio/loopback-recording)
- [Microsoft IAudioCaptureClient](https://learn.microsoft.com/windows/win32/coreaudio/capturing-a-stream)
- [Web Audio và gián đoạn trên Safari](https://developer.mozilla.org/en-US/docs/Web/API/BaseAudioContext/state)
- [Lên lịch phát mẫu](https://developer.mozilla.org/en-US/docs/Web/API/AudioBufferSourceNode/start)
