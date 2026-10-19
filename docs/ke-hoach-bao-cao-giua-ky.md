# KẾ HOẠCH — Soạn nội dung Báo cáo giữa kỳ (R14 Jellyfin · K09 Fuzz Testing)

> **Đầu ra**: bản nháp **nội dung** (Markdown nháp, chuyển sang Word bởi người dùng) theo bố cục đã chốt (mục 1–6, 8; **bỏ mục 7**).
> **Trạng thái**: lập kế hoạch trước — người dùng sẽ **bổ sung thông tin và sửa nhiều chỗ** trong quá trình soạn.
> **Nguồn tri thức** (chỉ dùng để lấy **nội dung**, KHÔNG được phép tham chiếu trong báo cáo): nghiên cứu về Jellyfin, kết quả phân định lỗi/tính năng, thiết kế phạm vi fuzz hộp đen-nạp-file-media, tài liệu môi trường/triển khai do nhóm đã thực hiện.

---

## 0. Ràng buộc bắt buộc khi viết (quy tắc "viết sạch")

| # | Ràng buộc | Cách áp dụng |
|---|---|---|
| R1 | **Không tham chiếu bất kỳ tài liệu nội bộ nào** của project (không liệt kê tên file tài liệu, không "theo tài liệu nội bộ…") | Mọi nội dung phải được **viết lại thành lời báo cáo**; không có mục "Tài liệu tham chiếu nội bộ" |
| R2 | Tham chiếu **code Jellyfin** chỉ ở **mức container/module đã nêu trong chính báo cáo** | Ví dụ chấp nhận: "SessionManager (Emby.Server.Implementations)"; **không** trích số dòng, không trích đoạn code dài, không nhắc tên file `.cs` ngoài các module đã liệt kê ở mục 2.3/3.3 |
| N3 | Tham chiếu **bên ngoài** (repo GitHub, issue công khai, docs jellyfin.org) — **được phép** | Dùng cho mục 5.3 (cơ sở hành vi mong đợi) và kết luận phân định |
| R4 | Số liệu/kết quả phải **trung thực**: phần chưa làm (chưa chạy fuzz thật, chưa có crash) thì viết ở dạng **kế hoạch/đề xuất**, không bịa kết quả | Mục 8 chỉ gồm: kết quả **đã có** (môi trường, phân định, thiết kế phạm vi) + phụ lục; phần kết quả fuzz dời sang báo cáo sau (tương ứng mục 7 bị bỏ) |

---

## 1. Bố cục & nguồn nội dung từng mục

### Mục 1 — Giới thiệu đề tài
| Tiểu mục | Nội dung dự kiến | Nguồn | Cần người dùng bổ sung |
|---|---|---|---|
| 1.1 Thông tin dự án | **Báo cáo giữa kỳ** (project **không có đề tài** chính thức → tiêu đề báo cáo = "Báo cáo giữa kỳ"). **Nhóm**: 4 thành viên — 2312739 **Nguyễn Hữu Trung Sơn**, 2312745 **Nguyễn Quốc Thái**, 2312576 **Trần Đức Anh**, 2212437 **Trần Chính Phát**; **GVHD: Nguyễn Thế Lâm**. Nội dung: nghiên cứu `jellyfin/jellyfin` (media server backend, open source, C#/.NET), kỹ thuật K09 Fuzz Testing, phiên bản **v12.2**; link repo công khai | Đã chốt (học phần **Kiểm thử phần mềm**, ngày nộp **20/10/2026**) |
| 1.2 Mục tiêu thực hiện | (1) Nắm bắt kiến trúc/hoạt động media server Jellyfin; (2) thiết lập môi trường chạy local trên Windows; (3) xác định **MỘT fuzz target** đã thống nhất — **bề mặt "Nạp file media vào thư viện" → parser `Emby.Naming`** (theo phạm vi đã chốt); (4) thiết kế experiment + kịch bản kiểm thử cho target đó; (5) (sau) chạy fuzz, thu reproducer, RCA. **Chỉ cần 1 fuzz target này**, không mở rộng backlog | Chốt — mục tiêu gộp quanh đúng 1 target |
| 1.3 Phạm vi và phương pháp | **Phạm vi: chỉ tập trung fuzz target đã thống nhất** (nạp file media → `Emby.Naming`); không phân tán sang các bề mặt khác. **Phương pháp**: phân tích mã nguồn (hộp trắng) + thực nghiệm local (hộp đen) + truy vấn issue tracker Jellyfin (trước: làm bằng chứng "hành vi session by design"; **nay bổ sung: tìm issue liên quan lỗi parse tên file / quét thư viện trong lịch sử Jellyfin → chứng minh target có giá trị khai thác**). Định dạng báo cáo: **đơn giản, dễ đọc** — không trang trọng hoá, không cấu trúc phức tạp | Đã chốt. **Cần research thêm** bước tìm issue backs-up target trước khi viết mục 1.2/5.2 |

### Mục 2 — Mô tả và phân tích hệ thống
| Tiểu mục | Nội dung dự kiến | Nguồn |
|---|---|---|
| 2.1 Mục tiêu, chức năng, nghiệp vụ chính | Jellyfin là gì (media server kế thừa Emby, open source); chức năng: quản lý thư viện (phim/series/nhạc/ảnh/sách/Live TV), lấy metadata tự động, streaming + transcoding (FFmpeg), người dùng/thiết bị/phiên, plugin; **5–7 nghiệp vụ chính** dạng bảng (đăng nhập, duyệt/phát media, nạp thư viện, transcode & stream, quản lý user, cài plugin, backup…) |
| 2.2 Actor & use case | **Actor**: Quản trị viên (Admin), Người dùng (User), Khách (Guest — public access), Hệ thống bên ngoài (FFmpeg/ffprobe, nhà cung cấp metadata TMDB/MusicBrainz, client web/mobile). **Use case chính** dạng bảng Actor × Use case; **sơ đồ use case** (mermaid) 6–8 use case cấp cao |
| 2.3 Cấu trúc mã nguồn | Các project C# chính ở mức **module**: `Jellyfin.Server` (entry), `Emby.Server.Implementations` (lõi nghiệp vụ), `Jellyfin.Api` (REST ~60 controllers), `MediaBrowser.Controller/Model`, `MediaBrowser.Providers`, `MediaBrowser.MediaEncoding`, `src/Jellyfin.*` (Networking, LiveTv, Database, Drawing…), `Emby.Naming` (parser tên file), `fuzz/` (hạ tầng fuzz sẵn có); web client là repo riêng `jellyfin-web` (React) — chỉ nêu mức tổng quan |
| 2.4 Module, dependency, container chính | Bảng module ↔ trách nhiệm ↔ module phụ thuộc (mức coarse); nhóm "container" logic: Kestrel/API, Managers, Providers, MediaEncoding(FFmpeg), DB(SQLite/EF), File system, WebSocket |
| 2.5 Dataflow | 2 luồng chính: (a) **Request streaming/playback** (client → Kestrel → Controller → MediaSourceManager → FS/FFmpeg → response/HLS); (b) **Nạp file media** (thư mục FS → LibraryMonitor/Refresh → Resolvers + `Emby.Naming` → ffprobe → DB) — luồng (b) là tiền đề cho mục 5–6 |

### Mục 3 — Kiến trúc và module liên quan
| Tiểu mục | Nội dung | Ghi chú |
|---|---|---|
| 3.1 Sơ đồ kiến trúc tổng thể (mức container) | Mermaid graph TB: Clients → Kestrel/middleware → API controllers → Managers → {Providers, MediaEncoding→FFmpeg, DB, FS}; WebSocket;Swagger | làm mới lại sơ đồ đã có ở mức sạch cho báo cáo |
| 3.2 Giải thích kiến trúc | Giải thích từng lớp + tại sao chọn **mức container**: thuận lợi cho fuzz (khoanh được bề mặt input) |
| 3.3 Module liên quan đến mục tiêu kiểm thử | Theo phạm vi đã chốt (xem mục 5.2): **`Emby.Naming`** (các parser tên), **Library resolvers** (`MovieResolver`, `SeriesResolver`, `EpisodeResolver` — mức module), **LibraryMonitor**, **LibraryController** (endpoint refresh), **MediaEncoding/ffprobe** (quan sát, không fuzz); hạ tầng `fuzz/` (2 project SharpFuzz/AFL++ sẵn). Ghi chú rõ: nhóm module phiên/playback **nằm ngoài phạm vi fuzz** (vì không phải lỗi — tóm tắt kết luận, giải thích ở mức chung "hành vi theo thiết kế", không dẫn tài liệu nội bộ) |

### Mục 4 — Thiết lập môi trường và vận hành (Windows)
| Tiểu mục | Nội dung | Trạng thái |
|---|---|---|
| 4.1 Yêu cầu môi trường | Windows; **.NET SDK 10.0.402** (đã chốt); FFmpeg (theo Jellyfin); Git | Chốt |
| 4.2 Cấu hình môi trường | Port **mặc định theo Jellyfin 8096** (chưa cấu hình `.env`/network); phiên bản server release **v12.2**; đường dẫn data/media → placeholder `{{ĐƯỜNG DẪN}}` | Port/version chốt; đường dẫn bạn điền sau |
| 4.3 Quy trình cài đặt & khởi chạy | Các bước dựng & chạy **lấy theo đúng quy trình đã kiểm chứng của nhóm** (nội dung viết lại thành lời báo cáo, **không** ghi nguồn tài liệu nội bộ): prerequisites → dựng → khởi chạy → truy cập web | Chốt — sẽ lấy từ quy trình đã kiểm chứng |
| 4.4 Kết quả thiết lập | server lắng nghe, truy cập `http://localhost:8096` thành công | **Ảnh do bạn tạo sau** → chèn `{{ẢNH:4.4}}` |
| 4.5 Xác minh luồng nghiệp vụ | **Chốt 3 luồng đề xuất**: ① Đăng nhập; ② Tạo thư viện + nạp file media + duyệt item; ③ Phát media tới web client. Mỗi luồng: bước thao tác + kết quả quan sát + `{{ẢNH}}` | Ảnh evidence bạn bổ sung sau |
| 4.6 Hướng dẫn onboarding | Checklist ngắn: prerequisites → dựng → chạy → verify 3 luồng → cài **SharpFuzz CLI + AFL++** | Chốt |

### Mục 5 — Kế hoạch áp dụng kiểm thử
| Tiểu mục | Nội dung | Nguồn |
|---|---|---|
| 5.1 Kỹ thuật kiểm thử (fuzz testing) | Định nghĩa, mục tiêu (crash/hang/exception), phân loại (generation/mutation/coverage-guided; in/out-of-process); vì sao Jellyfin phù hợp (parser nhiều, input không tin cậy phong phú, **có hạ tầng fuzz sẵn trong repo**); công cụ: **SharpFuzz + AFL++** (đã chốt, ghi cả 2 dù nhóm chưa dùng bao giờ — trình bày ở mức giới thiệu + vai trò của từng công cụ) | kiến trúc fuzz đã nghiên cứu |
| 5.2 Phạm vi kiểm thử | **Xuất phát hộp đen**: bề mặt **"Nạp file media vào thư viện"** — thả file vào thư mục library + refresh + quan sát (oracle: crash, scan treo, HTTP 5xx, log lỗi, item sai). **3 lớp biến**: tên file/thư mục (lõi), cấu trúc thư mục, nội dung file (radamsa/zzuf — ffprobe không phải target). **Hộp trắng (RCA)**: truy về parser trong **`Emby.Naming`** (VideoResolver, Episode/Season/SeriesPathParser, CleanStringParser, VideoListResolver, StackResolver). **Backlog**: JSON converters, subtitle parser, metadata XML/NFO, backup import. **Loại khỏi phạm vi**: logic phiên/playback (hành vi theo thiết kế, không phải lỗi — dẫn chứng ở mức chung: issue tracker không phản ánh; thiết kế "một thiết bị–một phiên"), FFmpeg engine, SQLite engine, toàn bộ HTTP pipeline | phạm vi đã chốt |
| 5.3 Giả định & cơ sở xác định hành vi mong đợi | (a) Đối với **tên file**: hành vi mong đợi = server quét không crash/treo, item được nhận diện đúng theo quy ước đặt tên Jellyfin (dẫn docs công khai jellyfin.org về naming); (b) đối với **file nội dung hỏng**: ffprobe fail là bình thường, server phải chịu lỗi và tiếp tục quét (không crash); (c) đối với **session/playback**: hành vi dùng chung phiên giữa các tab là **by design** — lập luận: **không có issue nào** trên 2 repo chính thức mô tả đúng kịch bản (kết quả ~50 truy vấn) + issue gần nhất bị đóng `not_planned` + thiết kế "một thiết bị = một phiên" được mã hóa trong module phiên; do đó **không đặt kỳ vọng lỗi** ở đây. Kèm bảng kỳ vọng-đối chiếu (input → hành vi mong đợi → nguồn cơ sở) |
| 5.4 Rủi ro và giới hạn | False positive từ ffprobe/FS; giới hạn tên file Windows; CPU nhiễu do quét lớn; đạo đức/phạm vi (chỉ local); giới hạn K09 (không phủ toàn hệ thống, không fuzz tiến trình ngoài) | rủi ro đã nêu |
| 5.5 Tiêu chí pass/fail | **Pass quy trình**: chạy trọn pipeline hộp đen (sinh corpus → thả file → oracle → thu hẹp reproducer) và trọn pipeline hộp trắng (harness → AFL++ → minimize) trên ≥1 parser nhóm A. **Pass phát hiện**: mọi tín hiệu quy về được reproducer tối thiểu + vị trí module. **Fail**: fuzz không có target/harness cụ thể; công nhận crash không tái hiện được | tiêu chí đã chốt |
| 5.6 Kế hoạch triển khai | Các bước + thứ tự: (1) chuẩn bị corpus seed L1/L2/L3; (2) experiment hộp đen từng batch 20–200 file, có stopwatch + monitor; (3) thu hẹp reproducer; (4) dựng harness SharpFuzz (dự kiến mở rộng project fuzz sẵn); (5) chạy AFL++; (6) RCA & viết báo cáo kết quả (mục 7 của lần sau). Timeline gợi ý theo mốc 20/10 → các mốc sau | kế hoạch experiment |

### Mục 6 — Kịch bản và thiết kế kiểm thử
Viết **đầy đủ** (đây là phần thế mạnh đã có sẵn design):
- 6.1 Tổng quan experiment hộp đen (sơ đồ flow: sinh corpus → thả vào thư mục → refresh → quan sát oracle → thu hẹp)
- 6.2 Thiết kế corpus seed: bảng nhóm seed L1 (phim chuẩn, series, ranh giới năm/version, ký tự Unicode/đặc biệt, chuỗi rỗng/dài, tập/season giả, stub/extra, extension mờ), L2 (cây sâu, nhiều file, path dài), L3 (file mp3/mkv mỏng + radamsa mutate)
- 6.3 Bảng oracle: cột (oracle, cách đo, ý nghĩa, ngưỡng) — crash/PID, treo scan, 5xx, log ERR, item ma, RAM
- 6.4 Quy trình chạy từng batch (steps 1–6) + quy tắc thu hẹp (binary search file)
- 6.5 Thiết kế harness hộp trắng: entry point gọi trực tiếp `Emby.Naming` với `NamingOptions` mặc định; seed = corpus L1 đã thu hẹp; công cụ SharpFuzz + AFL++; output mong đợi (crash/hang + minimized input)
- 6.6 Ma trận truy vết: lớp biến fuzz ↔ module ↔ oracle ↔ (nếu lỗi) quay về harness nào (ma trận coverage)

### Mục 7 — **BỎ** (kết quả sau kiểm thử — dành báo cáo lần sau)

### Mục 8 — Kết quả và phụ lục
- 8.1 Kết quả đã đạt được ở giai đoạn này (trung thực, không bịa fuzz result): ① môi trường chạy local được xác nhận (mục 4); ② **phân định hành vi nhiều-tab = by design** (kết luận + 1–2 bằng chứng public: issue #11755 đóng not_planned, PR #14494; không dẫn tài liệu nội bộ); ③ phạm vi fuzz đã sát định + thiết kế experiment (mục 5–6); ④ (nếu bạn chạy thử) ảnh log quét thư viện mẫu.
- 8.2 Phụ lục: ảnh dashboard/log môi trường; sơ đồ use case; bảng tóm tắt các issue GitHub công khai đã dùng làm bằng chứng; checklist onboarding rút gọn.

---

## 2. Câu hỏi đã chốt + việc còn thiếu

**Đã chốt** (bổ sung mới nhất):
- ✅ 4 thành viên + GVHD Nguyễn Thế Lâm; báo cáo **"Báo cáo giữa kỳ"** (không có đề tài chính thức).
- ✅ Mục tiêu & phạm vi: **chỉ 1 fuzz target** đã thống nhất — nạp file media vào thư viện → `Emby.Naming`; định dạng **đơn giản**.
- ✅ .NET SDK **10.0.402**; port mặc định **8096** (chưa cấu hình `.env`); quy trình cài đặt theo đúng tài liệu đã kiểm chứng (viết lại lời, không ghi nguồn).
- ✅ 3 luồng nghiệp vụ = đề xuất ①đăng nhập ②nạp thư viện+duyệt ③phát media; ảnh 4.4/4.5 **bạn tạo sau** → placeholder.
- ✅ Fuzz tools: **SharpFuzz + AFL++** (cả hai, mức giới thiệu).
- ✅ Mục 6 viết đầy đủ; 5.3 một đoạn ngắn.

**Cần làm research trước khi viết** (thêm vào đầu đợt 1):
- 🔍 **Tìm issue Jellyfin công khai liên quan lỗi/nhạy cảm ở bề mặt nạp file & parse tên file** (ví dụ: library scan crash/hang, lỗi nhận diện tên phim/tập, item sai sau quét, lỗi regex/naming) — dùng làm bằng chứng "target có giá trị khai thác" trong mục 1.2 / 5.2 (không bịa, chỉ dùng issue thật, link GitHub).

**Vẫn thiếu** (không blocker — để placeholder): ảnh screenshot (bổ sung sau).

**Thông tin nhận diện đã đủ**: Học phần **Kiểm thử phần mềm** · Ngày nộp **20/10/2026** · 4 thành viên + GVHD Nguyễn Thế Lâm · tiêu đề "Báo cáo giữa kỳ".

## 3. Quy trình soạn (sau khi bạn duyệt kế hoạch này)

0. ✅ **Research bổ sung (HOÀN TẤT)** — issue Jellyfin công khai backs-up target (dùng cho 1.2/5.2):
   - **[PR #18420](https://github.com/jellyfin/jellyfin/pull/18420)** (open) *"Fix episode name expression hanging on names with bracketed tags"* — **regex catastrophic backtracking** trong `EpisodePathParser`: tên tập dạng `[Grp] Series Name [1080p] x20` làm **quét thư viện treo** (41 ký tự → 0.7s, 53 ký tự → 29.3s, ~x3 mỗi 2 tag); regex **không có match timeout**; PR ghi rõ *"I could not find an existing issue for this"* → **lỗi còn nguyên trên master, bề mặt chưa được phủ**. Đây là bằng chứng trực tiếp: parser tên file Jellyfin **thực sự có lỗi treo**, fuzz target có giá trị.
   - **#15603** (bug, closed `not_planned`): quét thư viện vào **infinite loop** lỗi `DirectoryNotFoundException` khi đổi case folder.
   - **#16083** (bug, closed): quét treo ở 87% — infinite loop, 100% CPU.
   - **#15904** / PR #15906: infinite loop "File changed, pruning extracted data" (rclone).
   - **#15040** (bug): mọi season thành "virtual" rỗng sau quét; **#13197** (bug): NFO season không được tôn trọng khi import — lỗi sai kết quả parse/naming.
   - (khác kèm) #15070, #2600, #2059: quét chậm/treo lịch sử.
1. Soạn nháp **Mục 1–2** → bạn duyệt.
2. Soạn **Mục 3–4** (chèn `{{ẢNH}}`, `{{ĐƯỜNG DẪN}}`) → bạn duyệt + điền.
3. Soạn **Mục 5–6** (lõi báo cáo, mục 6 đầy đủ) → bạn duyệt.
4. Soạn **Mục 8** → bạn duyệt.
5. Rà ràng buộc R1–R4 toàn văn.
