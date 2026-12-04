using Quad5250.Protocol.DataStream;
using Quad5250.Protocol.Ebcdic;
using Quad5250.Protocol.Screen;
using Xunit;

namespace Quad5250.Protocol.Tests.DataStream;

public class QueryReplyTests
{
    private static readonly EbcdicTranslator Ebcdic = new();

    [Fact]
    public void Build_MatchesTheSpecLayout()
    {
        var record = QueryReply.Build(Ebcdic);

        Assert.Equal(new byte[]
        {
            // Record header (RFC 1205 section 4.1): length 71, GDS, opcode 0.
            0x00, 0x47, 0x12, 0xA0, 0x00, 0x00, 0x04, 0x00, 0x00, 0x00,
            // 0-7: cursor, AID X'88', length X'003A', class D9, type 70, flags 80.
            0x00, 0x00, 0x88, 0x00, 0x3A, 0xD9, 0x70, 0x80,
            // 8-12: other 5250 emulator, code level 1.0.0.
            0x06, 0x00, 0x01, 0x00, 0x00,
            // 13-28: reserved.
            0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            // 29-36: display station, "3179" "002" in EBCDIC.
            0x01, 0xF3, 0xF1, 0xF7, 0xF9, 0xF0, 0xF0, 0xF2,
            // 37-39: standard keyboard, no extended keyboard, reserved.
            0x02, 0x00, 0x00,
            // 40-43: no serial number. 44-45: 256 input fields. 46-48: reserved.
            0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x00,
            // 49-60: capabilities: only 24 x 80 colour (byte 1 = X'11').
            0x00, 0x11, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        }, record);
    }

    [Fact]
    public void Build_LengthsAgree()
    {
        var record = QueryReply.Build(Ebcdic);

        Assert.Equal(10 + QueryReply.PayloadLength, record.Length);
        Assert.Equal(record.Length, (record[0] << 8) | record[1]);
        // The structured field length counts from its own first byte (payload
        // byte 3) to the end of the payload.
        Assert.Equal(QueryReply.PayloadLength - 3, (record[13] << 8) | record[14]);
    }

    [Fact]
    public void Parser_AnswersTheRfc1205QueryCommand()
    {
        var parser = new DataStreamParser(new ScreenBuffer(), Ebcdic);

        // Server's Write Structured Field Query from RFC 1205 section 4.1
        // (without the trailing IAC EOR).
        parser.Apply(new byte[]
        {
            0x00, 0x11, 0x12, 0xA0, 0x00, 0x00, 0x04, 0x00, 0x00, 0x03,
            0x04, 0xF3, 0x00, 0x05, 0xD9, 0x70, 0x00,
        });

        Assert.True(parser.TryDequeueResponse(out var reply));
        Assert.Equal(QueryReply.Build(Ebcdic), reply);
        Assert.False(parser.TryDequeueResponse(out _));
    }
}
