
using System;
using System.Linq;
using System.Text;

namespace RevitApiOnline.MEP_Clash_Quick_Checker
{
    // ============================================================
    // HTML REPORT BUILDER
    // ============================================================
    public static class HtmlReportBuilder
    {
        public static string Build(ClashReport report)
        {
            var sb = new StringBuilder();

            sb.Append(@"<!DOCTYPE html>
<html lang='vi'>
<head>
<meta charset='UTF-8'>
<title>MEP Clash Report</title>
<style>
  body  { font-family:'Segoe UI',sans-serif; background:#1a1d23; color:#e8ecf3; margin:0; padding:30px; }
  h1    { font-size:22px; margin-bottom:4px; }
  .meta { color:#7a8499; font-size:12px; margin-bottom:22px; }
  .stats{ display:flex; gap:14px; margin-bottom:22px; flex-wrap:wrap; }
  .stat { background:#22262f; border:1px solid #363c4a; border-radius:8px; padding:12px 18px; min-width:90px; }
  .stat .n{ font-size:26px; font-weight:700; }
  .stat .l{ font-size:11px; color:#7a8499; margin-top:3px; }
  .tot{color:#7c5cfc} .hi{color:#f25a5a} .med{color:#f5974a} .res{color:#3dd68c}
  table { width:100%; border-collapse:collapse; }
  th    { background:#1a1e27; color:#7a8499; font-size:10px; letter-spacing:1px;
          padding:9px 13px; text-align:left; border-bottom:1px solid #363c4a; }
  td    { padding:9px 13px; border-bottom:1px solid #22262f; font-size:12px; }
  tr:hover td { background:#22262f; }
  .pill { display:inline-block; padding:2px 9px; border-radius:12px;
          font-size:10px; font-weight:700; }
  .pvd  { background:rgba(79,142,247,.15); color:#4f8ef7; border:1px solid rgba(79,142,247,.35); }
  .pvt  { background:rgba(61,214,140,.15); color:#3dd68c; border:1px solid rgba(61,214,140,.35); }
  .dvb  { background:rgba(240,192,64,.15); color:#f0c040; border:1px solid rgba(240,192,64,.35); }
  .tvb  { background:rgba(242,90,90,.15);  color:#f25a5a; border:1px solid rgba(242,90,90,.35);  }
  .sev-hi  { color:#f25a5a; font-weight:700; }
  .sev-med { color:#f0c040; }
  .mono    { font-family:Consolas,monospace; font-size:11px; color:#7a8499; }
  .resolved{ opacity:.4; text-decoration:line-through; }
</style>
</head>
<body>");

            sb.Append($@"
<h1>⚡ MEP Clash Report</h1>
<p class='meta'>Tạo lúc: {report.GeneratedAt:dd/MM/yyyy HH:mm:ss}</p>
<div class='stats'>
  <div class='stat'><div class='n tot'>{report.TotalCount}</div><div class='l'>Tổng Clash</div></div>
  <div class='stat'><div class='n hi'>{report.HighCount}</div><div class='l'>High</div></div>
  <div class='stat'><div class='n med'>{report.MediumCount}</div><div class='l'>Medium</div></div>
  <div class='stat'><div class='n res'>{report.ResolvedCount}</div><div class='l'>Resolved</div></div>
</div>
<table>
<thead>
  <tr>
    <th>#</th><th>LOẠI CLASH</th><th>SEVERITY</th>
    <th>ELEMENT A</th><th>ELEMENT B</th>
    <th>VỊ TRÍ</th><th>OVERLAP</th><th>STATUS</th>
  </tr>
</thead><tbody>");

            foreach (var item in report.Items)
            {
                string pc = item.Type switch
                {
                    ClashType.PipeVsDuct => "pvd",
                    ClashType.PipeVsCableTray => "pvt",
                    ClashType.DuctVsBeam => "dvb",
                    _ => "tvb"
                };
                string sc = item.Severity == "High" ? "sev-hi" : "sev-med";
                string row = item.IsResolved ? "resolved" : "";

                sb.Append($@"
  <tr class='{row}'>
    <td class='mono'>{item.Index:00}</td>
    <td><span class='pill {pc}'>{item.TypeLabel}</span></td>
    <td class='{sc}'>{item.Severity}</td>
    <td class='mono'>{item.NameA}</td>
    <td class='mono'>{item.NameB}</td>
    <td class='mono'>{item.LocationStr}</td>
    <td class='{sc}'>{item.OverlapStr}</td>
    <td>{(item.IsResolved ? "✅ Resolved" : "⚠ Open")}</td>
  </tr>");
            }

            sb.Append("</tbody></table></body></html>");
            return sb.ToString();
        }
    }

    // ============================================================
    // EXCEL REPORT BUILDER (SpreadsheetML — không cần thư viện ngoài)
    // ============================================================
    public static class ExcelReportBuilder
    {
        public static string Build(ClashReport report)
        {
            var sb = new StringBuilder();
            sb.Append(@"<?xml version='1.0' encoding='UTF-8'?>
<?mso-application progid='Excel.Sheet'?>
<Workbook xmlns='urn:schemas-microsoft-com:office:spreadsheet'
          xmlns:ss='urn:schemas-microsoft-com:office:spreadsheet'>
<Styles>
  <Style ss:ID='H'>
    <Font ss:Bold='1' ss:Color='#FFFFFF'/>
    <Interior ss:Color='#1A1E27' ss:Pattern='Solid'/>
    <Borders><Border ss:Position='Bottom' ss:LineStyle='Continuous' ss:Weight='1' ss:Color='#363C4A'/></Borders>
  </Style>
  <Style ss:ID='Hi'><Font ss:Color='#F25A5A' ss:Bold='1'/></Style>
  <Style ss:ID='Me'><Font ss:Color='#F0C040'/></Style>
  <Style ss:ID='Re'><Font ss:Color='#3DD68C'/></Style>
  <Style ss:ID='N'> <Font ss:Color='#E8ECF3'/></Style>
</Styles>
<Worksheet ss:Name='Clash Report'>
<Table ss:DefaultColumnWidth='120'>
  <Column ss:Width='35'/>
  <Column ss:Width='120'/>
  <Column ss:Width='80'/>
  <Column ss:Width='200'/>
  <Column ss:Width='200'/>
  <Column ss:Width='220'/>
  <Column ss:Width='90'/>
  <Column ss:Width='90'/>
  <Row>
    <Cell ss:StyleID='H'><Data ss:Type='String'>#</Data></Cell>
    <Cell ss:StyleID='H'><Data ss:Type='String'>Loại Clash</Data></Cell>
    <Cell ss:StyleID='H'><Data ss:Type='String'>Severity</Data></Cell>
    <Cell ss:StyleID='H'><Data ss:Type='String'>Element A</Data></Cell>
    <Cell ss:StyleID='H'><Data ss:Type='String'>Element B</Data></Cell>
    <Cell ss:StyleID='H'><Data ss:Type='String'>Vị Trí</Data></Cell>
    <Cell ss:StyleID='H'><Data ss:Type='String'>Overlap</Data></Cell>
    <Cell ss:StyleID='H'><Data ss:Type='String'>Status</Data></Cell>
  </Row>");

            foreach (var item in report.Items)
            {
                string style = item.IsResolved ? "Re"
                             : item.Severity == "High" ? "Hi" : "Me";
                string status = item.IsResolved ? "Resolved" : "Open";

                sb.Append($@"
  <Row>
    <Cell ss:StyleID='{style}'><Data ss:Type='Number'>{item.Index}</Data></Cell>
    <Cell ss:StyleID='{style}'><Data ss:Type='String'>{item.TypeLabel}</Data></Cell>
    <Cell ss:StyleID='{style}'><Data ss:Type='String'>{item.Severity}</Data></Cell>
    <Cell ss:StyleID='{style}'><Data ss:Type='String'>{item.NameA}</Data></Cell>
    <Cell ss:StyleID='{style}'><Data ss:Type='String'>{item.NameB}</Data></Cell>
    <Cell ss:StyleID='{style}'><Data ss:Type='String'>{item.LocationStr}</Data></Cell>
    <Cell ss:StyleID='{style}'><Data ss:Type='String'>{item.OverlapStr}</Data></Cell>
    <Cell ss:StyleID='{style}'><Data ss:Type='String'>{status}</Data></Cell>
  </Row>");
            }

            sb.Append(@"
</Table></Worksheet></Workbook>");
            return sb.ToString();
        }
    }
}
