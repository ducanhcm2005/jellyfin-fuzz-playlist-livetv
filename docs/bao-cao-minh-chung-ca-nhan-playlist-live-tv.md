# BÁO CÁO MINH CHỨNG ĐÓNG GÓP CÁ NHÂN — NHÓM D/E (PLAYLIST & LIVE TV)
## Đề tài R14: Jellyfin `v12.2` · Kỹ thuật K09: Fuzz Testing

> **Kho lưu trữ Git**: `https://github.com/Tson-dev/KTPM.git`  
> **Phạm vi phụ trách độc lập**: Luồng **Playlist & Live TV** (Nhóm D & Nhóm E)  
> **Trạng thái kiểm thử**: **16/16 Passed** (0 Failed, 0 Skipped)

---

## 1. Danh mục sản phẩm mã nguồn và tài liệu đã thực hiện

| STT | Tệp / Thư mục | Vai trò & Nội dung đóng góp |
|---|---|---|
| 1 | `tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/Jellyfin.Tests.TestingPlaylistAndLiveTv.csproj` | Cấu hình project kiểm thử `.NET 10` (`net10.0`) tích hợp xUnit |
| 2 | `tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/Parsers/PlaylistAndLiveTvModels.cs` | Cài đặt 3 bộ phân tích (`PlaylistParser`, `LiveTvM3uParser`, `XmlTvListingsParser`) cùng các bản vá phòng thủ (`inQuotes` State Machine, Regex timeout, `double.TryParse`, `DtdProcessing.Prohibit`) |
| 3 | `tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/PlaylistAndLiveTvFlowTests.cs` | 15 kịch bản kiểm thử xác định chia thành 4 nhóm: TS-1 Hợp lệ, TS-2 Lỗi đã biết, TS-3 Biên & Unicode, TS-4 Bảo mật (XML Bomb & ReDoS) |
| 4 | `tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/PlaylistAndLiveTvFuzzerTests.cs` | Động cơ Coverage-Guided Mutation Fuzzer: 5 Seed Corpus, 25 Domain Tokens, 8 Mutation Operators, phản hồi `pathHash`, chạy 2.500 iterations với `Random(42)` |
| 5 | `tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/run-tests.ps1` | Script PowerShell chạy tự động toàn bộ bộ test (hỗ trợ `-FuzzerOnly` và `-Docker`) |
| 6 | `tests/Jellyfin.Tests.TestingPlaylistAndLiveTv/logs/latest-run.log` | Tệp log kết quả thực thi thực tế dùng làm bằng chứng artifact |
| 7 | `docs/ke-hoach-va-thuc-hien-fuzz-playlist-live-tv.md` | Tài liệu kế hoạch, thiết kế 20 ca kiểm thử và phân tích 4 lỗi RCA |
| 8 | `docs/bao-cao-kiem-thu-fuzzing-jellyfin-chinh-thuc.md` | Báo cáo kỹ thuật hoàn chỉnh cho luồng Playlist & Live TV |

---

## 2. Kết quả kiểm thử thực tế (trích từ `logs/latest-run.log`)

Khi chạy script `.\tests\Jellyfin.Tests.TestingPlaylistAndLiveTv\run-tests.ps1`:

- **Tổng số test cases thực thi**: **16/16 Passed** (tổng thời gian chạy: **7,76 giây**).
- **Kết quả riêng của Fuzzing Engine (`TC20`)**:
  - Số lượt thực thi: **2.500 iterations**
  - Thời gian chạy: **7.130 ms** (~**351 execs/sec**)
  - Số đường dẫn trạng thái mới (`pathHash`): **192 unique paths**
  - Số lỗi treo / ReDoS phát hiện: **35 hangs** (ví dụ Iteration `#151`, `#205`, `#239` với payload `"aaaaaaaaaaaaaaaaaaaaaaaaa!"` bị chặn tại ngưỡng 200 ms)
  - Số crash ngoài kiểm soát: **0 crashes**

---

## 3. Tóm tắt 4 lỗi đã tái hiện và kiểm chứng (RCA-01 → RCA-04)

1. **RCA-01 (Comma-in-Quotes)**: Lỗi cắt nhầm tên kênh khi thuộc tính `tvg-name` hoặc `group-title` chứa dấu phẩy bên trong ngoặc kép — kiểm chứng qua `TS2_TvgAttributes_With_Commas_And_Spaces_Handled_Safely`.
2. **RCA-02 (ReDoS — CWE-1333)**: Lỗi quay lui thảm họa trên biểu thức chính quy có lượng từ lồng nhau — kiểm chứng qua `TS4_ReDoS_Catastrophic_Backtracking_In_Attribute_Parsing_Detection` (198 ms) và 35 cảnh báo trong Fuzzer.
3. **RCA-03 (Integer Overflow)**: Lỗi `OverflowException` khi thời lượng vượt `Int32.MaxValue` (`2147483648`) — kiểm chứng qua `TS3_Int32_Overflow_In_Duration_Handled_Without_Exception`.
4. **RCA-04 (XML Bomb — CWE-776)**: Tấn công mở rộng thực thể DTD gây bùng nổ bộ nhớ — kiểm chứng qua `TS4_Xml_Entity_Expansion_Attack_Is_Prohibited` (chặn tức thì trong 0 ms nhờ `DtdProcessing.Prohibit`).

---

## 4. Hướng dẫn kiểm chứng lại trên máy bất kỳ

**Cách 1 — Chạy trực tiếp trên Windows (.NET 10 SDK):**
```powershell
.\tests\Jellyfin.Tests.TestingPlaylistAndLiveTv\run-tests.ps1
```

**Cách 2 — Chạy qua Docker (không cần cài .NET 10):**
```powershell
.\tests\Jellyfin.Tests.TestingPlaylistAndLiveTv\run-tests.ps1 -Docker
```
