using System;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace YouhouApp.Services
{
    // Chrome 137+ 移除了 --load-extension，改用调试协议加载注入扩展。
    public static class DevToolsClient
    {
        private const int PortWaitMs = 15000;
        private const int SocketWaitMs = 5000;

        // 返回是否已成功导航；扩展加载失败只记日志，不阻断打开站点。
        public static bool LoadExtensionAndNavigate(string profileDir, string extDir, string url, LogService log)
        {
            int port;
            string browserPath;
            if (!WaitForActivePort(Path.Combine(profileDir, "DevToolsActivePort"), out port, out browserPath))
            {
                if (log != null)
                {
                    log.Warn("未等到内核调试端口，注入扩展未加载，改用直接打开网址");
                }
                return false;
            }

            string loaded = CallCdp(port, browserPath, "Extensions.loadUnpacked",
                "{\"path\":" + JsonConvert.SerializeObject(extDir) + "}");
            if (loaded == null)
            {
                if (log != null)
                {
                    log.Warn("通过调试协议加载注入扩展失败");
                }
            }
            else
            {
                var reply = JObject.Parse(loaded);
                var error = reply["error"];
                if (error != null)
                {
                    if (log != null)
                    {
                        log.Warn("注入扩展加载返回错误：" + error["message"]);
                    }
                }
                else
                {
                    // loadUnpacked 在安装完成前即返回；过早导航会让安装半途而废。
                    string extensionId = (string)((JObject)reply["result"])["id"];
                    if (!string.IsNullOrEmpty(extensionId) &&
                        !WaitForExtensionTarget(port, extensionId, 5000))
                    {
                        if (log != null)
                        {
                            log.Warn("注入扩展安装未确认完成，脚本可能未生效");
                        }
                    }
                    if (log != null)
                    {
                        log.Info("注入扩展已通过调试协议加载");
                    }
                }
            }

            if (string.IsNullOrEmpty(url))
            {
                return loaded != null;
            }
            return Navigate(port, url, log);
        }

        public static bool TryParseActivePortText(string text, out int port, out string browserPath)
        {
            port = 0;
            browserPath = null;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            string[] lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length < 2 || !int.TryParse(lines[0].Trim(), out port) || port <= 0)
            {
                return false;
            }
            string path = lines[1].Trim();
            if (!path.StartsWith("/", StringComparison.Ordinal))
            {
                return false;
            }
            browserPath = path;
            return true;
        }

        private static bool WaitForActivePort(string file, out int port, out string browserPath)
        {
            port = 0;
            browserPath = null;
            var deadline = DateTime.UtcNow.AddMilliseconds(PortWaitMs);
            while (DateTime.UtcNow < deadline)
            {
                try
                {
                    if (File.Exists(file))
                    {
                        using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                        using (var reader = new StreamReader(stream))
                        {
                            if (TryParseActivePortText(reader.ReadToEnd(), out port, out browserPath))
                            {
                                return true;
                            }
                        }
                    }
                }
                catch
                {
                }
                Thread.Sleep(100);
            }
            return false;
        }

        private static bool WaitForExtensionTarget(int port, string extensionId, int timeoutMs)
        {
            string prefix = "chrome-extension://" + extensionId + "/";
            var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (DateTime.UtcNow < deadline)
            {
                try
                {
                    foreach (var target in GetTargetList(port))
                    {
                        string targetUrl = (string)target["url"];
                        if (targetUrl != null && targetUrl.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }
                catch
                {
                }
                Thread.Sleep(100);
            }
            return false;
        }

        private static bool Navigate(int port, string url, LogService log)
        {
            try
            {
                foreach (var target in GetTargetList(port))
                {
                    if ((string)target["type"] != "page" || target["webSocketDebuggerUrl"] == null)
                    {
                        continue;
                    }
                    string address = ((string)target["webSocketDebuggerUrl"]).Replace("ws://", "");
                    string wsPath = address.Substring(address.IndexOf('/'));
                    string result = CallCdp(port, wsPath, "Page.navigate",
                        "{\"url\":" + JsonConvert.SerializeObject(url) + "}");
                    if (result != null && JObject.Parse(result)["error"] == null)
                    {
                        return true;
                    }
                }
            }
            catch (Exception ex)
            {
                if (log != null)
                {
                    log.Warn("通过调试协议打开网址失败：" + ex.Message);
                }
            }
            return false;
        }

        private static JArray GetTargetList(int port)
        {
            var request = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + port + "/json/list");
            request.Proxy = null;
            request.Timeout = 2000;
            request.ReadWriteTimeout = 2000;
            using (var response = request.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream()))
            {
                return JArray.Parse(reader.ReadToEnd());
            }
        }

        private static string CallCdp(int port, string wsPath, string method, string paramsJson)
        {
            string wsUri = "ws://127.0.0.1:" + port + wsPath;
            using (var socket = new ClientWebSocket())
            using (var timeout = new CancellationTokenSource(SocketWaitMs))
            {
                try
                {
                    socket.ConnectAsync(new Uri(wsUri), timeout.Token).GetAwaiter().GetResult();
                    string message = "{\"id\":1,\"method\":\"" + method + "\",\"params\":" + paramsJson + "}";
                    byte[] payload = Encoding.UTF8.GetBytes(message);
                    socket.SendAsync(new ArraySegment<byte>(payload), WebSocketMessageType.Text, true, timeout.Token)
                        .GetAwaiter().GetResult();

                    var buffer = new byte[65536];
                    var builder = new StringBuilder();
                    while (true)
                    {
                        var received = socket.ReceiveAsync(new ArraySegment<byte>(buffer), timeout.Token)
                            .GetAwaiter().GetResult();
                        if (received.MessageType == WebSocketMessageType.Close)
                        {
                            return null;
                        }
                        builder.Append(Encoding.UTF8.GetString(buffer, 0, received.Count));
                        if (!received.EndOfMessage)
                        {
                            continue;
                        }
                        string text = builder.ToString();
                        builder.Clear();
                        var reply = JObject.Parse(text);
                        if (reply["id"] != null && (int)reply["id"] == 1)
                        {
                            return text;
                        }
                    }
                }
                catch
                {
                    return null;
                }
            }
        }
    }
}
