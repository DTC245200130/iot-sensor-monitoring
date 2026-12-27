# Báo cáo thực hành tuần 5 - gRPC Calculator

## Phạm vi

Bài thực hành 5.2 (gRPC Calculator) của học phần Phát triển ứng dụng phân tán.
Đây là bài thực hành riêng, đặt trong `CalcGrpcPractice/`, không thuộc kiến trúc IoT của đề tài
và không nằm trong `IoTSensorMonitoring.slnx`. Bài làm theo Phần A (tái tạo, quan sát, điều chỉnh);
mã nguồn được đối chiếu với mô tả của đề vì tệp nguồn của giáo trình không được cấp kèm.

## Cấu trúc

```text
CalcGrpcPractice/
  CalculatorSystem.slnx
  src/CalcGrpcService/
    Protos/calculator.proto        hợp đồng dùng chung
    Services/CalculatorService.cs  logic bốn phép tính
    Program.cs                     AddGrpc, MapGrpcService, HTTP/2
  src/CalcGrpcClient/
    Program.cs                     GrpcChannel, CalculatorClient, các thử nghiệm
```

| Thành phần | Vai trò |
|---|---|
| `calculator.proto` | IDL mô tả dịch vụ `Calculator` (Add, Subtract, Multiply, Divide) và hai thông điệp `CalcRequest`, `CalcReply` |
| Mã sinh bởi `Grpc.Tools` | `CalculatorBase` cho server, `CalculatorClient` cho client; không sửa tay |
| `CalculatorService` | Kế thừa `CalculatorBase`, tự viết công thức; `Divide` ném `RpcException` khi mẫu số bằng 0 |
| `AddGrpc` và `MapGrpcService` | `AddGrpc` đăng ký dịch vụ gRPC vào DI; `MapGrpcService` ánh xạ lớp dịch vụ thành endpoint |
| `GrpcChannel` | Một kênh HTTP/2 dùng cho nhiều lời gọi RPC |

Số thứ tự trường (`a = 1`, `b = 2`, `result = 1`) là định danh trường khi mã hóa nhị phân protobuf,
nên không đổi số khi hợp đồng đã được dùng. Server dùng `GrpcServices="Server"`, client dùng
`GrpcServices="Client"` và cùng trỏ tới một tệp `.proto`. Vì dùng HTTP không mã hóa, endpoint được đặt
`HttpProtocols.Http2` (h2c); do đó trình duyệt không mở được `GET /` của server.

## Cách chạy

Chạy từ thư mục `CalcGrpcPractice`, trong hai terminal riêng:

```powershell
dotnet run --project src/CalcGrpcService --urls http://localhost:5200
dotnet run --project src/CalcGrpcClient
```

## Kết quả thử nghiệm

Kết quả thực tế của client:

| TN | Thao tác | Kết quả |
|---|---|---|
| TN1 - phép tính cơ bản | Add(10, 20), Subtract(20, 8), Multiply(7, 8), Divide(100, 4) | 30, 12, 56, 25 |
| TN2 - chia cho 0 | Divide(10, 0) | `StatusCode=InvalidArgument`, `Detail="Khong the chia cho 0."` |
| TN3 - deadline | Add(1, 2) với deadline trong quá khứ | `StatusCode=DeadlineExceeded`, `Detail=""` |
| TN4 - hủy | Add(1, 2) với token đã hủy trước khi gửi | `StatusCode=Cancelled`, `Detail="Call canceled by the client."` |
| TN4 - dừng server | Dừng service rồi chạy client | **Chưa chạy**, điền kết quả thực tế vào đây |

Nhận xét:

- TN1: mỗi phép tính là một RPC riêng, được xử lý trong phương thức tương ứng của `CalculatorService`.
- TN2: là lỗi nghiệp vụ. Server đã nhận và xử lý yêu cầu rồi từ chối đầu vào; lỗi ném ở `Divide` bằng
  `RpcException` với `StatusCode.InvalidArgument`.
- TN3: `Detail` rỗng cho thấy lỗi phát sinh ở phía client vì thời hạn đã qua sẵn; đây không phải bằng chứng
  server xử lý chậm. `DeadlineExceeded` khác `InvalidArgument` ở chỗ nguyên nhân là hết thời hạn, không phải dữ liệu sai.
- TN4: `Cancelled` do client chủ động hủy trước khi gửi, nên không phản ánh đầy đủ tình huống hủy một RPC
  đang xử lý. Khi server dừng, kỳ vọng các lời gọi cần kết nối báo lỗi giao tiếp (thường là `Unavailable`),
  khác với `Cancelled`; cần xác nhận bằng lần chạy thực tế.

## Phân biệt các loại lỗi

| Loại | StatusCode | Nguyên nhân |
|---|---|---|
| Lỗi nghiệp vụ | `InvalidArgument` | Dữ liệu vào không hợp lệ (chia cho 0) |
| Deadline | `DeadlineExceeded` | Lời gọi vượt thời hạn đặt ở client |
| Cancellation | `Cancelled` | Client chủ động hủy lời gọi |
| Lỗi kết nối | `[điền sau khi chạy TN4]` | Không kết nối được tới server |

## Hai chỉnh sửa nhỏ

| Chỉnh sửa | File và dòng | Trước | Sau |
|---|---|---|---|
| 1. Đổi toán hạng ở client | `src/CalcGrpcClient/Program.cs`, dòng `[điền]` | `[điền kết quả trước]` | `[điền kết quả sau]` |
| 2. Đổi thông điệp lỗi chia cho 0 | `src/CalcGrpcService/Services/CalculatorService.cs`, dòng `[điền]` | `Khong the chia cho 0.` | `[điền thông điệp mới]`; kỳ vọng `StatusCode` vẫn là `InvalidArgument` |

## Giải thích

- **Sơ đồ:** `CalcGrpcClient` → `GrpcChannel` → HTTP/2, protobuf → `CalcGrpcService` → `CalculatorService` → `CalcReply`.
- **Vai trò của `.proto` và stub:** `.proto` là hợp đồng dùng chung (dịch vụ, thông điệp, số thứ tự trường);
  `Grpc.Tools` sinh `CalculatorBase` và `CalculatorClient` nên hai bên không phải tự viết mã mã hóa dữ liệu.
- **Chuyển sang hệ thống thực tế:** cần dùng HTTPS/TLS thay vì h2c không mã hóa và đặt deadline hợp lý cho mọi lời gọi.
- **Lỗi còn tồn tại:** `[điền nếu có, hoặc ghi "không có"]`.
