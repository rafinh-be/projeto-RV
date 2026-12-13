using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace Drumset
{
    /// <summary>
    /// Tiny web server for the phone controller page. It serves the page and takes a WebSocket from each
    /// phone, keeping only the latest pose message per hand for PhoneHand to read on the main thread.
    /// It listens on every network interface with no login, so use it on a network you trust.
    /// Network threads never call a Unity API.
    /// </summary>
    public class PhoneServer : MonoBehaviour
    {
        private const int MaxRequestBytes = 8192;
        private const int FrameBufferBytes = 131072;
        private const int MaxAddressesShown = 3;

        [SerializeField] private int port = 8765;

        private readonly object _lock = new object();
        private readonly string[] _latest = new string[3]; // indexed by HandSide
        private readonly string[] _status = new string[3]; // main thread only
        private readonly List<TcpClient> _clients = new List<TcpClient>();

        private TcpListener _listener;
        private Thread _acceptThread;
        private volatile bool _running;
        private byte[] _pageBytes;
        private string _addressLines = string.Empty;
        private string _label = string.Empty;
        private GUIStyle _style;

        /// <summary>Takes the newest unread message text for a hand, if there is one.</summary>
        public bool TryTake(HandSide hand, out string json)
        {
            json = null;
            if (hand == HandSide.None) return false;

            lock (_lock)
            {
                json = _latest[(int)hand];
                _latest[(int)hand] = null;
            }
            return json != null;
        }

        /// <summary>Sets the line shown for a hand in the Game view box. Main thread only.</summary>
        public void SetStatus(HandSide hand, string text)
        {
            if (hand == HandSide.None || _status[(int)hand] == text) return;

            _status[(int)hand] = text;
            RebuildLabel();
        }

        private void Awake()
        {
            // The editor must keep running and reading phone messages while its window is not focused.
            Application.runInBackground = true;

            var page = Resources.Load<TextAsset>("PhoneController");
            if (page == null)
            {
                Debug.LogError("Drumset: Resources/PhoneController.html is missing, phone controllers are off.");
                return;
            }
            _pageBytes = page.bytes;
        }

        private void OnEnable()
        {
            if (_pageBytes == null) return;

            try
            {
                _listener = new TcpListener(IPAddress.Any, port);
                _listener.Start();
            }
            catch (SocketException e)
            {
                Debug.LogError("Drumset: could not listen on port " + port + " for phone controllers: " + e.Message);
                _listener = null;
                return;
            }

            _running = true;
            _acceptThread = new Thread(AcceptLoop) { IsBackground = true };
            _acceptThread.Start();

            _addressLines = BuildAddressLines();
            RebuildLabel();
            Debug.Log("Drumset: phone controllers listening on port " + port + ". " + _addressLines.Replace('\n', ' '));
        }

        private void OnDisable()
        {
            _running = false;
            try
            {
                if (_listener != null) _listener.Stop();
            }
            catch (SocketException)
            {
            }
            _listener = null;

            lock (_lock)
            {
                foreach (TcpClient client in _clients)
                {
                    try { client.Close(); } catch (Exception) { }
                }
                _clients.Clear();
                for (int i = 0; i < _latest.Length; i++) _latest[i] = null;
            }
        }

        private void OnGUI()
        {
            if (_listener == null) return;

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 14 };
            }

            int lines = _label.Split('\n').Length;
            // Top right, because the debug overlay (DebugKeys) already uses the top left.
            GUI.Box(new Rect(Screen.width - 450f, 10f, 440f, 12f + lines * 20f), _label, _style);
        }

        private void RebuildLabel()
        {
            _label = "Phone controllers\n" + _addressLines
                + "Left: " + (_status[(int)HandSide.Left] ?? "waiting for phone") + "\n"
                + "Right: " + (_status[(int)HandSide.Right] ?? "waiting for phone");
        }

        private string BuildAddressLines()
        {
            var text = new StringBuilder();
            int shown = 0;
            try
            {
                foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (adapter.OperationalStatus != OperationalStatus.Up) continue;
                    if (adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;

                    foreach (UnicastIPAddressInformation info in adapter.GetIPProperties().UnicastAddresses)
                    {
                        if (info.Address.AddressFamily != AddressFamily.InterNetwork) continue;
                        if (shown >= MaxAddressesShown) break;

                        string root = "http://" + info.Address + ":" + port + "/?hand=";
                        text.Append(root).Append("left\n").Append(root).Append("right\n");
                        shown++;
                    }
                }
            }
            catch (NetworkInformationException)
            {
            }

            if (shown == 0) text.Append("http://localhost:").Append(port).Append("/?hand=left (or right)\n");
            return text.ToString();
        }

        // ---- everything below runs on network threads ----

        private void AcceptLoop()
        {
            while (_running)
            {
                TcpClient client;
                try
                {
                    client = _listener.AcceptTcpClient();
                }
                catch (Exception)
                {
                    break; // the listener was stopped
                }

                lock (_lock) _clients.Add(client);
                var thread = new Thread(() => HandleClient(client)) { IsBackground = true };
                thread.Start();
            }
        }

        private void HandleClient(TcpClient client)
        {
            try
            {
                client.NoDelay = true;
                NetworkStream stream = client.GetStream();

                string head = ReadRequestHead(stream);
                if (head == null) return;

                string[] lines = head.Split(new[] { "\r\n" }, StringSplitOptions.None);
                string[] request = lines[0].Split(' ');
                if (request.Length < 2 || request[0] != "GET")
                {
                    WriteText(stream, "405 Method Not Allowed", "text/plain; charset=utf-8", "Method not allowed");
                    return;
                }

                string path = request[1];
                var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 1; i < lines.Length; i++)
                {
                    int colon = lines[i].IndexOf(':');
                    if (colon > 0) headers[lines[i].Substring(0, colon).Trim()] = lines[i].Substring(colon + 1).Trim();
                }

                bool isSocketPath = path == "/ws" || path.StartsWith("/ws?", StringComparison.Ordinal);
                if (isSocketPath
                    && headers.TryGetValue("Upgrade", out string upgrade)
                    && upgrade.Equals("websocket", StringComparison.OrdinalIgnoreCase)
                    && headers.TryGetValue("Sec-WebSocket-Key", out string key)
                    && key.Length > 0 && key.Length <= 64)
                {
                    RunWebSocket(stream, key);
                }
                else if (path == "/" || path.StartsWith("/?", StringComparison.Ordinal))
                {
                    byte[] header = Encoding.ASCII.GetBytes(
                        "HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: "
                        + _pageBytes.Length + "\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n");
                    stream.Write(header, 0, header.Length);
                    stream.Write(_pageBytes, 0, _pageBytes.Length);
                }
                else
                {
                    WriteText(stream, "404 Not Found", "text/plain; charset=utf-8", "Not found");
                }
            }
            catch (Exception)
            {
                // A dropped phone connection is normal. Nothing to report from a network thread.
            }
            finally
            {
                try { client.Close(); } catch (Exception) { }
                lock (_lock) _clients.Remove(client);
            }
        }

        private static string ReadRequestHead(NetworkStream stream)
        {
            var buffer = new byte[MaxRequestBytes];
            int count = 0;
            while (count < buffer.Length)
            {
                int read = stream.Read(buffer, count, buffer.Length - count);
                if (read <= 0) return null;
                count += read;

                string text = Encoding.ASCII.GetString(buffer, 0, count);
                int end = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
                if (end >= 0) return text.Substring(0, end);
            }
            return null;
        }

        private static void WriteText(NetworkStream stream, string status, string contentType, string body)
        {
            byte[] bodyBytes = Encoding.UTF8.GetBytes(body);
            byte[] header = Encoding.ASCII.GetBytes(
                "HTTP/1.1 " + status + "\r\nContent-Type: " + contentType + "\r\nContent-Length: "
                + bodyBytes.Length + "\r\nConnection: close\r\n\r\n");
            stream.Write(header, 0, header.Length);
            stream.Write(bodyBytes, 0, bodyBytes.Length);
        }

        private void RunWebSocket(NetworkStream stream, string clientKey)
        {
            byte[] handshake = Encoding.ASCII.GetBytes(
                "HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\n"
                + "Sec-WebSocket-Accept: " + WebSocketProtocol.AcceptKey(clientKey) + "\r\n\r\n");
            stream.Write(handshake, 0, handshake.Length);

            var buffer = new byte[FrameBufferBytes];
            int count = 0;
            while (_running)
            {
                int read = stream.Read(buffer, count, buffer.Length - count);
                if (read <= 0) return;
                count += read;

                while (count > 0)
                {
                    FrameStatus status = WebSocketProtocol.TryDecode(buffer, count, out WebSocketFrame frame, out int consumed);
                    if (status == FrameStatus.NeedMore) break;
                    if (status == FrameStatus.Invalid) return;
                    if (frame.Kind == FrameKind.Close) return;

                    if (frame.Kind == FrameKind.Text) Store(frame.Text);

                    Buffer.BlockCopy(buffer, consumed, buffer, 0, count - consumed);
                    count -= consumed;
                }
            }
        }

        private void Store(string text)
        {
            HandSide hand = PhoneMessage.PeekHand(text);
            if (hand == HandSide.None) return;

            lock (_lock) _latest[(int)hand] = text;
        }
    }
}
