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
        public bool? enabled { get; set; }
        public List<RecipeAction> actions { get; set; }
    }

    public class HistoryEntry
    {
        public string Time;
        public string Name;
        public string Title;
        public string Mode;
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
        public Color SidebarBg;
        public Color NavActiveBg;
        public Color CardBg;
        public Color CardHoverBg;
        public Color CardBorder;
        public Color InputBg;
        public Color Accent;
        public Color AccentText;
        public Color TextPrimary;
        public Color TextSecondary;
        public Color SubtleButtonBg;
        public Color DangerText;
        public Color OverlayDim;
        public Color BannerBg;
        public Color BannerText;

        public static ThemePalette Get(ThemePreference pref)
        {
            bool dark = pref == ThemePreference.Dark ||
                        (pref == ThemePreference.System && IsWindowsDarkMode());

            if (dark)
            {
                return new ThemePalette
                {
                    IsDark = true,
                    WindowBg = Color.FromArgb(32, 32, 36),
                    SidebarBg = Color.FromArgb(24, 24, 28),
                    NavActiveBg = Color.FromArgb(45, 46, 54),
                    CardBg = Color.FromArgb(43, 44, 51),
                    CardHoverBg = Color.FromArgb(50, 52, 60),
                    CardBorder = Color.FromArgb(58, 60, 70),
                    InputBg = Color.FromArgb(43, 44, 51),
                    Accent = Color.FromArgb(0, 103, 192),
                    AccentText = Color.White,
                    TextPrimary = Color.FromArgb(245, 246, 250),
                    TextSecondary = Color.FromArgb(166, 172, 186),
                    SubtleButtonBg = Color.FromArgb(55, 57, 66),
                    DangerText = Color.FromArgb(255, 130, 130),
                    OverlayDim = Color.FromArgb(10, 12, 18),
                    BannerBg = Color.FromArgb(238, 244, 252),
                    BannerText = Color.FromArgb(24, 28, 36)
                };
            }

            return new ThemePalette
            {
                IsDark = false,
                WindowBg = Color.FromArgb(243, 244, 248),
                SidebarBg = Color.FromArgb(235, 237, 243),
                NavActiveBg = Color.FromArgb(224, 228, 236),
                CardBg = Color.FromArgb(255, 255, 255),
                CardHoverBg = Color.FromArgb(249, 250, 253),
                CardBorder = Color.FromArgb(224, 227, 234),
                InputBg = Color.FromArgb(255, 255, 255),
                Accent = Color.FromArgb(0, 103, 192),
                AccentText = Color.White,
                TextPrimary = Color.FromArgb(24, 26, 32),
                TextSecondary = Color.FromArgb(96, 104, 118),
                SubtleButtonBg = Color.FromArgb(234, 236, 242),
                DangerText = Color.FromArgb(196, 43, 28),
                OverlayDim = Color.FromArgb(18, 22, 30),
                BannerBg = Color.FromArgb(36, 40, 48),
                BannerText = Color.White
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
                        if (val is int) return ((int)val) == 0;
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
                DwmSetWindowAttribute(form.Handle, 20, ref darkMode, sizeof(int));
                int corner = 2;
                DwmSetWindowAttribute(form.Handle, 33, ref corner, sizeof(int));
            }
            catch { }
        }
    }

    public class RoundedButton : Button
    {
        public int CornerRadius { get; set; }

        public RoundedButton()
        {
            CornerRadius = 7;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 9.2F);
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

    public class ToggleSwitch : Control
    {
        public bool Checked { get; set; }
        public Color ActiveColor { get; set; }
        public Color InactiveColor { get; set; }
        public event EventHandler CheckedChanged;

        public ToggleSwitch()
        {
            Size = new Size(44, 22);
            Cursor = Cursors.Hand;
            DoubleBuffered = true;
            ActiveColor = Color.FromArgb(56, 176, 240);
            InactiveColor = Color.FromArgb(100, 105, 118);
            Click += (s, e) =>
            {
                Checked = !Checked;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(1, 1, Width - 3, Height - 3);
            using (GraphicsPath path = new GraphicsPath())
            {
                int d = rect.Height;
                path.AddArc(rect.X, rect.Y, d, d, 90, 180);
                path.AddArc(rect.Right - d, rect.Y, d, d, 270, 180);
                path.CloseFigure();

                using (SolidBrush bg = new SolidBrush(Checked ? ActiveColor : InactiveColor))
                {
                    e.Graphics.FillPath(bg, path);
                }
            }

            int knobSize = Height - 8;
            int knobX = Checked ? Width - knobSize - 4 : 4;
            using (SolidBrush knob = new SolidBrush(Color.White))
            {
                e.Graphics.FillEllipse(knob, knobX, 4, knobSize, knobSize);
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
                Bounds = Screen.PrimaryScreen.Bounds;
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

            Panel card = new Panel { Size = new Size(cardW, cardH), BackColor = _theme.CardBg };

            if (_fullscreen)
            {
                card.Location = new Point((Width - cardW) / 2, (Height - cardH) / 2);
                Load += (s, e) => card.Region = Region.FromHrgn(Win11Dwm.CreateRoundRectRgn(0, 0, card.Width + 1, card.Height + 1, 24, 24));
            }
            else
            {
                card.Dock = DockStyle.Fill;
            }

            card.Paint += (s, e) =>
            {
                using (Pen p = new Pen(_theme.CardBorder, 1))
                {
                    e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
                }
            };

            int pad = _fullscreen ? 32 : 24;

            PictureBox pic = new PictureBox { Size = new Size(36, 36), Location = new Point(pad, pad), SizeMode = PictureBoxSizeMode.Zoom };
            if (File.Exists(iconPath))
            {
                try { pic.Image = Image.FromFile(iconPath); } catch { }
            }

            Label lblBadge = new Label
            {
                Text = ("WINFLOW · " + (string.IsNullOrEmpty(category) ? "SHORTCUT" : category)).ToUpperInvariant(),
                ForeColor = Color.FromArgb(56, 176, 240),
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
            btnSnooze.Click += (s, e) => { if (_onSnooze != null) _onSnooze(); Close(); };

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

        private Panel _sidebar;
        private Label _lblBrand;
        private Label _lblVersion;
        private readonly List<RoundedButton> _navButtons = new List<RoundedButton>();
        private Panel _navIndicator;
        private RoundedButton _btnNavGeneral;
        private RoundedButton _btnNavRecipes;
        private RoundedButton _btnNavNotify;
        private RoundedButton _btnNavHistory;
        private RoundedButton _btnNavSettings;
        private RoundedButton _btnHelp;
        private RoundedButton _btnGitHub;

        private Panel _mainHost;
        private Panel _viewGeneral;
        private Panel _viewRecipes;
        private Panel _viewNotify;
        private Panel _viewHistory;
        private Panel _viewSettings;

        // Recipes view controls
        private TextBox _txtSearch;
        private RoundedButton _btnRefresh;
        private RoundedButton _btnCreate;
        private FlowLayoutPanel _cardsFlow;

        // Notify view controls
        private TextBox _txtTitle;
        private TextBox _txtMessage;
        private ComboBox _cmbCategory;
        private ComboBox _cmbDisplayMode;
        private CheckBox _chkSilent;
        private RoundedButton _btnSendQuick;

        // History & General & Settings
        private ListBox _historyList;
        private Label _lblGeneralStats;
        private ComboBox _cmbTheme;
        private CheckBox _chkStartup;

        // Floating toast banner (bottom-right)
        private Panel _toastBanner;
        private Label _lblBannerText;
        private Button _btnBannerClose;

        private readonly Dictionary<string, System.Windows.Forms.Timer> _timers = new Dictionary<string, System.Windows.Forms.Timer>();
        private readonly List<Recipe> _recipes = new List<Recipe>();
        private readonly List<HistoryEntry> _history = new List<HistoryEntry>();
        private bool _allowClose = false;
        private int _activeTabIndex = 1;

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

            if (!Directory.Exists(_recipesDir)) Directory.CreateDirectory(_recipesDir);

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
                        if (File.Exists(_iconPngPath)) key.SetValue("IconUri", _iconPngPath, RegistryValueKind.String);
                    }
                }
            }
            catch { }
        }

        private void InitializeUi()
        {
            Text = "WinFlow — Windows Shortcuts & Notifications";
            Size = new Size(980, 640);
            MinimumSize = new Size(860, 540);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5F);
            DoubleBuffered = true;

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            Load += (s, e) => Win11Dwm.ApplyWin11Frame(this, _theme.IsDark);

            // Left Sidebar
            _sidebar = new Panel { Dock = DockStyle.Left, Width = 228 };

            PictureBox logoBox = new PictureBox { Size = new Size(38, 38), Location = new Point(18, 18), SizeMode = PictureBoxSizeMode.Zoom };
            if (File.Exists(_iconPngPath))
            {
                try { logoBox.Image = Image.FromFile(_iconPngPath); } catch { }
            }

            _lblBrand = new Label { Text = "WinFlow", Font = new Font("Segoe UI Semibold", 13.5F), AutoSize = true, Location = new Point(66, 15) };
            _lblVersion = new Label { Text = "v1.0.0", Font = new Font("Segoe UI", 8.5F), AutoSize = true, Location = new Point(67, 39) };

            _navIndicator = new Panel { Size = new Size(3, 20), BackColor = Color.FromArgb(56, 176, 240) };

            _btnNavGeneral = CreateNavButton("  ⚙   General", 80, 0);
            _btnNavRecipes = CreateNavButton("  ⚡   Shortcut Recipes", 122, 1);
            _btnNavNotify = CreateNavButton("  🔔   Quick Notification", 164, 2);
            _btnNavHistory = CreateNavButton("  🕒   Automation History", 206, 3);
            _btnNavSettings = CreateNavButton("  ≡   Settings", 248, 4);

            _btnHelp = new RoundedButton { Text = "  ?   Help & feedback", TextAlign = ContentAlignment.MiddleLeft, Size = new Size(200, 36), Location = new Point(14, 500), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            _btnHelp.Click += (s, e) => Process.Start("https://github.com/atulnotaka/WinFlow/issues");

            _btnGitHub = new RoundedButton { Text = "  ★   GitHub", TextAlign = ContentAlignment.MiddleLeft, Size = new Size(200, 36), Location = new Point(14, 540), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            _btnGitHub.Click += (s, e) => Process.Start("https://github.com/atulnotaka/WinFlow");

            _sidebar.Controls.AddRange(new Control[]
            {
                logoBox, _lblBrand, _lblVersion, _navIndicator,
                _btnNavGeneral, _btnNavRecipes, _btnNavNotify, _btnNavHistory, _btnNavSettings,
                _btnHelp, _btnGitHub
            });
            _navIndicator.BringToFront();
            Controls.Add(_sidebar);

            // Main Content Host
            _mainHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(28, 22, 28, 20) };
            Controls.Add(_mainHost);
            _mainHost.BringToFront();

            BuildGeneralView();
            BuildRecipesView();
            BuildNotifyView();
            BuildHistoryView();
            BuildSettingsView();
            BuildToastBanner();

            SwitchTab(1);

            // Tray
            _trayMenu = new ContextMenuStrip();
            _trayIcon = new NotifyIcon { Text = "WinFlow", Icon = Icon ?? SystemIcons.Application, ContextMenuStrip = _trayMenu, Visible = true };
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

        private RoundedButton CreateNavButton(string text, int y, int tabIdx)
        {
            RoundedButton btn = new RoundedButton
            {
                Text = text,
                TextAlign = ContentAlignment.MiddleLeft,
                Size = new Size(200, 38),
                Location = new Point(14, y),
                Font = new Font("Segoe UI", 9.8F)
            };
            btn.Click += (s, e) => SwitchTab(tabIdx);
            _navButtons.Add(btn);
            return btn;
        }

        private void BuildGeneralView()
        {
            _viewGeneral = new Panel { Dock = DockStyle.Fill };
            Label h = new Label { Text = "General", Font = new Font("Segoe UI Semibold", 20F), AutoSize = true, Location = new Point(0, 0) };
            Label sub = new Label { Text = "Overview of your local Windows shortcuts and automations.", Font = new Font("Segoe UI", 9.5F), AutoSize = true, Location = new Point(2, 42) };
            _lblGeneralStats = new Label { Text = "Loading...", Font = new Font("Segoe UI", 10.5F), Location = new Point(2, 90), Size = new Size(620, 120) };
            _viewGeneral.Controls.AddRange(new Control[] { h, sub, _lblGeneralStats });
            _mainHost.Controls.Add(_viewGeneral);
        }

        private void BuildRecipesView()
        {
            _viewRecipes = new Panel { Dock = DockStyle.Fill };

            Label h = new Label { Text = "Shortcut Recipes", Font = new Font("Segoe UI Semibold", 20F), AutoSize = true, Location = new Point(0, 0) };
            Label sub = new Label { Text = "Create and run Apple Shortcuts-style custom notifications & micro-automations on Windows.", Font = new Font("Segoe UI", 9.5F), AutoSize = true, Location = new Point(2, 42) };

            Panel toolbar = new Panel { Location = new Point(0, 76), Size = new Size(680, 42), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };

            _txtSearch = new TextBox { Location = new Point(0, 6), Width = 380, Height = 30, BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 10F), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            _txtSearch.TextChanged += (s, e) => RenderRecipeCards();

            _btnRefresh = new RoundedButton { Text = "↻ Refresh", Size = new Size(105, 34), Location = new Point(392, 4), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _btnRefresh.Click += (s, e) => LoadRecipes();

            _btnCreate = new RoundedButton { Text = "+ Create new recipe", Size = new Size(165, 34), Location = new Point(507, 4), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _btnCreate.Click += (s, e) => ShowRecipeDialog(null);

            toolbar.Controls.AddRange(new Control[] { _txtSearch, _btnRefresh, _btnCreate });

            _cardsFlow = new FlowLayoutPanel
            {
                Location = new Point(0, 128),
                Size = new Size(680, 420),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };
            _cardsFlow.SizeChanged += (s, e) => ResizeCards();

            _viewRecipes.Controls.AddRange(new Control[] { h, sub, toolbar, _cardsFlow });
            _mainHost.Controls.Add(_viewRecipes);
        }

        private void BuildNotifyView()
        {
            _viewNotify = new Panel { Dock = DockStyle.Fill };
            Label h = new Label { Text = "Quick Notification", Font = new Font("Segoe UI Semibold", 20F), AutoSize = true, Location = new Point(0, 0) };
            Label sub = new Label { Text = "Send an instant custom notification as a Center Popup, Full-Screen Focus overlay, or Windows Toast.", Font = new Font("Segoe UI", 9.5F), AutoSize = true, Location = new Point(2, 42) };

            Label l1 = new Label { Text = "Notification Title", Location = new Point(2, 86), AutoSize = true, Font = new Font("Segoe UI Semibold", 9.5F) };
            _txtTitle = new TextBox { Location = new Point(2, 110), Width = 500, BorderStyle = BorderStyle.FixedSingle, Text = "Focus Check, {user}" };

            Label l2 = new Label { Text = "Message ({user}, {time}, {date}, {battery}, {computer})", Location = new Point(2, 150), AutoSize = true, Font = new Font("Segoe UI Semibold", 9.5F) };
            _txtMessage = new TextBox { Location = new Point(2, 174), Width = 500, Height = 82, Multiline = true, BorderStyle = BorderStyle.FixedSingle, Text = "Time is {time} · Battery is at {battery}." };

            Label l3 = new Label { Text = "Popup Style", Location = new Point(2, 272), AutoSize = true, Font = new Font("Segoe UI Semibold", 9.5F) };
            _cmbDisplayMode = new ComboBox { Location = new Point(2, 296), Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbDisplayMode.Items.AddRange(new object[] { "Center Screen Popup", "Full-Screen (Dimmed Focus)", "Windows Action Center Toast" });
            _cmbDisplayMode.SelectedIndex = 0;

            Label l4 = new Label { Text = "Category", Location = new Point(262, 272), AutoSize = true, Font = new Font("Segoe UI Semibold", 9.5F) };
            _cmbCategory = new ComboBox { Location = new Point(262, 296), Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbCategory.Items.AddRange(new object[] { "shortcut", "productivity", "health", "system", "special" });
            _cmbCategory.SelectedIndex = 0;

            _chkSilent = new CheckBox { Text = "Silent (no toast sound)", Location = new Point(2, 338), AutoSize = true };

            _btnSendQuick = new RoundedButton { Text = "▶ Send Notification", Size = new Size(175, 38), Location = new Point(2, 378) };
            _btnSendQuick.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_txtTitle.Text) || string.IsNullOrWhiteSpace(_txtMessage.Text))
                {
                    MessageBox.Show("Please enter both a title and a message.", "WinFlow", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                string mode = _cmbDisplayMode.SelectedIndex == 0 ? "center" : (_cmbDisplayMode.SelectedIndex == 1 ? "fullscreen" : "toast");
                TriggerNotification("quick-notify", _txtTitle.Text, _txtMessage.Text, _cmbCategory.SelectedItem.ToString(), _chkSilent.Checked ? "Silent" : "Default", mode);
            };

            _viewNotify.Controls.AddRange(new Control[] { h, sub, l1, _txtTitle, l2, _txtMessage, l3, _cmbDisplayMode, l4, _cmbCategory, _chkSilent, _btnSendQuick });
            _mainHost.Controls.Add(_viewNotify);
        }

        private void BuildHistoryView()
        {
            _viewHistory = new Panel { Dock = DockStyle.Fill };
            Label h = new Label { Text = "Automation History", Font = new Font("Segoe UI Semibold", 20F), AutoSize = true, Location = new Point(0, 0) };
            Label sub = new Label { Text = "Recent notifications and shortcut triggers from this session.", Font = new Font("Segoe UI", 9.5F), AutoSize = true, Location = new Point(2, 42) };
            _historyList = new ListBox { Location = new Point(0, 82), Size = new Size(660, 420), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, BorderStyle = BorderStyle.FixedSingle };
            _viewHistory.Controls.AddRange(new Control[] { h, sub, _historyList });
            _mainHost.Controls.Add(_viewHistory);
        }

        private void BuildSettingsView()
        {
            _viewSettings = new Panel { Dock = DockStyle.Fill };
            Label h = new Label { Text = "Settings", Font = new Font("Segoe UI Semibold", 20F), AutoSize = true, Location = new Point(0, 0) };
            Label sub = new Label { Text = "Customize Windows 11 appearance and startup behavior.", Font = new Font("Segoe UI", 9.5F), AutoSize = true, Location = new Point(2, 42) };

            Label lt = new Label { Text = "App Theme (Windows 11 Light / Dark)", Location = new Point(2, 92), AutoSize = true, Font = new Font("Segoe UI Semibold", 9.5F) };
            _cmbTheme = new ComboBox { Location = new Point(2, 116), Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbTheme.Items.AddRange(new object[] { "Follow Windows System", "Windows 11 Light", "Windows 11 Dark" });
            _cmbTheme.SelectedIndex = 0;
            _cmbTheme.SelectedIndexChanged += (s, e) =>
            {
                _themePref = (ThemePreference)_cmbTheme.SelectedIndex;
                _theme = ThemePalette.Get(_themePref);
                ApplyTheme();
            };

            _chkStartup = new CheckBox { Text = "Start WinFlow automatically when signing into Windows", Location = new Point(2, 166), AutoSize = true, Checked = IsStartupEnabled() };
            _chkStartup.CheckedChanged += (s, e) => SetStartupEnabled(_chkStartup.Checked);

            _viewSettings.Controls.AddRange(new Control[] { h, sub, lt, _cmbTheme, _chkStartup });
            _mainHost.Controls.Add(_viewSettings);
        }

        private void BuildToastBanner()
        {
            _toastBanner = new Panel
            {
                Size = new Size(340, 44),
                Location = new Point(_mainHost.Width - 360, _mainHost.Height - 58),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Visible = false
            };
            _toastBanner.SizeChanged += (s, e) =>
            {
                _toastBanner.Region = Region.FromHrgn(Win11Dwm.CreateRoundRectRgn(0, 0, _toastBanner.Width + 1, _toastBanner.Height + 1, 12, 12));
            };

            _lblBannerText = new Label
            {
                Text = "Ready",
                Location = new Point(14, 12),
                Size = new Size(255, 22),
                Font = new Font("Segoe UI", 9.2F),
                AutoEllipsis = true
            };

            _btnBannerClose = new Button
            {
                Text = "Close",
                FlatStyle = FlatStyle.Flat,
                Location = new Point(272, 7),
                Size = new Size(58, 30),
                Cursor = Cursors.Hand,
                Font = new Font("Segoe UI Semibold", 8.8F)
            };
            _btnBannerClose.FlatAppearance.BorderSize = 0;
            _btnBannerClose.Click += (s, e) => _toastBanner.Visible = false;

            _toastBanner.Controls.AddRange(new Control[] { _lblBannerText, _btnBannerClose });
            _mainHost.Controls.Add(_toastBanner);
            _toastBanner.BringToFront();
        }

        private void ShowBanner(string text)
        {
            _lblBannerText.Text = text;
            _toastBanner.Visible = true;
            _toastBanner.BringToFront();
        }

        private void SwitchTab(int index)
        {
            _activeTabIndex = index;
            _viewGeneral.Visible = (index == 0);
            _viewRecipes.Visible = (index == 1);
            _viewNotify.Visible = (index == 2);
            _viewHistory.Visible = (index == 3);
            _viewSettings.Visible = (index == 4);

            for (int i = 0; i < _navButtons.Count; i++)
            {
                bool active = (i == index);
                _navButtons[i].BackColor = active ? _theme.NavActiveBg : _theme.SidebarBg;
                _navButtons[i].ForeColor = active ? _theme.TextPrimary : _theme.TextSecondary;
                if (active)
                {
                    _navIndicator.Location = new Point(14, _navButtons[i].Top + 9);
                }
            }
        }

        private void ApplyTheme()
        {
            Win11Dwm.ApplyWin11Frame(this, _theme.IsDark);

            BackColor = _theme.WindowBg;
            ForeColor = _theme.TextPrimary;
            _sidebar.BackColor = _theme.SidebarBg;
            _lblBrand.ForeColor = _theme.TextPrimary;
            _lblVersion.ForeColor = _theme.TextSecondary;

            _btnHelp.BackColor = _theme.SidebarBg;
            _btnHelp.ForeColor = _theme.TextSecondary;
            _btnGitHub.BackColor = _theme.SidebarBg;
            _btnGitHub.ForeColor = _theme.TextSecondary;

            _mainHost.BackColor = _theme.WindowBg;

            foreach (Panel view in new[] { _viewGeneral, _viewRecipes, _viewNotify, _viewHistory, _viewSettings })
            {
                view.BackColor = _theme.WindowBg;
                foreach (Control c in view.Controls)
                {
                    if (c is Label) c.ForeColor = (c.Font.Size > 12) ? _theme.TextPrimary : _theme.TextSecondary;
                    else if (c is TextBox || c is ComboBox || c is ListBox) { c.BackColor = _theme.InputBg; c.ForeColor = _theme.TextPrimary; }
                    else if (c is CheckBox) c.ForeColor = _theme.TextPrimary;
                }
            }

            _txtSearch.BackColor = _theme.InputBg;
            _txtSearch.ForeColor = _theme.TextPrimary;
            _btnRefresh.BackColor = _theme.SubtleButtonBg;
            _btnRefresh.ForeColor = _theme.TextPrimary;
            _btnCreate.BackColor = _theme.Accent;
            _btnCreate.ForeColor = _theme.AccentText;
            _btnSendQuick.BackColor = _theme.Accent;
            _btnSendQuick.ForeColor = _theme.AccentText;

            _toastBanner.BackColor = _theme.BannerBg;
            _lblBannerText.ForeColor = _theme.BannerText;
            _btnBannerClose.BackColor = _theme.BannerBg;
            _btnBannerClose.ForeColor = _theme.BannerText;

            SwitchTab(_activeTabIndex);
            RenderRecipeCards();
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
                        Recipe r = _json.Deserialize<Recipe>(File.ReadAllText(file, Encoding.UTF8));
                        if (r != null && !string.IsNullOrWhiteSpace(r.name))
                        {
                            _recipes.Add(r);
                            bool isEnabled = !r.enabled.HasValue || r.enabled.Value;
                            if (isEnabled && r.intervalMinutes > 0)
                            {
                                Recipe scheduled = r;
                                System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = scheduled.intervalMinutes * 60 * 1000 };
                                timer.Tick += (s, e) => TriggerNotification(scheduled.name, scheduled.title, scheduled.message, scheduled.category ?? "shortcut", scheduled.sound ?? "Default", scheduled.displayMode ?? "center");
                                timer.Start();
                                _timers[scheduled.name] = timer;
                            }
                        }
                    }
                    catch { }
                }
            }

            RenderRecipeCards();
            RebuildTrayMenu();
            _lblGeneralStats.Text = string.Format("• Loaded Recipes: {0}\r\n• Active Background Schedules: {1}\r\n• Recipes Folder: {2}", _recipes.Count, _timers.Count, _recipesDir);
            ShowBanner(string.Format("Loaded {0} shortcut recipe(s).", _recipes.Count));
        }

        private void RenderRecipeCards()
        {
            if (_cardsFlow == null) return;
            _cardsFlow.SuspendLayout();
            _cardsFlow.Controls.Clear();

            string query = (_txtSearch != null ? _txtSearch.Text : "").Trim().ToLowerInvariant();
            int cardWidth = Math.Max(520, _cardsFlow.ClientSize.Width - 24);

            foreach (Recipe r in _recipes)
            {
                if (!string.IsNullOrEmpty(query))
                {
                    string hay = ((r.name ?? "") + " " + (r.title ?? "") + " " + (r.message ?? "") + " " + (r.category ?? "")).ToLowerInvariant();
                    if (!hay.Contains(query)) continue;
                }
                _cardsFlow.Controls.Add(CreateRecipeCard(r, cardWidth));
            }

            _cardsFlow.ResumeLayout();
        }

        private void ResizeCards()
        {
            if (_cardsFlow == null) return;
            int cardWidth = Math.Max(520, _cardsFlow.ClientSize.Width - 24);
            foreach (Control c in _cardsFlow.Controls)
            {
                c.Width = cardWidth;
            }
        }

        private Panel CreateRecipeCard(Recipe r, int width)
        {
            Panel card = new Panel
            {
                Size = new Size(width, 84),
                Margin = new Padding(0, 0, 0, 10),
                BackColor = _theme.CardBg
            };
            card.SizeChanged += (s, e) =>
            {
                card.Region = Region.FromHrgn(Win11Dwm.CreateRoundRectRgn(0, 0, card.Width + 1, card.Height + 1, 14, 14));
            };
            card.Paint += (s, e) =>
            {
                using (Pen p = new Pen(_theme.CardBorder, 1))
                {
                    e.Graphics.DrawRectangle(p, 0, 0, card.Width - 1, card.Height - 1);
                }
            };

            string cat = string.IsNullOrEmpty(r.category) ? "shortcut" : r.category;
            string mode = string.IsNullOrEmpty(r.displayMode) ? "center" : r.displayMode;
            bool isEnabled = !r.enabled.HasValue || r.enabled.Value;

            // Left category icon badge
            Label iconLbl = new Label
            {
                Text = mode == "fullscreen" ? "⛶" : (cat == "health" ? "♥" : (cat == "system" ? "⚡" : "🔔")),
                Font = new Font("Segoe UI", 16F),
                ForeColor = Color.FromArgb(86, 182, 245),
                Size = new Size(42, 42),
                Location = new Point(14, 21),
                TextAlign = ContentAlignment.MiddleCenter
            };

            Label lblName = new Label
            {
                Text = r.name,
                Font = new Font("Segoe UI Semibold", 11F),
                ForeColor = _theme.TextPrimary,
                AutoSize = true,
                Location = new Point(66, 12)
            };

            Color pillBg = cat == "health" ? Color.FromArgb(72, 168, 120) : (cat == "system" ? Color.FromArgb(65, 130, 210) : Color.FromArgb(130, 100, 210));
            Label lblCat = new Label
            {
                Text = char.ToUpper(cat[0]) + cat.Substring(1),
                BackColor = pillBg,
                ForeColor = Color.White,
                Font = new Font("Segoe UI Semibold", 7.8F),
                AutoSize = true,
                Padding = new Padding(5, 1, 5, 2),
                Location = new Point(66 + TextRenderer.MeasureText(r.name, lblName.Font).Width + 8, 14)
            };

            Label lblMsg = new Label
            {
                Text = r.message ?? r.title ?? "",
                Font = new Font("Segoe UI", 9F),
                ForeColor = _theme.TextSecondary,
                Location = new Point(66, 36),
                Size = new Size(340, 20),
                AutoEllipsis = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            string triggerText = r.intervalMinutes > 0
                ? string.Format("Trigger: Every {0}m · {1}", r.intervalMinutes, mode)
                : string.Format("Trigger: Manual · {0}", mode);

            Label lblTrigger = new Label
            {
                Text = triggerText,
                Font = new Font("Segoe UI", 8.2F),
                ForeColor = _theme.TextSecondary,
                Location = new Point(66, 57),
                AutoSize = true
            };

            ToggleSwitch toggle = new ToggleSwitch
            {
                Checked = isEnabled,
                Location = new Point(width - 255, 31),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            toggle.CheckedChanged += (s, e) =>
            {
                r.enabled = toggle.Checked;
                SaveRecipe(r);
                LoadRecipes();
            };

            RoundedButton btnRun = new RoundedButton
            {
                Text = "▶ Run Now",
                BackColor = _theme.SubtleButtonBg,
                ForeColor = _theme.TextPrimary,
                Size = new Size(98, 32),
                Location = new Point(width - 196, 26),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnRun.Click += (s, e) => TriggerNotification(r.name, r.title, r.message, cat, r.sound ?? "Default", mode);

            RoundedButton btnEdit = new RoundedButton
            {
                Text = "✎",
                BackColor = _theme.CardBg,
                ForeColor = _theme.TextSecondary,
                Size = new Size(34, 32),
                Location = new Point(width - 88, 26),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnEdit.Click += (s, e) => ShowRecipeDialog(r);

            RoundedButton btnDel = new RoundedButton
            {
                Text = "🗑",
                BackColor = _theme.CardBg,
                ForeColor = _theme.DangerText,
                Size = new Size(34, 32),
                Location = new Point(width - 48, 26),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnDel.Click += (s, e) =>
            {
                if (MessageBox.Show("Delete recipe '" + r.name + "'?", "WinFlow", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    string path = Path.Combine(_recipesDir, r.name + ".json");
                    if (File.Exists(path)) File.Delete(path);
                    LoadRecipes();
                }
            };

            card.Controls.AddRange(new Control[] { iconLbl, lblName, lblCat, lblMsg, lblTrigger, toggle, btnRun, btnEdit, btnDel });
            return card;
        }

        private void SaveRecipe(Recipe r)
        {
            string path = Path.Combine(_recipesDir, r.name + ".json");
            File.WriteAllText(path, _json.Serialize(r), Encoding.UTF8);
        }

        private void ShowRecipeDialog(Recipe existing)
        {
            using (Form dlg = new Form())
            {
                bool isEdit = (existing != null);
                dlg.Text = isEdit ? "Edit Recipe" : "Create New Recipe";
                dlg.Size = new Size(440, 420);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = _theme.WindowBg;
                dlg.ForeColor = _theme.TextPrimary;
                dlg.Load += (s, e) => Win11Dwm.ApplyWin11Frame(dlg, _theme.IsDark);

                Label ln = new Label { Text = "Name (kebab-case)", Location = new Point(20, 16), AutoSize = true };
                TextBox tn = new TextBox { Location = new Point(20, 38), Width = 384, BackColor = _theme.InputBg, ForeColor = _theme.TextPrimary, Text = isEdit ? existing.name : "stretch-break", ReadOnly = isEdit };

                Label lt = new Label { Text = "Notification Title", Location = new Point(20, 72), AutoSize = true };
                TextBox tt = new TextBox { Location = new Point(20, 94), Width = 384, BackColor = _theme.InputBg, ForeColor = _theme.TextPrimary, Text = isEdit ? existing.title : "Time to Stretch" };

                Label lm = new Label { Text = "Message", Location = new Point(20, 128), AutoSize = true };
                TextBox tm = new TextBox { Location = new Point(20, 150), Width = 384, Height = 58, Multiline = true, BackColor = _theme.InputBg, ForeColor = _theme.TextPrimary, Text = isEdit ? existing.message : "Stand up and stretch for 60 seconds, {user}!" };

                Label ld = new Label { Text = "Popup Style", Location = new Point(20, 220), AutoSize = true };
                ComboBox cd = new ComboBox { Location = new Point(20, 242), Width = 180, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = _theme.InputBg, ForeColor = _theme.TextPrimary };
                cd.Items.AddRange(new object[] { "center", "fullscreen", "toast" });
                cd.SelectedItem = isEdit && !string.IsNullOrEmpty(existing.displayMode) ? existing.displayMode : "center";

                Label lc = new Label { Text = "Category", Location = new Point(212, 220), AutoSize = true };
                ComboBox cc = new ComboBox { Location = new Point(212, 242), Width = 100, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = _theme.InputBg, ForeColor = _theme.TextPrimary };
                cc.Items.AddRange(new object[] { "health", "productivity", "system", "shortcut" });
                cc.SelectedItem = isEdit && !string.IsNullOrEmpty(existing.category) ? existing.category : "health";

                Label li = new Label { Text = "Every (min)", Location = new Point(324, 220), AutoSize = true };
                NumericUpDown ni = new NumericUpDown { Location = new Point(324, 242), Width = 80, Minimum = 0, Maximum = 1440, Value = isEdit ? existing.intervalMinutes : 0, BackColor = _theme.InputBg, ForeColor = _theme.TextPrimary };

                RoundedButton btnSave = new RoundedButton { Text = "Save Recipe", BackColor = _theme.Accent, ForeColor = _theme.AccentText, Size = new Size(130, 38), Location = new Point(274, 314) };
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
                        category = cc.SelectedItem.ToString(),
                        sound = "Default",
                        displayMode = cd.SelectedItem.ToString(),
                        intervalMinutes = (int)ni.Value,
                        enabled = isEdit ? existing.enabled : true,
                        actions = new List<RecipeAction> { new RecipeAction { label = "Done", action = "dismiss" } }
                    };
                    SaveRecipe(r);
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };

                dlg.Controls.AddRange(new Control[] { ln, tn, lt, tt, lm, tm, ld, cd, lc, cc, li, ni, btnSave });
                if (dlg.ShowDialog(this) == DialogResult.OK) LoadRecipes();
            }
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
                    TriggerNotification(current.name, current.title, current.message, current.category ?? "shortcut", current.sound ?? "Default", current.displayMode ?? "center"));
            }

            if (_recipes.Count > 0) _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add("Exit", null, (s, e) => { _allowClose = true; _trayIcon.Visible = false; Application.Exit(); });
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

        private void TriggerNotification(string name, string rawTitle, string rawMessage, string category, string sound, string displayMode)
        {
            string title = ExpandPlaceholders(rawTitle);
            string message = ExpandPlaceholders(rawMessage);
            string mode = string.IsNullOrEmpty(displayMode) ? "center" : displayMode.ToLowerInvariant();

            _history.Insert(0, new HistoryEntry { Time = DateTime.Now.ToString("HH:mm:ss"), Name = name, Title = title, Mode = mode });
            if (_historyList != null)
            {
                _historyList.Items.Insert(0, string.Format("[{0}] {1} ({2}) — {3}", DateTime.Now.ToString("HH:mm:ss"), name, mode, title));
            }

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
                        TriggerNotification(name, rawTitle, rawMessage, category, sound, mode);
                    };
                    snoozeTimer.Start();
                    ShowBanner("Snoozed '" + title + "' for 5 minutes.");
                };

                NotificationPopupForm popup = new NotificationPopupForm(title, message, category, _iconPngPath, _theme, isFullscreen, onSnooze);
                popup.Show();
                popup.Activate();
                ShowBanner((isFullscreen ? "Full-screen alert: " : "Center popup: ") + title);
            }

            if (mode == "toast" || mode == "center")
            {
                SendWindowsToast(title, message, category, sound);
                if (mode == "toast") ShowBanner("Sent Windows Toast: " + title);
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
                        _psEnginePath, EscapeArg(title), EscapeArg(message), EscapeArg(category), EscapeArg(sound));

                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = args,
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        WindowStyle = ProcessWindowStyle.Hidden
                    });
                }
            }
            catch { }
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
                                        TriggerNotification("ipc", parts.Length > 0 ? parts[0] : "WinFlow", parts.Length > 1 ? parts[1] : "", "shortcut", "Default", parts.Length > 2 ? parts[2] : "center");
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

        private static string EscapeArg(string value) { return (value ?? "").Replace("\"", "\\\""); }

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
