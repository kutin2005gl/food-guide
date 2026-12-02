# D1: nghiên cứu khu ẩm thực thật quanh Vĩnh Khánh, Quận 4 (agy)

- **Goal:** dữ liệu POI thật cho demo app thuyết minh ẩm thực.
- **Scope (chỉ file này):** `.lead/research/poi-data.md`. KHÔNG lấy/tải ảnh. KHÔNG chạy lệnh shell (lead tự kiểm tra).
- **Việc:** tìm trên web 6–8 quán/món nổi tiếng quanh phố ẩm thực Vĩnh Khánh, Q4, TP.HCM. Mỗi quán một mục gồm:
  tên (vi), địa chỉ, lat/lon (độ chính xác ~10m, ghi nguồn), radius gợi ý (m, 30–80), món đặc trưng, mô tả ngắn (2 câu, vi), 
  bài thuyết minh tiếng Việt (60–90 từ, giọng hướng dẫn viên, đọc được bằng TTS), nguồn (URL), trạng thái `đã kiểm chứng` / `chưa kiểm chứng`.
- **Ràng buộc:** lat 10.75–10.77, lon 106.69–106.71 (khu Q4); không bịa số liệu, không chắc thì ghi `chưa kiểm chứng`. Các quán cách nhau >= 40m.
  Cuối file thêm 1 tour gợi ý (tên + thứ tự quán, ~1.5 km đi bộ).
- **Acceptance:** đủ 6–8 mục, mọi mục đủ trường, có nguồn.
- **Report:** 5 dòng cuối file `.lead/research/poi-data.md`: số quán, số đã kiểm chứng, điểm còn nghi ngờ.
