using CalcGrpc.Services;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);

// HTTP không mã hóa: phải chỉ định HTTP/2 (h2c) thì gRPC mới chạy được
builder.WebHost.ConfigureKestrel(options =>
    options.ConfigureEndpointDefaults(endpoint => endpoint.Protocols = HttpProtocols.Http2));

builder.Services.AddGrpc();

var app = builder.Build();

app.MapGrpcService<CalculatorService>();
app.MapGet("/", () => "CalcGrpcService dang chay. Hay goi RPC bang client gRPC qua HTTP/2.");

app.Run();
