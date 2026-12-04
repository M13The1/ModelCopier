using System;

namespace ModelCopier.Models
{
    /// <summary>
    /// Parsed structured audit log entry loaded from Records.txt.
    /// </summary>
    public class ReplicationRecordItem
    {
        public DateTime Timestamp { get; init; }
        public string TimestampDisplay => Timestamp == DateTime.MinValue ? "—" : Timestamp.ToString("yyyy-MM-dd HH:mm:ss");
        public string RecordType { get; init; } = "Backup"; // Reserve, Checker, Incremental, Backup
        public string ModelName { get; init; } = string.Empty;
        public string UserName { get; init; } = string.Empty;
        public string DestinationPath { get; init; } = string.Empty;
        public string DurationText { get; init; } = "—";
        public string SummaryText { get; init; } = string.Empty;
        public string RawBlock { get; init; } = string.Empty;
    }
}
