using System;
using System.Text;
using NUnit.Framework;

namespace Drumset.Tests
{
    public class WebSocketProtocolTests
    {
        private static readonly byte[] Mask = { 1, 2, 3, 4 };

        // The masked "Hello" frame from RFC 6455 section 5.7.
        private static readonly byte[] HelloFrame =
            { 0x81, 0x85, 0x37, 0xfa, 0x21, 0x3d, 0x7f, 0x9f, 0x4d, 0x51, 0x58 };

        /// <summary>Builds a masked client frame with a 7-bit or 16-bit length.</summary>
        private static byte[] Masked(string text, byte opcode)
        {
            byte[] payload = Encoding.UTF8.GetBytes(text);
            bool extended = payload.Length > 125;
            int header = extended ? 4 : 2;
            var frame = new byte[header + 4 + payload.Length];
            frame[0] = (byte)(0x80 | opcode);
            if (extended)
            {
                frame[1] = 0x80 | 126;
                frame[2] = (byte)(payload.Length >> 8);
                frame[3] = (byte)(payload.Length & 0xFF);
            }
            else
            {
                frame[1] = (byte)(0x80 | payload.Length);
            }
            Array.Copy(Mask, 0, frame, header, 4);
            for (int i = 0; i < payload.Length; i++)
            {
                frame[header + 4 + i] = (byte)(payload[i] ^ Mask[i % 4]);
            }
            return frame;
        }

        [Test]
        public void AcceptKey_MatchesTheRfcExample()
        {
            Assert.AreEqual("s3pPLMBiTxaQ9kYGzzhZRbK+xOo=", WebSocketProtocol.AcceptKey("dGhlIHNhbXBsZSBub25jZQ=="));
        }

        [Test]
        public void RfcHelloFrame_DecodesToHello()
        {
            FrameStatus status = WebSocketProtocol.TryDecode(HelloFrame, HelloFrame.Length, out WebSocketFrame frame, out int consumed);

            Assert.AreEqual(FrameStatus.Ok, status);
            Assert.AreEqual(FrameKind.Text, frame.Kind);
            Assert.AreEqual("Hello", frame.Text);
            Assert.AreEqual(11, consumed);
        }

        [Test]
        public void SixteenBitLength_DecodesTwoHundredCharacters()
        {
            string text = new string('a', 200);
            byte[] bytes = Masked(text, 1);

            FrameStatus status = WebSocketProtocol.TryDecode(bytes, bytes.Length, out WebSocketFrame frame, out int consumed);

            Assert.AreEqual(FrameStatus.Ok, status);
            Assert.AreEqual(text, frame.Text);
            Assert.AreEqual(208, consumed);
        }

        [Test]
        public void ShortBuffers_NeedMore()
        {
            Assert.AreEqual(FrameStatus.NeedMore, WebSocketProtocol.TryDecode(HelloFrame, 5, out _, out int consumedPartial));
            Assert.AreEqual(0, consumedPartial);
            Assert.AreEqual(FrameStatus.NeedMore, WebSocketProtocol.TryDecode(HelloFrame, 1, out _, out int consumedOne));
            Assert.AreEqual(0, consumedOne);
        }

        [Test]
        public void UnmaskedFrame_IsInvalid()
        {
            byte[] bytes = { 0x81, 0x05, (byte)'H', (byte)'e', (byte)'l', (byte)'l', (byte)'o' };

            Assert.AreEqual(FrameStatus.Invalid, WebSocketProtocol.TryDecode(bytes, bytes.Length, out _, out _));
        }

        [Test]
        public void FragmentedReservedAndContinuationFrames_AreInvalid()
        {
            byte[] noFin = (byte[])HelloFrame.Clone();
            noFin[0] = 0x01;
            byte[] reserved = (byte[])HelloFrame.Clone();
            reserved[0] = 0xC1;
            byte[] continuation = (byte[])HelloFrame.Clone();
            continuation[0] = 0x80;

            Assert.AreEqual(FrameStatus.Invalid, WebSocketProtocol.TryDecode(noFin, noFin.Length, out _, out _));
            Assert.AreEqual(FrameStatus.Invalid, WebSocketProtocol.TryDecode(reserved, reserved.Length, out _, out _));
            Assert.AreEqual(FrameStatus.Invalid, WebSocketProtocol.TryDecode(continuation, continuation.Length, out _, out _));
        }

        [Test]
        public void OversizeLength_IsInvalidBeforeThePayloadArrives()
        {
            byte[] header = { 0x81, 0xFF, 0, 0, 0, 0, 0, 1, 0, 1 }; // length 65537

            Assert.AreEqual(FrameStatus.Invalid, WebSocketProtocol.TryDecode(header, header.Length, out _, out _));
        }

        [Test]
        public void CloseAndPingFrames_AreRecognised()
        {
            byte[] close = { 0x88, 0x80, 1, 2, 3, 4 };
            byte[] ping = { 0x89, 0x80, 1, 2, 3, 4 };

            Assert.AreEqual(FrameStatus.Ok, WebSocketProtocol.TryDecode(close, close.Length, out WebSocketFrame closeFrame, out int closeConsumed));
            Assert.AreEqual(FrameKind.Close, closeFrame.Kind);
            Assert.AreEqual(6, closeConsumed);

            Assert.AreEqual(FrameStatus.Ok, WebSocketProtocol.TryDecode(ping, ping.Length, out WebSocketFrame pingFrame, out _));
            Assert.AreEqual(FrameKind.Other, pingFrame.Kind);
        }

        [Test]
        public void TwoFramesInOneBuffer_DecodeOneAfterTheOther()
        {
            var both = new byte[HelloFrame.Length * 2];
            Array.Copy(HelloFrame, 0, both, 0, HelloFrame.Length);
            Array.Copy(HelloFrame, 0, both, HelloFrame.Length, HelloFrame.Length);

            Assert.AreEqual(FrameStatus.Ok, WebSocketProtocol.TryDecode(both, both.Length, out _, out int firstConsumed));
            Assert.AreEqual(11, firstConsumed);

            var rest = new byte[both.Length - firstConsumed];
            Array.Copy(both, firstConsumed, rest, 0, rest.Length);
            Assert.AreEqual(FrameStatus.Ok, WebSocketProtocol.TryDecode(rest, rest.Length, out WebSocketFrame second, out int secondConsumed));
            Assert.AreEqual("Hello", second.Text);
            Assert.AreEqual(11, secondConsumed);
        }
    }
}
