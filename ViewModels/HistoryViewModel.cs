using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Data;
using System.Windows.Input;
using ModelCopier.Models;
using ModelCopier.Services;

namespace ModelCopier.ViewModels
{
    /// <summary>
    /// ViewModel for the searchable and filterable Replication History / Audit dialog.
    /// </summary>
    public class HistoryViewModel : ViewModelBase
    {
        private readonly string _recordsFilePath;
        private readonly IReadOnlyList<ModelEntry> _knownModels;

        private string _searchText = string.Empty;
        private string _selectedTypeFilter = "All";
        private string _selectedModelFilter = "All Models";
        private ReplicationRecordItem? _selectedRecord;
        private string _summaryLine = string.Empty;

        // Compact Analytics Summary bar properties
        private string _totalRunsText = "0";
        private string _todayRunsText = "Today: 0";
        private string _incrementalShareText = "0% Incr";
        private string _breakdownSubText = "0 Res • 0 Chk • 0 Incr";
        private string _avgDurationText = "—";
        private string _totalDurationText = "Total: —";
        private string _topModelText = "—";
        private string _topModelCountText = "0 runs";
        private string _coverageText = "0 / 0 models";
        private string _latestTimestampText = "Last: —";

        public ObservableCollection<ReplicationRecordItem> Records { get; } = new();
        public ObservableCollection<string> ModelFilters { get; } = new() { "All Models" };
        public IReadOnlyList<string> TypeFilters { get; } = new[] { "All", "Reserve", "Checker", "Incremental", "Backup" };

        public ICollectionView RecordsView { get; }

        public ICommand RefreshCommand { get; }
        public ICommand ClearFiltersCommand { get; }
        public ICommand OpenDestinationCommand { get; }
        public ICommand OpenRawFileCommand { get; }

        public HistoryViewModel(string recordsFilePath, IEnumerable<ModelEntry> knownModels)
        {
            _recordsFilePath = recordsFilePath;
            _knownModels = knownModels.ToList();

            RecordsView = CollectionViewSource.GetDefaultView(Records);
            RecordsView.Filter = FilterRecord;

            RefreshCommand = new RelayCommand(_ => LoadRecords());
            ClearFiltersCommand = new RelayCommand(_ =>
            {
                SearchText = string.Empty;
                SelectedTypeFilter = "All";
                SelectedModelFilter = "All Models";
            });
            OpenDestinationCommand = new RelayCommand(_ => OpenDestination(), _ => SelectedRecord != null && Directory.Exists(SelectedRecord.DestinationPath));
            OpenRawFileCommand = new RelayCommand(_ => OpenRawFile());

            LoadRecords();
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                if (SetField(ref _searchText, value))
                    RefreshFilter();
            }
        }

        public string SelectedTypeFilter
        {
            get => _selectedTypeFilter;
            set
            {
                if (SetField(ref _selectedTypeFilter, value))
                    RefreshFilter();
            }
        }

        public string SelectedModelFilter
        {
            get => _selectedModelFilter;
            set
            {
                if (SetField(ref _selectedModelFilter, value))
                    RefreshFilter();
            }
        }

        public ReplicationRecordItem? SelectedRecord
        {
            get => _selectedRecord;
            set => SetField(ref _selectedRecord, value);
        }

        public string SummaryLine
        {
            get => _summaryLine;
            private set => SetField(ref _summaryLine, value);
        }

        public string TotalRunsText { get => _totalRunsText; private set => SetField(ref _totalRunsText, value); }
        public string TodayRunsText { get => _todayRunsText; private set => SetField(ref _todayRunsText, value); }
        public string IncrementalShareText { get => _incrementalShareText; private set => SetField(ref _incrementalShareText, value); }
        public string BreakdownSubText { get => _breakdownSubText; private set => SetField(ref _breakdownSubText, value); }
        public string AvgDurationText { get => _avgDurationText; private set => SetField(ref _avgDurationText, value); }
        public string TotalDurationText { get => _totalDurationText; private set => SetField(ref _totalDurationText, value); }
        public string TopModelText { get => _topModelText; private set => SetField(ref _topModelText, value); }
        public string TopModelCountText { get => _topModelCountText; private set => SetField(ref _topModelCountText, value); }
        public string CoverageText { get => _coverageText; private set => SetField(ref _coverageText, value); }
        public string LatestTimestampText { get => _latestTimestampText; private set => SetField(ref _latestTimestampText, value); }

        private void LoadRecords()
        {
            var parsed = BackupService.ParseRecords(_recordsFilePath, _knownModels);
            Records.Clear();
            foreach (var r in parsed)
                Records.Add(r);

            string currentModel = SelectedModelFilter;
            ModelFilters.Clear();
            ModelFilters.Add("All Models");
            foreach (var name in parsed.Select(r => r.ModelName)
                                       .Where(n => !string.IsNullOrWhiteSpace(n))
                                       .Distinct(StringComparer.OrdinalIgnoreCase)
                                       .OrderBy(n => n))
            {
                ModelFilters.Add(name);
            }
            SelectedModelFilter = ModelFilters.Contains(currentModel) ? currentModel : "All Models";

            if (Records.Count > 0 && SelectedRecord == null)
                SelectedRecord = Records[0];

            RefreshFilter();
        }

        private void RefreshFilter()
        {
            RecordsView.Refresh();
            var filtered = RecordsView.Cast<ReplicationRecordItem>().ToList();
            SummaryLine = $"Showing {filtered.Count} of {Records.Count} replication event(s)";
            UpdateAnalytics(filtered);
        }

        private void UpdateAnalytics(IReadOnlyList<ReplicationRecordItem> items)
        {
            if (items.Count == 0)
            {
                TotalRunsText = "0";
                TodayRunsText = "Today: 0";
                IncrementalShareText = "0% Incr";
                BreakdownSubText = "0 Res • 0 Chk • 0 Incr";
                AvgDurationText = "—";
                TotalDurationText = "Total: —";
                TopModelText = "—";
                TopModelCountText = "0 runs";
                CoverageText = $"0 / {_knownModels.Count} models";
                LatestTimestampText = "Last: —";
                return;
            }

            var today = DateTime.Today;
            int todayCount = items.Count(i => i.Timestamp != DateTime.MinValue && i.Timestamp.Date == today);
            TotalRunsText = items.Count.ToString();
            TodayRunsText = $"Today: {todayCount}";

            int reserveCount = items.Count(i => string.Equals(i.RecordType, "Reserve", StringComparison.OrdinalIgnoreCase));
            int checkerCount = items.Count(i => string.Equals(i.RecordType, "Checker", StringComparison.OrdinalIgnoreCase));
            int incrCount    = items.Count(i => string.Equals(i.RecordType, "Incremental", StringComparison.OrdinalIgnoreCase));
            int incrPct      = (int)Math.Round(incrCount * 100.0 / items.Count);

            IncrementalShareText = $"{incrPct}% Incr";
            BreakdownSubText     = $"{reserveCount} Res • {checkerCount} Chk • {incrCount} Incr";

            var parsedDurations = items
                .Select(i => TryParseDurationSeconds(i.DurationText))
                .Where(d => d.HasValue)
                .Select(d => d!.Value)
                .ToList();

            if (parsedDurations.Count > 0)
            {
                double totalSec = parsedDurations.Sum();
                double avgSec   = totalSec / parsedDurations.Count;
                AvgDurationText   = FormatSecondsCompact(avgSec);
                TotalDurationText = $"Total: {FormatSecondsCompact(totalSec)}";
            }
            else
            {
                AvgDurationText   = "—";
                TotalDurationText = "Total: —";
            }

            var topGroup = items
                .Where(i => !string.IsNullOrWhiteSpace(i.ModelName))
                .GroupBy(i => i.ModelName, StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(g => g.Count())
                .FirstOrDefault();

            if (topGroup != null)
            {
                TopModelText      = topGroup.Key;
                TopModelCountText = $"{topGroup.Count()} run(s)";
            }
            else
            {
                TopModelText      = "—";
                TopModelCountText = "0 runs";
            }

            int distinctModels = items
                .Where(i => !string.IsNullOrWhiteSpace(i.ModelName))
                .Select(i => i.ModelName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();

            CoverageText = _knownModels.Count > 0
                ? $"{distinctModels} / {_knownModels.Count} models"
                : $"{distinctModels} model(s)";

            var latest = items
                .Where(i => i.Timestamp != DateTime.MinValue)
                .OrderByDescending(i => i.Timestamp)
                .FirstOrDefault();

            LatestTimestampText = latest != null
                ? $"Last: {latest.Timestamp:MM-dd HH:mm}"
                : "Last: —";
        }

        private static double? TryParseDurationSeconds(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text == "—") return null;

            double total = 0;
            bool matched = false;

            var minMatch = Regex.Match(text, @"(\d+(?:\.\d+)?)\s*min", RegexOptions.IgnoreCase);
            if (minMatch.Success && double.TryParse(minMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double mins))
            {
                total += mins * 60.0;
                matched = true;
            }

            var secMatch = Regex.Match(text, @"(\d+(?:\.\d+)?)\s*sec", RegexOptions.IgnoreCase);
            if (secMatch.Success && double.TryParse(secMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double secs))
            {
                total += secs;
                matched = true;
            }

            return matched ? total : null;
        }

        private static string FormatSecondsCompact(double seconds)
        {
            if (seconds >= 60.0)
            {
                int mins = (int)(seconds / 60.0);
                double rem = seconds % 60.0;
                return $"{mins}m {rem:0.0}s";
            }
            return $"{seconds:0.0} sec";
        }

        private bool FilterRecord(object obj)
        {
            if (obj is not ReplicationRecordItem item) return false;

            if (!string.Equals(SelectedTypeFilter, "All", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(item.RecordType, SelectedTypeFilter, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!string.Equals(SelectedModelFilter, "All Models", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(item.ModelName, SelectedModelFilter, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string q = SearchText.Trim();
                return item.ModelName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || item.DestinationPath.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || item.SummaryText.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || item.UserName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || item.TimestampDisplay.Contains(q, StringComparison.OrdinalIgnoreCase);
            }

            return true;
        }

        private void OpenDestination()
        {
            if (SelectedRecord == null || !Directory.Exists(SelectedRecord.DestinationPath)) return;
            try
            {
                Process.Start(new ProcessStartInfo { FileName = SelectedRecord.DestinationPath, UseShellExecute = true });
            }
            catch { }
        }

        private void OpenRawFile()
        {
            try
            {
                if (!File.Exists(_recordsFilePath))
                    File.WriteAllText(_recordsFilePath, string.Empty);
                Process.Start(new ProcessStartInfo { FileName = _recordsFilePath, UseShellExecute = true });
            }
            catch { }
        }
    }
}
