using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;

var host = args.Length > 0 ? args[0] : (Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost");

var factory = new ConnectionFactory { HostName = host };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

Console.WriteLine($"Da ket noi RabbitMQ tai {host}. Nhap ten cong viec (exit de thoat).");

var counter = 0;
while (true)
{
    Console.Write("> ");
    var line = Console.ReadLine();
    if (line is null || line.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase)) break;
    if (string.IsNullOrWhiteSpace(line)) continue;

    counter++;
    var message = new TaskMessage($"TASK-{counter:D4}", line.Trim(), Random.Shared.Next(1, 4), DateTimeOffset.UtcNow);
    var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(message));

    var props = new BasicProperties
    {
        ContentType = "application/json",
        MessageId = message.TaskId,
        Persistent = true
    };

    await channel.BasicPublishAsync(
        exchange: string.Empty,
        routingKey: QueueNames.TaskQueue,
        mandatory: false,
        basicProperties: props,
        body: body);

    Console.WriteLine($"Da gui {message.TaskId} | {message.TaskName} | uu tien {message.Priority}");
}
