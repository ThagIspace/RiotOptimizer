using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace ValorantResFix
{
    internal static class UiSettings
    {
        internal sealed class Choice
        {
            public int Value { get; set; }
            public string Label { get; set; }
        }

        internal static int? Selected(ComboBox box)
        {
            return (box.SelectedItem as Choice)?.Value;
        }

        internal static void SetQuality(ComboBox box, int max, int? value)
        {
            string[] labels = max == 5
                ? new[] { Loc.T("Thấp", "Low"), Loc.T("Trung bình", "Medium"), Loc.T("Cao", "High"), "Ultra", Loc.T("Nâng cao", "Advanced"), Loc.T("Nâng cao", "Advanced") }
                : new[] { Loc.T("Rất thấp", "Very low"), Loc.T("Thấp", "Low"), Loc.T("Trung bình", "Medium"), Loc.T("Cao", "High"), Loc.T("Rất cao", "Very high") };
            var items = Enumerable.Range(0, max + 1)
                .Select(i => new Choice { Value = i, Label = i + " — " + labels[i] }).ToList();
            if (value.HasValue && (value.Value < 0 || value.Value > max))
                items.Insert(0, new Choice { Value = value.Value, Label = value.Value + " — " + Loc.T("Ngoài phạm vi", "Out of range") });
            box.DisplayMemberPath = "Label";
            box.SelectedValuePath = "Value";
            box.ItemsSource = items;
            box.SelectedValue = value.HasValue ? (object)value.Value : null;
        }

        internal static bool ConfirmDiscard(bool dirty)
        {
            return !dirty || MessageBox.Show(
                Loc.T("Bỏ các thay đổi chưa lưu?", "Discard unsaved changes?"),
                Loc.T("Xác nhận", "Confirm"), MessageBoxButton.YesNo, MessageBoxImage.Warning,
                MessageBoxResult.No) == MessageBoxResult.Yes;
        }

        internal static void TrackStatus(Page page, Action refresh)
        {
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            timer.Tick += (sender, args) => refresh();
            page.Loaded += (sender, args) => { refresh(); timer.Start(); };
            page.Unloaded += (sender, args) => timer.Stop();
        }

        internal static void RefreshStatus(IEnumerable<string> paths, Func<string, string> backupPath,
            bool running, TextBlock game, TextBlock backup, TextBlock locked)
        {
            var list = paths.ToList();
            int backups = list.Count(p => File.Exists(backupPath(p)));
            int readOnly = 0, readable = 0;
            foreach (var path in list)
            {
                try
                {
                    var attrs = File.GetAttributes(path);
                    readable++;
                    if ((attrs & FileAttributes.ReadOnly) != 0) readOnly++;
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            game.Text = running ? Loc.T("Game đang chạy", "Game running") : Loc.T("Không phát hiện game", "Game not detected");
            game.Foreground = running ? Brushes.LightSalmon : Brushes.LightGreen;
            backup.Text = Loc.T("Sao lưu: ", "Backups: ") + backups + "/" + list.Count;
            locked.Text = "Read-Only: " + readOnly + "/" + readable;
            if (readable != list.Count)
                locked.Text += Loc.T(" (thiếu/không đọc được file)", " (missing/inaccessible)");
        }
    }
}
