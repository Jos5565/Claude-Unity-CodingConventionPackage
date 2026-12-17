using System;

namespace UnityConv.Editor
{
    /// <summary>
    /// Unity-MCP 서버, 세션 제어 (UnityConv 창용). 구현은 Unity-MCP가 설치된 경우에만 컴파일되는 UnityConv.Editor.Mcp가 등록
    /// </summary>
    internal interface IMcpConnection
    {
        /// <summary>
        /// 연결 방식 설명 (HTTP Local + 주소, HTTP Remote, stdio)
        /// </summary>
        string ModeLabel { get; }

        /// <summary>
        /// HTTP Local이면 true (Unity가 로컬 서버를 띄움), stdio / Remote는 서버를 Unity에서 띄우지 않음
        /// </summary>
        bool UsesLocalServer { get; }

        bool IsServerRunning { get; }
        bool IsConnected { get; }
        bool IsBusy { get; }
        string BusyLabel { get; }
        string LastError { get; }

        event Action Changed;

        /// <summary>
        /// 서버 응답(TCP 연결)을 확인하므로 매 프레임이 아니라 주기적으로 호출
        /// </summary>
        void RefreshStatus();

        /// <summary>
        /// 로컬 서버를 띄우고 준비되면 세션까지 연결
        /// </summary>
        void StartServer();

        void StopServer();
        void Connect();
        void Disconnect();
        void OpenMcpWindow();
    }

    internal static class McpConnection
    {
        public static IMcpConnection Current { get; private set; }

        public static void Register(IMcpConnection connection)
        {
            Current = connection;
        }
    }
}
