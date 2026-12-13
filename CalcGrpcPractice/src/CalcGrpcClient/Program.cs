using CalcGrpc;
using Grpc.Core;
using Grpc.Net.Client;

var address = args.Length > 0 ? args[0] : "http://localhost:5200";

// Một channel dùng cho nhiều lời gọi RPC (HTTP/2 ghép nhiều lời gọi trên một kết nối)
using var channel = GrpcChannel.ForAddress(address);
var client = new Calculator.CalculatorClient(channel);

Console.WriteLine("=== TN1: phép tính cơ bản ===");
await CallAsync("Add(10, 20)", () => client.AddAsync(new CalcRequest { A = 10, B = 20 }).ResponseAsync);
await CallAsync("Subtract(20, 8)", () => client.SubtractAsync(new CalcRequest { A = 20, B = 8 }).ResponseAsync);
await CallAsync("Multiply(7, 8)", () => client.MultiplyAsync(new CalcRequest { A = 7, B = 8 }).ResponseAsync);
await CallAsync("Divide(100, 4)", () => client.DivideAsync(new CalcRequest { A = 100, B = 4 }).ResponseAsync);

Console.WriteLine("=== TN2: chia cho 0 ===");
await CallAsync("Divide(10, 0)", () => client.DivideAsync(new CalcRequest { A = 10, B = 0 }).ResponseAsync);

Console.WriteLine("=== TN3: deadline đã hết hạn ===");
await CallAsync("Add(1, 2) với deadline trong quá khứ", () =>
    client.AddAsync(new CalcRequest { A = 1, B = 2 }, deadline: DateTime.UtcNow.AddSeconds(-1)).ResponseAsync);

Console.WriteLine("=== TN4: hủy trước khi gửi ===");
using var cts = new CancellationTokenSource();
cts.Cancel();
await CallAsync("Add(1, 2) với token đã hủy", () =>
    client.AddAsync(new CalcRequest { A = 1, B = 2 }, cancellationToken: cts.Token).ResponseAsync);

static async Task CallAsync(string label, Func<Task<CalcReply>> call)
{
    try
    {
        var reply = await call();
        Console.WriteLine($"{label} = {reply.Result}");
    }
    catch (RpcException ex)
    {
        Console.WriteLine($"{label} -> RpcException: StatusCode={ex.StatusCode}, Detail=\"{ex.Status.Detail}\"");
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine($"{label} -> OperationCanceledException (đã hủy ở phía client)");
    }
}
