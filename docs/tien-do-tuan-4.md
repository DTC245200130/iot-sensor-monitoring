# Báo cáo thực hành tuần 4 - GraphQL BookCatalog

## Phạm vi

Bài thực hành 4.2 (GraphQL BookCatalog giản lược) của học phần Phát triển ứng dụng phân tán.
Đây là bài thực hành riêng, đặt trong `BookCatalogPractice/`, không thuộc kiến trúc IoT của đề tài
và không nằm trong `IoTSensorMonitoring.slnx`. Bài làm theo Phần A (tái tạo, quan sát, điều chỉnh);
mã nguồn được đối chiếu với mô tả của đề vì tệp nguồn của giáo trình không được cấp kèm.

## Cấu trúc

```text
BookCatalogPractice/
  BookCatalog.slnx
  src/BookGraphqlApi/      Minimal API, endpoint POST /graphql
  src/BookGraphqlClient/   Console client gửi ba truy vấn A, B, C
```

| Thành phần | Vai trò |
|---|---|
| `record Book` | Kiểu C# lưu một cuốn sách (id, title, author, year, genre) |
| `ParseBookFields` | Dùng regex tách tên trường trong khối `books { ... }` |
| `ShapeBook` | Chỉ giữ các trường client yêu cầu (vai trò resolver) |
| `ExecuteQuery` | Kiểm tra truy vấn rỗng, tách trường, kiểm tra trường hợp lệ, dựng kết quả |
| `GraphqlResponse` | Chứa `Data` hoặc `Errors`; có lỗi thì endpoint trả HTTP 400 |

## Cách chạy

Chạy từ thư mục `BookCatalogPractice`, trong hai terminal riêng:

```powershell
dotnet run --project src/BookGraphqlApi --urls http://localhost:5200
dotnet run --project src/BookGraphqlClient -- http://localhost:5200
```

## Kết quả thử nghiệm

Kết quả thực tế của client:

| TN | Truy vấn | Kết quả |
|---|---|---|
| TN1 - chọn trường | `{ books { id title } }` | HTTP 200, 5 sách, mỗi sách chỉ có `id` và `title` |
| TN2 - đọc đủ trường | `{ books { id title author year genre } }` | HTTP 200, 5 sách, mỗi sách đủ 5 trường |
| TN3 - trường không hỗ trợ | `{ books { id price } }` | HTTP 400, `Field không hỗ trợ: price` |
| TN4 - thứ tự và cú pháp | `{ books { title id } }`, `{ books { id, title } }` | **Chưa chạy**, điền kết quả thực tế vào đây |

Nhận xét TN1-TN3:

- Cùng một endpoint `/graphql` nhưng hình dạng dữ liệu phụ thuộc vào truy vấn: TN1 và TN2 có cùng cấu trúc
  `data.books` nhưng khác số trường mỗi phần tử. Việc chọn trường nằm ở `ParseBookFields` và `ShapeBook`.
- TN3 cho thấy hai tầng lỗi: HTTP 400 là mã trạng thái của giao thức; `errors` trong body là lỗi mức truy vấn.
  Ở GraphQL thực tế, lỗi truy vấn thường vẫn trả HTTP 200 kèm `errors`; việc trả 400 là lựa chọn của ví dụ học tập.

TN4 cần ghi: dự đoán trước khi chạy, kết quả thực tế, và giải thích. Dự đoán dựa trên mã
(cần xác nhận bằng lần chạy thực tế): đổi thứ tự thì kết quả theo thứ tự yêu cầu; dấu phẩy làm `id,`
bị coi là tên trường lạ nên báo lỗi, vì bộ phân tích chỉ tách theo khoảng trắng.

## Hai chỉnh sửa nhỏ

| Chỉnh sửa | File và dòng | Trước | Sau |
|---|---|---|---|
| 1. Đổi một nhan đề sách | `src/BookGraphqlApi/Program.cs`, dòng `[điền]` | `[điền kết quả trước]` | `[điền kết quả sau]` |
| 2. Đổi tập trường ở client | `src/BookGraphqlClient/Program.cs`, dòng `[điền]` | `[điền kết quả trước]` | `[điền kết quả sau]` |

## Giải thích

- **Sơ đồ:** client gửi `POST /graphql` với JSON chứa `query` → server chạy `ParseBookFields`, `ExecuteQuery`,
  `ShapeBook` → trả JSON `data` hoặc `errors`.
- **Resolver và field selection:** field selection là việc client chọn trường cần lấy; resolver là phần mã
  lấy giá trị cho từng trường (ở đây chủ yếu là `ShapeBook`).
- **Giới hạn của ví dụ:** bộ phân tích dùng regex nên chỉ nhận một mẫu truy vấn cố định; không có schema thật,
  argument, variable, mutation, alias, fragment hay truy vấn lồng nhau. Đây chưa phải GraphQL engine đầy đủ.
- **Lỗi còn tồn tại:** `[điền nếu có, hoặc ghi "không có"]`.
