using IoTLocalServer.Models;
using MQTTnet;
using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using System.Xml.Linq;

namespace IoTLocalServer.Services
{
    public class ZigbeeService(IMqttClient client)
    {
        private volatile bool _isBridgeOnline;
        public bool IsMqttConnected => client.IsConnected;
        public bool IsBridgeOnline => client.IsConnected && _isBridgeOnline;

        private readonly ConcurrentDictionary<string, bool> _availability = new(StringComparer.Ordinal);

        public void ResetBridgeState()
        {
            _isBridgeOnline = false;
            _availability.Clear();
        }

        private IReadOnlyDictionary<string, Z2mDevice> _byIeee = new Dictionary<string, Z2mDevice>();
        private IReadOnlyDictionary<string, Z2mDevice> _byName = new Dictionary<string, Z2mDevice>();

        //칩 등록 및 신규 확인 이벤트
        public event Action<string, string>? OnDeviceJoined;
        // 연결되어있는지 확인 이벤트
        public event Action<string, bool>? OnDeviceAvailabilityChanged;
        // z2m 연결 상태 확인용 이벤트
        public event Action<bool>? OnBridgeStateChanged;
        // 재연결 이벤트 핸들러
        public event Action<string, string>? OnDeviceReconnected;

        public void HandleMessage(string topic, string json )
        {
            if (topic == "zigbee2mqtt/bridge/devices")
            {
                var list = JsonSerializer.Deserialize<List<Z2mDevice>>(json);
                if (list is not null)
                {
                    _byIeee = list.ToDictionary(d => d.IeeeAddress);
                    _byName = list.ToDictionary(d => d.FriendlyName);
                }
            }
            //새로 연결된경우 (신규 및 기존 있던녀석 포함)
            else if (topic == "zigbee2mqtt/bridge/event")
            {
                using var doc = JsonDocument.Parse(json);
                var type = doc.RootElement.GetProperty("type").GetString();

                if (type is "device_joined" or "device_announce")
                {
                    var data = doc.RootElement.GetProperty("data");
                    var ieee = data.GetProperty("ieee_address").GetString()!;
                    var name = data.GetProperty("friendly_name").GetString()!;

                    if (type == "device_joined") OnDeviceJoined?.Invoke(ieee, name);
                    else OnDeviceReconnected?.Invoke(ieee, name);
                }
            }
            //연결 상태 확인
            else if (topic.EndsWith("/availability"))
            {
                var name = topic["zigbee2mqtt/".Length..^"/availability".Length];
                // 이름 변경 시 기존 retained 메시지를 삭제하는 빈 페이로드 처리
                if (string.IsNullOrWhiteSpace(json))
                {
                    _availability.TryRemove(name, out _);
                    return;
                }

                var isOnline = ReadOnlineState(json);
                _availability[name] = isOnline;
                OnDeviceAvailabilityChanged?.Invoke(name, isOnline);
            }
            // z2m 연결상태확인
            else if (topic == "zigbee2mqtt/bridge/state")
            {
                var isOnline = ReadOnlineState(json);
                _isBridgeOnline = isOnline;
                if (!isOnline)
                    _availability.Clear();
                OnBridgeStateChanged?.Invoke(isOnline);
            }
        }
        //전체 목록 단건조회
        public IEnumerable<Z2mDevice> GetDevices() => _byIeee.Values;
        //전체 목록중 온라인 만 조회
        public IReadOnlyList<Z2mDevice> GetConnectedDevices() => IsBridgeOnline
            ? _byIeee.Values.Where(device => device.Type != "Coordinator"
                && _availability.TryGetValue(device.FriendlyName, out var online) && online).ToArray()
            : Array.Empty<Z2mDevice>();

        //json 페이로드에서 온라인 여부 확인
        private static bool ReadOnlineState(string? payload)
        {
            if (string.IsNullOrWhiteSpace(payload))
                return false;

            if (!payload.TrimStart().StartsWith("{"))
                return payload.Trim() == "online";

            using var doc = JsonDocument.Parse(payload);
            return doc.RootElement.TryGetProperty("state", out var state)
                && state.ValueKind == JsonValueKind.String && state.GetString() == "online";
        }
        public Z2mDevice? GetByIeee(string ieeeAddress) => _byIeee.GetValueOrDefault(ieeeAddress);
        public Z2mDevice? GetByName(string friendlyName) => _byName.GetValueOrDefault(friendlyName);

        // 등록된 기존 이름이 없으면 false, 변경 요청을 전송하면 true 반환
        public async Task<bool> RenameDeviceAsync(string from, string newFriendlyName)
        {
            if (string.IsNullOrWhiteSpace(from) || GetByName(from) is null)
                return false;

            var payload = JsonSerializer.Serialize(new { from, to = newFriendlyName });
            var message = new MqttApplicationMessageBuilder()
                .WithTopic("zigbee2mqtt/bridge/request/device/rename")
                .WithPayload(payload)
                .Build();

            await client.PublishAsync(message);
            return true;
        }
    }
}
