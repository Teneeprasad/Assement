
using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using OT.Assessment.App.DTOs;

namespace OT.Assessment.App.Messaging;

public interface IWagerPublisher
{
    void Publish(CasinoWagerRequest wager);
}

public sealed class RabbitMqPublisher : IWagerPublisher, IDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly object _publishLock = new();

    private const string QueueName = "casino-wager-queue";

    public RabbitMqPublisher(IConfiguration configuration)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:Host"]!,
            Port = configuration.GetValue<int>("RabbitMQ:Port"),
            UserName = configuration["RabbitMQ:Username"]!,
            Password = configuration["RabbitMQ:Password"]!,
            DispatchConsumersAsync = false
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        _channel.QueueDeclare(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false);

        _channel.ConfirmSelect();
    }

    public void Publish(CasinoWagerRequest wager)
    {
        var json = JsonSerializer.Serialize(wager);
        var body = Encoding.UTF8.GetBytes(json);

        var properties = _channel.CreateBasicProperties();

        properties.Persistent = true;
        properties.ContentType = "application/json";
        properties.MessageId = wager.WagerId.ToString();

        lock (_publishLock)
        {
            _channel.BasicPublish(
                exchange: "",
                routingKey: QueueName,
                mandatory: true,
                basicProperties: properties,
                body: body);

            _channel.WaitForConfirmsOrDie(
                TimeSpan.FromSeconds(5));
        }
    }

    public void Dispose()
    {
        _channel.Dispose();
        _connection.Dispose();
    }
}
