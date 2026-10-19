# BÁO CÁO GIỮA KỲ — Kiểm thử phần mềm

> **Học phần**: Kiểm thử phần mềm · **Ngày nộp**: 20/10/2026
> **GVHD**: Nguyễn Thế Lâm
> **Nhóm**: 2312739 — Nguyễn Hữu Trung Sơn · 2312745 — Nguyễn Quốc Thái · 2312576 — Trần Đức Anh · 2212437 — Trần Chính Phát

---

## 1. Giới thiệu đề tài

### 1.1 Thông tin dự án

| Hạng mục | Nội dung |
|---|---|
| Hình thức | **Báo cáo giữa kỳ** (dự án không có đề tài chính thức) |
| Dự án nghiên cứu | [`jellyfin/jellyfin`](https://github.com/jellyfin/jellyfin) — **Jellyfin Server**: phần mềm **media server mã nguồn mở** (kế thừa từ Emby), viết bằng C# / .NET, quản lý và phát phim/series/nhạc/ảnh, lấy metadata tự động, streaming và transcoding (qua FFmpeg) tới nhiều thiết bị |
| Kỹ thuật kiểm thử | **Fuzz Testing** — sinh lượng lớn input bất thường đưa vào hệ thống để tìm crash/treo/lỗi xử lý input |
| Phiên bản nghiên cứu | Release **v12.2** của `jellyfin/jellyfin` |
| Phần mềm khảo sát thêm | `jellyfin/jellyfin-web` — giao diện web của Jellyfin (repo riêng, React) — chỉ ở mức tổng quan |
| Bề mặt kiểm thử | Sắp xếp ở mục 5.2 (tập trung **một fuzz target**) |

### 1.2 Mục tiêu thực hiện

1. **Nắm bắt** kiến trúc và hoạt động của một media server thực tế (Jellyfin): cấu trúc mã nguồn, các module chính, luồng dữ liệu nghiệp vụ.
2. **Thiết lập môi trường** chạy Jellyfin Server cục bộ trên Windows và **xác nhận hệ thống vận hành được** (đăng nhập, nạp thư viện, phát media).
3. **Chốt một fuzz target duy nhất**: bề mặt **"Nạp file media vào thư viện"** → parser đặt tên file/tập phim `Emby.Naming` — lựa chọn sau khi phân tích bề mặt đầu vào, tiêu chí khả năng fuzz và bằng chứng từ issue tracker của dự án (xem 5.2).
4. **Thiết kế experiment và kịch bản kiểm thử** cụ thể cho fuzz target đó: cách sinh input (corpus), tiêu chí nhận biết lỗi (oracle), quy trình thu hẹp và truy vết nguyên nhân.
5. *(Giai đoạn tới — báo cáo sau)*: chạy fuzz bằng SharpFuzz + AFL++, thu input tái hiện lỗi tối thiểu và phân tích nguyên nhân.

> **Bằng chứng vì sao chọn target này** (tóm tắt; chi tiết ở 5.2): phân tích issue tracker của Jellyfin cho thấy bề mặt parse tên file/thư mục **đã từng phát sinh lỗi thật**: ví dụ [PR #18420](https://github.com/jellyfin/jellyfin/pull/18420) đang mở — một biểu thức chính quy trong parser tên tập phim **treo vô hạn** với tên file chứa nhiều dấu ngoặc vuông `[...]` kéo theo **quét thư viện treo** (tên dài ~53 ký tự đã mất ~29 giây); hay các lỗi quét thư viện vào vòng lặp vô hạn ([#15603](https://github.com/jellyfin/jellyfin/issues/15603), [#16083](https://github.com/jellyfin/jellyfin/issues/16083))… → bề mặt này **xứng đáng được fuzz**.

### 1.3 Phạm vi và phương pháp thực hiện

**Phạm vi:**
- Chỉ tập trung vào **một fuzz target** đã thống nhất: nạp file media vào thư viện → parser tên file trong module `Emby.Naming`. **Không** phân tán sang các bề mặt khác (các bề mặt khác chỉ được nhắc ở mức "ngoài phạm vi").
- Đối tượng khảo sát hệ thống: Jellyfin Server v12.2; chạy cục bộ trên Windows; không đụng tới hệ thống của người khác.

**Phương pháp:**
1. **Nghiên cứu tài liệu công khai** của dự án (README, tài liệu jellyfin.org) và **đọc mã nguồn** — cách phân tích *hộp trắng*.
2. **Thực nghiệm trên hệ thống chạy thật** (thả file vào thư mục thư viện, quan sát server) — cách phân tích *hộp đen*.
3. **Truy vấn issue/PR công khai** của dự án trên GitHub để: (a) kiểm chứng hành vi hệ thống là lỗi hay thiết kế có chủ đích; (b) tìm bằng chứng bề mặt kiểm thử có giá trị.
4. Kết hợp hai hướng hộp trắng/hộp đen: hộp đen để **vạch bề mặt và quan sát**, hộp trắng để **truy vết nguyên nhân** và viết fuzz target.

**Định dạng**: báo cáo trình bày đơn giản, dễ đọc; sơ đồ ở mức mức container/module chính.

---

## 2. Mô tả và phân tích hệ thống

### 2.1 Mục tiêu, chức năng của hệ thống (các nghiệp vụ chính)

**Jellyfin** là media server tự host: người dùng cài server trên máy/NAS riêng, trỏ thư mục phim/nhạc vào server, rồi phát lên TV/điện thoại/trình duyệt. Mục tiêu của hệ thống: **quản lý kho media cá nhân và phát nó tới mọi thiết bị trong gia đình**.

Các nghiệp vụ chính:

| # | Nghiệp vụ | Mô tả |
|---|---|---|
| 1 | Đăng nhập & quản lý phiên | Người dùng đăng nhập (tên đăng nhập/mật khẩu), server tạo phiên gắn với thiết bị; token dùng cho các request sau |
| 2 | Quản lý thư viện | Admin thêm thư viện (Movies/Music/TV Shows…), chỉ định thư mục trên đĩa; server **theo dõi và quét** thư mục tự động hoặc khi gọi lệnh quét |
| 3 | Lấy metadata tự động | Khi quét, server đối chiếu tên phim/tập với dịch vụ ngoài (TMDB, MusicBrainz…) để lấy poster, mô tả, năm phát hành, diễn viên |
| 4 | Phát media (streaming) | Client yêu cầu phát item → server **phát trực tiếp** (direct play) hoặc **chuyển mã** (transcode qua FFmpeg) rồi stream (HLS) tới client |
| 5 | Báo cáo trạng thái phát | Client báo tiến trình phát (bắt đầu/tiến trình/dừng) → server lưu "đã xem/đã nghe", vị trí tiếp tục xem |
| 6 | Quản lý người dùng & phân quyền | Admin tạo user, phân quyền (xem thư viện nào, có được chuyển mã không…) |
| 7 | Mở rộng (plugin, Live TV, sao lưu) | Cài plugin từ gói zip; Live TV (tuner/EPG); sao lưu–phục hồi toàn hệ thống |

> Các nghiệp vụ 1–5 là lõi vận hành nhóm đã xác minh trên môi trường cục bộ (mục 4.5).

### 2.2 Actor và Use case

**Actor:**

| Actor | Loại | Mô tả |
|---|---|---|
| **Quản trị viên (Admin)** | Chính | Toàn quyền: cấu hình server, thêm thư viện, quét thư viện, quản lý user/plugin, xem nhật ký |
| **Người dùng (User)** | Chính | Đăng nhập, duyệt thư viện, phát media, tìm kiếm, xem tiếp tục, yêu thích |
| **Khách (Guest)** | Chính (nếu admin bật truy cập công khai) | Duyệt/phát nội dung được phép mà không cần tài khoản |
| **FFmpeg/ffprobe** | Phụ (hệ thống ngoài) | Nhận lệnh từ server để đọc thông tin file media và chuyển mã |
| **Dịch vụ metadata** (TMDB, MusicBrainz…) | Phụ (hệ thống ngoài) | Cung cấp thông tin phim/nhạc khi server tra cứu |

**Bảng use case chính:**

| Actor | Use case |
|---|---|
| User / Admin | Đăng nhập; Đăng xuất |
| User / Admin / Guest | Duyệt thư viện; Tìm kiếm item; Phát item (direct play / transcode); Tạm dừng / dừng / tua; Xem tiếp tục; Đánh dấu yêu thích |
| Admin | Thêm/sửa thư viện; **Quét thư viện**; Quản lý người dùng; Cài plugin; Cấu hình server; Xem nhật ký hoạt động |
| Hệ thống | Theo dõi thay đổi thư mục (file mới/đổi tên) → **tự động quét**; Gọi FFprobe/FFmpeg; Tra cứu metadata ngoài |

**Sơ đồ use case:**

```mermaid
usecaseDiagram
    actor User
    actor Admin
    actor Guest
    actor "FFmpeg/ffprobe" as FF
    rectangle "Jellyfin Server" {
        usecase "Đăng nhập" as UC1
        usecase "Duyệt thư viện" as UC2
        usecase "Phát media" as UC3
        usecase "Quản lý thư viện" as UC4
        usecase "Quét thư viện" as UC5
        usecase "Quản lý người dùng" as UC6
        usecase "Gọi FFmpeg chuyển mã" as UC7
    }
    User --> UC1
    User --> UC2
    User --> UC3
    Admin --> UC1
    Admin --> UC4
    Admin --> UC5
    Admin --> UC6
    Guest --> UC2
    Guest --> UC3
    UC3 --> UC7
    UC5 --> UC7
```

### 2.3 Cấu trúc mã nguồn

Repo `jellyfin/jellyfin` là solution .NET gồm nhiều project (module), tách theo trách nhiệm:

| Project / thư mục | Vai trò |
|---|---|
| `Jellyfin.Server` | Điểm vào của ứng dụng (entry point) — nạp cấu hình, khởi động web server |
| `Jellyfin.Api` | Lớp REST API — khoảng 60 controller (Items, Sessions, Audio, Users, Library…), xử lý xác thực, WebSocket |
| `Emby.Server.Implementations` | **Lõi nghiệp vụ**: các "manager" (thư viện, phiên, nguồn media, người dùng…), luồng quét thư viện |
| `Jellyfin.Server.Implementations` | Các service phía server: người dùng, thiết bị, bảo mật/xác thực, nhật ký hoạt động, sao lưu, trickplay |
| `MediaBrowser.Controller` | Hợp đồng (interface) + thực thể nghiệp vụ (phim, tập phim, bài hát, phiên…) |
| `MediaBrowser.Model` | Dữ liệu DTO/model dùng chung |
| `MediaBrowser.Providers` | Các "nhà cung cấp metadata" (TMDB, MusicBrainz…) |
| `MediaBrowser.MediaEncoding` | Tương tác FFmpeg/ffprobe: đọc thông tin file, chuyển mã, phụ đề |
| `Emby.Naming` | **Parser tên file/thư mục media** — nhận diện phim/tập/season từ tên file *(fuzz target của báo cáo)* |
| `src/Jellyfin.*` | Các module phụ trợ: mạng, Live TV, database, vẽ ảnh (Drawing), tiện ích mở rộng… |
| `fuzz/` | **Hạ tầng fuzz có sẵn** trong repo (dựng trên SharpFuzz + AFL++) với một số fuzz target mẫu |
| `jellyfin-web` (repo riêng) | Giao diện web viết bằng React — chỉ tham khảo ở mức tổng quan |

### 2.4 Các module, dependency và container chính

**Container chính (mức logical — xem thêm mục 3.1):**

| Container | Chức năng | Tương tác chính |
|---|---|---|
| **Web server (Kestrel) + Middleware** | Nhận HTTP/WebSocket; xác thực, CORS, nén, bắt lỗi | Nhận request từ client |
| **API Controllers** | Dịch route REST thành lệnh nghiệp vụ | Gọi Managers |
| **Managers (lõi nghiệp vụ)** | Thư viện, phiên, nguồn media, người dùng — điều phối mọi thứ | Gọi Providers/MediaEncoding/DB/FS |
| **Metadata Providers** | Tra cứu thông tin phim/nhạc từ dịch vụ ngoài | Gọi mạng (TMDB…) |
| **MediaEncoding (FFmpeg)** | Đọc metadata file, chuyển mã | Gọi tiến trình FFmpeg ngoài |
| **Database (EF Core + SQLite)** | Lưu item, người dùng, trạng thái | Đọc/ghi `jellyfin.db` |
| **File system** | Thư mục media, cache, log | Đọc/ghi đĩa |
| **Hạ tầng fuzz (`fuzz/`)** | Chạy fuzz target bằng SharpFuzz/AFL++ | Gọi thẳng hàm của module cần test |

**Dependency (hướng phụ thuộc) giữa các project — rút gọn:**

```mermaid
graph LR
    A[Jellyfin.Server] --> B[Jellyfin.Api]
    B --> C[Emby.Server.Implementations]
    B --> D[Jellyfin.Server.Implementations]
    C --> E[MediaBrowser.Controller]
    E --> F[MediaBrowser.Model]
    C --> G[MediaBrowser.Providers]
    C --> H[MediaBrowser.MediaEncoding]
    C --> I[Emby.Naming]
    H --> J[(FFmpeg ngoài)]
    C --> K[(SQLite)]
```

### 2.5 Dataflow

**Luồng A — Phát media (streaming):**

```
Client (web/mobile)
  → Kestrel + middleware (xác thực)
  → Controller (Audio/Video/Playstate)
  → Managers (MediaSourceManager chọn direct play hay transcode)
     ├─ Direct play: đọc file từ đĩa → trả byte trực tiếp
     └─ Transcode: MediaEncoding → FFmpeg → luồng HLS → client
  ← Client báo cáo tiến trình (start/progress/stop) → lưu "đã xem"
```

**Luồng B — Nạp file media vào thư viện** *(luồng này là tiền đề cho fuzz target, xem mục 5–6):*

```
Thư mục media trên đĩa (file do người dùng đặt vào)
  → LibraryMonitor (theo dõi thay đổi)  HOẶC  lệnh "Quét thư viện" (API /Library/Refresh)
  → Quét: liệt kê file/thư mục
  → Resolvers quyết định loại item (phim/tập/bài hát…)
      └─ Gọi Emby.Naming để PARSE TÊN FILE → nhận diện phim / series / season / tập
  → FFprobe đọc thông tin kỹ thuật của file (codec, thời lượng…)
  → Lưu kết quả vào SQLite (jellyfin.db) → hiện ra API /Items cho client
```

> Trong luồng B, **tên file/thư mục là input không tin cậy do người dùng kiểm soát hoàn toàn** — đây là nơi fuzz target tác động (mục 5.2).

---

## 3. Kiến trúc hệ thống và module liên quan

### 3.1 Sơ đồ kiến trúc tổng thể (mức container)

```mermaid
graph TB
    subgraph Clients["Client"]
        Web["Jellyfin Web (React)"]
        Other["App mobile / TV / SDK"]
    end

    subgraph Server["Jellyfin Server — một tiến trình .NET (cổng 8096)"]
        MW["Kestrel + Middleware<br/>(xác thực, CORS, nén, bắt lỗi)"]
        API["API Controllers (REST)<br/>Items · Audio · Sessions · Users · Library ..."]
        WS["WebSocket<br/>(thông báo trạng thái thời gian thực)"]
        MGR["Managers — lõi nghiệp vụ<br/>(Thư viện · Phiên · Nguồn media · Người dùng)"]
        PROV["Metadata Providers<br/>(TMDB, MusicBrainz, ...)"]
        ENC["MediaEncoding<br/>(đọc file · chuyển mã)"]
        DB["Database<br/>EF Core + SQLite"]
        FS["File system<br/>(thư mục media, cache, log)"]
    end

    FFMPEG[("FFmpeg / ffprobe<br/>tiến trình ngoài")]

    Web --> MW
    Other --> MW
    MW --> API
    MW --> WS
    API --> MGR
    MGR --> PROV
    MGR --> ENC
    MGR --> DB
    MGR --> FS
    ENC --> FFMPEG
```

### 3.2 Giải thích kiến trúc

Hệ thống gồm **bốn lớp chính** chạy trong **một tiến trình duy nhất**:

1. **Lớp tiếp nhận** — Kestrel (web server của .NET) nhận HTTP/WebSocket, middleware xử lý xác thực, CORS, nén và bắt lỗi tập trung trước khi chuyển tiếp.
2. **Lớp API** — các controller REST dịch đường dẫn HTTP thành lệnh nghiệp vụ, không chứa logic nhiều — chỉ điều phối về Managers.
3. **Lớp lõi (Managers)** — trái tim của hệ thống: LibraryManager điều phối quét thư viện và chọn nguồn phát, SessionManager quản lý phiên/phát, MediaSourceManager quyết định direct play hay transcode, UserManager quản lý tài khoản. Lớp này nối tới **mọi tài nguyên**: Providers (metadata ngoài), MediaEncoding (FFmpeg), Database, File system.
4. **Lớp dữ liệu** — EF Core + SQLite cho dữ liệu có cấu trúc; file system cho media/cache/log; FFmpeg là tiến trình ngoài, mỗi lần cần sẽ được MediaEncoding khởi động và truyền tham số.

**Vì sao dừng ở mức container khi phân tích kiểm thử**: mỗi container là một "cửa vào" rõ ràng của input — ví dụ *"File system nhận file/thư mục từ người dùng"* hay *"API nhận query/JSON"*. Nhìn theo container, ta khoanh được **bề mặt input không tin cậy** cần fuzz mà không phải lần mò toàn bộ hàng trăm nghìn dòng code. Fuzz không phủ cả container (quá lớn) mà nhắm vào **các hàm parse bên trong** container phù hợp (mục 3.3, 5.2).

### 3.3 Các module liên quan đến mục tiêu kiểm thử

Fuzz target đã chốt là bề mặt **"Nạp file media vào thư viện"** (chi tiết ở 5.2). Các module nằm trên luồng nạp file, theo thứ tự dữ liệu đi qua:

| Module (project) | Thành phần tham gia luồng nạp file | Vai trò với kiểm thử |
|---|---|---|
| `Emby.Server.Implementations` | **LibraryMonitor** (theo dõi thư mục), **LibraryManager** (điều phối quét), các **Resolver** (MovieResolver, SeriesResolver, EpisodeResolver…) quyết định loại item | **Tầng quét**: nhận file từ đĩa, gọi parser, ghi DB. Là nơi oracle hộp đen quan sát (crash/treo khi quét) |
| **`Emby.Naming`** | Các parser: `VideoResolver`, `VideoListResolver`, `EpisodePathParser`, `SeasonPathParser`, `SeriesPathParser`, `CleanStringParser`, `StackResolver` | **FUZZ TARGET CHÍNH** — nhận chuỗi tên file/thư mục, trả về kết quả nhận diện (phim/tập/season…). Thuần xử lý chuỗi, input do người dùng kiểm soát hoàn toàn |
| `Jellyfin.Api` | **LibraryController** — endpoint lệnh quét thư viện (`/Library/Refresh`) | Điểm hộp đen để **chủ động kích hoạt** quét khi experiment |
| `MediaBrowser.MediaEncoding` | **MediaEncoding/ffprobe** — đọc thông tin kỹ thuật file | **Không phải fuzz target** (gọi tiến trình ngoài); chỉ quan sát cách server xử lý khi ffprobe gặp file hỏng |
| `fuzz/` (trong repo) | Hạ tầng fuzz sẵn có (SharpFuzz + AFL++) kèm một số target mẫu | **Tận dụng** làm nền cho fuzz target mới thay vì dựng từ đầu |

**Module ngoài phạm vi fuzz** (liệt kê để rõ ranh giới, lý do chi tiết ở 5.3): nhóm module **quản lý phiên & báo cáo phát playback** (SessionManager, các WebSocket listener của phiên). Qua đối chiếu issue tracker và mã nguồn, hành vi dùng chung phiên giữa nhiều tab trình duyệt là **thiết kế có chủ đích, không phải lỗi** — nên không có gì để fuzz ở đây; bài chỉ kiểm thử bề mặt nhập file.

---

## 4. Môi trường triển khai và kiểm chứng (Windows)

### 4.1 Yêu cầu môi trường

| Phần mềm | Phiên bản đã dùng | Ghi chú |
|---|---|---|
| Windows 10/11 x64 | — | Môi trường thực hiện của nhóm |
| **.NET SDK** | **10.0.402** | Bắt buộc — `global.json` của dự án yêu cầu .NET 10 |
| Git | bất kỳ | Lấy mã nguồn và chốt phiên bản |
| Node.js / npm | ≥ 24 / ≥ 11 | Chỉ phục vụ build giao diện web (`jellyfin-web`) |
| FFmpeg | khuyến nghị | Cần cho probe/transcode/thumbnail; thiếu thì server vẫn chạy nhưng không phát được video |
| VS Code + C# Dev Kit | mới nhất | Khuyến nghị — dùng F5 để chạy server |

### 4.2 Cấu hình hệ thống

| Hạng mục | Giá trị |
|---|---|
| Phiên bản mã nguồn | Release **v12.2** (server `SharedVersion.cs = 12.2.0`, web `package.json = 12.2.0`) |
| Cổng server | **8096** — cổng mặc định của Jellyfin, **chưa cấu hình lại** (không dùng file `.env`) |
| Kiểu chạy | Server chạy `--nowebclient` (chỉ backend/API); web client chạy riêng bằng webpack-dev-server ở cổng **8080**, trỏ về `http://localhost:8096` |
| Đường dẫn server | `{{ĐƯỜNG DẪN SERVER}}` |
| Đường dẫn web client | `{{ĐƯỜNG DẪN WEB}}` |
| Dữ liệu / DB | `%LocalAppData%\jellyfin\` (chứa `jellyfin.db`, `config\`, `log\`) — mặc định của Jellyfin trên Windows |

### 4.3 Quy trình cài đặt và khởi chạy

**Bước 1 — Lấy mã nguồn và chốt phiên bản**

```powershell
# Server: clone và checkout đúng tag release 12.2
git clone https://github.com/jellyfin/jellyfin.git {{ĐƯỜNG DẪN SERVER}}
git -C {{ĐƯỜNG DẪN SERVER}} checkout v12.2

# Web: tải bản release 12.2 của jellyfin-web (giải nén, không cần clone)
#   https://github.com/jellyfin/jellyfin-web/releases/tag/v12.2
```

Kiểm tra đã đúng phiên bản: `SharedVersion.cs` = `12.2.0` (server), `package.json` `"version": "12.2.0"` (web).

**Bước 2 — Build giao diện web (tạo thư mục `dist`)**

```powershell
npm --prefix {{ĐƯỜNG DẪN WEB}} install
npm --prefix {{ĐƯỜNG DẪN WEB}} run build:production
```

**Bước 3 — Cấu hình khởi chạy server**

Trong `Jellyfin.Server\Properties\launchSettings.json`:
- Thêm `"commandLineArgs": "--nowebclient"` cho profile `Jellyfin.Server` (server không phục vụ web tĩnh, chỉ chạy API).
- Khai báo biến môi trường `JELLYFIN_WEB_DIR` trỏ tới `{{ĐƯỜNG DẪN WEB}}\dist` (phòng khi chuyển sang chế độ server tự host web).
- `applicationUrl`: `http://localhost:8096`.

**Bước 4 — Khởi chạy**

```powershell
# Terminal 1 — server
dotnet run --project {{ĐƯỜNG DẪN SERVER}}\Jellyfin.Server -- --nowebclient

# Terminal 2 — web client (dev, hot reload)
npm --prefix {{ĐƯỜNG DẪN WEB}} start
```

**Bước 5 — Kết nối và thiết lập lần đầu**

1. Mở `http://localhost:8080` → **Add Server** → nhập `http://localhost:8096`.
2. Lần đầu server trống → wizard **tạo tài khoản admin**.
3. Đăng nhập → thêm thư mục media → quét thư viện → dùng được.

### 4.4 Kết quả kiểm chứng

Server khởi động thành công (log mong đợi):

```
Jellyfin version: 12.2.0.0
Program data path: C:\Users\<user>\AppData\Local\jellyfin
Now listening on: http://0.0.0.0:8096
Startup complete
```

| # | Hạng mục | Kết quả |
|---|---|---|
| 1 | Server bind cổng 8096 | {{kiểm tra: log Now listening}} |
| 2 | API công khai phản hồi (`GET /System/Info/Public`) | {{JSON Version 12.2.0}} |
| 3 | Web client tại 8080 kết nối server qua Add Server | {{kiểm tra}} |
| 4 | Đăng nhập / tạo admin thành công | {{kiểm tra}} |
| 5 | DB được tạo (`jellyfin.db` trong `%LocalAppData%\jellyfin`) | {{kiểm tra}} |

{{ẢNH 4.4 — log khởi động server / trang đăng nhập}}

### 4.5 Kiểm chứng luồng nghiệp vụ chính

Nhóm đã chạy tuần tự **3 luồng** trên môi trường cục bộ:

**Luồng 1 — Đăng nhập**
1. Mở web → Add Server `http://localhost:8096` → đăng nhập tài khoản admin.
2. **Kết quả mong đợi**: vào được giao diện chính, hiện danh sách thư viện ({{ẢNH 4.5-1}}).

**Luồng 2 — Tạo thư viện + nạp file media + duyệt item**
1. Dashboard → **Library → Add Media Library** → chọn loại (Movies/TV Shows) → trỏ tới thư mục media mẫu trên đĩa.
2. Chờ server quét (hoặc bấm **Scan**).
3. **Kết quả mong đợi**: file xuất hiện trong Items (poster/tên/tập đúng với tên file đã đặt); log server ghi hoạt động quét ({{ẢNH 4.5-2}}).
4. *Quan sát phục vụ fuzz*: đổi tên file/thư mục lạ → quét lại → xem parser xử lý thế nào.

**Luồng 3 — Phát media tới web client**
1. Chọn item → bấm Play.
2. **Kết quả mong đợi**: video phát được (direct play hoặc transcode qua FFmpeg — xem log để biết); tiến trình phát báo về server, item hiển thị "đã xem một phần" sau khi dừng ({{ẢNH 4.5-3}}).

### 4.6 Kiểm tra tổng thể môi trường (onboarding checklist)

- [ ] `.NET SDK 10.0.402` — `dotnet --list-sdks`
- [ ] Server đúng v12.2 — `SharedVersion.cs = 12.2.0`
- [ ] Web đúng v12.2 — `package.json = 12.2.0`
- [ ] Server chạy, log `Now listening on: http://0.0.0.0:8096`
- [ ] `GET /System/Info/Public` phản hồi JSON
- [ ] Web 8080 kết nối server 8096, đăng nhập được
- [ ] Tạo thư viện → quét → item hiện ra
- [ ] Phát thử 1 video thành công
- [ ] `jellyfin.db` được tạo trong `%LocalAppData%\jellyfin`

---

## 5. Kế hoạch áp dụng kiểm thử

### 5.1 Kỹ thuật kiểm thử (Fuzz Testing)

**Định nghĩa.** Fuzz testing (fuzzing) là kỹ thuật **sinh tự động lượng lớn input** — hợp lệ lẫn bất thường — rồi đưa vào hệ thống/tương đương hàm cần kiểm tra, theo dõi xem hệ thống **crash, treo, ném exception không được bắt hoặc cho sai kết quả**. Mục tiêu là phá vỡ các giả định ẩn của lập trình viên về input ("tên file luôn có phần mở rộng", "tên phim ngắn", "đường dẫn không quá dài"…).

**Phân loại fuzzing** (nhóm kỹ thuật quan tâm):

| Phân loại | Ý nghĩa |
|---|---|
| **Generation-based** | Sinh input mới **từ quy tắc/grammar** (từ template tên phim, cấu trúc thư mục…) — chủ động bao phủ được các kiểu "đẹp" và biến thể lạ |
| **Mutation-based** | Lấy input có sẵn rồi **đột biến** (đổi byte, chèn/xóa ký tự) — rẻ, giữ được tính hợp lệ tương đối của seed |
| **Coverage-guided** | Theo dõi **đường code đã đi qua** (coverage) để hướng dẫn biến đổi — tìm được nhánh khó chạm tới hơn (AFL++ là dạng này) |
| **In-process / out-of-process** | Fuzz **trong cùng tiến trình** (nhanh, crash được ghi nhận trực tiếp, cần target ổn định) vs fuzz **qua tiến trình riêng** (cô lập hơn, chậm hơn) |

**Vì sao Jellyfin phù hợp với fuzz:**
1. **Input không tin cậy phong phú**: tên file/thư mục, nội dung file, query API, metadata XML… — nhiều bề mặt do người dùng kiểm soát hoàn toàn.
2. **Nhiều parser chuỗi phức tạp**: đặt tên phim/tập, phụ đề, metadata — nơi lỗi regex/parse thường ẩn (xem 5.2).
3. **Có sẵn hạ tầng fuzz trong repo**: thư mục `fuzz/` của Jellyfin đã chứa các project fuzz dựng sẵn trên **SharpFuzz** — nhóm không phải dựng pipeline từ đầu.

**Công cụ đã chọn: SharpFuzz + AFL++** (ở mức giới thiệu, nhóm chưa sử dụng trước đây):

| Công cụ | Vai trò |
|---|---|
| **SharpFuzz** | Thư viện **fuzz cho .NET** — bọc một hàm/harness .NET thành fuzz target chạy **in-process** cùng afl-fuzz: nhận input (chuỗi/byte) từ bộ sinh, đưa thẳng vào hàm target. Dùng để fuzz trực tiếp các parser của `Emby.Naming` |
| **AFL++** | **Engine fuzz coverage-guided** mạnh (thế hệ sau AFL) — thực hiện việc **biến đổi corpus, theo dõi coverage, tìm input mới**, quản lý thư mục crashes/hangs. SharpFuzz và AFL++ **bổ sung cho nhau**: SharpFuzz "nói chuyện" với mã .NET, AFL++ điều khiển chiến lược tìm kiếm |

> Repo Jellyfin có sẵn một số fuzz target mẫu dựng bằng SharpFuzz — làm nền để nhóm thêm target mới của mình.

### 5.2 Phạm vi kiểm thử

**Xuất phát từ hộp đen — bề mặt "Nạp file media vào thư viện":**

Người dùng thả file vào thư mục media (kể cả qua ổ mạng/NAS) → server **theo dõi thay đổi** hoặc nhận lệnh **quét thư viện** → quét: liệt kê file → **parse tên** → probe nội dung → ghi DB → hiện item. Thả file là xong, **không cần biết credentials API** → bề mặt đầu vào "rẻ" mà rộng.

**Ba lớp biến fuzz** (thứ tự ưu tiên):

| Lớp | Biến | Cách sinh | Bề mặt bị tấn công |
|---|---|---|---|
| **L1 — Tên file/thư mục** *(lõi)* | Tên phim/tập, năm, phần mở rộng, ký tự Unicode/đặc biệt, độ dài | **Generator** (script) sinh tên theo grammar quy ước đặt tên + ký tự bất thường | Các parser trong **`Emby.Naming`** |
| **L2 — Cấu trúc thư mục** | Cây sâu, nhiều file, trùng tên, path quá dài | Script tạo tree | Logic quét + resolver danh sách file |
| **L3 — Nội dung file** | Byte rác trong container `.mkv/.mp4/.mp3` "hợp lệ giả" | **Mutation**: `radamsa`/`zzuf` trên seed thật | (Gián tiếp) sự chịu lỗi của luồng quét khi ffprobe gặp file hỏng — **ffprobe không phải target** |

**Hộp trắng (RCA)**: khi L1 gây crash/treo, truy về **hàm parse trong `Emby.Naming`** tương ứng (`VideoResolver`, `EpisodePathParser`, `SeasonPathParser`, `SeriesPathParser`, `CleanStringParser`, `VideoListResolver`, `StackResolver`) rồi fuzz sâu.

**Bằng chứng bề mặt có giá trị khai thác** (issue/PR công khai của Jellyfin):

| Issue/PR | Nội dung | Trạng thái |
|---|---|---|
| [PR #18420](https://github.com/jellyfin/jellyfin/pull/18420) | **Regex treo trong parser tên tập phim**: tên chứa nhiều dấu ngoặc `[...]` gây backtracking vô hạn — 53 ký tự đã mất ~29 giây, **quét thư viện treo**; regex không có match timeout. PR ghi *"không tìm thấy issue nào trước đây"* → lỗi **còn nguyên, chưa được phủ test** | Mở (open) |
| [#15603](https://github.com/jellyfin/jellyfin/issues/15603) | Quét thư viện vào **vòng lặp vô hạn** lỗi `DirectoryNotFoundException` khi đổi tên thư mục | Đóng (`not_planned`) |
| [#16083](https://github.com/jellyfin/jellyfin/issues/16083) | Quét treo ở 87%, **vòng lặp vô hạn, CPU 100%** | Đóng |
| [#15040](https://github.com/jellyfin/jellyfin/issues/15040), [#13197](https://github.com/jellyfin/jellyfin/issues/13197) | Kết quả quét **sai**: season thành mục rỗng / NFO season không được tôn trọng khi import | Đóng (bug) |

**Backlog (mở rộng sau, không thuộc đợt này)**: JSON converters, parser phụ đề, metadata XML/NFO, import backup; các fuzz target sẵn có trong `fuzz/`.

**Loại khỏi phạm vi** (kèm lý do):

| Hạng mục | Lý do loại |
|---|---|
| Logic **phiên/playback** (quản lý phiên, báo cáo phát) | Hành vi dùng chung phiên giữa nhiều tab là **thiết kế có chủ đích** — xem 5.3; không phải lỗi → không có gì để fuzz |
| **FFmpeg/ffprobe** | Tiến trình ngoài — chỉ quan sát server xử lý khi nó fail |
| **SQLite engine**, toàn bộ **HTTP pipeline** | Thư viện ngoài / bề mặt quá lớn, không thuộc mục tiêu K09 |

### 5.3 Giả định & cơ sở xác định hành vi mong đợi

| Input | Hành vi mong đợi | Cơ sở |
|---|---|---|
| Tên file/thư mục hợp lệ theo quy ước | Quét không crash/treo; item nhận diện đúng (phim/tập/season) | Tài liệu đặt tên media chính thức của Jellyfin (jellyfin.org/docs) |
| Tên file bất thường (dài, Unicode, bracket, rỗng…) | Vẫn không crash/treo; nếu không nhận diện được thì bỏ qua item đó — **không được treo vô hạn** | Quy tắc chung của hệ thống: input xấu → bỏ qua, không sập (đối chiếu [PR #18420](https://github.com/jellyfin/jellyfin/pull/18420): hiện tại vi phạm giả định này) |
| File **nội dung hỏng** (byte rác) | ffprobe báo lỗi là **bình thường**; server phải chịu lỗi, ghi log, **tiếp tục quét** các file khác | Thiết kế chịu lỗi của luồng quét (ffprobe là tiến trình ngoài, fail được dự kiến) |
| Session/playback giữa nhiều tab | **Không đặt kỳ vọng lỗi** — đây là hành vi theo thiết kế | Đoạn dưới |

**Về hành vi nhiều tab cùng phiên (session)**: qua truy vấn issue tracker của cả hai repo chính thức (khoảng 50 truy vấn), **không có issue nào mô tả đúng kịch bản "nhiều tab trình duyệt dùng chung một phiên"**; issue gần nhất liên quan ([#11755](https://github.com/jellyfin/jellyfin/issues/11755)) bị đóng `not_planned`, và thay đổi hành vi phiên đi kèm [PR #14494](https://github.com/jellyfin/jellyfin/pull/14494). Về mặt thiết kế, Jellyfin xác định phiên theo **"một thiết bị = một phiên"** (khóa phiên ghép từ client, thiết bị và người dùng), còn web client chủ động giữ mã thiết bị ở phía trình duyệt — hai tab cùng trình duyệt mặc nhiên cùng thiết bị, tức cùng phiên. Do đó đây là **thiết kế có chủ đích, không phải lỗi** → module phiên/playback bị loại khỏi phạm vi fuzz (5.2).

### 5.4 Rủi ro và giới hạn

| Rủi ro / giới hạn | Cách xử lý |
|---|---|
| **False positive từ ffprobe**: file rác → log `ERR` dày đặc | Chỉ coi là tín hiệu khi **tiến trình server** crash/treo hoặc exception trong mã Jellyfin; lọc log theo nguồn |
| **Filesystem Windows giới hạn ký tự** (`<>:"/\|?*`) | Ghi rõ giới hạn; bổ sung corpus trên WSL/Linux nếu cần phủ ký tự đó |
| **Nhiễu oracle "treo"** do quét số file lớn | Chọn ngưỡng timeout theo baseline corpus seed; cô lập CPU/RAM máy chạy |
| **Phạm vi đạo đức** | Chỉ thả file vào thư viện **local do nhóm dựng**; không đụng tới server của người khác |
| **Giới hạn của K09** | Không phủ toàn hệ thống; không fuzz tiến trình ngoài (FFmpeg); một fuzz target duy nhất theo đã chốt |

### 5.5 Tiêu chí pass/fail

| Loại | Tiêu chí |
|---|---|
| **Pass — quy trình** *(không phụ thuộc tìm được bug)* | Chạy **trọn pipeline hộp đen**: sinh corpus → thả file → refresh → quan sát oracle → thu hẹp reproducer; **và trọn pipeline hộp trắng**: dựng harness → chạy AFL++ → minimize — trên ít nhất **1 parser** của `Emby.Naming` |
| **Pass — phát hiện** | Mọi tín hiệu oracle quy về được **reproducer tối thiểu + vị trí module**; crash chỉ được công nhận khi **tái hiện được** bằng reproducer |
| **Fail** | Fuzz "mù": không có target/harness cụ thể; công nhận crash không tái hiện được; dùng server thật ngoài máy local |

### 5.6 Kế hoạch triển khai

| # | Bước | Đầu ra |
|---|---|---|
| 1 | Chuẩn bị **corpus seed** L1/L2/L3 (mục 6.2) | Thư mục corpus `00_seed` + các batch `NN_...` |
| 2 | **Experiment hộp đen** từng batch (20–200 file/batch) theo quy trình 6.4, có stopwatch + giám sát PID/CPU | Nhật ký batch + tín hiệu oracle (nếu có) |
| 3 | **Thu hẹp reproducer** (binary search file) | Tập file/tên nhỏ nhất gây lỗi |
| 4 | Dựng **harness SharpFuzz** (mở rộng project fuzz sẵn có trong `fuzz/`) trên parser gây lỗi | Fuzz target chạy được |
| 5 | **Chạy AFL++** ≥ N phút rồi minimize | Crash/hang + minimized input |
| 6 | **RCA & viết báo cáo kết quả** | Kết quả fuzz — dành cho **báo cáo lần sau** (mục 7 của lần sau) |

**Timeline**: hoàn thành bước 1–3 trước/bằng **20/10** (đây là nội dung báo cáo giữa kỳ); bước 4–6 chạy sau khi báo cáo giữa kỳ được chốt.

---

## 6. Kịch bản và thiết kế kiểm thử

### 6.1 Tổng quan experiment hộp đen

```mermaid
flowchart LR
    A["Sinh corpus<br/>(generator L1/L2,<br/>radamsa L3)"] --> B["Thả vào thư mục<br/>library (Movies/TV Shows)"]
    B --> C["Trigger: LibraryMonitor<br/>tự nhận / gọi<br/>POST /Library/Refresh"]
    C --> D["Quan sát oracle<br/>trong lúc quét + 60s sau<br/>(PID, CPU, log, HTTP, /Items)"]
    D --> E{"Có tín hiệu?"}
    E -- Không --> F["Batch tiếp theo"]
    E -- Có --> G["Thu hẹp: binary search<br/>file trong batch"]
    G --> H["Minimized reproducer<br/>(tên file/thư mục)"]
    H --> I["RCA → gọi thẳng hàm<br/>Emby.Naming bằng harness"]
    F --> A
```

### 6.2 Thiết kế corpus seed

**L1 — Tên file/thư mục** (lõi; seed cho cả hộp trắng):

| Nhóm seed | Ví dụ tên file (`.mkv`) | Mục tiêu |
|---|---|---|
| Phim chuẩn | `The Matrix (1999).mkv`, `Inception (2010) [1080p].mkv` | baseline hợp lệ |
| Series chuẩn | `Show.Name.S01E02.1080p.mkv` trong `Show/Season 1/` | baseline TV |
| Ranh giới năm/version | `Film (9999).mkv`, `Film (0).mkv`, `Film (2024) {imdb-tt123}.mkv`, `Film (2024) part1.mkv` | regex năm, multi-version, stacking |
| Ký tự bất thường | Unicode (Tiếng Việt có dấu, emoji), `{}[]()#!&%$`, quote, space/dot đầu-cuối | phá vỡ giả định của parser |
| Kiểu chuỗi | tên **rỗng**, 300+ ký tự, chuỗi lặp `aaaa…`, số thuần `12345.mkv`, hex GUID-like | `CleanStringParser`, regex DoS |
| Tập/season giả | `Show.S00E00.mkv`, `Show 1x99.mkv`, `Show Season 10 Episode -1.mkv` | `EpisodePathParser`, `SeasonPathParser` |
| Stub/extra/trailer | `movie-cd1.mkv`, `movie-trailer.mkv`, `movie-sample.mkv`, `movie.iso` | `StackResolver`, `StubResolver` |
| Extension mờ | `file.MKV`, `file.mkv.txt`, `file.mp3.mkv`, `file` (không ext) | `IsVideoFile` / `IsAudioFile` |

**L2 — Cấu trúc thư mục**: cây `a/b/c/…` sâu 30 cấp; 5.000 file cùng thư mục; 2 file khác tên nhưng chuẩn hoá trùng nhau; đường dẫn > 255 ký tự (nếu FS cho).

**L3 — Nội dung file**: 1 file `.mp3` và 1 file `.mkv` vài KB tự tạo hợp lệ → mutate bằng `radamsa --seed` (100 biến thể/lượt).

### 6.3 Bảng oracle (tiêu chí "lỗi")

| Oracle | Cách đo | Ngưỡng | Ý nghĩa |
|---|---|---|---|
| **Server crash / PID đổi** | Theo dõi PID + log `Main: Shutdown` | Bất kỳ lần nào | Lỗi nghiêm trọng nhất — exception không được bắt trong luồng quét |
| **Scan treo / không kết thúc** | Chưa có `Library refresh completed` | Quá **5× thời gian** quét baseline corpus seed, CPU vẫn pinned | Hang/vòng lặp trong parser hoặc resolver |
| **HTTP 5xx** khi refresh/duyệt item | Log `ExceptionMiddleware: Error processing request` + curl lại endpoint Items | Bất kỳ lần nào | Exception lộ ra ngoài API |
| **Log `ERR` hàng loạt** | Grep log theo batch | Cao bất thường so với baseline | Early-warning, "gần lỗi" |
| **Kết quả quét sai** (item ma, metadata lệch, item biến mất) | So sánh API `/Items` trước/sau | Mọi sai khác không giải thích được | Sai chức năng (không crash) — mức thấp hơn, ghi nhận |
| **RAM phình theo corpus** | Đo before/after | Tăng lớn theo số file | DoS tiềm tàng |

> **False positive cần loại**: ffprobe log `ERR` với file rác là **bình thường** — chỉ coi là tín hiệu khi **tiến trình server** chết/treo hoặc exception nằm trong mã Jellyfin.

### 6.4 Quy trình chạy từng batch

1. **Dọn**: dừng server (hoặc chờ debounce), đưa thư mục library về corpus `00_seed`.
2. **Thả** corpus `NN_...` vào thư mục (mỗi batch 20–200 file để dễ khoanh vùng).
3. **Khởi động server / gọi `POST /Library/Refresh`**; bật stopwatch.
4. **Quan sát oracle** (6.3) **trong suốt quét + 60s sau**.
5. **Nếu có tín hiệu** → **thu hẹp**: binary search các file trong batch (chạy nửa đầu, nửa sau…) cho tới **tập file nhỏ nhất** gây lỗi = *minimized reproducer*.
6. **RCA**: reproducer là **tên file/thư mục** → bước sang hộp trắng (6.5); reproducer là **nội dung file** → ghi nhận ranh giới xử lý lỗi của luồng quét (không thuộc `Emby.Naming`).

### 6.5 Thiết kế harness hộp trắng (SharpFuzz + AFL++)

| Thành phần | Thiết kế |
|---|---|
| **Entry point** | Gọi trực tiếp hàm parse tương ứng trong `Emby.Naming` với `NamingOptions` **mặc định** (chuần, không mock) — ví dụ reproducer tên tập → `EpisodePathParser`; tên phim → `VideoResolver`; tên bẩn → `CleanStringParser` |
| **Harness** | Nhận `string data` từ SharpFuzz → truyền vào entry point. Đặt trong thư mục `fuzz/` (dựng lại project fuzz sẵn có của repo, bổ sung tham chiếu tới `Emby.Naming`) |
| **Seed corpus** | **Chính các tên đã gây tín hiệu ở hộp đen** (đã thu hẹp) + corpus L1 baseline |
| **Chạy** | afl-fuzz (qua SharpFuzz) — biến đổi corpus, theo dõi coverage, ghi `crashes/` & `hangs/` |
| **Output mong đợi** | (1) **crash/exception in-process** hoặc **hang** kèm stack trace; (2) **minimized input** (afl-tmin) — tên file ngắn nhất gây lỗi; (3) đối chiếu lại oracle hộp đen để xác nhận **cùng gốc lỗi** |
| **Đầu ra K09 mong đợi** | fuzz target + seed corpus + input tái hiện lỗi |

### 6.6 Ma trận truy vết (lớp biến ↔ module ↔ oracle ↔ harness)

| Lớp biến | Module bị tác động | Oracle chính | Nếu lỗi → quay về |
|---|---|---|---|
| **L1 — tên file/thư mục** | `Emby.Naming` (các parser) + resolvers | Scan treo; HTTP 5xx; item sai; log ERR | **Harness hộp trắng** (6.5) trên parser tương ứng |
| **L2 — cấu trúc thư mục** | Resolvers + logic quét thư viện (LibraryManager) | Scan treo; RAM phình; item biến mất | Harness (nếu gốc ở parser) hoặc ghi nhận lỗi tầng quét |
| **L3 — nội dung file** | Luồng quét → ffprobe (ngoài) → xử lý lỗi | Server chịu lỗi? (crash/5xx); ffprobe ERR là bình thường | Không thuộc `Emby.Naming` — ghi nhận ranh giới, không fuzz ffprobe |
| *(tham chiếu)* Session/playback | — | — | **Loại khỏi phạm vi** (5.2, 5.3) |

---

## 8. Kết quả và phụ lục

### 8.1 Kết quả đã đạt được ở giai đoạn này

*(Giai đoạn giữa kỳ — chưa chạy fuzz; phần kết quả fuzz sẽ có ở báo cáo lần sau)*

| # | Kết quả | Nội dung |
|---|---|---|
| 1 | **Môi trường chạy local được xác nhận** | Jellyfin Server v12.2 dựng và chạy trên Windows (cổng 8096), web client kết nối, đăng nhập thành công; 3 luồng nghiệp vụ đã kiểm chứng: **đăng nhập → tạo thư viện/nạp file → phát media** (chi tiết mục 4) |
| 2 | **Phân định hành vi nhiều-tab = thiết kế, không phải lỗi** | Kết luận: dùng chung phiên giữa nhiều tab trình duyệt là **by design** ("một thiết bị = một phiên"). Bằng chứng công khai: issue [#11755](https://github.com/jellyfin/jellyfin/issues/11755) bị đóng `not_planned`; thay đổi hành vi phiên đi kèm [PR #14494](https://github.com/jellyfin/jellyfin/pull/14494) (mục 5.3). Hệ quả: **module phiên/playback bị loại khỏi phạm vi fuzz** |
| 3 | **Phạm vi fuzz đã sát định + thiết kế experiment hoàn chỉnh** | Chốt **1 fuzz target**: bề mặt "Nạp file media vào thư viện" → parser `Emby.Naming`; thiết kế 3 lớp biến fuzz, corpus seed, oracle kèm ngưỡng, quy trình batch, harness SharpFuzz + AFL++, ma trận truy vết (mục 5–6) |
| 4 | **Bằng chứng bề mặt target có giá trị khai thác** | Tra cứu issue/PR công khai của Jellyfin: [PR #18420](https://github.com/jellyfin/jellyfin/pull/18420) (regex treo trong parser tên tập phim, **còn nguyên**), [#15603](https://github.com/jellyfin/jellyfin/issues/15603), [#16083](https://github.com/jellyfin/jellyfin/issues/16083) (quét treo/vòng lặp vô hạn), [#15040](https://github.com/jellyfin/jellyfin/issues/15040), [#13197](https://github.com/jellyfin/jellyfin/issues/13197) (kết quả quét sai) — mục 5.2 |
| 5 | *(Nếu có)* Log quét thư viện mẫu | {{ẢNH 8.1 — log quét / dashboard (tùy chọn)}} |

### 8.2 Phụ lục

**Phụ lục A — Ảnh môi trường & luồng nghiệp vụ**

- {{ẢNH A1 — log khởi động server (tương ứng 4.4)}}
- {{ẢNH A2 — trang đăng nhập / dashboard sau khi kết nối (4.5-1)}}
- {{ẢNH A3 — thư viện sau khi quét (4.5-2)}}
- {{ẢNH A4 — phát media trên web client (4.5-3)}}

**Phụ lục B — Sơ đồ use case**

Xem mục 2.2.

**Phụ lục C — Bảng tóm tắt issue/PR GitHub công khai đã dùng làm bằng chứng**

| # | Tiêu đề | Loại | Trạng thái | Dùng cho |
|---|---|---|---|---|
| [#11755](https://github.com/jellyfin/jellyfin/issues/11755) | Vấn đề liên quan dùng chung phiên/nhiều tab | Issue | Đóng `not_planned` | 5.3 — phân định by design |
| [PR #14494](https://github.com/jellyfin/jellyfin/pull/14494) | Thay đổi hành vi phiên của server | PR | — | 5.3 — phân định by design |
| [PR #18420](https://github.com/jellyfin/jellyfin/pull/18420) | Regex treo khi parse tên tập phim có dấu ngoặc `[...]` | PR | Mở (open) | 1.2, 5.2 — target có giá trị |
| [#15603](https://github.com/jellyfin/jellyfin/issues/15603) | Quét thư viện vào vòng lặp vô hạn (`DirectoryNotFoundException`) | Bug | Đóng `not_planned` | 5.2 |
| [#16083](https://github.com/jellyfin/jellyfin/issues/16083) | Quét treo 87%, vòng lặp vô hạn, CPU 100% | Bug | Đóng | 5.2 |
| [#15904](https://github.com/jellyfin/jellyfin/issues/15904) | Vòng lặp vô hạn "File changed, pruning extracted data" | Bug | Đóng (PR #15906) | 5.2 (tham chiếu) |
| [#15040](https://github.com/jellyfin/jellyfin/issues/15040) | Mọi season thành mục rỗng sau quét | Bug | Đóng | 5.2 — lỗi nhận diện |
| [#13197](https://github.com/jellyfin/jellyfin/issues/13197) | NFO season không được tôn trọng khi import | Bug | Đóng | 5.2 — lỗi nhận diện |

**Phụ lục D — Checklist onboarding rút gọn**

- [ ] Cài .NET SDK **10.0.402**, Node ≥ 24, npm ≥ 11, FFmpeg
- [ ] Clone server + checkout tag **v12.2**; tải release web **12.2**
- [ ] Build web (`npm install` + `build:production`)
- [ ] Cấu hình `launchSettings.json` (`--nowebclient`, cổng 8096)
- [ ] Chạy server (terminal 1) + web dev (terminal 2, 8080)
- [ ] Add Server `http://localhost:8096` → tạo admin → đăng nhập
- [ ] Tạo thư viện → quét → phát thử 1 video
- [ ] Cài **SharpFuzz CLI + AFL++** (cho các bước fuzz tiếp theo)
