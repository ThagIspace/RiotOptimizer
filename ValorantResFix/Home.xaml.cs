using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;

namespace ValorantResFix
{
    public partial class Home : Page
    {
        const string RiotSection = "Settings";
        const string VSyncSection = "/Script/ShooterGame.ShooterGameUserSettings";
        internal const string ConfigName = "GameUserSettings.ini";
        internal const string BackupKind = "valorant-graphics-v25";
        sealed class Account
        {
            public string Riot, Game, Name;
            public string Display { get { return Name; } }
        }
        sealed class Setting
        {
            public string Key, Vi, En;
            public string[] Values, LabelsVi, LabelsEn;
            public bool VSync;
            public ComboBox Box;
            public int Initial = -1;
            public string Original;
        }
        readonly List<Setting> specs = new List<Setting>();
        List<Account> accounts = new List<Account>();
        Account selected;
        bool updating;
        string discoveryError = "";
        static readonly string IntPrefix = "EAresIntSettingName::";
        static readonly string BoolPrefix = "EAresBoolSettingName::";
        const string Missing = "\u0001";
        string T(string vi, string en) { return Loc.T(vi, en); }

        public Home(List<string> unused)
        {
            InitializeComponent();
            Add(IntPrefix + "MaterialQuality", "Chất liệu", "Material Quality", new[] { "0", Missing, "1" }, false, "quality");
            Add(IntPrefix + "TextureQuality", "Kết cấu", "Texture Quality", new[] { "0", Missing, "2" }, false, "quality");
            Add(IntPrefix + "DetailQuality", "Chi tiết", "Detail Quality", new[] { "0", Missing, "2" }, false, "quality");
            Add(IntPrefix + "UIQuality", "Giao diện", "UI Quality", new[] { "0", Missing, "2" }, false, "quality");
            Add(BoolPrefix + "VignetteEnabled", "Vignette", "Vignette", new[] { Missing, "True" }, false, "toggle");
            Add("bUseVSync", "VSync", "VSync", new[] { "False", "True" }, true, "toggle");
            Add(IntPrefix + "AntiAliasing", "Khử răng cưa", "Anti-Aliasing", new[] { Missing, "1", "2" }, false, "aa");
            Add(IntPrefix + "AnisotropicFiltering", "Lọc bất đẳng hướng", "Anisotropic Filtering", new[] { "1", "2", "4", "8", "16" }, false, "af");
            Add(BoolPrefix + "ImproveClarity", "Tăng độ rõ", "Improve Clarity", new[] { Missing, "True" }, false, "toggle");
            Add(BoolPrefix + "AdaptiveSharpenEnabled", "Làm nét thử nghiệm", "Experimental Sharpening", new[] { Missing, "True" }, false, "toggle");
            Add(IntPrefix + "BloomQuality", "Bloom", "Bloom Quality", new[] { "0", Missing }, false, "toggle");
            Add(BoolPrefix + "DisableDistortion", "Biến dạng", "Distortion", new[] { "True", Missing }, false, "toggle");
            Add(BoolPrefix + "ShadowsEnabled", "Đổ bóng", "Cast Shadows", new[] { Missing, "True" }, false, "toggle");
            Loc.OnLanguageChanged += Localize;
            Rescan(null);
            Localize();
        }
        void Add(string key, string vi, string en, string[] values, bool vsync, string type)
        {
            var s = new Setting { Key = key, Vi = vi, En = en, Values = values, VSync = vsync };
            if (type == "quality") { s.LabelsVi = new[] { "Thấp", "Trung bình", "Cao" }; s.LabelsEn = new[] { "Low", "Medium", "High" }; }
            else if (type == "toggle") { s.LabelsVi = new[] { "Tắt", "Bật" }; s.LabelsEn = new[] { "Off", "On" }; }
            else if (type == "aa") { s.LabelsVi = new[] { "Không", "MSAA 2x", "MSAA 4x" }; s.LabelsEn = new[] { "None", "MSAA 2x", "MSAA 4x" }; }
            else { s.LabelsVi = s.LabelsEn = new[] { "1x", "2x", "4x", "8x", "16x" }; }
            specs.Add(s);
        }
        void Localize()
        {
            Hint.Text = T("Chọn một tài khoản. File mới sửa gần nhất chỉ là gợi ý, không đảm bảo là tài khoản đang chơi. Giá trị mặc định được ghi nhận có thể thay đổi theo phiên bản game; lọc 2x/4x chưa kiểm chứng.", "Select one account. The most recently modified file is a suggestion, not necessarily the active account. Observed defaults may differ by game version; filtering 2x/4x is unverified.");
            Reload.Content = T("Tải lại", "Reload"); Save.Content = T("Lưu thay đổi", "Save changes"); Low.Content = "Full Low";
            Restore.Content = T("Khôi phục", "Restore"); Unlock.Content = T("Mở khóa file", "Unlock files");
            Restore.ToolTip = T("Chỉ khôi phục các khóa đồ họa được hỗ trợ từ bản sao riêng của tài khoản.", "Restore only supported graphics keys from this account's backups.");
            Unlock.ToolTip = T("Bỏ Chỉ đọc cho các file của tài khoản đang chọn.", "Remove Read-Only from the selected account's files.");
            RebuildRows(); Refresh();
        }
        void RebuildRows()
        {
            updating = true; Settings.Children.Clear();
            foreach (var s in specs)
            {
                int selection = s.Box == null ? s.Initial : s.Box.SelectedIndex - 1;
                var grid = new Grid { Width = 330, Margin = new Thickness(8, 3, 8, 3) };
                grid.ColumnDefinitions.Add(new ColumnDefinition()); grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(145) });
                var label = new TextBlock { Text = T(s.Vi, s.En), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
                var box = new ComboBox { Height = 30, Tag = s, ToolTip = s.Key };
                box.Items.Add(T("Không rõ / giữ nguyên", "Unknown / unchanged"));
                foreach (string item in Loc.IsVi ? s.LabelsVi : s.LabelsEn) box.Items.Add(item);
                box.SelectedIndex = selection >= 0 && selection < s.Values.Length ? selection + 1 : 0;
                box.IsEnabled = selected != null && s.Original != null;
                box.SelectionChanged += Changed; s.Box = box;
                Grid.SetColumn(box, 1); grid.Children.Add(label); grid.Children.Add(box); Settings.Children.Add(grid);
            }
            updating = false;
        }
        bool Dirty { get { return specs.Any(s => s.Box != null && s.Box.SelectedIndex > 0 && s.Box.SelectedIndex - 1 != s.Initial); } }
        bool Discard() { return !Dirty || MessageBox.Show(T("Bỏ các thay đổi chưa lưu?", "Discard unsaved changes?"), T("Xác nhận", "Confirm"), MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes; }
        void Changed(object sender, SelectionChangedEventArgs e) { if (!updating) Refresh(); }
        void Refresh()
        {
            Paths.Text = selected == null ? T("Không tìm thấy cấu hình tài khoản.", "No account configuration found.") : "RiotUserSettings.ini: " + selected.Riot + "\nGameUserSettings.ini: " + (selected.Game ?? T("không tìm thấy", "not found"));
            string lockInfo = "";
            if (selected != null) foreach (string p in new[] { selected.Riot, selected.Game }.Where(x => x != null))
                try { if ((File.GetAttributes(p) & FileAttributes.ReadOnly) != 0) lockInfo += "\n" + T("Chỉ đọc: ", "Read-Only: ") + p; } catch (Exception ex) { lockInfo += "\n" + p + ": " + ex.Message; }
            Status.Text = lockInfo + (Dirty ? T("Có thay đổi chưa lưu. ", "Unsaved changes. ") : "") + T("Kết quả lưu chỉ xác nhận trên đĩa, không xác nhận trong game.", "Saving verifies the file on disk, not in-game application.") + (discoveryError.Length == 0 ? "" : "\n" + discoveryError);
            Save.IsEnabled = selected != null && Dirty; Low.IsEnabled = selected != null; Restore.IsEnabled = selected != null; Unlock.IsEnabled = selected != null;
        }
        void Rescan(string previous)
        {
            discoveryError = ""; var found = new List<Account>();
            string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VALORANT", "Saved", "Config");
            try
            {
                if (Directory.Exists(root)) foreach (string dir in Directory.GetDirectories(root))
                {
                    try
                    {
                        string name = Path.GetFileName(dir);
                        if (name.IndexOf("crashreportclient", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("backup", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                        if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) continue;
                        string riot = Path.Combine(dir, "Windows", "RiotUserSettings.ini");
                        if (!File.Exists(riot)) continue;
                        string game = Path.Combine(dir, "WindowsClient", "GameUserSettings.ini");
                        found.Add(new Account { Name = name, Riot = riot, Game = File.Exists(game) ? game : null });
                    }
                    catch (Exception ex) { discoveryError += "\n" + ex.Message; }
                }
            }
            catch (Exception ex) { discoveryError = ex.Message; }
            accounts = found.GroupBy(a => Path.GetFullPath(a.Riot), StringComparer.OrdinalIgnoreCase).Select(g => g.First()).OrderByDescending(a => { try { return File.GetLastWriteTimeUtc(a.Riot); } catch { return DateTime.MinValue; } }).ToList();
            updating = true; Accounts.ItemsSource = accounts; selected = accounts.FirstOrDefault(a => string.Equals(a.Riot, previous, StringComparison.OrdinalIgnoreCase)) ?? accounts.FirstOrDefault(); Accounts.SelectedItem = selected; updating = false;
            LoadAccount();
        }
        void LoadAccount()
        {
            foreach (var s in specs) { s.Initial = -1; s.Original = null; s.Box = null; }
            var errors = new List<string>();
            if (selected != null)
            {
                foreach (bool game in new[] { false, true })
                {
                    string path = game ? selected.Game : selected.Riot;
                    if (path == null) continue;
                    try
                    {
                        var ini = IniFile.Read(path);
                        string section = game ? VSyncSection : RiotSection;
                        foreach (var s in specs.Where(x => x.VSync == game))
                        {
                            string value = ini.Get(section, s.Key);
                            if (game && value == Missing) continue;
                            s.Original = value;
                            s.Initial = Array.FindIndex(s.Values, v => string.Equals(v, value, StringComparison.OrdinalIgnoreCase));
                        }
                    }
                    catch (Exception ex) { errors.Add(path + ": " + ex.Message); }
                }
            }
            RebuildRows(); Refresh();
            if (errors.Count > 0) MessageBox.Show(string.Join("\n", errors), T("Không đọc được cấu hình", "Cannot read configuration"));
        }
        void AccountChanged(object sender, SelectionChangedEventArgs e)
        {
            if (updating) return;
            var next = Accounts.SelectedItem as Account;
            if (!Discard()) { updating = true; Accounts.SelectedItem = selected; updating = false; return; }
            selected = next; Result.Text = ""; LoadAccount();
        }
        void Reload_Click(object sender, RoutedEventArgs e) { if (!Discard()) return; string path = selected == null ? null : selected.Riot; Result.Text = ""; Rescan(path); }
        static bool GameRunning()
        {
            foreach (var name in new[] { "VALORANT-Win64-Shipping", "VALORANT" })
            {
                var processes = Process.GetProcessesByName(name); bool found = processes.Length != 0;
                foreach (var p in processes) p.Dispose(); if (found) return true;
            }
            return false;
        }
        bool CanWrite()
        {
            try { if (!GameRunning()) return true; }
            catch (Exception ex) { MessageBox.Show(ex.Message); return false; }
            MessageBox.Show(T("Hãy đóng VALORANT trước khi thay đổi cấu hình.", "Close VALORANT before changing the configuration.")); return false;
        }
        void Save_Click(object sender, RoutedEventArgs e)
        {
            if (selected == null || !CanWrite()) return;
            var changes = specs.Where(s => s.Box.IsEnabled && s.Box.SelectedIndex > 0 && s.Box.SelectedIndex - 1 != s.Initial).ToDictionary(s => s, s => s.Values[s.Box.SelectedIndex - 1]);
            Apply(changes, true);
        }
        void Low_Click(object sender, RoutedEventArgs e)
        {
            if (selected == null || !Discard() || !CanWrite()) return;
            if (MessageBox.Show(T("Áp dụng Full Low cho tài khoản đã chọn?", "Apply Full Low to the selected account?"), "Full Low", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            var changes = specs.Where(s => s.Original != null).ToDictionary(s => s, s => s.Values[0]);
            Apply(changes, true);
        }
        void Apply(Dictionary<Setting, string> changes, bool checkOriginal)
        {
            var results = new List<string>();
            foreach (bool game in new[] { false, true })
            {
                var group = changes.Where(x => x.Key.VSync == game).ToList(); if (group.Count == 0) continue;
                string path = game ? selected.Game : selected.Riot; string section = game ? VSyncSection : RiotSection;
                try
                {
                    if (path == null) throw new IOException("Missing file");
                    if (!CanWrite()) { results.Add(path + ": " + T("đã dừng; game đang chạy hoặc không kiểm tra được", "stopped; game is running or process check failed")); break; }
                    var ini = IniFile.Read(path);
                    foreach (var pair in group)
                        if (checkOriginal && !string.Equals(ini.Get(section, pair.Key.Key), pair.Key.Original, StringComparison.Ordinal))
                            throw new IOException(T("Giá trị đã thay đổi bên ngoài; tải lại trước khi lưu: ", "Value changed externally; reload before saving: ") + pair.Key.Key);
                    var values = group.ToDictionary(x => x.Key.Key, x => x.Value, StringComparer.OrdinalIgnoreCase);
                    ini.Set(section, values, game); ini.Write(path, ConfigFiles.BackupPath(path, BackupKind));
                    var verify = IniFile.Read(path);
                    foreach (var pair in group) if (!string.Equals(verify.Get(section, pair.Key.Key), pair.Value, StringComparison.OrdinalIgnoreCase)) throw new IOException("Verification failed: " + pair.Key.Key);
                    updating = true;
                    foreach (var pair in group) { pair.Key.Original = pair.Value; pair.Key.Initial = Array.FindIndex(pair.Key.Values, v => string.Equals(v, pair.Value, StringComparison.OrdinalIgnoreCase)); pair.Key.Box.SelectedIndex = pair.Key.Initial + 1; pair.Key.Box.IsEnabled = true; }
                    updating = false;
                    results.Add(path + ": " + T("đã lưu và đọc lại", "saved and read back"));
                }
                catch (Exception ex) { results.Add(path + ": " + T("lỗi: ", "error: ") + ex.Message); }
            }
            if (changes.Count == 0) results.Add(T("Không có thay đổi có thể ghi.", "No writable changes."));
            foreach (var s in specs.Where(s => s.Original == null)) results.Add(T("Không khả dụng: ", "Unavailable: ") + T(s.Vi, s.En));
            Refresh(); Result.Text = string.Join("\n", results);
        }
        void Restore_Click(object sender, RoutedEventArgs e)
        {
            if (selected == null || !Discard() || !CanWrite()) return;
            if (MessageBox.Show(T("Chỉ khôi phục các khóa đồ họa được hỗ trợ trong hai file của tài khoản này; các thiết lập khác được giữ lại. Bản sao cũ không bị thay thế. Tiếp tục?", "Restore only supported graphics keys in this account's two files, preserving other settings? Existing backups remain unchanged."), T("Xác nhận", "Confirm"), MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            var errors = new List<string>(); var changes = new Dictionary<Setting, string>();
            foreach (bool game in new[] { false, true })
            {
                string path = game ? selected.Game : selected.Riot;
                if (path == null) { errors.Add("GameUserSettings.ini: " + T("không có file", "file missing")); continue; }
                string backup = ConfigFiles.BackupPath(path, BackupKind);
                try
                {
                    if (!File.Exists(backup)) throw new IOException(T("không có bản sao lưu mới", "no new-format backup"));
                    var ini = IniFile.Read(backup); string section = game ? VSyncSection : RiotSection;
                    foreach (var s in specs.Where(x => x.VSync == game))
                    {
                        string value = ini.Get(section, s.Key);
                        if (game && value == Missing) throw new IOException("VSync missing in backup");
                        changes[s] = value;
                    }
                }
                catch (Exception ex) { foreach (var s in specs.Where(x => x.VSync == game)) changes.Remove(s); errors.Add(path + ": " + ex.Message); }
            }
            Apply(changes, false);
            if (errors.Count != 0) Result.Text += "\n" + string.Join("\n", errors);
        }
        void Unlock_Click(object sender, RoutedEventArgs e)
        {
            if (selected == null || !CanWrite()) return;
            var errors = new List<string>();
            foreach (var path in new[] { selected.Riot, selected.Game }.Where(p => p != null))
                try { File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly); errors.Add(path + ": " + T("đã mở khóa", "unlocked")); }
                catch (Exception ex) { errors.Add(path + ": " + ex.Message); }
            Refresh(); Result.Text = string.Join("\n", errors);
        }

        sealed class IniFile
        {
            readonly byte[] original; readonly Encoding encoding; readonly byte[] preamble; readonly List<string> lines; readonly string newline;
            IniFile(byte[] bytes, Encoding enc, byte[] bom, string text)
            {
                original = bytes; encoding = enc; preamble = bom; newline = text.Contains("\r\n") ? "\r\n" : text.Contains("\n") ? "\n" : "\r";
                lines = Regex.Matches(text, @"[^\r\n]*(?:\r\n|\r|\n|$)").Cast<Match>().Select(m => m.Value).Where(x => x.Length != 0).ToList();
            }
            public static IniFile Read(string path)
            {
                byte[] bytes = File.ReadAllBytes(path); Encoding enc; int skip = 0;
                if (bytes.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf) { enc = new UTF8Encoding(false, true); skip = 3; }
                else if (bytes.Length >= 2 && bytes[0] == 0xff && bytes[1] == 0xfe) { enc = new UnicodeEncoding(false, false, true); skip = 2; }
                else if (bytes.Length >= 2 && bytes[0] == 0xfe && bytes[1] == 0xff) { enc = new UnicodeEncoding(true, false, true); skip = 2; }
                else { enc = new UTF8Encoding(false, true); try { enc.GetString(bytes); } catch (DecoderFallbackException) { enc = Encoding.GetEncoding(1252, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback); } }
                string text = enc.GetString(bytes, skip, bytes.Length - skip);
                if (text.IndexOf('\0') >= 0) throw new IOException("Unsupported or malformed encoding");
                return new IniFile(bytes, enc, bytes.Take(skip).ToArray(), text);
            }
            static string Content(string line) { return line.TrimEnd('\r', '\n'); }
            static string Ending(string line) { return line.Substring(Content(line).Length); }
            List<int> Sections(string name)
            {
                var result = new List<int>();
                for (int i = 0; i < lines.Count; i++) if (string.Equals(Content(lines[i]).Trim(), "[" + name + "]", StringComparison.OrdinalIgnoreCase)) result.Add(i);
                return result;
            }
            List<int> Find(string section, string key)
            {
                var sections = Sections(section); if (sections.Count != 1) throw new IOException("Missing or duplicate section: [" + section + "]");
                var found = new List<int>();
                for (int i = sections[0] + 1; i < lines.Count; i++)
                {
                    string line = Content(lines[i]).Trim(); if (line.StartsWith("[")) break;
                    if (line.StartsWith(";") || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('='); if (eq < 0) continue;
                    if (string.Equals(line.Substring(0, eq).Trim(), key, StringComparison.OrdinalIgnoreCase)) found.Add(i);
                }
                if (found.Count > 1) throw new IOException("Duplicate key: " + key); return found;
            }
            public string Get(string section, string key)
            {
                var found = Find(section, key); if (found.Count == 0) return Missing;
                string line = Content(lines[found[0]]); string value = line.Substring(line.IndexOf('=') + 1).Trim();
                int comment = value.IndexOfAny(new[] { ';', '#' }); if (comment >= 0) value = value.Substring(0, comment).TrimEnd();
                return value;
            }
            public void Set(string section, Dictionary<string, string> values, bool requireExisting)
            {
                foreach (var pair in values)
                {
                    var found = Find(section, pair.Key);
                    if (requireExisting && found.Count == 0) throw new IOException("Missing key: " + pair.Key);
                    if (found.Count == 0 && pair.Value == Missing) continue;
                    if (found.Count == 0)
                    {
                        int at = Sections(section)[0] + 1;
                        if (Ending(lines[at - 1]).Length == 0) lines[at - 1] += newline;
                        lines.Insert(at, pair.Key + "=" + pair.Value + newline); continue;
                    }
                    int index = found[0];
                    if (pair.Value == Missing)
                    {
                        string removed = Content(lines[index]); int pos = removed.IndexOf('='); int commentAt = removed.IndexOfAny(new[] { ';', '#' }, pos + 1);
                        if (commentAt >= 0) lines[index] = removed.Substring(0, removed.Length - removed.TrimStart().Length) + removed.Substring(commentAt) + Ending(lines[index]);
                        else lines.RemoveAt(index);
                        continue;
                    }
                    string old = Content(lines[index]); int eq = old.IndexOf('='); string tail = old.Substring(eq + 1); int comment = tail.IndexOfAny(new[] { ';', '#' });
                    string suffix = comment >= 0 ? " " + tail.Substring(comment) : "";
                    lines[index] = old.Substring(0, eq + 1) + pair.Value + suffix + Ending(lines[index]);
                }
            }
            public void Write(string path, string backup)
            {
                if ((File.GetAttributes(path) & FileAttributes.ReadOnly) != 0) throw new IOException("Read-Only: unlock the selected account first");
                if (!File.ReadAllBytes(path).SequenceEqual(original)) throw new IOException("File changed during save; reload and retry");
                Directory.CreateDirectory(Path.GetDirectoryName(backup));
                if (!File.Exists(backup))
                {
                    string backupTemp = backup + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    try
                    {
                        using (var b = new FileStream(backupTemp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) b.Write(original, 0, original.Length);
                        try { File.Move(backupTemp, backup); }
                        catch (IOException) { if (!File.Exists(backup)) throw; }
                    }
                    finally { if (File.Exists(backupTemp)) File.Delete(backupTemp); }
                }
                string temp = Path.Combine(Path.GetDirectoryName(path), ".riotoptimizer-" + Guid.NewGuid().ToString("N") + ".tmp");
                try
                {
                    byte[] body = encoding.GetBytes(string.Concat(lines));
                    using (var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { output.Write(preamble, 0, preamble.Length); output.Write(body, 0, body.Length); }
                    if (!File.ReadAllBytes(path).SequenceEqual(original)) throw new IOException("File changed during save; reload and retry");
                    File.Replace(temp, path, null);
                    File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly);
                }
                finally { if (File.Exists(temp)) File.Delete(temp); }
            }
        }
    }
}
