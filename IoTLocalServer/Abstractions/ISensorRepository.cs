// 센서 데이터베이스 초기화와 데이터 저장에 대한 계약을 정의합니다.
using IoTLocalServer.Models;

namespace IoTLocalServer.Abstractions;

public interface ISensorRepository
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task InsertAsync(string sensorId, SensorPayLoad data, CancellationToken cancellationToken = default);
    Task UpdateFriendlyNameAsync(string sensorId, SensorPayLoad data, CancellationToken cancellationToken = default);
}
