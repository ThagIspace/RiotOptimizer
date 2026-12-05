using IniParser;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;

namespace ValorantResFix
{
    /// <summary>
    /// Interaction logic for LoLPage.xaml
    /// </summary>
    public partial class LoLPage : Page
    {
        private const string ConfigName = "game.cfg";
        private const string BackupKind = "lol";
        private string _cfgPath;
        private readonly FileIniDataParser _parser = new FileIniDataParser();

        private bool _updating = true;
        private bool _ready;
        private string _cleanSettings;
        private string _resultVi = "", _resultEn = "";
        private ComboBox[] QualityBoxes => new[] { ShadowQBox, CharacterQBox, EnvironmentQBox, EffectsQBox };
        private CheckBox[] EffectChecks => new[] { DisableGodraysCheck, HideEyeCandyCheck, DisableHUDAnimCheck, DisableFXAACheck, DisableEternalsCheck, DisableVSyncCheck };

        private static string GetBackupPath(string path)
        {
            return ConfigFiles.BackupPath(path, BackupKind);
        }

        public LoLPage()
        {
            InitializeComponent();

            // LoL game.cfg uses Windows ANSI encoding — must set parser encoding
            // to avoid corrupting non-ASCII characters when writing back the file
            _parser.Parser.Configuration.SkipInvalidLines = true;
            _parser.Parser.Configuration.AllowDuplicateKeys = true;
            _parser.Parser.Configuration.OverrideDuplicateKeys = true;

            Loc.OnLanguageChanged += ApplyLocalization;
            ApplyLocalization();

            StartUP();
            UiSettings.TrackStatus(this, RefreshStatus);
        }

        private void ApplyLocalization()
        {
            if (Loc.IsVi)
            {
                CfgPathHeader.Text = "Đường dẫn game.cfg:";
                BrowseLoLBtn.Content = "Chọn file...";
                DispModeLbl.Text = "Chế độ hiển thị";
                ShadowQLbl.Text = "Đổ bóng";
                CharQLbl.Text = "Chi tiết tướng";
                EnvQLbl.Text = "Chi tiết bản đồ";
                EffectsQLbl.Text = "Chi tiết hiệu ứng";

                ComboFullscreen.Content = "Toàn màn hình";
                ComboBorderless.Content = "Không viền";
                ComboWindowed.Content = "Cửa sổ";

                DisableGodraysCheck.Content = "Tắt tia nắng mặt trời";
                HideEyeCandyCheck.Content = "Tắt sinh vật cảnh trên sông";
                DisableHUDAnimCheck.Content = "Tắt chuyển động HUD";
                DisableFXAACheck.Content = "Tắt khử răng cưa";
                DisableEternalsCheck.Content = "Tắt thông báo Cột Mốc Thần Thoại";
                DisableVSyncCheck.Content = "Tắt V-Sync";

                SaveBtn.Content = "Lưu thay đổi";
                SaveBtn.ToolTip = "Lưu các thiết lập vào game.cfg";
                ApplyLowBtn.Content = "Tối ưu FPS (Low)";
                ApplyLowBtn.ToolTip = "Tự động tắt toàn bộ hiệu ứng nặng để đạt FPS tối đa";
                ResDefBtnLoLText.Text = "Khôi phục bản sao lưu";
                resDefBtn.ToolTip = "Khôi phục bản sao lưu game.cfg và mở khóa file";
            }
            else
            {
                CfgPathHeader.Text = "game.cfg path:";
                BrowseLoLBtn.Content = "Browse...";
                DispModeLbl.Text = "Display Mode";
                ShadowQLbl.Text = "Shadow Quality";
                CharQLbl.Text = "Character Quality";
                EnvQLbl.Text = "Environment Quality";
                EffectsQLbl.Text = "Effects Quality";

                ComboFullscreen.Content = "Fullscreen";
                ComboBorderless.Content = "Borderless";
                ComboWindowed.Content = "Windowed";

                DisableGodraysCheck.Content = "Disable sun godrays";
                HideEyeCandyCheck.Content = "Hide river & map eye candy";
                DisableHUDAnimCheck.Content = "Disable HUD animations";
                DisableFXAACheck.Content = "Disable anti-aliasing";
                DisableEternalsCheck.Content = "Disable Eternals milestones";
                DisableVSyncCheck.Content = "Disable V-Sync";

                SaveBtn.Content = "Save Changes";
                SaveBtn.ToolTip = "Save settings to game.cfg";
                ApplyLowBtn.Content = "Apply Low (FPS)";
                ApplyLowBtn.ToolTip = "Automatically disable heavy graphics for maximum FPS";
                ResDefBtnLoLText.Text = "Restore Backup";
                resDefBtn.ToolTip = "Restore and unlock game.cfg from its backup";
            }
            ReloadBtn.Content = Loc.T("Tải lại cấu hình", "Reload config");
            DisableGodraysCheck.ToolTip = "ShowGodray=0";
            HideEyeCandyCheck.ToolTip = "HideEyeCandy=1";
            DisableHUDAnimCheck.ToolTip = "EnableHUDAnimations=0";
            DisableFXAACheck.ToolTip = "EnableFXAA=0";
            DisableEternalsCheck.ToolTip = "EternalsMilestoneDisplayMode=0";
            DisableVSyncCheck.ToolTip = "WaitForVerticalSync=0";
            bool wasUpdating = _updating;
            _updating = true;
            foreach (var box in QualityBoxes)
                UiSettings.SetQuality(box, 4, UiSettings.Selected(box));
            _updating = wasUpdating;
            RefreshStatus();
        }

        private bool HasChanges => _ready && _cleanSettings != CurrentSettings();

        private string CurrentSettings()
        {
            return string.Join("|", QualityBoxes.Select(b => UiSettings.Selected(b)?.ToString() ?? "-"))
                + "|" + WindowModeCombo.SelectedValue
                + "|" + string.Join("|", EffectChecks.Select(c => c.IsChecked.ToString()));
        }

        private void SettingsChanged(object sender, RoutedEventArgs e)
        {
            if (!_updating && _ready) UpdateDirty();
        }

        private void UpdateDirty()
        {
            DirtyStatusTxt.Text = HasChanges ? Loc.T("Chưa lưu", "Unsaved") : "";
            bool valid = WindowModeCombo.SelectedIndex >= 0 && QualityBoxes.All(b =>
                UiSettings.Selected(b).HasValue && UiSettings.Selected(b).Value >= 0 && UiSettings.Selected(b).Value <= 4);
            SaveBtn.IsEnabled = _ready && valid;
            ConfigWarningTxt.Text = Loc.T("Có giá trị ngoài phạm vi. Hãy chọn lại trước khi lưu.", "Out-of-range settings. Select valid values before saving.");
            ConfigWarningTxt.Visibility = _ready && !valid ? Visibility.Visible : Visibility.Collapsed;
        }

        private void RefreshStatus()
        {
            var paths = string.IsNullOrEmpty(_cfgPath) ? new string[0] : new[] { _cfgPath };
            UiSettings.RefreshStatus(paths, GetBackupPath, IsLoLRunning(), GameStatusTxt, BackupStatusTxt, LockStatusTxt);
            resDefBtn.IsEnabled = paths.Any(p => File.Exists(GetBackupPath(p)));
            if (string.IsNullOrEmpty(_cfgPath))
                PathBox.Text = Loc.T("Không tự động tìm thấy game.cfg. Vui lòng bấm 'Chọn file...'", "Could not find game.cfg automatically. Please click 'Browse...'");
            ResultTxt.Text = Loc.T(_resultVi, _resultEn);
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
            if (!UiSettings.ConfirmDiscard(HasChanges)) return;
            if (string.IsNullOrEmpty(_cfgPath)) StartUP();
            else LoadConfig(_cfgPath);
        }

        public void StartUP()
        {
            string path = FindLoLConfigPath();
            if (path != null)
            {
                LoadConfig(path);
            }
            else
            {
                _cfgPath = null;
                _ready = false;
                _updating = false;
                SettingsPanel.IsEnabled = false;
                RefreshStatus();
                SaveBtn.IsEnabled = false;
                ApplyLowBtn.IsEnabled = false;
                resDefBtn.IsEnabled = false;
                PathBox.Text = Loc.T("Không tự động tìm thấy game.cfg. Vui lòng bấm 'Chọn file...'", "Could not find game.cfg automatically. Please click 'Browse...'");
            }
        }

        public static string FindLoLConfigPath()
        {
            // 1. Registry detection
            try
            {
                string[] regKeys = new string[]
                {
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                    @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
                };

                foreach (var rk in regKeys)
                {
                    using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(rk))
                    {
                        if (key != null)
                        {
                            foreach (var sub in key.GetSubKeyNames())
                            {
                                using (var subKey = key.OpenSubKey(sub))
                                {
                                    if (subKey != null)
                                    {
                                        string name = subKey.GetValue("DisplayName") as string;
                                        string path = subKey.GetValue("InstallLocation") as string;
                                        if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(path))
                                        {
                                            if (name.Contains("League of Legends") || name.Contains("Liên Minh Huyền Thoại"))
                                            {
                                                string cfg = System.IO.Path.Combine(path, "Config", "game.cfg");
                                                if (File.Exists(cfg)) return cfg;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch {}

            // 2. Scan common paths across all fixed drives
            try
            {
                foreach (var drive in DriveInfo.GetDrives())
                {
                    if (drive.IsReady && drive.DriveType == DriveType.Fixed)
                    {
                        string root = drive.RootDirectory.FullName;
                        string[] candidates = new string[]
                        {
                            System.IO.Path.Combine(root, "Games", "Riot Games", "League of Legends", "Config", "game.cfg"),
                            System.IO.Path.Combine(root, "Riot Games", "League of Legends", "Config", "game.cfg"),
                            System.IO.Path.Combine(root, "League of Legends", "Config", "game.cfg"),
                            System.IO.Path.Combine(root, "Program Files", "Riot Games", "League of Legends", "Config", "game.cfg"),
                            System.IO.Path.Combine(root, "Program Files (x86)", "Riot Games", "League of Legends", "Config", "game.cfg")
                        };

                        foreach (var cand in candidates)
                        {
                            if (File.Exists(cand)) return cand;
                        }
                    }
                }
            }
            catch {}

            return null;
        }

        private int ParseInt(string val, int defaultVal)
        {
            if (string.IsNullOrWhiteSpace(val)) return defaultVal;
            int comment = val.IndexOf(';');
            if (comment >= 0) val = val.Substring(0, comment);
            decimal res;
            if (decimal.TryParse(val, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out res))
            {
                return (int)res;
            }
            return defaultVal;
        }

        private bool LoadConfig(string path)
        {
            _updating = true;
            _ready = false;
            _resultVi = _resultEn = "";
            SettingsPanel.IsEnabled = false;
            foreach (var box in QualityBoxes) UiSettings.SetQuality(box, 4, null);
            WindowModeCombo.SelectedIndex = -1;
            foreach (var check in EffectChecks) check.IsChecked = false;
            _cfgPath = path;
            PathBox.Text = path;
            SaveBtn.IsEnabled = false;
            ApplyLowBtn.IsEnabled = false;
            if (!File.Exists(path) && File.Exists(GetBackupPath(path)))
            {
                _updating = false;
                SetResult("Thiếu file cấu hình. Có thể khôi phục từ backup.", "Config missing. Restore from backup is available.");
                return false;
            }

            try
            {
                var loadedData = _parser.ReadFile(path, Encoding.Default);

                // Performance
                var perf = loadedData["Performance"];
                int shadow = perf != null ? ParseInt(perf["ShadowQuality"], 0) : 0;
                int character = perf != null ? ParseInt(perf["CharacterQuality"], 1) : 1;
                int env = perf != null ? ParseInt(perf["EnvironmentQuality"], 1) : 1;
                int fx = perf != null ? ParseInt(perf["EffectsQuality"], 1) : 1;
                int fxaa = perf != null ? ParseInt(perf["EnableFXAA"], 0) : 0;
                int hudAnim = perf != null ? ParseInt(perf["EnableHUDAnimations"], 0) : 0;

                UiSettings.SetQuality(ShadowQBox, 4, shadow);
                UiSettings.SetQuality(CharacterQBox, 4, character);
                UiSettings.SetQuality(EnvironmentQBox, 4, env);
                UiSettings.SetQuality(EffectsQBox, 4, fx);

                DisableFXAACheck.IsChecked = (fxaa == 0);
                DisableHUDAnimCheck.IsChecked = (hudAnim == 0);

                // General
                var general = loadedData["General"];
                int winMode = general != null ? ParseInt(general["WindowMode"], 0) : 0;
                int vsync = general != null ? ParseInt(general["WaitForVerticalSync"], 0) : 0;
                int godray = general != null ? ParseInt(general["ShowGodray"], 0) : 0;
                int eyecandy = general != null ? ParseInt(general["HideEyeCandy"], 1) : 1;

                // Select WindowMode in ComboBox
                if (winMode == 0) WindowModeCombo.SelectedIndex = 0; // Fullscreen
                else if (winMode == 2) WindowModeCombo.SelectedIndex = 1; // Borderless
                else if (winMode == 1) WindowModeCombo.SelectedIndex = 2; // Windowed
                else WindowModeCombo.SelectedIndex = -1;

                DisableGodraysCheck.IsChecked = (godray == 0);
                HideEyeCandyCheck.IsChecked = (eyecandy == 1);
                DisableVSyncCheck.IsChecked = (vsync == 0);

                // HUD
                var hud = loadedData["HUD"];
                int eternals = hud != null ? ParseInt(hud["EternalsMilestoneDisplayMode"], 0) : 0;
                DisableEternalsCheck.IsChecked = (eternals == 0);
                _ready = true;
                SettingsPanel.IsEnabled = true;
                ApplyLowBtn.IsEnabled = true;
                _cleanSettings = CurrentSettings();
                _updating = false;
                RefreshStatus();
                return true;
            }
            catch (Exception ex)
            {
                _updating = false;
                RefreshStatus();
                MessageBox.Show(
                    Loc.T("Không thể đọc file game.cfg: ", "Unable to read game.cfg: ") + ex.Message + "\n\n" +
                    Loc.T("Bạn có thể khôi phục file nếu có bản sao lưu.", "You can restore the file if a backup exists."),
                    Loc.T("Lỗi", "Error"));
                return false;
            }
        }

        private bool IsLoLRunning()
        {
            try
            {
                var processes = Process.GetProcesses();
                try
                {
                    foreach (var proc in processes)
                    {
                        try
                        {
                            string name = proc.ProcessName;
                            if (string.Equals(name, "League of Legends", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(name, "LeagueClient", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(name, "LeagueClientUx", StringComparison.OrdinalIgnoreCase))
                                return true;
                        }
                        catch { }
                    }
                    return false;
                }
                finally
                {
                    foreach (var proc in processes) proc.Dispose();
                }
            }
            catch { return false; }
        }

        private void SaveBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_cfgPath) || !File.Exists(_cfgPath))
            {
                MessageBox.Show(
                    Loc.T("Không tìm thấy file game.cfg. Vui lòng bấm 'Chọn file...' để chỉ định đường dẫn.",
                          "game.cfg not found. Please click 'Browse...' to select your file."),
                    Loc.T("Lỗi", "Error"));
                return;
            }

            if (IsLoLRunning())
            {
                var ans = MessageBox.Show(
                    Loc.T("Liên Minh Huyền Thoại hiện đang chạy!\n\nVui lòng đóng game trước khi lưu để tránh bị game ghi đè mất cấu hình khi thoát.\n\nBạn có muốn tiếp tục lưu không?",
                          "League of Legends is currently running!\n\nPlease close the game before saving, otherwise LoL will overwrite your changes.\n\nDo you want to save anyway?"),
                    Loc.T("Cảnh báo: LMHT đang chạy", "LoL is Running"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (ans != MessageBoxResult.Yes) return;
            }

            try
            {
                int shadow = UiSettings.Selected(ShadowQBox).Value;
                int character = UiSettings.Selected(CharacterQBox).Value;
                int env = UiSettings.Selected(EnvironmentQBox).Value;
                int fx = UiSettings.Selected(EffectsQBox).Value;

                if (shadow < 0 || shadow > 4 || character < 0 || character > 4 || env < 0 || env > 4 || fx < 0 || fx > 4)
                {
                    MessageBox.Show(
                        Loc.T("Các giá trị đồ họa phải nằm trong khoảng từ 0 đến 4.", "Quality values must be between 0 and 4."),
                        Loc.T("Lỗi", "Error"));
                    return;
                }

                // WindowMode
                int winMode = int.Parse((string)WindowModeCombo.SelectedValue);

                SaveLoLConfig(
                    shadow, character, env, fx,
                    winMode,
                    DisableGodraysCheck.IsChecked == true,
                    HideEyeCandyCheck.IsChecked == true,
                    DisableHUDAnimCheck.IsChecked == true,
                    DisableFXAACheck.IsChecked == true,
                    DisableEternalsCheck.IsChecked == true,
                    DisableVSyncCheck.IsChecked == true);

                if (LoadConfig(_cfgPath))
                    SetResult("Đã lưu cấu hình.", "Settings saved.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    Loc.T("Dữ liệu nhập không hợp lệ hoặc lỗi lưu: ", "Invalid input or error saving: ") + ex.Message,
                    Loc.T("Lỗi", "Error"));
            }
        }

        private void ApplyLowBtn_Click(object sender, RoutedEventArgs e)
        {
            if (!UiSettings.ConfirmDiscard(HasChanges)) return;
            if (string.IsNullOrEmpty(_cfgPath) || !File.Exists(_cfgPath))
            {
                MessageBox.Show(
                    Loc.T("Không tìm thấy file game.cfg. Vui lòng bấm 'Chọn file...' để chỉ định đường dẫn.",
                          "game.cfg not found. Please click 'Browse...' to select your file."),
                    Loc.T("Lỗi", "Error"));
                return;
            }

            if (IsLoLRunning())
            {
                var ans = MessageBox.Show(
                    Loc.T("Liên Minh Huyền Thoại hiện đang chạy!\n\nVui lòng đóng game trước khi áp dụng cấu hình.\n\nBạn có muốn tiếp tục không?",
                          "League of Legends is currently running!\n\nPlease close the game before applying changes.\n\nDo you want to apply anyway?"),
                    Loc.T("Cảnh báo: LMHT đang chạy", "LoL is Running"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (ans != MessageBoxResult.Yes) return;
            }

            try
            {
                // Maximum FPS preset for LoL
                SaveLoLConfig(
                    shadow: 0,
                    character: 0,
                    env: 0,
                    fx: 0,
                    winMode: 0, // Exclusive Fullscreen for maximum GPU priority
                    disableGodray: true,
                    hideEyeCandy: true,
                    disableHUDAnim: true,
                    disableFXAA: true,
                    disableEternals: true,
                    disableVSync: true);

                if (LoadConfig(_cfgPath))
                    SetResult("Đã lưu preset FPS.", "FPS preset saved.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    Loc.T("Lỗi khi áp dụng thiết lập: ", "Error applying settings: ") + ex.Message,
                    Loc.T("Lỗi", "Error"));
            }
        }

        private void resDefBtn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_cfgPath)) return;

            if (IsLoLRunning())
            {
                var ans = MessageBox.Show(
                    Loc.T("Liên Minh Huyền Thoại hiện đang chạy!\n\nVui lòng đóng game trước khi khôi phục thiết lập.\n\nBạn có muốn tiếp tục không?",
                          "League of Legends is currently running!\n\nPlease close the game before restoring.\n\nDo you want to restore anyway?"),
                    Loc.T("Cảnh báo: LMHT đang chạy", "LoL is Running"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (ans != MessageBoxResult.Yes) return;
            }

            try
            {
                string backupPath = GetBackupPath(_cfgPath);
                if (!File.Exists(backupPath))
                {
                    MessageBox.Show(Loc.T("Không tìm thấy bản sao lưu cho file này.", "No backup exists for this file."), Loc.T("Lỗi", "Error"));
                    return;
                }
                var answer = MessageBox.Show(
                    Loc.T("Khôi phục sẽ ghi đè toàn bộ file cấu hình bằng bản sao lưu. Các thay đổi khác trong game sau khi sao lưu sẽ bị mất. Tiếp tục?",
                          "Restoring replaces the entire configuration file with its backup. Other in-game changes made after the backup will be lost. Continue?"),
                    Loc.T("Xác nhận khôi phục", "Confirm restore"), MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (answer != MessageBoxResult.Yes) return;
                ConfigFiles.Restore(_cfgPath, backupPath);

                if (!LoadConfig(_cfgPath)) return;
                SetResult("Đã khôi phục bản sao lưu.", "Backup restored.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    Loc.T("Lỗi khi khôi phục bản sao lưu: ", "Error restoring backup: ") + ex.Message,
                    Loc.T("Lỗi", "Error"));
            }
        }

        private void SaveLoLConfig(
            int shadow, int character, int env, int fx,
            int winMode,
            bool disableGodray, bool hideEyeCandy, bool disableHUDAnim,
            bool disableFXAA, bool disableEternals, bool disableVSync)
        {
            var sections = new Dictionary<string, IDictionary<string, string>>(StringComparer.Ordinal)
            {
                ["Performance"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["ShadowQuality"] = shadow.ToString(),
                    ["CharacterQuality"] = character.ToString(),
                    ["EnvironmentQuality"] = env.ToString(),
                    ["EffectsQuality"] = fx.ToString(),
                    ["EnableFXAA"] = disableFXAA ? "0" : "1",
                    ["EnableHUDAnimations"] = disableHUDAnim ? "0" : "1"
                },
                ["General"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["WindowMode"] = winMode.ToString(),
                    ["WaitForVerticalSync"] = disableVSync ? "0" : "1",
                    ["ShowGodray"] = disableGodray ? "0" : "1",
                    ["HideEyeCandy"] = hideEyeCandy ? "1" : "0"
                },
                ["HUD"] = new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["EternalsMilestoneDisplayMode"] = disableEternals ? "0" : "2"
                }
            };
            LoLConfigText.Save(_cfgPath, GetBackupPath(_cfgPath), _parser.Parser, sections);
        }

        private void BrowseLoLBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string path = ConfigFiles.Browse(ConfigName, BackupKind);
                if (path != null && UiSettings.ConfirmDiscard(HasChanges))
                    LoadConfig(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.T("Lỗi khi mở file: ", "Error opening file: ") + ex.Message, Loc.T("Lỗi", "Error"));
            }
        }
    }
}
