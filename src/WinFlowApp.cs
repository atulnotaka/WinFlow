using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace WinFlow
{
    public class RecipeAction
    {
        public string label { get; set; }
        public string action { get; set; }
    }

    public class Recipe
    {
        public string name { get; set; }
        public string title { get; set; }
        public string message { get; set; }
        public string category { get; set; }
        public string sound { get; set; }
        public int intervalMinutes { get; set; }
        public List<RecipeAction> actions { get; set; }
    }

    public class MainForm : Form
    {
        private readonly string _baseDir;
        private readonly string _recipesDir;
        private readonly string _iconPngPath;
        private readonly string _psEnginePath;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();

        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;
        private ListView _recipeList;
        private TextBox _txtTitle;
        private TextBox _txtMessage;
        private ComboBox _cmbCategory;
        private CheckBox _chkSilent;
        private CheckBox _chkStartup;
        private Label _lblStatus;
        private readonly Dictionary<string, Timer> _timers = new Dictionary<string, Timer>();
        private readonly List<Recipe> _recipes = new List<Recipe>();
        private bool _allowClose = false;

        private const string RunRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppRegName = "WinFlow";
        private const string AumidKey = @"Software\Classes\AppUserModelId\WinFlow.App";

        public MainForm()
        {
            _baseDir = AppDomain.CurrentDomain.BaseDirectory;
            _recipesDir = ResolvePath("recipes");
            _iconPngPath = ResolvePath(Path.Combine("assets", "winflow.png"));
            _psEnginePath = ResolvePath(Path.Combine("src", "winflow.ps1"));

            if (!Directory.Exists(_recipesDir))
            {
                Directory.CreateDirectory(_recipesDir);
            }

            RegisterAppIdentity();
            InitializeUi();
            LoadRecipes();
        }

        private string ResolvePath(string relativePath)
        {
            string local = Path.Combine(_baseDir, relativePath);
            if (File.Exists(local) || Directory.Exists(local))
            {
                return local;
            }
            string parent = Path.GetFullPath(Path.Combine(_baseDir, "..", relativePath));
            if (File.Exists(parent) || Directory.Exists(parent))
            {
                return parent;
            }
            return local;
        }

        private void RegisterAppIdentity()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(AumidKey))
                {
                    if (key != null)
                    {
                        key.SetValue("DisplayName", "WinFlow", RegistryValueKind.String);
                        key.SetValue("ShowInSettings", 1, RegistryValueKind.DWord);
                        if (File.Exists(_iconPngPath))
                        {
                            key.SetValue("IconUri", _iconPngPath, RegistryValueKind.String);
                        }
                    }
                }
            }
            catch
            {
                // Ignore registry errors in restricted environments.
            }
        }

        private void InitializeUi()
        {
            Text = "WinFlow — Windows Shortcuts & Notifications";
            Size = new Size(760, 520);
            MinimumSize = new Size(680, 460);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(245, 247, 250);
            Font = new Font("Segoe UI", 9.5F);

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            // Header Panel
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 64,
                BackColor = Color.FromArgb(18, 24, 38),
                Padding = new Padding(16, 12, 16, 12)
            };

            Label lblHeader = new Label
            {
                Text = "WinFlow",
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 15F),
                AutoSize = true,
                Location = new Point(16, 10)
            };

            Label lblSub = new Label
            {
                Text = "Apple Shortcuts-style custom Windows notifications & micro-automations",
                ForeColor = Color.FromArgb(180, 192, 212),
                Font = new Font("Segoe UI", 9F),
                AutoSize = true,
                Location = new Point(18, 37)
            };

            _chkStartup = new CheckBox
            {
                Text = "Run at Windows Startup",
                ForeColor = Color.White,
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(550, 22),
                Checked = IsStartupEnabled()
            };
            _chkStartup.CheckedChanged += (s, e) => SetStartupEnabled(_chkStartup.Checked);

            header.Controls.Add(lblHeader);
            header.Controls.Add(lblSub);
            header.Controls.Add(_chkStartup);
            Controls.Add(header);

            // Main Split / Tabs
            TabControl tabs = new TabControl
            {
                Dock = DockStyle.Fill,
                Padding = new Point(12, 6)
            };

            // Tab 1: Shortcut Recipes
            TabPage tabRecipes = new TabPage("Shortcut Recipes")
            {
                BackColor = Color.White,
                Padding = new Padding(12)
            };

            _recipeList = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                GridLines = true,
                MultiSelect = false
            };
            _recipeList.Columns.Add("Recipe", 170);
            _recipeList.Columns.Add("Category", 95);
            _recipeList.Columns.Add("Title", 180);
            _recipeList.Columns.Add("Message", 250);
            _recipeList.DoubleClick += (s, e) => RunSelectedRecipe();

            Panel recipeButtons = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 48,
                Padding = new Padding(0, 8, 0, 0)
            };

            Button btnRun = CreateButton("Run Now", Color.FromArgb(0, 120, 212), Color.White, 110);
            btnRun.Location = new Point(0, 8);
            btnRun.Click += (s, e) => RunSelectedRecipe();

            Button btnNew = CreateButton("+ New Recipe", Color.FromArgb(240, 242, 245), Color.Black, 120);
            btnNew.Location = new Point(120, 8);
            btnNew.Click += (s, e) => ShowNewRecipeDialog();

            Button btnDelete = CreateButton("Delete", Color.FromArgb(240, 242, 245), Color.FromArgb(180, 35, 35), 90);
            btnDelete.Location = new Point(250, 8);
            btnDelete.Click += (s, e) => DeleteSelectedRecipe();

            Button btnReload = CreateButton("Refresh", Color.FromArgb(240, 242, 245), Color.Black, 90);
            btnReload.Location = new Point(350, 8);
            btnReload.Click += (s, e) => LoadRecipes();

            recipeButtons.Controls.AddRange(new Control[] { btnRun, btnNew, btnDelete, btnReload });
            tabRecipes.Controls.Add(_recipeList);
            tabRecipes.Controls.Add(recipeButtons);

            // Tab 2: Quick Notification
            TabPage tabNotify = new TabPage("Quick Notification")
            {
                BackColor = Color.White,
                Padding = new Padding(20)
            };

            Label l1 = new Label { Text = "Title:", Location = new Point(20, 24), AutoSize = true };
            _txtTitle = new TextBox { Location = new Point(20, 46), Width = 440, Text = "Hello, {user}!" };

            Label l2 = new Label { Text = "Message (supports {user}, {time}, {date}, {battery}, {computer}):", Location = new Point(20, 86), AutoSize = true };
            _txtMessage = new TextBox { Location = new Point(20, 108), Width = 440, Height = 70, Multiline = true, Text = "Time is {time} and battery is at {battery}." };

            Label l3 = new Label { Text = "Category:", Location = new Point(20, 194), AutoSize = true };
            _cmbCategory = new ComboBox { Location = new Point(20, 216), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbCategory.Items.AddRange(new object[] { "shortcut", "productivity", "health", "system" });
            _cmbCategory.SelectedIndex = 0;

            _chkSilent = new CheckBox { Text = "Silent (no sound)", Location = new Point(240, 218), AutoSize = true };

            Button btnSendQuick = CreateButton("Send Notification", Color.FromArgb(0, 120, 212), Color.White, 160);
            btnSendQuick.Location = new Point(20, 266);
            btnSendQuick.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_txtTitle.Text) || string.IsNullOrWhiteSpace(_txtMessage.Text))
                {
                    MessageBox.Show("Please enter both a title and a message.", "WinFlow", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                SendToast(_txtTitle.Text, _txtMessage.Text, _cmbCategory.SelectedItem.ToString(), _chkSilent.Checked ? "Silent" : "Default");
            };

            tabNotify.Controls.AddRange(new Control[] { l1, _txtTitle, l2, _txtMessage, l3, _cmbCategory, _chkSilent, btnSendQuick });

            tabs.TabPages.Add(tabRecipes);
            tabs.TabPages.Add(tabNotify);
            Controls.Add(tabs);
            tabs.BringToFront();

            // Status Bar
            Panel statusBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 28,
                BackColor = Color.FromArgb(235, 238, 243),
                Padding = new Padding(12, 5, 12, 5)
            };
            _lblStatus = new Label { Text = "Ready", Dock = DockStyle.Fill, ForeColor = Color.FromArgb(70, 80, 95) };
            statusBar.Controls.Add(_lblStatus);
            Controls.Add(statusBar);

            // System Tray
            _trayMenu = new ContextMenuStrip();
            _trayIcon = new NotifyIcon
            {
                Text = "WinFlow",
                Icon = Icon ?? SystemIcons.Application,
                ContextMenuStrip = _trayMenu,
                Visible = true
            };
            _trayIcon.DoubleClick += (s, e) => RestoreWindow();

            FormClosing += (s, e) =>
            {
                if (!_allowClose && e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    Hide();
                    _trayIcon.ShowBalloonTip(2000, "WinFlow", "WinFlow is still running in the system tray.", ToolTipIcon.Info);
                }
            };
        }

        private Button CreateButton(string text, Color back, Color fore, int width)
        {
            Button btn = new Button
            {
                Text = text,
                BackColor = back,
                ForeColor = fore,
                FlatStyle = FlatStyle.Flat,
                Width = width,
                Height = 34,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void RestoreWindow()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void LoadRecipes()
        {
            _recipes.Clear();
            _recipeList.Items.Clear();

            foreach (Timer t in _timers.Values)
            {
                t.Stop();
                t.Dispose();
            }
            _timers.Clear();

            if (Directory.Exists(_recipesDir))
            {
                string[] files = Directory.GetFiles(_recipesDir, "*.json");
                Array.Sort(files);
                foreach (string file in files)
                {
                    try
                    {
                        string raw = File.ReadAllText(file, Encoding.UTF8);
                        Recipe r = _json.Deserialize<Recipe>(raw);
                        if (r != null && !string.IsNullOrWhiteSpace(r.name))
                        {
                            _recipes.Add(r);
                            ListViewItem item = new ListViewItem(r.name);
                            item.SubItems.Add(string.IsNullOrEmpty(r.category) ? "shortcut" : r.category);
                            item.SubItems.Add(r.title ?? "");
                            item.SubItems.Add(r.message ?? "");
                            item.Tag = r;
                            _recipeList.Items.Add(item);

                            if (r.intervalMinutes > 0)
                            {
                                Recipe scheduled = r;
                                Timer timer = new Timer { Interval = scheduled.intervalMinutes * 60 * 1000 };
                                timer.Tick += (s, e) => SendToast(scheduled.title, scheduled.message, scheduled.category ?? "shortcut", scheduled.sound ?? "Default");
                                timer.Start();
                                _timers[scheduled.name] = timer;
                            }
                        }
                    }
                    catch
                    {
                        // Skip malformed recipe JSON.
                    }
                }
            }

            RebuildTrayMenu();
            _lblStatus.Text = string.Format("Loaded {0} shortcut recipe(s).", _recipes.Count);
        }

        private void RebuildTrayMenu()
        {
            _trayMenu.Items.Clear();
            _trayMenu.Items.Add("Open WinFlow", null, (s, e) => RestoreWindow());
            _trayMenu.Items.Add(new ToolStripSeparator());

            foreach (Recipe r in _recipes)
            {
                Recipe current = r;
                _trayMenu.Items.Add("Run: " + current.name, null, (s, e) =>
                    SendToast(current.title, current.message, current.category ?? "shortcut", current.sound ?? "Default"));
            }

            if (_recipes.Count > 0)
            {
                _trayMenu.Items.Add(new ToolStripSeparator());
            }

            _trayMenu.Items.Add("Exit", null, (s, e) =>
            {
                _allowClose = true;
                _trayIcon.Visible = false;
                Application.Exit();
            });
        }

        private void RunSelectedRecipe()
        {
            if (_recipeList.SelectedItems.Count == 0)
            {
                MessageBox.Show("Select a recipe first.", "WinFlow", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Recipe r = (Recipe)_recipeList.SelectedItems[0].Tag;
            SendToast(r.title, r.message, r.category ?? "shortcut", r.sound ?? "Default");
        }

        private void DeleteSelectedRecipe()
        {
            if (_recipeList.SelectedItems.Count == 0) return;
            Recipe r = (Recipe)_recipeList.SelectedItems[0].Tag;
            if (MessageBox.Show("Delete recipe '" + r.name + "'?", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                string path = Path.Combine(_recipesDir, r.name + ".json");
                if (File.Exists(path)) File.Delete(path);
                LoadRecipes();
            }
        }

        private void ShowNewRecipeDialog()
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "New Shortcut Recipe";
                dlg.Size = new Size(420, 340);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;

                Label ln = new Label { Text = "Name (kebab-case):", Location = new Point(16, 16), AutoSize = true };
                TextBox tn = new TextBox { Location = new Point(16, 36), Width = 368, Text = "stretch-break" };

                Label lt = new Label { Text = "Notification Title:", Location = new Point(16, 70), AutoSize = true };
                TextBox tt = new TextBox { Location = new Point(16, 90), Width = 368, Text = "Time to Stretch" };

                Label lm = new Label { Text = "Message:", Location = new Point(16, 124), AutoSize = true };
                TextBox tm = new TextBox { Location = new Point(16, 144), Width = 368, Height = 56, Multiline = true, Text = "Stand up and stretch for 60 seconds, {user}!" };

                Label li = new Label { Text = "Repeat every (minutes, 0 = manual only):", Location = new Point(16, 210), AutoSize = true };
                NumericUpDown ni = new NumericUpDown { Location = new Point(16, 230), Width = 100, Minimum = 0, Maximum = 1440, Value = 0 };

                Button btnSave = CreateButton("Save Recipe", Color.FromArgb(0, 120, 212), Color.White, 120);
                btnSave.Location = new Point(264, 254);
                btnSave.Click += (s, e) =>
                {
                    string safeName = tn.Text.Trim().ToLowerInvariant().Replace(" ", "-");
                    if (string.IsNullOrWhiteSpace(safeName) || string.IsNullOrWhiteSpace(tt.Text) || string.IsNullOrWhiteSpace(tm.Text))
                    {
                        MessageBox.Show("Name, title, and message are required.", "WinFlow", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    Recipe r = new Recipe
                    {
                        name = safeName,
                        title = tt.Text.Trim(),
                        message = tm.Text.Trim(),
                        category = "shortcut",
                        sound = "Default",
                        intervalMinutes = (int)ni.Value,
                        actions = new List<RecipeAction> { new RecipeAction { label = "Done", action = "dismiss" } }
                    };
                    string path = Path.Combine(_recipesDir, safeName + ".json");
                    File.WriteAllText(path, _json.Serialize(r), Encoding.UTF8);
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };

                dlg.Controls.AddRange(new Control[] { ln, tn, lt, tt, lm, tm, li, ni, btnSave });
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    LoadRecipes();
                }
            }
        }

        private void SendToast(string title, string message, string category, string sound)
        {
            try
            {
                if (File.Exists(_psEnginePath))
                {
                    string args = string.Format(
                        "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File \"{0}\" notify -Title \"{1}\" -Message \"{2}\" -Category \"{3}\" -Sound \"{4}\"",
                        _psEnginePath,
                        EscapeArg(title),
                        EscapeArg(message),
                        EscapeArg(category),
                        EscapeArg(sound));

                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = args,
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };
                    Process.Start(psi);
                    _lblStatus.Text = "Sent notification: " + title;
                }
                else
                {
                    _trayIcon.ShowBalloonTip(3000, title, message, ToolTipIcon.Info);
                    _lblStatus.Text = "Sent tray notification: " + title;
                }
            }
            catch (Exception ex)
            {
                _lblStatus.Text = "Error: " + ex.Message;
            }
        }

        private static string EscapeArg(string value)
        {
            return (value ?? "").Replace("\"", "\\\"");
        }

        private bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegKey, false))
                {
                    return key != null && key.GetValue(AppRegName) != null;
                }
            }
            catch { return false; }
        }

        private void SetStartupEnabled(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegKey, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        key.SetValue(AppRegName, "\"" + Application.ExecutablePath + "\" --minimized");
                    }
                    else
                    {
                        key.DeleteValue(AppRegName, false);
                    }
                }
            }
            catch { }
        }

        [STAThread]
        public static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            MainForm form = new MainForm();
            if (args.Length > 0 && args[0] == "--minimized")
            {
                form.WindowState = FormWindowState.Minimized;
                form.ShowInTaskbar = false;
                Application.Run();
            }
            else
            {
                Application.Run(form);
            }
        }
    }
}
