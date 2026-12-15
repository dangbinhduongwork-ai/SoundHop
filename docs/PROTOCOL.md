# Giao thức cục bộ 1.0

- Mỗi lượt bấm Bắt đầu phát tạo một phiên mới. Windows mở một cổng TCP do hệ điều hành cấp trên IPv4 riêng đã chọn. Không lắng nghe trên mọi giao diện. Loopback chỉ dùng trong bài thử.
- Link ghép nối có dạng `http://<ip>:<port>/#<32 ký tự hex>`. Fragment không gửi theo yêu cầu HTTP. Trang gốc và /app.css, /app.js được nhúng trong assembly. Không có endpoint đọc file, cài đặt hoặc lệnh máy chủ.
- Trình duyệt mở `ws://<ip>:<port>/listen` và gửi khóa ASCII trong một tin nhắn text hoàn chỉnh. Yêu cầu Host và Origin phải khớp địa chỉ phiên. Máy chủ cho 4 giây để gửi khóa. Khóa sai trả mã đóng 1008, đang có máy nghe trả 4009.
- Sau khi xác thực, máy chủ trả text `ready`, rồi `alive` mỗi khoảng 2 giây, kể cả lúc đầu ra im lặng. Máy nghe gửi `ping` mỗi 3 giây. Máy chủ ngắt khi không nhận ping trong 18 giây. Trang thử kết nối lại sau 9 giây mất tín hiệu, tối đa 10 lần.
- Mỗi tin nhắn binary là các frame PCM signed 16 bit little-endian stereo xen kẽ trái/phải, 48.000 frame/giây. Độ dài chia hết cho 4, có thể thay đổi theo WASAPI. 10 ms thường là 1.920 byte. Khi Windows không phát, có thể không có gói nhị phân.
- Hàng đợi máy chủ giữ tối đa 6 gói và loại gói cũ khi đầy. Trên máy nghe, Web Audio lên lịch theo bộ đệm mục tiêu 40, 80 hoặc 160 ms. Tạm bỏ gói đến nếu đã xếp quá mục tiêu 100 ms. Khi người dùng ngắt hoặc iOS tạm ngưng, tách đầu ra cũ để tránh phát lại dữ liệu tồn.
- Phiên dùng HTTP/WS không mã hóa. Người có thể quan sát lưu lượng có thể biết khóa và nghe nội dung. Cơ chế này chỉ dành cho mạng nhà tin cậy. Dừng phát để thu hồi cả liên kết. Không lưu nội dung hoặc khóa trong nhật ký.
