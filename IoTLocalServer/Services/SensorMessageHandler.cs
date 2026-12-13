// 브리지 메시지를 제외하고 센서 JSON을 해석하여 유효한 측정값을 저장합니다.
using System.Text.Json;
using IoTLocalServer.Abstractions;
using IoTLocalServer.Models;

namespace IoTLocalServer.Services;

public class SensorMessageHandler(ILogger<SensorMessageHandler> logger, ISensorRepository repository, ZigbeeService zigbee)
{
    public async Task HandleAsync(string topic, string json, CancellationToken cancellationToken = default)
    {
        if (topic.StartsWith("zigbee2mqtt/bridge", StringComparison.Ordinal)) return;

        // MQTT에서는 retained 메시지 삭제 등에 빈 payload를 사용합니다.
        // 센서 JSON이 아니므로 역직렬화하지 않습니다.
        if (string.IsNullOrWhiteSpace(json))
        {
            logger.LogDebug("빈 MQTT payload 무시 - Topic: {Topic}", topic);
            return;
        }

        SensorPayLoad? data;
        try
        {
            data = JsonSerializer.Deserialize<SensorPayLoad>(json);
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Json 파싱 실패 - Topic : {Topic}, Row: {Json}", topic, json);
            return;
        }

        if (data is null || (data.Temperature is null && data.Humidity is null)) return;

        string friendlyName = topic.Split('/').Last();
        var device = zigbee.GetByName(friendlyName);
        if (device is null || string.IsNullOrWhiteSpace(device.IeeeAddress))
        {
            logger.LogWarning(
                "장비 주소를 확인할 수 없어 저장을 건너뜁니다: {FriendlyName}",
                friendlyName);
            return;
        }

        string sensorId = device.IeeeAddress;
        logger.LogInformation("[{SensorId}] 온도: {Temp}°C, 습도: {Hum}%, 신호: {Lqi}",
            sensorId, data.Temperature, data.Humidity, data.LinkQuality);
        await repository.InsertAsync(sensorId, data, cancellationToken);


    }
}
