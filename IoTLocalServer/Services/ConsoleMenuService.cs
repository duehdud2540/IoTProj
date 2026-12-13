using IoTLocalServer.View;
using System;
using System.Collections.Generic;
using System.Text;

namespace IoTLocalServer.Services
{
    public class ConsoleMenuService(ZigbeeService zigbee, IHostApplicationLifetime lifetime,
        ILogger<StartupBannerView> bannerLogger) : BackgroundService
    {
        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            return Task.Run(() => KeyListenerLoopAsync(stoppingToken), stoppingToken);
        }

        private async Task KeyListenerLoopAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    // 키 입력이 없으면 짧게 쉬면서 대기 (CPU 낭비 방지 + 정상 종료 지원)
                    if (!Console.KeyAvailable)
                    {
                        await Task.Delay(50, ct);
                        continue;
                    }

                    // intercept: true -> 눌린 스페이스바가 콘솔 화면에 공백으로 찍히지 않음
                    var key = Console.ReadKey(intercept: true).Key;

                    if (key == ConsoleKey.Spacebar)
                    {
                        await RunMenuAsync(ct);
                    }
                }
            }
            catch (OperationCanceledException) { }
        }
        private async Task RunMenuAsync(CancellationToken ct)
        {
            var warning = !zigbee.IsMqttConnected
                ? "현재 연결된 Mosquitto가 없습니다. MQTT 브로커 실행 및 연결 상태를 확인해 주세요."
                : !zigbee.IsBridgeOnline
                    ? "현재 연결된 Zigbee2MQTT(Z2M)가 없습니다. Z2M 실행 및 연결 상태를 확인해 주세요."
                    : null;
            if (warning is not null)
            {
                StartupBannerView.Show(bannerLogger, warning);
                return;
            }

            Console.Clear();
            Console.Write("\x1b[3J");
            Console.WriteLine("=== IoT 서버 메뉴 (로그 복귀: 엔터) ===");
            Console.WriteLine("1. 연결된 기기 목록 조회");
            Console.WriteLine("2. 기기 이름 변경");
            Console.WriteLine("0. 서버 종료");
            Console.Write("선택 > ");

            var input = Console.ReadLine()?.Trim();

            switch (input)
            {
                case "1":
                    var devices = zigbee.GetConnectedDevices();
                    if (devices.Count == 0)
                        Console.WriteLine("현재 온라인 상태가 확인된 장비가 없습니다.");
                    foreach (var d in devices)
                        Console.WriteLine($"- {d.FriendlyName} ({d.IeeeAddress})");
                    break;
                case "2":
                    Console.Write("기존 이름: ");
                    var from = Console.ReadLine()?.Trim();
                    Console.Write("새 이름: ");
                    var to = Console.ReadLine()?.Trim();
                    if (!string.IsNullOrEmpty(from) && !string.IsNullOrEmpty(to))
                    {
                        if (!await zigbee.RenameDeviceAsync(from, to))
                            Console.WriteLine($"이름 변경이 반려되었습니다. 등록된 기기 목록에 '{from}' 이름이 없습니다.");
                    }
                    break;
                case "0":
                    lifetime.StopApplication();
                    break;
                default:
                    Console.WriteLine("메뉴를 닫습니다. (스페이스바로 다시 열기)");
                    break;
            }
        }
    }
}
