using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using TefIP.Internal;

namespace TefIP;

/// <summary>One line of a printed receipt or of a full-screen text: plain text, a divider, a blank gap, columns, a table or a QR code.</summary>
public sealed class TextLine
{
    private readonly string _kind;
    private readonly Action<Utf8JsonWriter> _writeLine;

    private TextLine(string kind, Action<Utf8JsonWriter> writeLine)
    {
        _kind = kind;
        _writeLine = writeLine;
    }

    /// <param name="sensitiveContent">Printed, but hidden on the screen.</param>
    public static TextLine Text(string content, TextStyle? style = null, string? sensitiveContent = null)
    {
        Required(content, "content");
        return new TextLine(nameof(Text), writer =>
        {
            TextStyle.WriteOptional(writer, style);
            writer.WriteString("content", content);
            writer.WriteOptional("sensive_content", sensitiveContent);
        });
    }

    public static TextLine Divider() => new(nameof(Divider), static writer => writer.WriteBoolean("divider", true));

    /// <param name="lines">How many blank lines, 1 or more.</param>
    public static TextLine Jump(int lines = 1)
    {
        if (lines < 1)
        {
            throw new TefIPValidationException("lines must be 1 or more");
        }

        return new TextLine(nameof(Jump), writer => writer.WriteNumber("jump", lines));
    }

    /// <summary>Cells side by side on one line.</summary>
    public static TextLine Columns(params TextCell[] cells)
    {
        var copy = NonEmpty(cells, "cells");
        return new TextLine(nameof(Columns), writer => writer.WriteList("column", copy, static (cellWriter, cell) => cell.Write(cellWriter)));
    }

    /// <summary>A table: the header sets the column widths, each row is a list of cells.</summary>
    public static TextLine Table(IReadOnlyList<TextCell> header, IReadOnlyList<IReadOnlyList<TextCell>> rows)
    {
        var headerCopy = NonEmpty(header, "header");
        var rowsCopy = (rows ?? throw new TefIPValidationException("rows must be a list")).Select(row => NonEmpty(row, "rows[]")).ToList();
        return new TextLine(nameof(Table), writer =>
        {
            writer.WriteStartArray("column");
            writer.WriteStartObject();
            writer.WriteList("header", headerCopy, static (cellWriter, cell) => cell.Write(cellWriter));
            writer.WriteList("items", rowsCopy, static (rowWriter, row) => rowWriter.WriteList(row, static (cellWriter, cell) => cell.Write(cellWriter)));
            writer.WriteEndObject();
            writer.WriteEndArray();
        });
    }

    /// <param name="size">The side of the QR code in pixels.</param>
    public static TextLine QrCode(string content, int? size = null, QrCodeLevel? level = null)
    {
        Required(content, "content");
        var levelWire = level is { } value ? Wire.QrCodeLevels.Wire(value, "level") : null;
        return new TextLine(nameof(QrCode), writer => writer.WriteObject("qrcode", qrCode =>
        {
            qrCode.WriteOptional("size", size);
            qrCode.WriteString("content", content);
            qrCode.WriteOptional("level", levelWire);
        }));
    }

    public override string ToString() => "TextLine " + _kind;

    internal static void WriteAll(Utf8JsonWriter writer, IReadOnlyList<TextLine> lines) =>
        writer.WriteList(NonEmpty(lines, "content"), static (lineWriter, line) => line.Write(lineWriter));

    private void Write(Utf8JsonWriter writer)
    {
        writer.WriteStartObject();
        writer.WriteObject("line", _writeLine);
        writer.WriteEndObject();
    }

    private static void Required(string content, string field)
    {
        if (content is null)
        {
            throw new TefIPValidationException($"{field} must be a text");
        }
    }

    private static List<T> NonEmpty<T>(IEnumerable<T>? items, string field)
    {
        var copy = items?.ToList();
        if (copy is null || copy.Count == 0 || copy.Any(item => item is null))
        {
            throw new TefIPValidationException($"{field} must have at least one item and no null item");
        }

        return copy;
    }
}
