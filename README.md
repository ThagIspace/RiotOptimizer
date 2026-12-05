# RiotOptimizer v2.5

An open-source, lightweight all-in-one optimizer for Riot Games titles (**VALORANT** & **League of Legends**). Edits client configuration files; actual FPS, latency and graphics effects depend on game support.

---

## 🚀 Tính năng nổi bật (Features)

### 🎯 VALORANT
- Chọn một tài khoản tìm được trong `%LOCALAPPDATA%\VALORANT\Saved\Config`. File mới sửa gần nhất chỉ là gợi ý, không chắc là tài khoản đang chơi.
- Chỉnh 13 thiết lập đồ họa trong `Windows\RiotUserSettings.ini`; VSync dùng `WindowsClient\GameUserSettings.ini` của cùng tài khoản. Chỉ ghi lựa chọn đã thay đổi, sau khi đóng game; Full Low ghi các thiết lập khả dụng.
- Các giá trị dựa trên quan sát của phiên bản game hiện tại; mức lọc 2x và 4x chưa được kiểm chứng. Đọc lại file sau khi lưu không chứng minh game đã áp dụng.
- File VALORANT không tự bị khóa Chỉ đọc. Nếu bản cũ đã khóa, dùng nút mở khóa cho tài khoản được chọn.

### ⚔️ LEAGUE OF LEGENDS (Liên Minh Huyền Thoại)
- **Tối ưu độ trễ (Input Latency):** Thiết lập Fullscreen độc quyền, tắt V-Sync.
- **Tắt hiệu ứng làm tụt FPS:** Tắt tia nắng mặt trời (`ShowGodray=0`), tắt sinh vật cảnh sông (`HideEyeCandy=1`), tắt hoạt ảnh thanh máu (`EnableHUDAnimations=0`), tắt khử răng cưa FXAA.
- **Chống khựng giao tranh:** Tắt thông báo Cột Mốc Thần Thoại (`EternalsMilestoneDisplayMode=0`).

### 🛡️ Tiện ích chung
- **Khôi phục bản sao lưu:** VALORANT khôi phục các khóa đồ họa được hỗ trợ từ bản sao riêng cho từng file; LMHT khôi phục toàn bộ file như trước.
- **Bảng Lưu ý (Notice):** Tích hợp hướng dẫn sử dụng và lưu ý quan trọng ngay trên giao diện.
- **Giao diện Tiếng Việt thân thiện:** Dễ sử dụng cho game thủ Việt Nam.

---

## 🛡️ An Toàn & Tuân Thủ Riot Vanguard (Safety)
- **Phạm vi chỉnh sửa:** Không can thiệp bộ nhớ RAM, không inject DLL hay sửa đổi file thực thi của game.
- Chỉ chỉnh sửa file cấu hình text (`RiotUserSettings.ini`, `GameUserSettings.ini` và `game.cfg`); không đảm bảo tương thích với chính sách hoặc anti-cheat của Riot.

---

## 📦 Hướng Dẫn Sử Dụng (How to Use)

Nhánh `main` chứa mã nguồn v2.5. Để dùng phiên bản này, mở `ValorantResFix.sln` trong Visual Studio trên Windows với thành phần **.NET desktop development** và **.NET Framework 4.6.1 targeting pack**, khôi phục gói NuGet rồi build cấu hình **Release**. Chạy `ValorantResFix/bin/Release/RiotOptimizer.exe`.

[Gói tải sẵn v2.0](https://github.com/ThagIspace/RiotOptimizer/releases/tag/v2.0) chỉ hỗ trợ VALORANT.

1. Tắt VALORANT / LMHT trước khi mở tool.
2. Mở file **`RiotOptimizer.exe`**.
3. Chọn tab game muốn tối ưu (**VALORANT** hoặc **LEAGUE OF LEGENDS**).
4. Với VALORANT, chọn đúng tài khoản, điều chỉnh rồi bấm **Lưu thay đổi** hoặc chọn **Full Low**. Các thiết lập không khả dụng được báo riêng. Với LMHT, dùng preset Low hoặc chỉnh riêng.
5. Mở game và tự đối chiếu các thiết lập. Việc ghi file thành công không chứng minh game đã áp dụng.

Để hoàn tác, bấm **Khôi phục**. Với VALORANT, chỉ các khóa đồ họa được hỗ trợ được khôi phục, các thiết lập khác được giữ lại. Bản sao mới lưu riêng theo đường dẫn từng file và không ghi đè bản sao cũ; bản sao cũ `Backup.dat` hoặc bản sao của phiên bản trước được giữ nguyên và không tự nhập. Với LMHT, việc khôi phục vẫn thay toàn bộ file như trước.

Bản sửa này đang chờ build Windows và kiểm tra đầy đủ trong game.

---

## 🤝 Credits & Acknowledgments
- **Original Author & Project:** [xFahim](https://github.com/xFahim) ([xFahim/ValorantResFix](https://github.com/xFahim/ValorantResFix))
- **Maintained & Expanded as RiotOptimizer by:** [ThagIspace](https://github.com/ThagIspace) ([ThagIspace/RiotOptimizer](https://github.com/ThagIspace/RiotOptimizer))

