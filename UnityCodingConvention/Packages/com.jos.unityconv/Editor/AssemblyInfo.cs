using System.Runtime.CompilerServices;

// Unity-MCP 연결 구현(Unity-MCP가 있을 때만 컴파일)이 IMcpConnection을 등록할 수 있게
[assembly: InternalsVisibleTo("UnityConv.Editor.Mcp")]
