using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;

namespace eCommerce.BLL.RabbitMQ;

public class RabbitMQConsumer(
    IOptions<RabbitMQOptions> rabbitMQOptions,
    ILogger<RabbitMQConsumer> logger) : IRabbitMQConsumer, IDisposable
{
    private readonly RabbitMQOptions _options = rabbitMQOptions.Value;
    private readonly ILogger<RabbitMQConsumer> _logger = logger;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);

    private IConnection? _connection;
    private IChannel? _channel;

    private async Task<IChannel> EnsureChannelAsync()
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        await _connectionLock.WaitAsync();
        try
        {
            if (_channel is { IsOpen: true })
            {
                return _channel;
            }

            _channel?.Dispose();
            _connection?.Dispose();

            var connectionFactory = new ConnectionFactory
            {
                HostName = _options.RABBITMQ_HOST,
                Port = int.TryParse(_options.RABBITMQ_PORT, out var port) ? port : 5672,
                UserName = _options.RABBITMQ_USERNAME,
                Password = _options.RABBITMQ_PASSWORD
            };

            _connection = await connectionFactory.CreateConnectionAsync();
            _channel = await _connection.CreateChannelAsync();
            return _channel;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async Task ConsumeAsync<T>(string queueName, string routingKey, Func<T, Task> onMessageReceived) where T : class
    {
        var channel = await EnsureChannelAsync();
        var exchangeName = _options.RABBITMQ_PRODUCT_EXCHANGE;

        await channel.ExchangeDeclareAsync(exchange: exchangeName, type: ExchangeType.Direct, durable: true);
        await channel.QueueDeclareAsync(queue: queueName, durable: true, exclusive: false, autoDelete: false);
        await channel.QueueBindAsync(queue: queueName, exchange: exchangeName, routingKey: routingKey);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var messageString = Encoding.UTF8.GetString(body);
                var message = JsonSerializer.Deserialize<T>(messageString);

                if (message != null)
                {
                    await onMessageReceived(message);
                }

                await channel.BasicAckAsync(deliveryTag: ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing RabbitMQ message on queue '{QueueName}'.", queueName);
                await channel.BasicNackAsync(deliveryTag: ea.DeliveryTag, multiple: false, requeue: false);
            }
        };

        await channel.BasicConsumeAsync(queue: queueName, autoAck: false, consumer: consumer);
    }

    public void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        _connectionLock.Dispose();
        GC.SuppressFinalize(this);
    }
}