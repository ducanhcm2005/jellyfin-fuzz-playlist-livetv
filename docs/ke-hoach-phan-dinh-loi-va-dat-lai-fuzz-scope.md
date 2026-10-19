# KẾ HOẠCH — Phân định "lỗi hay tính năng" & xác định lại phạm vi Fuzz Testing

> **Mục tiêu**: (1) Truy vấn issue trên `jellyfin/jellyfin` để phân định hành vi bất thường trong `TIEN_DO_1.md` §3 là **lỗi hay tính năng/cố ý**; (2) trên cơ sở kết luận đó, **sat định lại scope fuzz testing** dựa trên `xac-dinh-fuzz-target.md`.
> **Repo**: https://github.com/jellyfin/jellyfin · **Bản pin**: `v12.2`
> **Thời lượng ước tính**: research ~0.5–1 ngày; cập nhật tài liệu ~0.5 ngày.

---

## 0. Tóm tắt đề bài

- `TIEN_DO_1.md` §3 ghi nhận hành vi: **nhiều tab cùng tài khoản + cùng trình duyệt dùng chung một session** (vì `deviceId` lưu ở localStorage), nên khi **pause/stop ở 1 tab → tất cả tab "bị lỗi"**.
- Giả thuyết trong tài liệu (§3.4): đây là **hệ quả của thiết kế session key `Client + DeviceId + UserId`** — có thể **không phải bug** mà là hành vi cố ý (một browser = một thiết bị = một session).
- Yêu cầu: kiểm chứng bằng **issue tracker chính thức**; nếu không phải lỗi → **bỏ** hướng fuzz liên quan tới session/playback, **chuyển scope** sang các parser/import (ưu tiên K09) theo `xac-dinh-fuzz-target.md`.

---

## 1. Mục tiêu cụ thể (deliverables)

| # | Deliverable | Ghi chú |
|---|---|---|
| D1 | Bảng tổng hợp issue/trình duyệt liên quan (link, trạng thái, nhãn, kết luận maintainer) | Ghi vào tài liệu mới |
| D2 | Kết luận phân định: **Lỗi / Tính năng (by design) / Không đủ bằng chứng** + lập luận trích dẫn | Có trích dẫn comment/PR |
| D3 | Scope fuzz **đã sát định lại**: danh sách target giữ lại / loại bỏ, ưu tiên mới | Ánh xạ vào nhóm A–K của `xac-dinh-fuzz-target.md` |
| D4 | Cập nhật `TIEN_DO_1.md` §3.4–§3.5 (kết luận thay cho "giả thuyết") | Giữ nguyên lịch sử, đánh dấu đã chốt |

---

## 2. Giai đoạn 1 — Truy vấn issue Jellyfin (phân định lỗi/tính năng)

### 2.1 Chiến lược tìm kiếm (ưu tiên công khai, không cần token)

**Phương tiện**: GitHub REST API (`https://api.github.com/search/issues?q=repo:jellyfin/jellyfin+...`) + trang web GitHub; `gh` CLI nếu đã cài & đăng nhập (không bắt buộc).

**Truy vấn từ khoá đề xuất** (sắp theo độ liên quan giảm dần):

| # | Query (repo:jellyfin/jellyfin) | Lý do |
|---|---|---|
| Q1 | `multiple tabs playback stop` / `several tabs same user playback` | Trùng kịch bản nhiều tab |
| Q2 | `pause all devices` / `stop playback every device` | Biểu hiện "tất cả tab dừng" |
| Q3 | `deviceId shared between tabs` / `same deviceId` | Gốc giả thuyết: deviceId chung |
| Q4 | `NowPlayingItem cleared` / `NowPlaying queue wrong` | Triệu chứng trạng thái NowPlaying |
| Q5 | `session per tab` / `one session per browser` | Thiết kế session của client |
| Q6 | `playback stops unexpectedly` (label `bug`) + sắp xếp theo mới nhất | Bắt lỗi tương tự đang mở |
| Q7 | (jellyfin-web) `repo:jellyfin/jellyfin-web deviceId` | Nguồn gốc `deviceId` localStorage |

**Kỹ thuật bổ sung**:
- Tìm trong **`jellyfin-web`** vì hành vi `deviceId` nằm ở client (`apphost.js`) — issue có thể nằm ở repo web chứ không ở server.
- Xem **Linked PRs / closing references** trong issue; kiểm tra release notes `v12.x` nếu issue đã đóng.
- Nếu cần, đối chiếu **mã nguồn tại tag `v12.2`** (`SessionManager.GetSessionKey`, `CloseIfNeededAsync`, `apphost.js getDeviceId`) để xác nhận hành vi có chủ đích trong code.

### 2.2 Tiêu chí phân định (decision criteria)

| Kết luận | Điều kiện (đủ hoặc gần đủ) |
|---|---|
| **Tính năng (by design)** | (a) Có issue mô tả đúng triệu chứng, **maintainer giải thích là hành vi mong đợi / cố ý** ("by design", "expected", "works as intended"); **hoặc** (b) **không có issue nào** phản ánh vấn đề sau khi search đủ từ khoá + code cho thấy thiết kế có chủ đích (session key = Client+DeviceId+UserId; deviceId lưu localStorage cố ý) → hiểu là **tính năng** theo đúng đề bài. |
| **Lỗi thật (bug)** | Có issue đang mở/đã đóng với nhãn `bug`, hoặc maintainer thừa nhận sai, hoặc có PR fix liên quan. |
| **Chưa đủ bằng chứng** | Có issue nhưng tranh cãi / không rõ quan điểm maintainer → ghi nhận rủi ro, xử lý theo hướng **an toàn** (giả định by design, nhưng ghi chú để kiểm chứng thêm bằng log). |

> **Quy tắc của đề bài**: "không có issue nào nói về vấn đề này → có thể hiểu là tính năng" — áp dụng trực tiếp trường hợp (b).

### 2.3 Kết quả trung gian của giai đoạn 1

- Bảng evidence: | Issue/PR | Repo | Trạng thái | Trích dẫn quan điểm | Suy luận |
- Kết luận D2 có trích dẫn, không suy đoán thuần.

---

## 3. Giai đoạn 2 — Xác định lại scope fuzz testing

### 3.1 Ma trận ra quyết định

| Kết luận giai đoạn 1 | Hành động scope |
|---|---|
| **Không phải lỗi** (by design / không có issue) | **Loại bỏ** mọi hướng fuzz gắn với session/playback/WebSocket state (Nhóm 2, "logic phiên" vốn đã bị khuyến nghị **không fuzz trực tiếp** trong `xac-dinh-fuzz-target.md` §5). Kịch bản nhiều-tab chuyển thành **case test tích hợp / kiểm thử hồi quy chức năng**, KHÔNG phải fuzz target. |
| **Là lỗi thật** | Giữ khoanh vùng module §3.3 như **bề mặt ứng viên**, nhưng vẫn chọn **fuzz target là hàm parse/thuần** liên quan (nếu có); phần stateful được test bằng test tích hợp. Vẫn áp ưu tiên K09. |
| **Chưa đủ bằng chứng** | Giả định "không phải lỗi" cho mục đích fuzz (không mở rộng scope session), đồng thời ghi nhận mục cần xác minh bằng log ở mốc sau. |

### 3.2 Scope sát định (kịch bản chính — "không phải lỗi")

Dựa trên shortlist §5 của `xac-dinh-fuzz-target.md` + ưu tiên K09 (parser / upload / import-export):

| Ưu tiên mới | Target | Nhóm | Lý do |
|---|---|---|---|
| **1** | `Emby.Naming` — `VideoResolver`, `EpisodePathParser`, `SeasonPathParser`, `CleanStringParser` | A | Thuần chuỗi→model, harness dễ, tận dụng hạ tầng SharpFuzz + AFL++ sẵn có |
| **2** | `Jellyfin.Extensions/Json/Converters/*` | F | Hàm parse thuần, corpus dễ sinh |
| **3** | `SubtitleEditParser.Parse(Stream, ext)` | B | Đúng ưu tiên "upload file" của K09 |
| **4** | Metadata XML/NFO `.Fetch(...)`, `ComicInfoReader` | C | Import file, liên quan XXE/entity expansion |
| **5** | `BackupService.GetBackupManifest` / `RestoreBackupAsync` | G | Đúng ưu tiên "Import/Export" |
| — | Duy trì chạy 3 target có sẵn để làm quen quy trình | J, K | `UrlDecodeQueryFeature`, `ItemImageInfoFromValueString`, `TryReplaceSubPath` |

**Loại khỏi scope fuzz** (ghi rõ lý do vào tài liệu):
- Session/playback/WebSocket state (kết quả giai đoạn 1).
- FFmpeg, SQLite engine, toàn bộ HTTP pipeline (giữ khuyến nghị §5 hiện tại).

### 3.3 Câu hỏi cần chốt trước khi chạy (hỏi người dùng ở cuối research)

1. Chọn **1 hay nhiều** target đầu tiên? (đề xuất: bắt đầu nhóm A — `Emby.Naming`).
2. Phạm vi harness: **hộp trắng** (SharpFuzz) là chính; có muốn bổ sung **hộp đen** (ffuf/schemathesis trên REST API local) để demo đa dạng kỹ thuật không?

---

## 4. Giai đoạn 3 — Cập nhật tài liệu

| File | Nội dung cập nhật |
|---|---|
| `docs/tim-kiem-issue-phan-dinh.md` (mới) | D1 + D2: bảng issue, trích dẫn, kết luận phân định |
| `docs/TIEN_DO_1.md` §3 | Thay §3.4 "giả thuyết" → kết luận đã kiểm chứng; §3.5 định hướng fuzz sát định lại theo §3.2 |
| `docs/xac-dinh-fuzz-target.md` | (nếu cần) thêm ghi chú "phiên/playback đã bị loại khỏi scope sau phân định" — chỉ chỉnh tối thiểu |

---

## 5. Kiểm chứng (verification)

- Mỗi kết luận phân định đều **có link issue/PR cụ thể** hoặc lập luận "search X, Y, Z không ra → coi là tính năng".
- Danh sách scope sát định **không mâu thuẫn** với tiêu chí fuzzability §3 của `xac-dinh-fuzz-target.md` (mọi target còn lại đều là hàm parse/thuần, input không tin cậy).
- `TIEN_DO_1.md` sau chỉnh sửa vẫn nhất quán với tài liệu mới (không còn "giả thuyết" mâu thuẫn kết luận).

## 6. Rủi ro & giảm thiểu

| Rủi ro | Giảm thiểu |
|---|---|
| Issue tracker thiếu chủ đề → kết luận "by design" sai | Bù đắp bằng đối chiếu code tại `v12.2` (session key, deviceId) + ghi rõ giới hạn "không có issue ≠ chắc chắn by design" |
| Quá trình search GitHub API bị rate-limit (không token) | Dùng truy vấn hẹp, cache kết quả; dùng `gh` nếu có sẵn |
| Scope mới rộng quá → không chạy kịp trước mốc | Chốt **1 target đầu tiên** (nhóm A) cho mốc 20/10, các target sau là backlog |

---

## 7. Thứ tự thực thi đề xuất

1. Search issue (Q1–Q7) trên `jellyfin/jellyfin` và `jellyfin-web`; ghi bảng evidence.
2. Đối chiếu code `v12.2` cho thiết kế session/deviceId.
3. Kết luận phân định (D2) → hỏi người dùng chốt target đầu tiên (§3.3).
4. Viết tài liệu D1, cập nhật `TIEN_DO_1.md` (D4), sát định scope (D3).
