using System.Buffers.Binary;
using Civix.Application.Features.Registry;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Writer;

namespace Civix.Infrastructure.Persistence;

internal sealed class CardWriter : ICardWriter
{
    private static readonly byte[] Font = ReadFont();

    private static byte[] ReadFont()
    {
        using var stream = typeof(CardWriter).Assembly.GetManifestResourceStream("Civix.Infrastructure.Fonts.Lato-Regular.ttf")!;
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }

    public byte[] Create(string association, string heading, string color, byte[]? logo, string title, Entry person)
    {
        using var pdf = new PdfDocumentBuilder();
        var font = pdf.AddTrueTypeFont(Font);
        var page = pdf.AddPage(243, 153);
        var rgb = Convert.FromHexString(color[1..]);
        page.SetStrokeColor(rgb[0], rgb[1], rgb[2]);
        page.DrawLine(new(0, 150), new(243, 150), 6);
        page.DrawLine(new(12, 102), new(231, 102), 1);
        var left = 12;
        if (logo is { Length: >= 24 })
        {
            var width = BinaryPrimitives.ReadInt32BigEndian(logo.AsSpan(16));
            var height = BinaryPrimitives.ReadInt32BigEndian(logo.AsSpan(20));
            if (width is > 0 and <= 2048 && height is > 0 and <= 2048)
            {
                var scale = 30d / Math.Max(width, height);
                page.AddPng(logo, new PdfRectangle(12, 110, 12 + scale * width, 110 + scale * height));
                left = 50;
            }
        }
        void Line(string text, int x, int y, double size)
        {
            if (text.Length == 0) return;
            var point = new PdfPoint(x, y);
            var width = page.MeasureText(text, size, point, font).Sum(l => l.Width);
            page.AddText(text, width > 231 - x ? size * (231 - x) / width : size, point, font);
        }
        Line(association, left, 129, 11);
        Line(heading, left, 114, 8);
        Line(title, 12, 86, 9);
        Line(person.Name, 12, 65, 15);
        Line("Matricola  " + person.Number, 12, 47, 10);
        Line(person.Membership + " / " + person.Status, 12, 29, 9);
        Line(person.Team, 12, 14, 8);
        return pdf.Build();
    }
}
