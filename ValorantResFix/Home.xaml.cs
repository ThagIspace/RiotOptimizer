using IniParser;
using IniParser.Model;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ValorantResFix
{
    /// <summary>
    /// Interaction logic for Home.xaml
    /// </summary>
    public partial class Home : Page
    {
        internal const string ConfigName = "GameUserSettings.ini";
        internal const string BackupKind = "valorant";

        private readonly List<string> _fnames;
        private readonly FileIniDataParser parser = new FileIniDataParser();

        private bool _updating = true;
        private bool _ready;
        private static readonly string[] QualityKeys = {
            "sg.ViewDistanceQuality", "sg.AntiAliasingQuality", "sg.ShadowQuality", "sg.PostProcessQuality",
            "sg.TextureQuality", "sg.EffectsQuality", "sg.FoliageQuality", "sg.ShadingQuality",
            "sg.GlobalIlluminationQuality", "sg.ReflectionQuality"
        };
        private readonly int?[] _initialValues = new int?[QualityKeys.Length];
        private readonly int[] _availableCounts = new int[QualityKeys.Length];
        private readonly string[] _observedValues = new string[QualityKeys.Length];
        private string _resultVi = "", _resultEn = "";
        private bool _mixedSettings;
        private int _readCount;
        private ComboBox[] QualityBoxes => new[] { ViewDistanceQBox, AntiAliasisBox, ShadowQBox, PostProcessBox, TextureQBox, EffectQBox, FoliageQBox, ShadingQBox, GIQualityBox, ReflectionQBox };

        private static string GetBackupPath(string path)
        {
            return ConfigFiles.BackupPath(path, BackupKind);
        }

        public Home(List<string> fl)
        {
            InitializeComponent();

            _fnames = fl.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            Loc.OnLanguageChanged += ApplyLocalization;
            ApplyLocalization();

            StartUP();
            UiSettings.TrackStatus(this, RefreshStatus);
        }

        private void ApplyLocalization()
        {
            if (Loc.IsVi)
            {
                TotalAccountsLbl.Text = "File cấu hình:";
                SaveBtn.Content = "Lưu thay đổi";
                SaveBtn.ToolTip = "Chỉ ghi thông số đã thay đổi và có sẵn trong file";
                ApplyLowBtn.Content = "Đặt mức 0 (thử nghiệm)";
                ApplyLowBtn.ToolTip = "Đặt các nhóm có sẵn về 0; chưa xác minh hiệu quả trong game";
                ResDefBtnText.Text = "Khôi phục bản sao lưu";
                BrowseBtn.Content = "Chọn file...";
                resDefBtn.ToolTip = "Khôi phục các file có bản sao lưu và mở khóa file";
                ValScaleHintTxt.Text = "Thử nghiệm: mức 0–3, chỉ ghi khóa có sẵn. Khóa thiếu hoặc không hợp lệ được bỏ qua. Game có thể bỏ qua các mức này.";
            }
            else
            {
                TotalAccountsLbl.Text = "Config files:";
                SaveBtn.Content = "Save Changes";
                SaveBtn.ToolTip = "Write changed existing settings only";
                ApplyLowBtn.Content = "Set level 0 (experimental)";
                ApplyLowBtn.ToolTip = "Set existing groups to 0; in-game effects are unverified";
                ResDefBtnText.Text = "Restore Backup";
                BrowseBtn.Content = "Browse...";
                resDefBtn.ToolTip = "Restore and unlock configs with backups";
                ValScaleHintTxt.Text = "Experimental: levels 0–3, existing keys only. Missing or invalid keys are skipped. The game may ignore these levels.";
            }
            ReloadBtn.Content = Loc.T("Tải lại cấu hình", "Reload config");
            FilesExpander.Header = Loc.T("Danh sách file cấu hình", "Listed config files");
            ResolutionLbl.Text = Loc.T("Resolution Quality: đã tắt vì có thể không còn tác dụng. Hãy chỉnh độ phân giải trong game.", "Resolution Quality: disabled because it may no longer work. Use the in-game resolution setting.");
            ViewDistanceLbl.Text = Loc.T("Khoảng cách hiển thị", "View distance");
            AntiAliasingLbl.Text = Loc.T("Khử răng cưa", "Anti-aliasing");
            ShadowLbl.Text = Loc.T("Đổ bóng", "Shadows");
            PostProcessLbl.Text = Loc.T("Hậu kỳ", "Post-processing");
            TextureLbl.Text = Loc.T("Chất lượng kết cấu", "Textures");
            EffectLbl.Text = Loc.T("Hiệu ứng", "Effects");
            FoliageLbl.Text = Loc.T("Thảm thực vật", "Foliage");
            ShadingLbl.Text = Loc.T("Đổ màu", "Shading");
            GILbl.Text = Loc.T("Chiếu sáng toàn cục", "Global illumination");
            ReflectionLbl.Text = Loc.T("Phản chiếu", "Reflections");
            bool wasUpdating = _updating;
            _updating = true;
            for (int i = 0; i < QualityKeys.Length; i++)
                SetQualityBox(i, UiSettings.Selected(QualityBoxes[i]));
            _updating = wasUpdating;
            RefreshStatus();
        }

        private bool HasChanges => _ready && PendingChanges().Count > 0;

        private Dictionary<string, int> PendingChanges()
        {
            var changes = new Dictionary<string, int>();
            for (int i = 0; i < QualityKeys.Length; i++)
            {
                int? value = UiSettings.Selected(QualityBoxes[i]);
                if (_availableCounts[i] > 0 && value.HasValue && value.Value >= 0 &&
                    value.Value <= 3 && value != _initialValues[i])
                    changes.Add(QualityKeys[i], value.Value);
            }
            return changes;
        }

        private void SetQualityBox(int index, int? selected)
        {
            var box = QualityBoxes[index];
            var choices = new List<UiSettings.Choice>
            {
                new UiSettings.Choice { Value = -1, Label = _availableCounts[index] == 0
                    ? Loc.T("Không có", "Unavailable")
                    : Loc.T("Giữ nguyên", "Keep unchanged") }
            };
            string[] labels = { Loc.T("Thấp", "Low"), Loc.T("Trung bình", "Medium"), Loc.T("Cao", "High"), "Ultra" };
            for (int value = 0; value <= 3; value++)
                choices.Add(new UiSettings.Choice { Value = value, Label = value + " — " + labels[value] });
            box.DisplayMemberPath = "Label";
            box.SelectedValuePath = "Value";
            box.ItemsSource = choices;
            box.SelectedValue = selected.HasValue && selected.Value >= 0 && selected.Value <= 3
                ? selected.Value : -1;
            box.IsEnabled = _availableCounts[index] > 0;
            box.ToolTip = QualityKeys[index] + ": " + _availableCounts[index] + "/" + _fnames.Count +
                Loc.T(" file có giá trị đọc được. Giá trị: ", " files have a readable value. Values: ") +
                (_observedValues[index] ?? "—") + Loc.T(". Chưa xác minh trong game.", ". Not verified in-game.");
        }

        private void SettingsChanged(object sender, RoutedEventArgs e)
        {
            if (!_updating && _ready) UpdateDirty();
        }

        private void UpdateDirty()
        {
            DirtyStatusTxt.Text = HasChanges ? Loc.T("Chưa lưu", "Unsaved") : "";
            SaveBtn.IsEnabled = HasChanges;
            ApplyLowBtn.IsEnabled = _ready && _availableCounts.Any(count => count > 0);
            ConfigWarningTxt.Text = Loc.T("Không tìm thấy nhóm đồ họa có thể chỉnh trong danh sách file.", "No editable scalability groups found in the listed files.");
            ConfigWarningTxt.Visibility = _ready && !_availableCounts.Any(count => count > 0)
                ? Visibility.Visible : Visibility.Collapsed;
        }

        private void RefreshStatus()
        {
            if (_fnames == null) return;
            UiSettings.RefreshStatus(_fnames, GetBackupPath, IsValorantRunning(), GameStatusTxt, BackupStatusTxt, LockStatusTxt);
            TotalFileTxt.Text = _readCount + "/" + _fnames.Count;
            resDefBtn.IsEnabled = _fnames.Any(p => File.Exists(GetBackupPath(p))) || HasLegacyBackup();
            ResultTxt.Text = Loc.T(_resultVi, _resultEn);
            SourceTxt.Text = !_ready ? Loc.T("Không đọc được cấu hình.", "No readable config.") :
                (_mixedSettings ? Loc.T("Các file khác nhau: Giữ nguyên = không ghi đè.", "Configs differ: Keep unchanged preserves existing values.") :
                Loc.T("Giá trị đọc từ file; chưa xác nhận trong game.", "Values read from files; not confirmed in-game."));
            UpdateDirty();
        }

        private void SetResult(string vi, string en)
        {
            _resultVi = vi;
            _resultEn = en;
            RefreshStatus();
        }

        private void ReloadBtn_Click(object sender, RoutedEventArgs e)
        {
            if (UiSettings.ConfirmDiscard(HasChanges)) StartUP();
        }

        private bool ConfirmTargets()
        {
            return _fnames.Count <= 1 || MessageBox.Show(
                Loc.T("Ghi các thông số đã chọn vào các file có khóa tương ứng trong danh sách (", "Write selected settings to files containing the corresponding keys (") + _fnames.Count +
                Loc.T(" file)?", " files)?"),
                Loc.T("Xác nhận phạm vi", "Confirm targets"), MessageBoxButton.YesNo, MessageBoxImage.Warning,
                MessageBoxResult.No) == MessageBoxResult.Yes;
        }

        private static int? ReadQuality(IniData data, string key)
        {
            if (!data.Sections.ContainsSection("ScalabilityGroups")) return null;
            var section = data["ScalabilityGroups"];
            if (!section.ContainsKey(key)) return null;
            int value;
            return int.TryParse(section[key], System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out value) ? (int?)value : null;
        }

        private bool IsValorantRunning()
        {
            try
            {
                foreach (var name in new[] { "VALORANT-Win64-Shipping", "VALORANT" })
                {
                    var processes = Process.GetProcessesByName(name);
                    bool found = processes.Length > 0;
                    foreach (var process in processes) process.Dispose();
                    if (found) return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        private void StartUP()
        {
            _updating = true;
            _ready = false;
            _resultVi = _resultEn = "";
            _mixedSettings = false;
            var failedFiles = new List<string>();
            var loaded = new List<IniData>();
            foreach (var path in _fnames)
            {
                try { loaded.Add(parser.ReadFile(path)); }
                catch (Exception ex) { failedFiles.Add(path + ": " + ex.Message); }
            }

            _readCount = loaded.Count;
            FilesList.ItemsSource = _fnames.ToArray();
            _ready = loaded.Count > 0;
            SettingsPanel.IsEnabled = _ready;
            for (int i = 0; i < QualityKeys.Length; i++)
            {
                var values = loaded.Select(data => ReadQuality(data, QualityKeys[i])).ToList();
                var present = values.Where(value => value.HasValue).Select(value => value.Value).ToList();
                _availableCounts[i] = present.Count;
                _observedValues[i] = present.Count == 0 ? "—" : string.Join(", ", present.Distinct().OrderBy(value => value));
                _initialValues[i] = present.Count > 0 && present.Distinct().Count() == 1 &&
                    present[0] >= 0 && present[0] <= 3 ? (int?)present[0] : null;
                if (values.Distinct().Count() > 1) _mixedSettings = true;
                SetQualityBox(i, _initialValues[i]);
            }

            _updating = false;
            RefreshStatus();
            if (failedFiles.Count > 0)
                MessageBox.Show(
                    Loc.T("Chưa đọc được các file sau. Bạn vẫn có thể khôi phục file có bản sao lưu:\n",
                          "The following files could not be read. You can still restore files with a backup:\n") + string.Join("\n", failedFiles),
                    Loc.T("Cảnh báo", "Warning"));
        }

        private bool ConfirmGameClosed()
        {
            if (!IsValorantRunning()) return true;
            MessageBox.Show(
                Loc.T("Hãy đóng VALORANT trước khi lưu để tránh game ghi đè cấu hình.", "Close VALORANT before saving to avoid configuration overwrites."),
                Loc.T("VALORANT đang chạy", "VALORANT running"), MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            var changes = PendingChanges();
            if (changes.Count == 0 || !ConfirmGameClosed() || !ConfirmTargets()) return;
            SaveChanges(changes);
        }

        private void ApplyLowBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!UiSettings.ConfirmDiscard(HasChanges) || !ConfirmGameClosed()) return;
            var changes = QualityKeys.Where((key, i) => _availableCounts[i] > 0)
                .ToDictionary(key => key, key => 0);
            if (changes.Count == 0) return;
            if (MessageBox.Show(
                Loc.T("Đặt các nhóm có sẵn về 0? Đây chỉ là thử nghiệm; game có thể không áp dụng và FPS có thể không đổi. Resolution Quality sẽ không bị chỉnh.",
                      "Set existing groups to 0? This is experimental; the game may ignore them and FPS may not change. Resolution Quality will not be modified."),
                Loc.T("Xác nhận", "Confirm"), MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes ||
                !ConfirmTargets()) return;
            SaveChanges(changes);
        }

        private void resDefBtn_Click(object sender, RoutedEventArgs e)
        {
            if (IsValorantRunning())
            {
                var answer = MessageBox.Show(
                    Loc.T("VALORANT hiện đang chạy!\n\nVui lòng đóng VALORANT trước khi khôi phục thiết lập.\n\nBạn có muốn tiếp tục không?",
                          "VALORANT is currently running!\n\nPlease close VALORANT before restoring settings.\n\nDo you want to restore anyway?"),
                    Loc.T("Cảnh báo: VALORANT đang chạy", "VALORANT Running"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (answer != MessageBoxResult.Yes) return;
            }

            var missing = new List<string>();
            var available = new List<string>();
            foreach (string path in _fnames)
            {
                (File.Exists(GetBackupPath(path)) ? available : missing).Add(path);
            }
            if (available.Count == 0)
            {
                string warningText = Loc.T("Không có bản sao lưu cho các file đã chọn.", "No backups exist for the selected files.");
                if (HasLegacyBackup())
                    warningText += "\n\n" + LegacyBackupNotice();
                MessageBox.Show(warningText, Loc.T("Lỗi", "Error"));
                return;
            }
            string warning = Loc.T(
                "Khôi phục sẽ ghi đè toàn bộ file cấu hình bằng bản sao lưu. Các thay đổi khác trong game sau khi sao lưu sẽ bị mất.",
                "Restoring replaces the entire configuration file with its backup. Other in-game changes made after the backup will be lost.");
            warning += Loc.T("\n\nCác file sẽ được khôi phục:\n", "\n\nFiles to restore:\n") + string.Join("\n", available);
            if (missing.Count > 0)
                warning += Loc.T("\n\nCác file không có bản sao lưu sẽ được bỏ qua:\n", "\n\nFiles without backups will be skipped:\n") + string.Join("\n", missing);
            if (MessageBox.Show(warning, Loc.T("Xác nhận khôi phục", "Confirm restore"), MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            var errors = new List<string>();
            int restored = 0;
            foreach (string path in available)
            {
                try
                {
                    ConfigFiles.Restore(path, GetBackupPath(path));
                    restored++;
                }
                catch (Exception ex)
                {
                    errors.Add(path + ": " + ex.Message);
                }
            }
            StartUP();
            string result = Loc.T("Đã khôi phục: ", "Restored: ") + restored + "/" + available.Count;
            if (missing.Count > 0) result += Loc.T("\nKhông có bản sao lưu: ", "\nMissing backups: ") + missing.Count;
            if (errors.Count > 0) result += Loc.T("\nLỗi:\n", "\nErrors:\n") + string.Join("\n", errors);
            if (errors.Count > 0 || missing.Count > 0)
                MessageBox.Show(result, Loc.T("Kết quả khôi phục", "Restore result"));
            SetResult("Đã khôi phục: " + restored + "/" + available.Count,
                      "Restored: " + restored + "/" + available.Count);
        }

        private void BrowseBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string path = ConfigFiles.Browse(ConfigName, BackupKind);
                if (path == null || !UiSettings.ConfirmDiscard(HasChanges)) return;
                if (!_fnames.Contains(path, StringComparer.OrdinalIgnoreCase))
                    _fnames.Add(path);
                StartUP();
            }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.T("Lỗi khi mở file: ", "Error opening file: ") + ex.Message, Loc.T("Lỗi", "Error"));
            }
        }

        private static bool HasLegacyBackup()
        {
            return File.Exists("Backup.dat") ||
                   File.Exists(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Backup.dat"));
        }

        private static string LegacyBackupNotice()
        {
            return Loc.T(
                "Đã tìm thấy Backup.dat của bản cũ. Nếu đã tối ưu bằng bản cũ, hãy dùng bản cũ để khôi phục trên đúng cấu hình trước khi lưu bằng bản này. Bản này sẽ sao lưu nội dung hiện có của từng file.",
                "A legacy Backup.dat was found. If you applied settings with the old version, use that version to restore the matching config before saving here. This version backs up each file's current contents.");
        }

        private void SaveChanges(Dictionary<string, int> changes)
        {
            if (HasLegacyBackup() && _fnames.Any(path => File.Exists(path) && !File.Exists(GetBackupPath(path))))
            {
                if (MessageBox.Show(LegacyBackupNotice(), Loc.T("Tiếp tục lưu?", "Continue saving?"),
                    MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
                    return;
            }

            int written = 0, verified = 0, skipped = 0, skippedKeys = 0;
            var errors = new List<string>();
            foreach (string path in _fnames)
            {
                try
                {
                    var data = parser.ReadFile(path);
                    var applicable = changes.Where(pair => ReadQuality(data, pair.Key).HasValue).ToList();
                    skippedKeys += changes.Count - applicable.Count;
                    if (applicable.Count == 0)
                    {
                        skipped++;
                        continue;
                    }
                    if (applicable.Any(pair => ReadQuality(data, pair.Key) != pair.Value))
                    {
                        foreach (var pair in applicable)
                            data["ScalabilityGroups"][pair.Key] = pair.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        ConfigFiles.Save(path, GetBackupPath(path), temp => parser.WriteFile(temp, data));
                        written++;
                    }

                    var readBack = parser.ReadFile(path);
                    if (applicable.Any(pair => ReadQuality(readBack, pair.Key) != pair.Value))
                        throw new IOException(Loc.T("Giá trị đọc lại không khớp.", "Read-back values do not match."));
                    verified++;
                }
                catch (Exception ex)
                {
                    errors.Add(path + ": " + ex.Message);
                }
            }

            StartUP();
            string vi = "Đã kiểm tra trên file: " + verified + "/" + _fnames.Count +
                " • Đã ghi: " + written + " • Bỏ qua file: " + skipped + " • Bỏ qua khóa: " + skippedKeys +
                " • Lỗi: " + errors.Count + ". Chưa xác nhận trong game.";
            string en = "Verified on disk: " + verified + "/" + _fnames.Count +
                " • Written: " + written + " • Files skipped: " + skipped + " • Keys skipped: " + skippedKeys +
                " • Errors: " + errors.Count + ". Not confirmed in-game.";
            if (written == 0 && verified > 0 && errors.Count == 0)
            {
                vi += " Các khóa có sẵn đã ở mức đã chọn.";
                en += " Existing keys were already at the selected levels.";
            }
            SetResult(vi, en);
            if (errors.Count > 0 || skippedKeys > 0)
                MessageBox.Show(Loc.T(vi, en) + (errors.Count > 0 ? "\n\n" + string.Join("\n", errors) : ""),
                    Loc.T("Kết quả lưu file", "File save result"), MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
