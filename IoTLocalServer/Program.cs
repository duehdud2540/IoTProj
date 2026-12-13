// 의존성을 등록하고 데이터베이스 초기화 후 앱을 실행합니다.
using IoTLocalServer.Abstractions;
using IoTLocalServer.Persistence;
using IoTLocalServer.Services;
using MQTTnet;

SQLitePCL.Batteries_V2.Init();
var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddSingleton<IMqttClient>(_ => new MqttClientFactory().CreateMqttClient());
builder.Services.AddSingleton<ZigbeeService>();
builder.Services.AddSingleton<ISensorRepository, SensorRepository>();
builder.Services.AddSingleton<SensorMessageHandler>();
builder.Services.AddHostedService<Worker>();
builder.Services.AddHostedService<ConsoleMenuService>();

using var host = builder.Build();
// [추가: Program.cs] 호스트 시작 로그 뒤에 배너를 출력하도록 시작 완료 이벤트에 뷰를 연결합니다
await host.Services.GetRequiredService<ISensorRepository>().InitializeAsync();
using var startupBannerRegistration = host.Services
    .GetRequiredService<IHostApplicationLifetime>()
    .ApplicationStarted.Register(() => IoTLocalServer.View.StartupBannerView.Show(
        host.Services.GetRequiredService<ILogger<IoTLocalServer.View.StartupBannerView>>()));
await host.RunAsync();
