namespace IoTLocalServer.View;

// [신규 파일: View/StartupBannerView.cs]
// 서버 시작 시 표시할 콘솔 배너의 모양과 출력을 담당합니다.
// 기존 ConsoleView와 서버 동작은 변경하지 않고, Program.cs의 시작 완료 이벤트에서 호출합니다.
public sealed class StartupBannerView
{
    private StartupBannerView() { }

    public static void Show(ILogger<StartupBannerView> logger, string? warning = null)
    {
        void WriteBanner(string content)
        {
            if (warning is null)
                logger.LogInformation("{StartupBanner}", content);
            else
                logger.LogWarning("{StartupBanner}\n[경고] {ConnectionWarning}", content, warning);
        }

        // [추가] 대화형 터미널에서는 전체 화면 뷰를 사용하고, 파일 출력 등에서는 기존 배너를 유지합니다.
        if (TerminalStartupBannerView.TryCreate(out var terminalBanner))
        {
            WriteBanner(terminalBanner + ConsoleView.MenuPrompt);
            return;
        }

        // Console.WriteLine 대신 기존 로거의 출력 큐를 사용해 호스트 시작 로그와의 순서를 유지합니다.
        // 배너 전체를 하나의 로그로 기록해 다른 로그가 배너 줄 사이에 끼어들지 않게 합니다.
        // ASCII 문자만 사용하므로 콘솔 인코딩 변경 없이 표시할 수 있습니다.
        const string banner = """

            +----------------------------------------------------------+
            |                                                          |
            |           IIIIIII    OOOOO    TTTTTTTTT                  |
            |              I      O     O       T                      |
            |              I      O     O       T                      |
            |              I      O     O       T                      |
            |           IIIIIII    OOOOO        T                      |
            |                                                          |
            |                   IOTLocalServer                         |
            |              LOCAL IoT GATEWAY  /  MQTT                  |
            |                                                          |
            |            [ HOST STARTED ]  Waiting for data            |
            |                                                          |
            +----------------------------------------------------------+

            """;

        WriteBanner(banner + Environment.NewLine + ConsoleView.MenuPrompt);
    }
}
