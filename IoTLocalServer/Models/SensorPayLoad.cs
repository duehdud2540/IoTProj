// 센서 JSON 메시지의 온도, 습도, 신호 품질 데이터를 표현합니다.
using System.Text.Json.Serialization;

namespace IoTLocalServer.Models;

public class SensorPayLoad
{
    [JsonPropertyName("temperature")]
    public double? Temperature { get; set; }

    [JsonPropertyName("humidity")]
    public double? Humidity { get; set; }

    [JsonPropertyName("linkquality")]
    public int? LinkQuality { get; set; }
}
