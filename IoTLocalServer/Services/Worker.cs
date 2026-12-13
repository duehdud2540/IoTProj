// MQTT 연결과 구독 및 재접속을 관리하고 수신 메시지를 처리 서비스에 전달합니다.
using MQTTnet;

namespace IoTLocalServer.Services;



public class Worker(ILogger<Worker> logger, SensorMessageHandler handler , ZigbeeService zigbee , IMqttClient mqttClient)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var options = new MqttClientOptionsBuilder()
            .WithTcpServer("localhost", 1883)
            .WithClientId("IoTLocalServer-Worker")
            .Build();

        // 1. Zigbee 이벤트 핸들러 등록 (브로커 연결 전에 등록)
        zigbee.OnDeviceJoined += (ieee, name) =>
        {
            logger.LogInformation("신규 기기 연결됨: {Name} ({Ieee})", name, ieee);
            // TODO: 신규 기기 DB 등록, 관리자 알림 등
        };
        // 칩 재연결시
        zigbee.OnDeviceReconnected += (ieee, name) =>
        {
            logger.LogInformation("기존 기기 재연결됨: {Name} ({Ieee})", name, ieee);
        };
        // 기기 상태 확인
        zigbee.OnDeviceAvailabilityChanged += (name, isOnline) =>
        {
            logger.LogWarning("기기 상태 변경: {Name} -> {State}", name, isOnline ? "온라인" : "오프라인");
        };
        //z2m연결상태 확인
        zigbee.OnBridgeStateChanged += (isOnline) =>
        {
            logger.LogInformation("현재 상태 : {Online}", isOnline);
        };

        //토픽이나 메시지가 들어왔을 때 처리 로직
        mqttClient.ApplicationMessageReceivedAsync += async e =>
        {
            var topic = e.ApplicationMessage.Topic;
            var payload = e.ApplicationMessage.ConvertPayloadToString();

            //기기 및 시스템 생존 상태 토픽
            if (topic.StartsWith("zigbee2mqtt/bridge/") || topic.EndsWith("/availability"))
                zigbee.HandleMessage(topic, payload);
            //실제 기기 데이터 및 동작 상태
            else
                await handler.HandleAsync(topic, payload, cancellationToken);
        };

        //mosquitto와 연결 끊겼을 때 실행 로직
        mqttClient.DisconnectedAsync += e =>
        {
            zigbee.ResetBridgeState();
            return Task.CompletedTask;
        };

        try
        {
            // 최초 연결 실패와 실행 중 연결 끊김을 같은 루프에서 처리합니다.
            // 이벤트 안에서 재접속하지 않아 중복 연결 시도를 방지합니다.
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    zigbee.ResetBridgeState();
                    await ConnectAndSubscribeAsync(options, cancellationToken);
                    logger.LogInformation("Mosquitto 연결 및 구독 완료");
                    while (mqttClient.IsConnected)
                        await Task.Delay(500, cancellationToken);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Mosquitto 연결 또는 구독 실패");
                    if (mqttClient.IsConnected)
                        await mqttClient.DisconnectAsync();
                }

                zigbee.ResetBridgeState();
                logger.LogWarning("Mosquitto 연결이 없습니다. 5초 후 재접속합니다.");
                await Task.Delay(TimeSpan.FromSeconds(5), cancellationToken);
            }

        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        finally
        {
            if (mqttClient.IsConnected)
                await mqttClient.DisconnectAsync();
        }
    }
    private async Task ConnectAndSubscribeAsync(MqttClientOptions options, CancellationToken ct)
    {
        await mqttClient.ConnectAsync(options, ct);

        var subOptions = new MqttClientSubscribeOptionsBuilder()
            .WithTopicFilter("zigbee2mqtt/+")
            .WithTopicFilter("zigbee2mqtt/bridge/devices")
            .WithTopicFilter("zigbee2mqtt/bridge/event")
            .WithTopicFilter("zigbee2mqtt/+/availability")
            .WithTopicFilter("zigbee2mqtt/bridge/state")
            .Build();

        await mqttClient.SubscribeAsync(subOptions, ct);
    }
}
