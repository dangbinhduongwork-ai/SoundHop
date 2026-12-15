# Bàn giao SoundHop

Đọc AGENTS.md trước. Mục tiêu là bộ phát Windows và trang nghe Safari qua mạng nhà, dùng tai nghe đã ghép với iPhone. Dự án tách riêng khỏi bộ cài LoopPair ở thư mục cha.

## Khởi tạo · 15/12/2026

- Đã kiểm tra Windows x64, .NET SDK 10 và 11, Desktop Runtime và ASP.NET Core Runtime 10, Node, Python. Chọn SDK 10 bằng global.json.
- Git từ môi trường ban đầu không tới được GitHub qua HTTPS. Repo cục bộ khởi tạo trên main, origin trỏ đến https://github.com/dangbinhduongwork-ai/SoundHop.git. Kiểm tra remote trước khi đồng bộ. Không ghi đè lịch sử có sẵn.
- Trước khi công bố đã dùng được trên thiết bị thật, cần quét mã trên iPhone, nghe cả hai kênh qua tai nghe, thử chuyển ứng dụng và khóa màn hình.
