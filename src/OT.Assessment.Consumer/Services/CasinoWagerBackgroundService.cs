
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using OT.Assessment.Consumer.Services;
using OT.Assessment.Infrastructure.Contracts;

namespace OT.Assessment.Consumer.BackgroundServices;

public sealed class CasinoWagerBackgroundService : BackgroundService
{
    private const string MainQueue = "casino-wager-queue";
    private const string RetryQueue = "casino-wager-retry-queue";
    private const string DeadLetterQueue = "casino-wager-dead-letter-queue";
    private const int MaxRetries = 3;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<CasinoWagerBackgroundService> _logger;

    public CasinoWagerBackgroundService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<CasinoWagerBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ:Host"]!,
            Port = _configuration.GetValue<int>("RabbitMQ:Port"),
            UserName = _configuration["RabbitMQ:Username"]!,
            Password = _configuration["RabbitMQ:Password"]!,
            DispatchConsumersAsync = false,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(5)
        };

        using var connection = factory.CreateConnection();
        using var channel = connection.CreateModel();

        channel.QueueDeclare(
            MainQueue, true, false, false);

        channel.QueueDeclare(
            DeadLetterQueue, true, false, false);

        var retryArguments = new Dictionary<string, object>
        {
            ["x-message-ttl"] = 5000,
            ["x-dead-letter-exchange"] = "",
            ["x-dead-letter-routing-key"] = MainQueue
        };

        channel.QueueDeclare(
            RetryQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: retryArguments);

        channel.BasicQos(
            prefetchSize: 0,
            prefetchCount: 1,
            global: false);

        var consumer = new EventingBasicConsumer(channel);

        consumer.Received += async (_, eventArgs) =>
        {
            var wagerId = eventArgs.BasicProperties.MessageId;

            try
            {
                var message = JsonSerializer.Deserialize<CasinoWagerMessage>(
                    eventArgs.Body.ToArray());

                if (message == null ||
                    message.WagerId == Guid.Empty ||
                    message.AccountId == Guid.Empty ||
                    string.IsNullOrWhiteSpace(message.Username) ||
                    string.IsNullOrWhiteSpace(message.GameName) ||
                    string.IsNullOrWhiteSpace(message.Provider) ||
                    message.Amount < 0 ||
                    message.NumberOfBets < 0)
                {
                    throw new InvalidDataException(
                        "Invalid casino wager message.");
                }

                using var scope = _scopeFactory.CreateScope();

                var processor = scope.ServiceProvider
                    .GetRequiredService<WagerMessageProcessor>();

                await processor.ProcessAsync(
                    message,
                    stoppingToken);

                channel.BasicAck(
                    eventArgs.DeliveryTag,
                    multiple: false);

                _logger.LogInformation(
                    "Processed wager {WagerId}", message.WagerId);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed processing wager {WagerId}", wagerId);

                try
                {
                    var retryCount = 0;

                    if (eventArgs.BasicProperties.Headers != null &&
                        eventArgs.BasicProperties.Headers.TryGetValue(
                            "x-retry-count", out var header))
                    {
                        retryCount = Convert.ToInt32(header);
                    }

                    var properties = channel.CreateBasicProperties();
                    properties.Persistent = true;
                    properties.MessageId = wagerId;
                    properties.ContentType = "application/json";
                    properties.Headers =
                        new Dictionary<string, object>();

                    if (retryCount < MaxRetries)
                    {
                        properties.Headers["x-retry-count"] =
                            retryCount + 1;

                        channel.BasicPublish(
                            exchange: "",
                            routingKey: RetryQueue,
                            mandatory: true,
                            basicProperties: properties,
                            body: eventArgs.Body.ToArray());

                        _logger.LogWarning(
                            "Wager retry {RetryCount}: {WagerId}",
                            retryCount + 1,
                            wagerId);
                    }
                    else
                    {
                        channel.BasicPublish(
                            exchange: "",
                            routingKey: DeadLetterQueue,
                            mandatory: true,
                            basicProperties: properties,
                            body: eventArgs.Body.ToArray());

                        _logger.LogError(
                            "Wager moved to dead-letter queue: {WagerId}",
                            wagerId);
                    }

                    // Confirm the retry/DLQ publication before ACK.
                    channel.WaitForConfirmsOrDie(
                        TimeSpan.FromSeconds(5));

                    channel.BasicAck(
                        eventArgs.DeliveryTag,
                        multiple: false);
                }
                catch (Exception publishException)
                {
                    _logger.LogError(
                        publishException,
                        "Failed to forward failed wager. Requeueing.");

                    channel.BasicNack(
                        eventArgs.DeliveryTag,
                        multiple: false,
                        requeue: true);
                }
            }
        };

        channel.ConfirmSelect();

        channel.BasicConsume(
            queue: MainQueue,
            autoAck: false,
            consumer: consumer);

        _logger.LogInformation(
            "Casino wager consumer started.");

        try
        {
            await Task.Delay(
                Timeout.Infinite,
                stoppingToken);
        }
        catch (OperationCanceledException)
            when (stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation(
                "Casino wager consumer stopping.");
        }
    }
}
