using System;
using System.Security.Cryptography;
using System.Text;

namespace Drumset
{
    public enum FrameStatus
    {
        NeedMore,
        Ok,
        Invalid
    }

    public enum FrameKind
    {
        Text,
        Close,
        Other
    }

    /// <summary>One decoded client frame. Text is null unless Kind is Text.</summary>
    public readonly struct WebSocketFrame
    {
        public readonly FrameKind Kind;
        public readonly string Text;

        public WebSocketFrame(FrameKind kind, string text)
        {
            Kind = kind;
            Text = text;
        }
    }

    /// <summary>
    /// The small part of RFC 6455 the phone page needs: the handshake key and decoding masked client frames.
    /// Pure C#, no Unity API, so the network threads can use it.
    /// </summary>
    public static class WebSocketProtocol
    {
        public const int MaxPayload = 65536;

        private const string HandshakeGuid = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";

        /// <summary>The Sec-WebSocket-Accept value for a client's Sec-WebSocket-Key.</summary>
        public static string AcceptKey(string clientKey)
        {
            using (SHA1 sha1 = SHA1.Create())
            {
                byte[] hash = sha1.ComputeHash(Encoding.UTF8.GetBytes(clientKey + HandshakeGuid));
                return Convert.ToBase64String(hash);
            }
        }

        /// <summary>
        /// Decodes the frame at the start of buffer. Only whole, unfragmented, masked client frames are
        /// accepted. On Ok, consumed is the size of the frame; otherwise it is 0.
        /// </summary>
        public static FrameStatus TryDecode(byte[] buffer, int count, out WebSocketFrame frame, out int consumed)
        {
            frame = default;
            consumed = 0;
            if (buffer == null || count < 2) return FrameStatus.NeedMore;

            byte first = buffer[0];
            byte second = buffer[1];
            bool fin = (first & 0x80) != 0;
            int reserved = first & 0x70;
            int opcode = first & 0x0F;
            bool masked = (second & 0x80) != 0;
            int length7 = second & 0x7F;

            if (reserved != 0 || !fin || opcode == 0 || !masked) return FrameStatus.Invalid;

            int headerSize = 2;
            long payloadLength = length7;
            if (length7 == 126)
            {
                if (count < 4) return FrameStatus.NeedMore;
                payloadLength = (buffer[2] << 8) | buffer[3];
                headerSize = 4;
            }
            else if (length7 == 127)
            {
                if (count < 10) return FrameStatus.NeedMore;
                payloadLength = 0;
                for (int i = 0; i < 8; i++)
                {
                    payloadLength = (payloadLength << 8) | buffer[2 + i];
                    if (payloadLength > MaxPayload) return FrameStatus.Invalid;
                }
                headerSize = 10;
            }

            if (payloadLength > MaxPayload) return FrameStatus.Invalid;

            int total = headerSize + 4 + (int)payloadLength;
            if (count < total) return FrameStatus.NeedMore;

            int maskOffset = headerSize;
            int payloadOffset = headerSize + 4;
            var payload = new byte[(int)payloadLength];
            for (int i = 0; i < payload.Length; i++)
            {
                payload[i] = (byte)(buffer[payloadOffset + i] ^ buffer[maskOffset + (i & 3)]);
            }

            if (opcode == 1)
            {
                frame = new WebSocketFrame(FrameKind.Text, Encoding.UTF8.GetString(payload));
            }
            else if (opcode == 8)
            {
                frame = new WebSocketFrame(FrameKind.Close, null);
            }
            else
            {
                frame = new WebSocketFrame(FrameKind.Other, null);
            }

            consumed = total;
            return FrameStatus.Ok;
        }
    }
}
