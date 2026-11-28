using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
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
        public string displayMode { get; set; } // "center", "fullscreen", "toast"
        public int intervalMinutes { get; set; }
        public List<RecipeAction> actions { get; set; }
    }

    public enum ThemePreference
    {
        System,
        Light,
        Dark
    }

    public class ThemePalette
    {
        public bool IsDark;
        public Color WindowBg;
        public Color SurfaceBg;
        public Color CardBg;
        public Color CardBorder;
        public Color InputBg;
        public Color Accent;
        public Color AccentHover;
        public Color AccentText;
        public Color TextPrimary;
        public Color TextSecondary;
        public Color SubtleButtonBg;
        public Color DangerText;
        public Color OverlayDim;
        public Color StatusBg;

        public static ThemePalette Get(ThemePreference pref)
        {
            bool dark = pref == ThemePreference.Dark ||
                        (pref == ThemePreference.System && IsWindowsDarkMode());

            if (dark)
            {
                return new ThemePalette
                {
                    IsDark = true,
                    WindowBg = Color.FromArgb(24, 24, 28),
                    SurfaceBg = Color.FromArgb(32, 32, 38),
                    CardBg = Color.FromArgb(40, 41, 48),
                    CardBorder = Color.FromArgb(62, 64, 74),
                    InputBg = Color.FromArgb(48, 50, 58),
                    Accent = Color.FromArgb(96, 205, 255),
                    AccentHover = Color.FromArgb(120, 215, 255),
                    AccentText = Color.FromArgb(16, 20, 28),
                    TextPrimary = Color.FromArgb(245, 246, 250),
                    TextSecondary = Color.FromArgb(168, 174, 188),
                    SubtleButtonBg = Color.FromArgb(52, 54, 64),
                    DangerText = Color.FromArgb(255, 130, 130),
                    OverlayDim = Color.FromArgb(10, 12, 18),
                    StatusBg = Color.FromArgb(28, 29, 34)
                };
            }

            return new ThemePalette
            {
                IsDark = false,
                WindowBg = Color.FromArgb(243, 243, 247),
                SurfaceBg = Color.FromArgb(249, 249, 252),
                CardBg = Color.FromArgb(255, 255, 255),
                CardBorder = Color.FromArgb(224, 227, 234),
                InputBg = Color.FromArgb(255, 255, 255),
                Accent = Color.FromArgb(0, 103, 192),
                AccentHover = Color.FromArgb(0, 90, 170),
                AccentText = Color.White,
                TextPrimary = Color.FromArgb(26, 28, 34),
                TextSecondary = Color.FromArgb(96, 102, 114),
                SubtleButtonBg = Color.FromArgb(236, 238, 244),
                DangerText = Color.FromArgb(196, 43, 28),
                OverlayDim = Color.FromArgb(18, 22, 30),
                StatusBg = Color.FromArgb(235, 237, 242)
            };
        }

        public static bool IsWindowsDarkMode()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("AppsUseLightTheme");
                        if (val is int)
                        {
                            return ((int)val) == 0;
                        }
                    }
                }
            }
            catch { }
            return false;
        }
    }

    internal static class Win11Dwm
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
        public static extern IntPtr CreateRoundRectRgn(int nLeftRect, int nTopRect, int nRightRect, int nBottomRect, int nWidthEllipse, int nHeightEllipse);

        public static void ApplyWin11Frame(Form form, bool isDark)
        {
            if (form == null || !form.IsHandleCreated) return;
            try
            {
                int darkMode = isDark ? 1 : 0;
                DwmSetWindowAttribute(form.Handle, 20, ref darkMode, sizeof(int)); // DWMWA_USE_IMMERSIVE_DARK_MODE
                int corner = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(form.Handle, 33, ref corner, sizeof(int)); // DWMWA_WINDOW_CORNER_PREFERENCE
            }
            catch { }
        }
    }

    public class RoundedButton : Button
    {
        public int CornerRadius { get; set; }

        public RoundedButton()
        {
            CornerRadius = 8;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 9.5F);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Width > 0 && Height > 0)
            {
                Region = Region.FromHrgn(Win11Dwm.CreateRoundRectRgn(0, 0, Width + 1, Height + 1, CornerRadius * 2, CornerRadius * 2));
            }
        }
    }

    public class NotificationPopupForm : Form
    {
        private readonly bool _fullscreen;
        private readonly ThemePalette _theme;
        private readonly Action _onSnooze;

        public NotificationPopupForm(string title, string message, string category, string iconPath, ThemePalette theme, bool fullscreen, Action onSnooze)
        {
            _theme = theme;
            _fullscreen = fullscreen;
            _onSnooze = onSnooze;

            FormBorderStyle = FormBorderStyle.None;
            TopMost = true;
            ShowInTaskbar = false;
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };

            if (fullscreen)
            {
                Rectangle bounds = Screen.PrimaryScreen.Bounds;
                Bounds = bounds;
                StartPosition = FormStartPosition.Manual;
                BackColor = theme.OverlayDim;
                Opacity = 0.94;
            }
            else
            {
                Size = new Size(460, 260);
                StartPosition = FormStartPosition.CenterScreen;
                BackColor = theme.CardBg;
                Load += (s, e) =>
                {
                    Win11Dwm.ApplyWin11Frame(this, theme.IsDark);
                    Region = Region.FromHrgn(Win11Dwm.CreateRoundRectRgn(0, 0, Width + 1, Height + 1, 20, 20));
                };
            }

            BuildCard(title, message, category, iconPath);
        }

        private void BuildCard(string title, string message, string category, string iconPath)
        {
            int cardW = _fullscreen ? 560 : Width;
            int cardH = _fullscreen ? 320 : Height;

            Panel card = new Panel
            {
                Size = new Size(cardW, cardH),
                BackColor = _theme.CardBg
            };

            if (_fullscreen)
            {
                card.Location = new Point((Width - cardW) / 2, (Height - cardH) / 2);
                card.Paint += (s, e) =>
                {
                    using (Pen p = new Pen(_theme.CardBorder, 1))
                    {
                        e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
                    }
                };
                Load += (s, e) =>
                {
                    card.Region = Region.FromHrgn(Win11Dwm.CreateRoundRectRgn(0, 0, card.Width + 1, card.Height + 1, 24, 24));
                };
            }
            else
            {
                card.Dock = DockStyle.Fill;
                card.Paint += (s, e) =>
                {
                    using (Pen p = new Pen(_theme.CardBorder, 1))
                    {
                        e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
                    }
                };
            }

            int pad = _fullscreen ? 32 : 24;

            PictureBox pic = new PictureBox
            {
                Size = new Size(36, 36),
                Location = new Point(pad, pad),
                SizeMode = PictureBoxSizeMode.Zoom
            };
            if (File.Exists(iconPath))
            {
                try { pic.Image = Image.FromFile(iconPath); } catch { }
            }

            Label lblBadge = new Label
            {
                Text = ("WINFLOW · " + (string.IsNullOrEmpty(category) ? "SHORTCUT" : category)).ToUpperInvariant(),
                ForeColor = _theme.Accent,
                Font = new Font("Segoe UI Semibold", 8.5F),
                AutoSize = true,
                Location = new Point(pad + 48, pad + 8)
            };

            Label lblTitle = new Label
            {
                Text = title,
                ForeColor = _theme.TextPrimary,
                Font = new Font("Segoe UI Semibold", _fullscreen ? 18F : 14.5F),
                Location = new Point(pad, pad + 52),
                Size = new Size(cardW - pad * 2, _fullscreen ? 42 : 34),
                AutoEllipsis = true
            };

            Label lblMsg = new Label
            {
                Text = message,
                ForeColor = _theme.TextSecondary,
                Font = new Font("Segoe UI", _fullscreen ? 11.5F : 10.5F),
                Location = new Point(pad, pad + (_fullscreen ? 100 : 90)),
                Size = new Size(cardW - pad * 2, _fullscreen ? 110 : 80)
            };

            RoundedButton btnDone = new RoundedButton
            {
                Text = _fullscreen ? "Acknowledge" : "Done",
                BackColor = _theme.Accent,
                ForeColor = _theme.AccentText,
                Size = new Size(130, 38),
                Location = new Point(cardW - pad - 130, cardH - pad - 38)
            };
            btnDone.Click += (s, e) => Close();

            RoundedButton btnSnooze = new RoundedButton
            {
                Text = "Snooze 5m",
                BackColor = _theme.SubtleButtonBg,
                ForeColor = _theme.TextPrimary,
                Size = new Size(110, 38),
                Location = new Point(cardW - pad - 252, cardH - pad - 38)
            };
            btnSnooze.Click += (s, e) =>
            {
                if (_onSnooze != null) _onSnooze();
                Close();
            };

            card.Controls.AddRange(new Control[] { pic, lblBadge, lblTitle, lblMsg, btnSnooze, btnDone });
            Controls.Add(card);
        }
    }

    public class MainForm : Form
    {
        private readonly string _baseDir;
        private readonly string _recipesDir;
        private readonly string _iconPngPath;
        private readonly string _psEnginePath;
        private readonly JavaScriptSerializer _json = new JavaScriptSerializer();

        private ThemePreference _themePref = ThemePreference.System;
        private ThemePalette _theme;

        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;
        private Panel _headerPanel;
        private Label _lblBrand;
        private Label _lblSubtitle;
        private ComboBox _cmbTheme;
        private CheckBox _chkStartup;

        private Panel _navPanel;
        private RoundedButton _btnNavRecipes;
        private RoundedButton _btnNavNotify;
        private Panel _contentPanel;
        private Panel _recipesView;
        private Panel _notifyView;

        private ListView _recipeList;
        private RoundedButton _btnRun;
        private RoundedButton _btnNew;
        private RoundedButton _btnDelete;
        private RoundedButton _btnReload;

        private TextBox _txtTitle;
        private TextBox _txtMessage;
        private ComboBox _cmbCategory;
        private ComboBox _cmbDisplayMode;
        private CheckBox _chkSilent;
        private RoundedButton _btnSendQuick;

        private Panel _statusBar;
        private Label _lblStatus;

        private readonly Dictionary<string, System.Windows.Forms.Timer> _timers = new Dictionary<string, System.Windows.Forms.Timer>();
        private readonly List<Recipe> _recipes = new List<Recipe>();
        private bool _allowClose = false;

        private const string RunRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppRegName = "WinFlow";
        private const string AumidKey = @"Software\Classes\AppUserModelId\WinFlow.App";
        private const string PipeName = "WinFlowIpcPipe";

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
            _theme = ThemePalette.Get(_themePref);
            InitializeUi();
            ApplyTheme();
            LoadRecipes();
            StartIpcServer();
        }

        private string ResolvePath(string relativePath)
        {
            string local = Path.Combine(_baseDir, relativePath);
            if (File.Exists(local) || Directory.Exists(local)) return local;
            string parent = Path.GetFullPath(Path.Combine(_baseDir, "..", relativePath));
            if (File.Exists(parent) || Directory.Exists(parent)) return parent;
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
            catch { }
        }

        private void InitializeUi()
        {
            Text = "WinFlow";
            Size = new Size(860, 580);
            MinimumSize = new Size(760, 500);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5F);

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Load += (s, e) => Win11Dwm.ApplyWin11Frame(this, _theme.IsDark);

            // Header
            _headerPanel = new Panel { Dock = DockStyle.Top, Height = 68, Padding = new Padding(20, 12, 20, 12) };

            PictureBox logoBox = new PictureBox
            {
                Size = new Size(34, 34),
                Location = new Point(20, 17),
                SizeMode = PictureBoxSizeMode.Zoom
            };
            if (File.Exists(_iconPngPath))
            {
                try { logoBox.Image = Image.FromFile(_iconPngPath); } catch { }
            }

            _lblBrand = new Label
            {
                Text = "WinFlow",
                Font = new Font("Segoe UI Semibold", 14.5F),
                AutoSize = true,
                Location = new Point(64, 12)
            };

            _lblSubtitle = new Label
            {
                Text = "Windows 11 Shortcuts & Custom Notifications",
                Font = new Font("Segoe UI", 8.8F),
                AutoSize = true,
                Location = new Point(65, 38)
            };

            _cmbTheme = new ComboBox
            {
                Width = 120,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(540, 21)
            };
            _cmbTheme.Items.AddRange(new object[] { "Theme: System", "Theme: Light", "Theme: Dark" });
            _cmbTheme.SelectedIndex = 0;
            _cmbTheme.SelectedIndexChanged += (s, e) =>
            {
                _themePref = (ThemePreference)_cmbTheme.SelectedIndex;
                _theme = ThemePalette.Get(_themePref);
                ApplyTheme();
            };

            _chkStartup = new CheckBox
            {
                Text = "Start with Windows",
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(675, 24),
                Checked = IsStartupEnabled()
            };
            _chkStartup.CheckedChanged += (s, e) => SetStartupEnabled(_chkStartup.Checked);

            _headerPanel.Controls.AddRange(new Control[] { logoBox, _lblBrand, _lblSubtitle, _cmbTheme, _chkStartup });
            Controls.Add(_headerPanel);

            // Left Navigation Sidebar (Win11 Fluent style)
            _navPanel = new Panel { Dock = DockStyle.Left, Width = 190, Padding = new Padding(14, 16, 14, 16) };

            _btnNavRecipes = new RoundedButton
            {
                Text = "  Shortcut Recipes",
                TextAlign = ContentAlignment.MiddleLeft,
                Size = new Size(162, 40),
                Location = new Point(14, 16)
            };
            _btnNavRecipes.Click += (s, e) => SwitchView(true);

            _btnNavNotify = new RoundedButton
            {
                Text = "  Quick Notification",
                TextAlign = ContentAlignment.MiddleLeft,
                Size = new Size(162, 40),
                Location = new Point(14, 64)
            };
            _btnNavNotify.Click += (s, e) => SwitchView(false);

            _navPanel.Controls.AddRange(new Control[] { _btnNavRecipes, _btnNavNotify });
            Controls.Add(_navPanel);

            // Content Area
            _contentPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(16) };
            Controls.Add(_contentPanel);
            _contentPanel.BringToFront();

            BuildRecipesView();
            BuildNotifyView();
            SwitchView(true);

            // Status Bar
            _statusBar = new Panel { Dock = DockStyle.Bottom, Height = 30, Padding = new Padding(16, 6, 16, 6) };
            _lblStatus = new Label { Text = "Ready", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 8.8F) };
            _statusBar.Controls.Add(_lblStatus);
            Controls.Add(_statusBar);

            // Tray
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
                    _trayIcon.ShowBalloonTip(2000, "WinFlow", "WinFlow is running in the system tray.", ToolTipIcon.Info);
                }
            };
        }

        private void BuildRecipesView()
        {
            _recipesView = new Panel { Dock = DockStyle.Fill };

            _recipeList = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                BorderStyle = BorderStyle.None,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                MultiSelect = false
            };
            _recipeList.Columns.Add("Recipe", 160);
            _recipeList.Columns.Add("Style", 95);
            _recipeList.Columns.Add("Title", 165);
            _recipeList.Columns.Add("Message", 200);
            _recipeList.DoubleClick += (s, e) => RunSelectedRecipe();

            Panel bar = new Panel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(0, 12, 0, 0) };

            _btnRun = new RoundedButton { Text = "Trigger Now", Size = new Size(125, 38), Location = new Point(0, 12) };
            _btnRun.Click += (s, e) => RunSelectedRecipe();

            _btnNew = new RoundedButton { Text = "+ New Recipe", Size = new Size(125, 38), Location = new Point(135, 12) };
            _btnNew.Click += (s, e) => ShowNewRecipeDialog();

            _btnDelete = new RoundedButton { Text = "Delete", Size = new Size(95, 38), Location = new Point(270, 12) };
            _btnDelete.Click += (s, e) => DeleteSelectedRecipe();

            _btnReload = new RoundedButton { Text = "Refresh", Size = new Size(95, 38), Location = new Point(375, 12) };
            _btnReload.Click += (s, e) => LoadRecipes();

            bar.Controls.AddRange(new Control[] { _btnRun, _btnNew, _btnDelete, _btnReload });
            _recipesView.Controls.Add(_recipeList);
            _recipesView.Controls.Add(bar);
            _contentPanel.Controls.Add(_recipesView);
        }

        private void BuildNotifyView()
        {
            _notifyView = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8) };

            Label l1 = new Label { Text = "Notification Title", Location = new Point(8, 12), AutoSize = true, Font = new Font("Segoe UI Semibold", 9.5F) };
            _txtTitle = new TextBox { Location = new Point(8, 36), Width = 480, BorderStyle = BorderStyle.FixedSingle, Text = "Focus Check, {user}" };

            Label l2 = new Label { Text = "Message ({user}, {time}, {date}, {battery}, {computer})", Location = new Point(8, 78), AutoSize = true, Font = new Font("Segoe UI Semibold", 9.5F) };
            _txtMessage = new TextBox { Location = new Point(8, 102), Width = 480, Height = 82, Multiline = true, BorderStyle = BorderStyle.FixedSingle, Text = "Time is {time} · Battery is at {battery}." };

            Label l3 = new Label { Text = "Popup Style", Location = new Point(8, 200), AutoSize = true, Font = new Font("Segoe UI Semibold", 9.5F) };
            _cmbDisplayMode = new ComboBox { Location = new Point(8, 224), Width = 230, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbDisplayMode.Items.AddRange(new object[] { "Center Screen Popup", "Full-Screen (Dimmed Focus)", "Windows Action Center Toast" });
            _cmbDisplayMode.SelectedIndex = 0;

            Label l4 = new Label { Text = "Category", Location = new Point(258, 200), AutoSize = true, Font = new Font("Segoe UI Semibold", 9.5F) };
            _cmbCategory = new ComboBox { Location = new Point(258, 224), Width = 230, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbCategory.Items.AddRange(new object[] { "shortcut", "productivity", "health", "system", "special" });
            _cmbCategory.SelectedIndex = 0;

            _chkSilent = new CheckBox { Text = "Silent (no toast sound)", Location = new Point(8, 266), AutoSize = true };

            _btnSendQuick = new RoundedButton { Text = "Send Notification", Size = new Size(165, 40), Location = new Point(8, 308) };
            _btnSendQuick.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_txtTitle.Text) || string.IsNullOrWhiteSpace(_txtMessage.Text))
                {
                    MessageBox.Show("Please enter both a title and a message.", "WinFlow", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                string mode = _cmbDisplayMode.SelectedIndex == 0 ? "center" : (_cmbDisplayMode.SelectedIndex == 1 ? "fullscreen" : "toast");
                TriggerNotification(_txtTitle.Text, _txtMessage.Text, _cmbCategory.SelectedItem.ToString(), _chkSilent.Checked ? "Silent" : "Default", mode);
            };

            _notifyView.Controls.AddRange(new Control[] { l1, _txtTitle, l2, _txtMessage, l3, _cmbDisplayMode, l4, _cmbCategory, _chkSilent, _btnSendQuick });
            _contentPanel.Controls.Add(_notifyView);
        }

        private void SwitchView(bool showRecipes)
        {
            _recipesView.Visible = showRecipes;
            _notifyView.Visible = !showRecipes;
            ApplyNavButtonTheme(showRecipes);
        }

        private void ApplyNavButtonTheme(bool recipesActive)
        {
            if (_btnNavRecipes == null || _btnNavNotify == null) return;
            _btnNavRecipes.BackColor = recipesActive ? _theme.CardBg : _theme.SurfaceBg;
            _btnNavRecipes.ForeColor = recipesActive ? _theme.Accent : _theme.TextPrimary;
            _btnNavNotify.BackColor = !recipesActive ? _theme.CardBg : _theme.SurfaceBg;
            _btnNavNotify.ForeColor = !recipesActive ? _theme.Accent : _theme.TextPrimary;
        }

        private void ApplyTheme()
        {
            Win11Dwm.ApplyWin11Frame(this, _theme.IsDark);

            BackColor = _theme.WindowBg;
            ForeColor = _theme.TextPrimary;

            _headerPanel.BackColor = _theme.WindowBg;
            _lblBrand.ForeColor = _theme.TextPrimary;
            _lblSubtitle.ForeColor = _theme.TextSecondary;
            _chkStartup.ForeColor = _theme.TextPrimary;
            _cmbTheme.BackColor = _theme.InputBg;
            _cmbTheme.ForeColor = _theme.TextPrimary;

            _navPanel.BackColor = _theme.SurfaceBg;
            _contentPanel.BackColor = _theme.WindowBg;
            _recipesView.BackColor = _theme.WindowBg;
            _notifyView.BackColor = _theme.WindowBg;

            _recipeList.BackColor = _theme.CardBg;
            _recipeList.ForeColor = _theme.TextPrimary;

            _btnRun.BackColor = _theme.Accent;
            _btnRun.ForeColor = _theme.AccentText;
            _btnNew.BackColor = _theme.SubtleButtonBg;
            _btnNew.ForeColor = _theme.TextPrimary;
            _btnDelete.BackColor = _theme.SubtleButtonBg;
            _btnDelete.ForeColor = _theme.DangerText;
            _btnReload.BackColor = _theme.SubtleButtonBg;
            _btnReload.ForeColor = _theme.TextPrimary;

            foreach (Control c in _notifyView.Controls)
            {
                if (c is Label) c.ForeColor = _theme.TextPrimary;
                else if (c is TextBox || c is ComboBox) { c.BackColor = _theme.InputBg; c.ForeColor = _theme.TextPrimary; }
                else if (c is CheckBox) c.ForeColor = _theme.TextPrimary;
            }
            _btnSendQuick.BackColor = _theme.Accent;
            _btnSendQuick.ForeColor = _theme.AccentText;

            _statusBar.BackColor = _theme.StatusBg;
            _lblStatus.ForeColor = _theme.TextSecondary;

            ApplyNavButtonTheme(_recipesView.Visible);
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

            foreach (System.Windows.Forms.Timer t in _timers.Values)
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
                            string mode = string.IsNullOrEmpty(r.displayMode) ? "center" : r.displayMode;
                            ListViewItem item = new ListViewItem(r.name);
                            item.SubItems.Add(mode);
                            item.SubItems.Add(r.title ?? "");
                            item.SubItems.Add(r.message ?? "");
                            item.Tag = r;
                            _recipeList.Items.Add(item);

                            if (r.intervalMinutes > 0)
                            {
                                Recipe scheduled = r;
                                System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = scheduled.intervalMinutes * 60 * 1000 };
                                timer.Tick += (s, e) => TriggerNotification(scheduled.title, scheduled.message, scheduled.category ?? "shortcut", scheduled.sound ?? "Default", scheduled.displayMode ?? "center");
                                timer.Start();
                                _timers[scheduled.name] = timer;
                            }
                        }
                    }
                    catch { }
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
                    TriggerNotification(current.title, current.message, current.category ?? "shortcut", current.sound ?? "Default", current.displayMode ?? "center"));
            }

            if (_recipes.Count > 0) _trayMenu.Items.Add(new ToolStripSeparator());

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
            TriggerNotification(r.title, r.message, r.category ?? "shortcut", r.sound ?? "Default", r.displayMode ?? "center");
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
                dlg.Size = new Size(440, 400);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = _theme.WindowBg;
                dlg.ForeColor = _theme.TextPrimary;
                dlg.Load += (s, e) => Win11Dwm.ApplyWin11Frame(dlg, _theme.IsDark);

                Label ln = new Label { Text = "Name (kebab-case)", Location = new Point(20, 16), AutoSize = true };
                TextBox tn = new TextBox { Location = new Point(20, 38), Width = 384, BackColor = _theme.InputBg, ForeColor = _theme.TextPrimary, Text = "stretch-break" };

                Label lt = new Label { Text = "Notification Title", Location = new Point(20, 72), AutoSize = true };
                TextBox tt = new TextBox { Location = new Point(20, 94), Width = 384, BackColor = _theme.InputBg, ForeColor = _theme.TextPrimary, Text = "Time to Stretch" };

                Label lm = new Label { Text = "Message", Location = new Point(20, 128), AutoSize = true };
                TextBox tm = new TextBox { Location = new Point(20, 150), Width = 384, Height = 58, Multiline = true, BackColor = _theme.InputBg, ForeColor = _theme.TextPrimary, Text = "Stand up and stretch for 60 seconds, {user}!" };

                Label ld = new Label { Text = "Popup Style", Location = new Point(20, 220), AutoSize = true };
                ComboBox cd = new ComboBox { Location = new Point(20, 242), Width = 220, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = _theme.InputBg, ForeColor = _theme.TextPrimary };
                cd.Items.AddRange(new object[] { "center", "fullscreen", "toast" });
                cd.SelectedIndex = 0;

                Label li = new Label { Text = "Repeat (min)", Location = new Point(260, 220), AutoSize = true };
                NumericUpDown ni = new NumericUpDown { Location = new Point(260, 242), Width = 144, Minimum = 0, Maximum = 1440, Value = 0, BackColor = _theme.InputBg, ForeColor = _theme.TextPrimary };

                RoundedButton btnSave = new RoundedButton { Text = "Save Recipe", BackColor = _theme.Accent, ForeColor = _theme.AccentText, Size = new Size(130, 38), Location = new Point(274, 304) };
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
                        displayMode = cd.SelectedItem.ToString(),
                        intervalMinutes = (int)ni.Value,
                        actions = new List<RecipeAction> { new RecipeAction { label = "Done", action = "dismiss" } }
                    };
                    string path = Path.Combine(_recipesDir, safeName + ".json");
                    File.WriteAllText(path, _json.Serialize(r), Encoding.UTF8);
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };

                dlg.Controls.AddRange(new Control[] { ln, tn, lt, tt, lm, tm, ld, cd, li, ni, btnSave });
                if (dlg.ShowDialog(this) == DialogResult.OK) LoadRecipes();
            }
        }

        private string ExpandPlaceholders(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string battery = "N/A";
            try
            {
                PowerStatus ps = SystemInformation.PowerStatus;
                if (ps.BatteryChargeStatus != BatteryChargeStatus.NoSystemBattery)
                {
                    battery = Math.Round(ps.BatteryLifePercent * 100) + "%";
                }
            }
            catch { }

            return text
                .Replace("{user}", Environment.UserName)
                .Replace("{computer}", Environment.MachineName)
                .Replace("{time}", DateTime.Now.ToString("HH:mm"))
                .Replace("{date}", DateTime.Now.ToString("yyyy-MM-dd"))
                .Replace("{battery}", battery);
        }

        private void TriggerNotification(string rawTitle, string rawMessage, string category, string sound, string displayMode)
        {
            string title = ExpandPlaceholders(rawTitle);
            string message = ExpandPlaceholders(rawMessage);
            string mode = string.IsNullOrEmpty(displayMode) ? "center" : displayMode.ToLowerInvariant();

            if (mode == "fullscreen" || mode == "center")
            {
                bool isFullscreen = (mode == "fullscreen");
                Action onSnooze = () =>
                {
                    System.Windows.Forms.Timer snoozeTimer = new System.Windows.Forms.Timer { Interval = 5 * 60 * 1000 };
                    snoozeTimer.Tick += (s, e) =>
                    {
                        snoozeTimer.Stop();
                        snoozeTimer.Dispose();
                        TriggerNotification(rawTitle, rawMessage, category, sound, mode);
                    };
                    snoozeTimer.Start();
                    _lblStatus.Text = "Snoozed '" + title + "' for 5 minutes.";
                };

                NotificationPopupForm popup = new NotificationPopupForm(title, message, category, _iconPngPath, _theme, isFullscreen, onSnooze);
                popup.Show();
                popup.Activate();
                _lblStatus.Text = (isFullscreen ? "Full-screen alert: " : "Center popup: ") + title;
            }

            if (mode == "toast" || mode == "center")
            {
                SendWindowsToast(title, message, category, sound);
            }
        }

        private void SendWindowsToast(string title, string message, string category, string sound)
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
                }
            }
            catch (Exception ex)
            {
                _lblStatus.Text = "Toast error: " + ex.Message;
            }
        }

        private void StartIpcServer()
        {
            Thread t = new Thread(() =>
            {
                while (true)
                {
                    try
                    {
                        using (NamedPipeServerStream server = new NamedPipeServerStream(PipeName, PipeDirection.In))
                        {
                            server.WaitForConnection();
                            using (StreamReader reader = new StreamReader(server, Encoding.UTF8))
                            {
                                string payload = reader.ReadToEnd();
                                if (!string.IsNullOrWhiteSpace(payload) && !IsDisposed)
                                {
                                    BeginInvoke(new Action(() =>
                                    {
                                        string[] parts = payload.Split(new[] { "||" }, StringSplitOptions.None);
                                        string pTitle = parts.Length > 0 ? parts[0] : "WinFlow";
                                        string pMsg = parts.Length > 1 ? parts[1] : "";
                                        string pMode = parts.Length > 2 ? parts[2] : "center";
                                        TriggerNotification(pTitle, pMsg, "shortcut", "Default", pMode);
                                    }));
                                }
                            }
                        }
                    }
                    catch { Thread.Sleep(500); }
                }
            });
            t.IsBackground = true;
            t.Start();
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
                    if (enable) key.SetValue(AppRegName, "\"" + Application.ExecutablePath + "\" --minimized");
                    else key.DeleteValue(AppRegName, false);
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
