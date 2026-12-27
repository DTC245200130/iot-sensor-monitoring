using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EventContracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var pattern = args.Length > 0 ? args[0] : "order.*";
var host = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";

var factory = new ConnectionFactory { HostName = host };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.ExchangeDeclareAsync(
    exchange: EventNames.Exchange,
    type: ExchangeType.Topic,
    durable: true,
    autoDelete: false);

// Tên queue theo pattern: * thành star, # thành hash
var queueName = "demo.sub." + pattern.Replace("*", "star").Replace("#", "hash");

await channel.QueueDeclareAsync(
    queue: queueName,
    durable: false,
    exclusive: true,
    autoDelete: true,
    arguments: null);

await channel.QueueBindAsync(queue: queueName, exchange: EventNames.Exchange, routingKey: pattern);

// Khử trùng lặp theo EventId, chỉ có hiệu lực trong một tiến trình
var processedIds = new ConcurrentDictionary<string, byte>();

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    DemoEvent? evt;
    try
    {
        var json = Encoding.UTF8.GetString(ea.Body.Span);
        evt = JsonSerializer.Deserialize<DemoEvent>(json);
    }
    catch (JsonException ex)
    {
        Console.WriteLine($"[{pattern}] JSON khong hop le: {ex.Message}");
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    if (evt is null || string.IsNullOrEmpty(evt.EventId))
    {
        Console.WriteLine($"[{pattern}] Su kien rong hoac thieu EventId, bo qua.");
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    if (!processedIds.TryAdd(evt.EventId, 0))
    {
        Console.WriteLine($"[{pattern}] Bo qua su kien trung {evt.EventId}");
        await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
        return;
    }

    Console.WriteLine($"[{pattern}] Nhan {evt.EventId} | {evt.EventType} | v{evt.Version} | {evt.Message} | routingKey={ea.RoutingKey}");
    await Task.Delay(500);   // mô phỏng xử lý
    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(queueName, autoAck: false, consumer: consumer);

Console.WriteLine($"[{pattern}] Dang lang nghe tren queue {queueName}. Ctrl+C de dung.");
await Task.Delay(Timeout.Infinite);
