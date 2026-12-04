using Quad5250.Protocol.Ebcdic;

namespace Quad5250.Protocol.DataStream;

/// <summary>
/// Builds the reply to the host's 5250 QUERY structured field (class X'D9',
/// type X'70'). IBM i waits for this reply before it continues past the screen
/// that sent the query.
/// </summary>
/// <remarks>
/// Sources:
/// <list type="bullet">
///   <item>RFC 1205 section 5, "Query Reply" format (bytes 0-60), and the
///   "Query Device Example" in section 4.1 for the record header.</item>
///   <item>IBM 5494 Remote Control Unit Functions Reference (SC30-3533),
///   Tables 12-38 and 12-39, for the meaning of each data-field byte.</item>
/// </list>
/// The reply describes what this emulator implements, and nothing more: a
/// 24 x 80 colour display with a standard keyboard, no PA keys, no light pen,
/// no DBCS, no graphics and none of the enhanced user interface commands
/// (Create Window, selection fields, scroll bars), so the host draws pop-up
/// windows with ordinary characters. Advertise a capability here only once
/// the parser handles it.
/// </remarks>
public static class QueryReply
{
    /// <summary>Bytes 0-60 of the reply, per RFC 1205 section 5.</summary>
    public const int PayloadLength = 61;

    /// <summary>Machine type and model reported in bytes 30-36. Matches the
    /// IBM-3179-2 terminal type that <see cref="Telnet.Tn5250Client"/>
    /// negotiates.</summary>
    public const string MachineType = "3179";
    public const string Model = "002";

    public static byte[] Build(EbcdicTranslator ebcdic)
    {
        var p = new byte[PayloadLength];

        // 0-1: cursor row/column, zero in a query reply.
        // 2: inbound Write Structured Field AID.
        p[2] = 0x88;
        // 3-4: structured field length X'003A' (58, bytes 3-60), SC30-3533 Table 12-38.
        p[3] = 0x00;
        p[4] = 0x3A;
        // 5: class X'D9' (5250), 6: type X'70' (query), 7: flags X'80' (this is a reply).
        p[5] = 0xD9;
        p[6] = 0x70;
        p[7] = 0x80;

        // 8-9: controller hardware class. RFC 1205: X'0600' = other WSF or any
        // other 5250 emulator.
        p[8] = 0x06;
        p[9] = 0x00;
        // 10-12: controller code level, ours: version 1 release 0.0.
        p[10] = 0x01;
        // 13-28: reserved, nulls.

        // 29: workstation type X'01' = display station.
        p[29] = 0x01;
        // 30-33: machine type, 34-36: model number, both EBCDIC.
        WriteEbcdic(ebcdic, MachineType + Model, p.AsSpan(30, 7));
        // 37: keyboard ID X'02' = standard keyboard.
        p[37] = 0x02;
        // 38: extended keyboard ID, 39: reserved (RFC 1205), both zero.
        // 40-43: display serial number. SC30-3533: zero for a workstation
        // with no serial number.
        // 44-45: maximum number of input fields, X'0100' = 256.
        p[44] = 0x01;
        p[45] = 0x00;
        // 46-48: reserved / control unit customization, zero: the host may not
        // send WSC CUSTOMIZATION or QUERY STATION STATE.

        // 49-60: device capabilities (SC30-3533 Table 12-39 bytes 0-11).
        // 49 (byte 0): no Row 1/Col 1, Read MDT Alternate, PA keys, cursor
        //   select, Move Cursor order or Read Modified Immediate Alternate.
        // 50 (byte 1): bit 3 = 24 x 80 (always set), bits 6-7 = B'01' colour.
        p[50] = 0b0001_0001;
        // 51 (byte 2): no text symbols, extended attributes or extended colours.
        // 52 (byte 3): no ideographic or bidirectional support.
        // 53 (byte 4): no graphics, pointer device, GUI characters or enhanced
        //   user interface commands (bit 6), no Write Error Code to Window (bit 7).
        // 54-60 (bytes 5-11): reserved or not applicable to a display, zero.

        // Record header, as in the RFC 1205 section 4.1 example: length,
        // record type X'12A0' (GDS), reserved, variable header length X'04',
        // flags X'0000', opcode X'00'.
        var record = new byte[10 + p.Length];
        record[0] = (byte)(record.Length >> 8);
        record[1] = (byte)record.Length;
        record[2] = 0x12;
        record[3] = 0xA0;
        record[6] = 0x04;
        Buffer.BlockCopy(p, 0, record, 10, p.Length);
        return record;
    }

    private static void WriteEbcdic(EbcdicTranslator ebcdic, string text, Span<byte> destination)
    {
        var written = ebcdic.ToEbcdic(text, destination);
        if (written != text.Length)
            throw new InvalidOperationException($"Could not encode '{text}' in CCSID {ebcdic.Ccsid}.");
    }
}
