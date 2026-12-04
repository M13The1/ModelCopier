using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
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
            int visible = RecordsView.Cast<object>().Count();
            SummaryLine = $"Showing {visible} of {Records.Count} replication event(s)";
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
