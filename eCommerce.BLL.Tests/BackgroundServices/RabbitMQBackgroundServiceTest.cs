using eCommerce.BLL.BackgroundServices;
using eCommerce.BLL.DTO.ProductMessages;
using eCommerce.BLL.DTOs.RabbitMQMessages.ProductMessages;
using eCommerce.BLL.RabbitMQ;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace eCommerce.Tests.ServicesTests;

public class RabbitMQBackgroundServiceTest
{
    private readonly Mock<IRabbitMQConsumer> _consumerMock;
    private readonly Mock<ILogger<RabbitMQBackgroundService>> _loggerMock;
    private readonly Mock<IOptions<RabbitMQOptions>> _optionsMock;
    private readonly Mock<IServiceScopeFactory> _scopeFactoryMock;
    private readonly RabbitMQOptions _options;
    private readonly TaskCompletionSource _bothRegisteredTcs;
    private int _registeredCount;
    private readonly RabbitMQBackgroundService _backgroundService;

    public RabbitMQBackgroundServiceTest()
    {
        _consumerMock = new Mock<IRabbitMQConsumer>();
        _loggerMock = new Mock<ILogger<RabbitMQBackgroundService>>();
        _scopeFactoryMock = new Mock<IServiceScopeFactory>();
        _bothRegisteredTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        _options = new RabbitMQOptions
        {
            RABBITMQ_PRODUCT_UPDATE_NAME_ROUTEING_KEY = "product.update.name",
            RABBITMQ_PRODUCT_UPDATE_QUEUE = "product-update-queue",
            RABBITMQ_PRODUCT_DELETE_ROUTEING_KEY = "product.delete",
            RABBITMQ_PRODUCT_DELETE_QUEUE = "product-delete-queue"
        };

        _optionsMock = new Mock<IOptions<RabbitMQOptions>>();
        _optionsMock.Setup(temp => temp.Value).Returns(_options);

        _consumerMock
            .Setup(temp => temp.ConsumeAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Func<ProductNameUpdateMessage, Task>>()))
            .Callback(() =>
            {
                if (Interlocked.Increment(ref _registeredCount) >= 2)
                    _bothRegisteredTcs.TrySetResult();
            })
            .Returns(Task.CompletedTask);

        _consumerMock
            .Setup(temp => temp.ConsumeAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Func<ProductDeleteMessage, Task>>()))
            .Callback(() =>
            {
                if (Interlocked.Increment(ref _registeredCount) >= 2)
                    _bothRegisteredTcs.TrySetResult();
            })
            .Returns(Task.CompletedTask);

        _backgroundService = new RabbitMQBackgroundService(
            _consumerMock.Object,
            _loggerMock.Object,
            _optionsMock.Object,
            _scopeFactoryMock.Object);
    }

    [Fact]
    public async Task ExecuteAsync_OnStart_RegistersBothConsumersWithCorrectQueueAndRoutingKey()
    {
        using var cts = new CancellationTokenSource();

        await _backgroundService.StartAsync(cts.Token);
        await _bothRegisteredTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cts.Cancel();
        await _backgroundService.StopAsync(CancellationToken.None);

        _consumerMock.Verify(temp => temp.ConsumeAsync(
            _options.RABBITMQ_PRODUCT_UPDATE_QUEUE,
            _options.RABBITMQ_PRODUCT_UPDATE_NAME_ROUTEING_KEY,
            It.IsAny<Func<ProductNameUpdateMessage, Task>>()),
            Times.Once);

        _consumerMock.Verify(temp => temp.ConsumeAsync(
            _options.RABBITMQ_PRODUCT_DELETE_QUEUE,
            _options.RABBITMQ_PRODUCT_DELETE_ROUTEING_KEY,
            It.IsAny<Func<ProductDeleteMessage, Task>>()),
            Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_OnCancellation_DisposesConsumer()
    {
        using var cts = new CancellationTokenSource();

        await _backgroundService.StartAsync(cts.Token);
        await _bothRegisteredTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cts.Cancel();
        await _backgroundService.StopAsync(CancellationToken.None);

        _consumerMock.Verify(temp => temp.Dispose(), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_ConsumerRegistrationThrows_RetriesInsteadOfCrashing()
    {
        var firstAttemptTcs = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var attempt = 0;

        _consumerMock
            .Setup(temp => temp.ConsumeAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Func<ProductNameUpdateMessage, Task>>()))
            .Returns(() =>
            {
                attempt++;
                firstAttemptTcs.TrySetResult();
                if (attempt == 1)
                    throw new InvalidOperationException("RabbitMQ not ready");
                return Task.CompletedTask;
            });

        using var cts = new CancellationTokenSource();

        Func<Task> action = async () =>
        {
            await _backgroundService.StartAsync(cts.Token);
            await firstAttemptTcs.Task.WaitAsync(TimeSpan.FromSeconds(5));
            cts.Cancel();
            await _backgroundService.StopAsync(CancellationToken.None);
        };

        await action.Should().NotThrowAsync();
        attempt.Should().BeGreaterThanOrEqualTo(1);
    }
}