using System;
using System.Collections.Generic;
using System.Text;

namespace IoTLocalServer.View
{
    public class ConsoleView
    {
        public const string MenuPrompt = "메뉴를 선택하려면 스페이스바를 눌러주세요";

        public const string Menu = """
            ========================================
                     IoT Local Server 메뉴
            ========================================
              1. 기기 목록 조회
              2. 기기 별칭 변경
              3. 신규 기기 연결 허용
              4. 신규 기기 연결 차단
              0. 메뉴 닫기
            ========================================
            원하는 메뉴 번호를 입력하세요:
            """;

    }
}
