using System.Text;
using System.Text.Json;
using Messaging.Contracts;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

var host = Environment.GetEnvironmentVariable("RabbitMQ__HostName") ?? "localhost";

var factory = new ConnectionFactory { HostName = host };
await using var connection = await factory.CreateConnectionAsync();
await using var channel = await connection.CreateChannelAsync();

await channel.QueueDeclareAsync(
    queue: QueueNames.TaskQueue,
    durable: true,
    exclusive: false,
    autoDelete: false,
    arguments: null);

// Mỗi lần chỉ giao 1 task chưa ack cho worker này
await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false);

var consumer = new AsyncEventingBasicConsumer(channel);
consumer.ReceivedAsync += async (_, ea) =>
{
    TaskMessage? task;
    try
    {
        var json = Encoding.UTF8.GetString(ea.Body.Span);
        task = JsonSerializer.Deserialize<TaskMessage>(json);
    }
    catch (JsonException ex)
    {
        Console.WriteLine($"[Worker] JSON khong hop le: {ex.Message}");
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    if (task is null)
    {
        Console.WriteLine("[Worker] Payload rong, khong chuyen thanh TaskMessage duoc.");
        await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
        return;
    }

    Console.WriteLine($"[Worker] Nhan {task.TaskId} | {task.TaskName} | uu tien {task.Priority} | redelivered={ea.Redelivered}");
    await Task.Delay(TimeSpan.FromSeconds(2));   // mô phỏng xử lý
    Console.WriteLine($"[Worker] Xong {task.TaskId} luc {DateTimeOffset.Now:HH:mm:ss}");

    await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
};

await channel.BasicConsumeAsync(QueueNames.TaskQueue, autoAck: false, consumer: consumer);

Console.WriteLine($"[Worker] Dang cho task tai {host}. Ctrl+C de dung.");
await Task.Delay(Timeout.Infinite);
