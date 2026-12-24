namespace MultiTERP.Web.Models;

public sealed record AttendanceMonitoringListModel(
    string Mode,
    string GridId,
    string GridTitle,
    string ExportFileName,
    string ListUrl,
    string LookupsUrl);
