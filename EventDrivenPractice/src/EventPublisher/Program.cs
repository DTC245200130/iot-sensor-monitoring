using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;

var host = args.Length > 0 ? args[0] : (Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost");

var factory = new ConnectionFactory { HostName = host };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false);

var menu = new[]
{
    (RoutingKeys.OrderCreated, "Don hang duoc tao"),
    (RoutingKeys.OrderPaid, "Don hang da thanh toan"),
    (RoutingKeys.OrderShipped, "Don hang da giao van chuyen"),
    (RoutingKeys.UserRegistered, "Nguoi dung moi dang ky"),
    (RoutingKeys.UserUpdated, "Nguoi dung cap nhat ho so"),
};

Console.WriteLine($"Da ket noi RabbitMQ tai {host}. Exchange: {EventNames.Exchange} (topic)");

var counter = 0;
while (true)
{
    Console.WriteLine();
    for (var i = 0; i < menu.Length; i++)
        Console.WriteLine($"  {i + 1}. {menu[i].Item1}");
    Console.WriteLine("  exit. Thoat");
    Console.Write("Chon: ");

    var input = Console.ReadLine()?.Trim();
    if (input is null || input.Equals("exit", StringComparison.OrdinalIgnoreCase)) break;
    if (!int.TryParse(input, out var choice) || choice < 1 || choice > menu.Length)
    {
        Console.WriteLine("Lua chon khong hop le (nhap 1-5 hoac exit).");
        continue;
    }

    var (routingKey, description) = menu[choice - 1];
    counter++;
    var evt = new DemoEvent($"EVT-{counter:D4}", routingKey, description, "1.0", DateTimeOffset.UtcNow);
    var json = JsonSerializer.Serialize(evt);
    var body = Encoding.UTF8.GetBytes(json);

    var props = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = evt.EventId,
        Type = evt.EventType,
        Persistent = true
    };

    await channel.BasicPublishAsync(
        exchange: EventNames.Exchange,
        routingKey: routingKey,
        mandatory: false,
        basicProperties: props,
        body: body);

    Console.WriteLine($"Da phat {evt.EventId} | routing key = {routingKey}");
    Console.WriteLine($"JSON: {json}");
}
