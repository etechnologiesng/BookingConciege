using System.Globalization;
using System.Text;
using BookingConcierge.Domain;

namespace BookingConcierge.Api.Infrastructure;

internal static class EstimatePdf
{
    public static byte[] Create(string companyName, Estimate estimate)
    {
        var lines = new List<string>
        {
            companyName,
            "Service estimate",
            "",
            $"Prepared for: {estimate.CustomerName ?? "Customer"}",
            estimate.CustomerEmail is null ? "" : $"Email: {estimate.CustomerEmail}",
            "",
            $"Service: {estimate.ServiceName}",
            ""
        };
        lines.AddRange(estimate.Items.Select(item => $"{item.Label}: ${item.Amount.ToString("0.00", CultureInfo.InvariantCulture)} USD"));
        lines.Add("");
        lines.Add($"Total: ${estimate.Total.ToString("0.00", CultureInfo.InvariantCulture)} USD");
        lines.Add("");
        lines.Add("Illustrative estimate. Taxes and fees are not included.");

        var content = new StringBuilder("BT\n/F1 12 Tf\n50 790 Td\n");
        foreach (var line in lines)
        {
            content.Append('(').Append(Escape(line)).Append(") Tj\n0 -24 Td\n");
        }
        content.Append("ET");

        var stream = Encoding.ASCII.GetBytes(content.ToString());
        var objects = new[]
        {
            Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"),
            Encoding.ASCII.GetBytes("<< /Type /Pages /Kids [3 0 R] /Count 1 >>"),
            Encoding.ASCII.GetBytes("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>"),
            Encoding.ASCII.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"),
            Encoding.ASCII.GetBytes($"<< /Length {stream.Length} >>\nstream\n{content}\nendstream")
        };

        using var output = new MemoryStream();
        using var writer = new BinaryWriter(output, Encoding.ASCII, leaveOpen: true);
        writer.Write(Encoding.ASCII.GetBytes("%PDF-1.4\n"));
        var offsets = new List<long> { 0 };
        for (var i = 0; i < objects.Length; i++)
        {
            offsets.Add(output.Position);
            writer.Write(Encoding.ASCII.GetBytes($"{i + 1} 0 obj\n"));
            writer.Write(objects[i]);
            writer.Write(Encoding.ASCII.GetBytes("\nendobj\n"));
        }
        var xref = output.Position;
        writer.Write(Encoding.ASCII.GetBytes($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n"));
        foreach (var offset in offsets.Skip(1))
            writer.Write(Encoding.ASCII.GetBytes($"{offset:0000000000} 00000 n \n"));
        writer.Write(Encoding.ASCII.GetBytes($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF"));
        writer.Flush();
        return output.ToArray();
    }

    private static string Escape(string value)
    {
        var ascii = new string(value.Select(character => character <= 127 && !char.IsControl(character) ? character : '?').ToArray());
        return ascii.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("(", "\\(", StringComparison.Ordinal)
            .Replace(")", "\\)", StringComparison.Ordinal);
    }
}
