using System;
using System.Threading.Tasks;
using MCPForUnity.Editor.Helpers;
using MCPForUnity.Editor.Services;
using MCPForUnity.Editor.Services.Transport;
using MCPForUnity.Editor.Windows;
using UnityEditor;
using UnityEngine;

namespace UnityConv.Editor
{
    /// <summary>
    /// Unity-MCP(MCP for Unity)의 공개 서비스로 로컬 서버 시작/중지, 세션 연결/해제
    /// 흐름은 MCP for Unity 창의 Start Server / Start Session 버튼과 같음
    /// </summary>
    [InitializeOnLoad]
    internal sealed class UnityConvMcpConnection : IMcpConnection
    {
        private const string LogTag = "[UnityConv]";
        private const int PollDelayMs = 500;
        private const double ServerWaitSeconds = 60d;

        private bool isServerRunning;
        private bool isConnected;
        private string busyLabel;
        private string lastError;

        static UnityConvMcpConnection()
        {
            McpConnection.Register(new UnityConvMcpConnection());
        }

        public event Action Changed;

        public bool UsesLocalServer
        {
            get
            {
                EditorConfigurationCache cache = EditorConfigurationCache.Instance;
                return cache.UseHttpTransport && !string.Equals(cache.HttpTransportScope, "remote", StringComparison.OrdinalIgnoreCase);
            }
        }

        public string ModeLabel
        {
            get
            {
                EditorConfigurationCache cache = EditorConfigurationCache.Instance;
                if (!cache.UseHttpTransport)
                {
                    return "stdio (서버는 Claude Code가 실행)";
                }
                return UsesLocalServer ? $"HTTP Local · {HttpEndpointUtility.GetLocalBaseUrl()}" : $"HTTP Remote · {HttpEndpointUtility.GetRemoteBaseUrl()}";
            }
        }

        public bool IsServerRunning => isServerRunning;
        public bool IsConnected => isConnected;
        public bool IsBusy => busyLabel != null;
        public string BusyLabel => busyLabel;
        public string LastError => lastError;

        public void RefreshStatus()
        {
            if (IsBusy)
            {
                return;
            }

            bool serverRunning = UsesLocalServer && MCPServiceLocator.Server.IsLocalHttpServerReachable();
            bool connected = MCPServiceLocator.Bridge.IsRunning;
            if (serverRunning != isServerRunning || connected != isConnected)
            {
                isServerRunning = serverRunning;
                isConnected = connected;
                Changed?.Invoke();
            }
        }

        public async void StartServer()
        {
            if (IsBusy || !UsesLocalServer)
            {
                return;
            }
            if (!MCPServiceLocator.Server.CanStartLocalServer())
            {
                SetError("보안 설정 때문에 로컬 서버를 시작할 수 없습니다. MCP 창에서 HTTP Local 주소를 확인하세요.");
                return;
            }

            await RunAsync("서버 시작 중...", async () =>
            {
                if (!MCPServiceLocator.Server.StartLocalHttpServer())
                {
                    SetError("로컬 서버를 시작하지 못했습니다. Console 로그를 확인하세요.");
                    return;
                }

                // 서버 프로세스가 살아 있는 동안 포트가 열릴 때까지 기다린 뒤 세션 연결
                double startTime = EditorApplication.timeSinceStartup;
                while (!MCPServiceLocator.Server.IsLocalHttpServerReachable())
                {
                    double elapsed = EditorApplication.timeSinceStartup - startTime;
                    bool isAlive = MCPServiceLocator.Server.IsManagedServerLaunchProcessAlive();
                    if ((!isAlive && elapsed > 1d) || elapsed > ServerWaitSeconds)
                    {
                        MCPServiceLocator.Server.LogLocalHttpServerLaunchFailure();
                        SetError("서버가 응답하지 않습니다. Console의 서버 실행 로그를 확인하세요.");
                        return;
                    }
                    await Task.Delay(PollDelayMs);
                }

                busyLabel = "연결 중...";
                Changed?.Invoke();
                await StartSessionAsync();
            });
        }

        public async void StopServer()
        {
            if (IsBusy || !UsesLocalServer)
            {
                return;
            }

            await RunAsync("서버 중지 중...", async () =>
            {
                if (MCPServiceLocator.Bridge.IsRunning)
                {
                    await MCPServiceLocator.Bridge.StopAsync();
                }
                if (!MCPServiceLocator.Server.StopLocalHttpServer())
                {
                    SetError("서버를 중지하지 못했거나 실행 중인 서버가 없습니다.");
                }
            });
        }

        public async void Connect()
        {
            if (IsBusy)
            {
                return;
            }
            if (UsesLocalServer && !MCPServiceLocator.Server.IsLocalHttpServerReachable())
            {
                SetError("로컬 서버가 꺼져 있습니다. 먼저 서버를 시작하세요.");
                return;
            }

            await RunAsync("연결 중...", StartSessionAsync);
        }

        public async void Disconnect()
        {
            if (IsBusy)
            {
                return;
            }
            await RunAsync("연결 해제 중...", () => MCPServiceLocator.Bridge.StopAsync());
        }

        public void OpenMcpWindow()
        {
            MCPForUnityEditorWindow.ShowWindow();
        }

        private async Task StartSessionAsync()
        {
            if (await MCPServiceLocator.Bridge.StartAsync())
            {
                Debug.Log($"{LogTag} Unity-MCP 세션 연결됨 ({ModeLabel})");
                return;
            }

            TransportMode mode = EditorConfigurationCache.Instance.UseHttpTransport ? TransportMode.Http : TransportMode.Stdio;
            TransportState state = MCPServiceLocator.TransportManager.GetState(mode);
            SetError(state?.Error ?? "세션을 연결하지 못했습니다. 서버 주소와 실행 여부를 확인하세요.");
        }

        /// <summary>
        /// 작업 중 표시 → 실행 → 상태 갱신, 예외는 오류 문구로
        /// </summary>
        private async Task RunAsync(string label, Func<Task> action)
        {
            busyLabel = label;
            lastError = null;
            Changed?.Invoke();
            try
            {
                await action();
            }
            catch (Exception e)
            {
                SetError(e.Message);
                Debug.LogException(e);
            }
            finally
            {
                busyLabel = null;
                RefreshStatus();
                Changed?.Invoke();
            }
        }

        private void SetError(string message)
        {
            lastError = message;
            Debug.LogWarning($"{LogTag} Unity-MCP: {message}");
            Changed?.Invoke();
        }
    }
}
