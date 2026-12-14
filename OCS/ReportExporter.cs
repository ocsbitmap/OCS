using System.Text;
using ClosedXML.Excel;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace OCS
{
    /// <summary>
    /// Exports tabular reports to CSV, XLSX, DOCX and PDF with no Office installation:
    /// CSV is written directly, XLSX via ClosedXML, DOCX via DocumentFormat.OpenXml,
    /// and PDF by rendering styled HTML in a hidden WebView2 (Edge) control.
    /// All three libraries are MIT-licensed and free for commercial use.
    /// </summary>
    public static class ReportExporter
    {
        /// <summary>
        /// Writes one report in all four formats. Must be called from the UI thread
        /// (WebView2 requires a message pump).
        /// </summary>
        public static async Task ExportAll(string csvPath, string xlsxPath, string docxPath, string pdfPath,
                                           string title, string[] headers, IReadOnlyList<object?[]> rows)
        {
            ExportCsv(csvPath, title, headers, rows);
            ExportXlsx(xlsxPath, title, headers, rows);
            ExportDocx(docxPath, title, headers, rows);
            await ExportPdf(pdfPath, BuildHtml(title, headers, rows));
        }

        // ---- CSV ---------------------------------------------------------------

        public static void ExportCsv(string path, string title, string[] headers, IReadOnlyList<object?[]> rows)
        {
            var sb = new StringBuilder();
            sb.AppendLine(Escape(title));
            sb.AppendLine(string.Join(",", headers.Select(Escape)));
            foreach (var row in rows)
                sb.AppendLine(string.Join(",", row.Select(Escape)));
            // UTF-8 with BOM so spreadsheet apps open unicode correctly
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        private static string Escape(object? value)
        {
            var s = value?.ToString() ?? "";
            return s.Contains(',') || s.Contains('"') || s.Contains('\n')
                ? "\"" + s.Replace("\"", "\"\"") + "\""
                : s;
        }

        // ---- XLSX via ClosedXML --------------------------------------------------

        public static void ExportXlsx(string path, string title, string[] headers, IReadOnlyList<object?[]> rows)
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Report");

            ws.Cell(1, 1).Value = title;
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontSize = 14;

            const int headerRow = 3;
            for (int c = 0; c < headers.Length; c++)
            {
                var cell = ws.Cell(headerRow, c + 1);
                cell.Value = headers[c];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.LightGray;
            }

            for (int r = 0; r < rows.Count; r++)
                for (int c = 0; c < headers.Length; c++)
                    ws.Cell(headerRow + 1 + r, c + 1).Value = ToCellValue(rows[r][c]);

            ws.Columns().AdjustToContents();
            wb.SaveAs(path);
        }

        private static XLCellValue ToCellValue(object? value) => value switch
        {
            null => XLCellValue.FromObject(""),
            int i => i,
            long l => l,
            double d => d,
            bool b => b,
            _ => XLCellValue.FromObject(value.ToString() ?? "")
        };

        // ---- DOCX via DocumentFormat.OpenXml --------------------------------------

        public static void ExportDocx(string path, string title, string[] headers, IReadOnlyList<object?[]> rows)
        {
            using var doc = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
            var main = doc.AddMainDocumentPart();
            main.Document = new Document();
            var body = main.Document.AppendChild(new Body());

            body.AppendChild(new Paragraph(new Run(
                new RunProperties(new Bold(), new FontSize { Val = "32" }),   // 16 pt
                new Text(title))));
            body.AppendChild(new Paragraph(new Run(
                new RunProperties(new Italic()),
                new Text($"Generated {DateTime.Now:yyyy-MM-dd HH:mm:ss}"))));
            body.AppendChild(new Paragraph());

            var table = new Table();
            table.AppendChild(new TableProperties(
                new TableBorders(
                    new TopBorder { Val = BorderValues.Single, Size = 4 },
                    new BottomBorder { Val = BorderValues.Single, Size = 4 },
                    new LeftBorder { Val = BorderValues.Single, Size = 4 },
                    new RightBorder { Val = BorderValues.Single, Size = 4 },
                    new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4 },
                    new InsideVerticalBorder { Val = BorderValues.Single, Size = 4 })));

            var header = new TableRow();
            foreach (var h in headers)
                header.AppendChild(MakeCell(h, bold: true));
            table.AppendChild(header);

            foreach (var row in rows)
            {
                var tr = new TableRow();
                for (int c = 0; c < headers.Length; c++)
                    tr.AppendChild(MakeCell(row[c]?.ToString() ?? "", bold: false));
                table.AppendChild(tr);
            }

            body.AppendChild(table);
            main.Document.Save();
        }

        private static TableCell MakeCell(string text, bool bold)
        {
            var runProps = new RunProperties();
            if (bold) runProps.AppendChild(new Bold());
            return new TableCell(new Paragraph(new Run(runProps, new Text(text) { Space = SpaceProcessingModeValues.Preserve })));
        }

        // ---- PDF via hidden WebView2 (HTML -> Print to PDF) ------------------------

        public static string BuildHtml(string title, string[] headers, IReadOnlyList<object?[]> rows)
        {
            var sb = new StringBuilder();
            sb.Append("""
                <html><head><meta charset='utf-8'><style>
                  body { font-family: 'Segoe UI', Arial, sans-serif; margin: 24px; color: #222; }
                  h1 { font-size: 20px; margin-bottom: 2px; }
                  .stamp { color: #666; font-style: italic; margin-bottom: 16px; }
                  table { border-collapse: collapse; width: 100%; }
                  th, td { border: 1px solid #999; padding: 5px 8px; font-size: 12px; text-align: left; }
                  th { background: #e8e8e8; }
                </style></head><body>
                """);
            sb.Append($"<h1>{System.Net.WebUtility.HtmlEncode(title)}</h1>");
            sb.Append($"<div class='stamp'>Generated {DateTime.Now:yyyy-MM-dd HH:mm:ss}</div>");
            sb.Append("<table><tr>");
            foreach (var h in headers)
                sb.Append($"<th>{System.Net.WebUtility.HtmlEncode(h)}</th>");
            sb.Append("</tr>");
            foreach (var row in rows)
            {
                sb.Append("<tr>");
                foreach (var cell in row)
                    sb.Append($"<td>{System.Net.WebUtility.HtmlEncode(cell?.ToString() ?? "")}</td>");
                sb.Append("</tr>");
            }
            sb.Append("</table></body></html>");
            return sb.ToString();
        }

        public static async Task ExportPdf(string pdfPath, string html)
        {
            // Hidden form hosting a WebView2; PrintToPdfAsync renders the HTML to a PDF file.
            using var form = new Form
            {
                ShowInTaskbar = false,
                Opacity = 0,
                FormBorderStyle = FormBorderStyle.FixedToolWindow,
                ClientSize = new Size(1000, 700),
                StartPosition = FormStartPosition.Manual,
                Location = new Point(-4000, -4000)
            };
            var wv = new WebView2 { Dock = DockStyle.Fill };
            form.Controls.Add(wv);
            form.Show();
            try
            {
                var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Path.GetTempPath(), "OCS.WebView2"));
                await wv.EnsureCoreWebView2Async(env);

                var navDone = new TaskCompletionSource();
                wv.NavigationCompleted += (_, _) => navDone.TrySetResult();
                wv.CoreWebView2.NavigateToString(html);
                await Task.WhenAny(navDone.Task, Task.Delay(5000));

                var printed = await wv.CoreWebView2.PrintToPdfAsync(pdfPath);
                if (!printed)
                    throw new InvalidOperationException($"WebView2 could not write the PDF to {pdfPath}");
            }
            finally
            {
                form.Close();
            }
        }
    }
}
