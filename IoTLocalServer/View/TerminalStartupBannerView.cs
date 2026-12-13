using System.Text;

namespace IoTLocalServer.View;

// [신규 파일: View/TerminalStartupBannerView.cs]
// 리눅스 대화형 터미널 크기에 맞는 전체 화면 시작 배너를 만듭니다.
// 실제 출력은 StartupBannerView의 로거에 맡겨 시작 로그와의 출력 순서를 유지합니다.
// 서버 처리, 콘솔 입력, 커서 표시 상태는 변경하지 않으며 이후 로그는 배너 아래에서 이어집니다.
internal static class TerminalStartupBannerView
{
    public static bool TryCreate(out string banner)
    {
        banner = string.Empty;
        var terminal = Environment.GetEnvironmentVariable("TERM");

        // systemd, Docker 로그 수집, 파일 리디렉션과 ANSI 미지원 터미널에는 제어 문자를 출력하지 않습니다.
        if (Console.IsOutputRedirected || string.IsNullOrEmpty(terminal) || terminal == "dumb")
            return false;

        int width;
        int height;
        try
        {
            width = Console.WindowWidth;
            height = Console.WindowHeight;
        }
        catch (IOException)
        {
            return false;
        }
        catch (PlatformNotSupportedException)
        {
            return false;
        }

        // 작은 창에서는 줄바꿈으로 레이아웃이 깨지지 않도록 기존 간단한 배너로 돌아갑니다.
        if (width < 44 || height < 20)
            return false;

        var useColor = string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR"));
        var accent = useColor ? "\u001b[1;96m" : string.Empty;
        var muted = useColor ? "\u001b[36m" : string.Empty;
        var bright = useColor ? "\u001b[1;97m" : string.Empty;
        const string reset = "\u001b[0m";

        // 현재 화면만 지우고 절대 좌표로 배치합니다. 스크롤백 삭제나 대체 화면 전환은 하지 않습니다.
        // 개행 없는 단일 메시지이므로 기본 콘솔 로거의 여러 줄 들여쓰기에도 위치가 어긋나지 않습니다.
        var screen = new StringBuilder("\u001b[0m\u001b[2J\u001b[H");
        // [수정] 100열 제한을 없애 큰 터미널에서도 화면 전체 너비를 사용합니다.
        var frameWidth = width - 4;
        var left = (width - frameWidth) / 2 + 1;
        var top = 2;
        var bottom = height - 4;
        var edge = "+" + new string('-', frameWidth - 2) + "+";

        void Put(int row, int column, string text, string color)
        {
            screen.Append($"\u001b[{row};{column}H").Append(color).Append(text).Append(reset);
        }

        void Center(int row, string text, string color)
        {
            Put(row, (width - text.Length) / 2 + 1, text, color);
        }

        Put(top, left, edge, muted);
        Put(bottom, left, edge, muted);
        for (var row = top + 1; row < bottom; row++)
        {
            Put(row, left, "|", muted);
            Put(row, left + frameWidth - 1, "|", muted);
        }

        // [수정] 글자 자체를 터미널 크기에 맞게 확대합니다.
        // 일반 창에서는 서버 이름 전체를, 좁은 창에서는 IOT를 크게 표시합니다.
        var logoWidth = width - 10;
        var title = logoWidth >= 55 ? "IOTLOCALSERVER" : "IOT";
        var logoHeight = Math.Max(5, height - 14);
        var logoTop = top + 2;
        var logo = CreateLargeTitle(title, logoWidth, logoHeight);
        for (var row = 0; row < logo.Length; row++)
            Center(logoTop + row, logo[row], accent);

        Center(logoTop + logoHeight + 1, "IOTLocalServer", bright);
        Center(logoTop + logoHeight + 2, "L O C A L   I o T   G A T E W A Y", muted);
        // 호스트 시작 상태만 표시합니다. MQTT 연결 성공 여부를 임의로 표시하지 않습니다.
        Center(bottom - 1, "[ HOST STARTED ]", accent);
        Center(height - 2, "LIVE LOGS BELOW  /  Ctrl+C to stop", muted);
        screen.Append($"\u001b[{height - 1};1H").Append(reset);

        banner = screen.ToString();
        return true;
    }

    // [추가] 3x5 비트맵 글꼴을 목표 크기로 확대하여 고정 크기 ASCII 로고의 제한을 없앱니다.
    // 좌표 비율로 확대하므로 창 크기가 배수가 아니어도 가로 공간을 충분히 사용합니다.
    private static string[] CreateLargeTitle(string title, int width, int height)
    {
        var font = new Dictionary<char, string[]>
        {
            ['I'] = ["###", " # ", " # ", " # ", "###"],
            ['O'] = ["###", "# #", "# #", "# #", "###"],
            ['T'] = ["###", " # ", " # ", " # ", " # "],
            ['L'] = ["#  ", "#  ", "#  ", "#  ", "###"],
            ['C'] = ["###", "#  ", "#  ", "#  ", "###"],
            ['A'] = [" # ", "# #", "###", "# #", "# #"],
            ['S'] = ["###", "#  ", "###", "  #", "###"],
            ['E'] = ["###", "#  ", "###", "#  ", "###"],
            ['R'] = ["## ", "# #", "## ", "# #", "# #"],
            ['V'] = ["# #", "# #", "# #", "# #", " # "]
        };
        var source = Enumerable.Range(0, 5)
            .Select(row => string.Join(" ", title.Select(letter => font[letter][row])))
            .ToArray();
        var result = new string[height];
        for (var row = 0; row < height; row++)
        {
            var pixels = new char[width];
            for (var column = 0; column < width; column++)
                pixels[column] = source[row * 5 / height][column * source[0].Length / width] == '#'
                    ? '█' : ' ';
            result[row] = new string(pixels);
        }
        return result;
    }
}
