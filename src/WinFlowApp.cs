using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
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
        public string displayMode { get; set; }
        public int intervalMinutes { get; set; }
        public bool? enabled { get; set; }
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
        public Color SidebarBg;
        public Color NavHoverBg;
        public Color CardBg;
        public Color CardHoverBg;
        public Color CardBorder;
        public Color InputBg;
        public Color InputBorder;
        public Color Accent;
        public Color AccentHover;
        public Color AccentText;
        public Color TextPrimary;
        public Color TextSecondary;
        public Color SubtleBtnBg;
        public Color SubtleBtnHoverBg;
        public Color DangerText;
        public Color OverlayDim;
        public Color MenuBg;
        public Color MenuBorder;

        public static ThemePalette Get(ThemePreference pref)
        {
            bool dark = pref == ThemePreference.Dark ||
                        (pref == ThemePreference.System && IsWindowsDarkMode());

            if (dark)
            {
                return new ThemePalette
                {
                    IsDark = true,
                    WindowBg = Color.FromArgb(32, 32, 32),
                    SidebarBg = Color.FromArgb(28, 28, 28),
                    NavHoverBg = Color.FromArgb(45, 45, 45),
                    CardBg = Color.FromArgb(43, 43, 43),
                    CardHoverBg = Color.FromArgb(50, 50, 50),
                    CardBorder = Color.FromArgb(56, 56, 56),
                    InputBg = Color.FromArgb(45, 45, 45),
                    InputBorder = Color.FromArgb(66, 66, 66),
                    Accent = Color.FromArgb(96, 205, 255),
                    AccentHover = Color.FromArgb(118, 214, 255),
                    AccentText = Color.FromArgb(18, 20, 24),
                    TextPrimary = Color.FromArgb(243, 243, 243),
                    TextSecondary = Color.FromArgb(158, 158, 158),
                    SubtleBtnBg = Color.FromArgb(52, 52, 52),
                    SubtleBtnHoverBg = Color.FromArgb(62, 62, 62),
                    DangerText = Color.FromArgb(255, 138, 138),
                    OverlayDim = Color.FromArgb(10, 10, 12),
                    MenuBg = Color.FromArgb(44, 44, 44),
                    MenuBorder = Color.FromArgb(64, 64, 64)
                };
            }

            return new ThemePalette
            {
                IsDark = false,
                WindowBg = Color.FromArgb(243, 243, 243),
                SidebarBg = Color.FromArgb(238, 238, 238),
                NavHoverBg = Color.FromArgb(228, 228, 228),
                CardBg = Color.FromArgb(255, 255, 255),
                CardHoverBg = Color.FromArgb(249, 249, 249),
                CardBorder = Color.FromArgb(226, 226, 226),
                InputBg = Color.FromArgb(255, 255, 255),
                InputBorder = Color.FromArgb(208, 208, 208),
                Accent = Color.FromArgb(0, 103, 192),
                AccentHover = Color.FromArgb(0, 90, 170),
                AccentText = Color.White,
                TextPrimary = Color.FromArgb(26, 26, 26),
                TextSecondary = Color.FromArgb(97, 97, 97),
                SubtleBtnBg = Color.FromArgb(240, 240, 240),
                SubtleBtnHoverBg = Color.FromArgb(229, 229, 229),
                DangerText = Color.FromArgb(196, 43, 28),
                OverlayDim = Color.FromArgb(16, 18, 22),
                MenuBg = Color.FromArgb(252, 252, 252),
                MenuBorder = Color.FromArgb(218, 218, 218)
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

    internal static class Win11Native
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static void ApplyWin11Frame(Form form, bool isDark)
        {
            if (form == null || !form.IsHandleCreated) return;
            try
            {
                int darkMode = isDark ? 1 : 0;
                DwmSetWindowAttribute(form.Handle, 20, ref darkMode, sizeof(int)); // DWMWA_USE_IMMERSIVE_DARK_MODE
                int corner = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(form.Handle, 33, ref corner, sizeof(int)); // DWMWA_WINDOW_CORNER_PREFERENCE
                int backdrop = 2; // DWMSBT_MAINWINDOW (Mica)
                DwmSetWindowAttribute(form.Handle, 38, ref backdrop, sizeof(int));
            }
            catch { }
        }

        public static GraphicsPath CreateRoundedRect(RectangleF bounds, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = radius * 2f;
            if (d <= 0f)
            {
                path.AddRectangle(bounds);
                return path;
            }
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class FluentButton : Control
    {
        private bool _hover;
        private bool _pressed;

        public Color NormalColor { get; set; }
        public Color HoverColor { get; set; }
        public Color BorderColor { get; set; }
        public bool ShowBorder { get; set; }
        public float CornerRadius { get; set; }
        public ContentAlignment TextAlign { get; set; }
        public bool IsActiveNav { get; set; }
        public Color IndicatorColor { get; set; }

        public FluentButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            CornerRadius = 6f;
            TextAlign = ContentAlignment.MiddleCenter;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9.2F);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _pressed = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color fill = (_hover || _pressed || IsActiveNav) ? HoverColor : NormalColor;

            using (GraphicsPath path = Win11Native.CreateRoundedRect(rect, CornerRadius))
            {
                if (fill.A > 0)
                {
                    using (SolidBrush b = new SolidBrush(fill))
                    {
                        e.Graphics.FillPath(b, path);
                    }
                }
                if (ShowBorder)
                {
                    using (Pen p = new Pen(BorderColor, 1f))
                    {
                        e.Graphics.DrawPath(p, path);
                    }
                }
            }

            if (IsActiveNav)
            {
                RectangleF pill = new RectangleF(2f, Height * 0.25f, 3f, Height * 0.5f);
                using (GraphicsPath pPath = Win11Native.CreateRoundedRect(pill, 1.5f))
                using (SolidBrush pb = new SolidBrush(IndicatorColor))
                {
                    e.Graphics.FillPath(pb, pPath);
                }
            }

            TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
            Rectangle textRect = new Rectangle(10, 0, Width - 20, Height);
            if (TextAlign == ContentAlignment.MiddleCenter)
            {
                flags |= TextFormatFlags.HorizontalCenter;
                textRect = new Rectangle(4, 0, Width - 8, Height);
            }
            TextRenderer.DrawText(e.Graphics, Text, Font, textRect, ForeColor, flags);
        }
    }

    public class FluentSearchBox : Panel
    {
        private readonly TextBox _inner;
        private bool _focused;
        public ThemePalette Theme { get; set; }
        public string Placeholder { get; set; }
        public event EventHandler SearchChanged;

        public string SearchText
        {
            get { return _inner.Text; }
            set { _inner.Text = value; }
        }

        public FluentSearchBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Height = 34;
            Padding = new Padding(12, 7, 12, 7);
            Placeholder = "Search recipes...";

            _inner = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9.5F)
            };
            _inner.GotFocus += (s, e) => { _focused = true; Invalidate(); };
            _inner.LostFocus += (s, e) => { _focused = false; Invalidate(); };
            _inner.TextChanged += (s, e) =>
            {
                Invalidate();
                if (SearchChanged != null) SearchChanged(this, EventArgs.Empty);
            };
            Controls.Add(_inner);
        }

        public void ApplyPalette(ThemePalette theme)
        {
            Theme = theme;
            BackColor = theme.WindowBg;
            _inner.BackColor = theme.InputBg;
            _inner.ForeColor = theme.TextPrimary;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Theme == null) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = Win11Native.CreateRoundedRect(rect, 6f))
            {
                using (SolidBrush b = new SolidBrush(Theme.InputBg))
                {
                    e.Graphics.FillPath(b, path);
                }
                using (Pen p = new Pen(_focused ? Theme.Accent : Theme.InputBorder, 1f))
                {
                    e.Graphics.DrawPath(p, path);
                }
            }

            if (string.IsNullOrEmpty(_inner.Text) && !_focused)
            {
                TextRenderer.DrawText(e.Graphics, Placeholder, _inner.Font, new Rectangle(12, 0, Width - 24, Height), Theme.TextSecondary, TextFormatFlags.VerticalCenter);
            }
        }
    }

    public class FluentToggle : Control
    {
        public bool Checked { get; set; }
        public ThemePalette Theme { get; set; }
        public event EventHandler CheckedChanged;

        public FluentToggle()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(40, 20);
            Cursor = Cursors.Hand;
            Click += (s, e) =>
            {
                Checked = !Checked;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            };
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (Theme == null) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = Win11Native.CreateRoundedRect(rect, (Height - 2f) / 2f))
            {
                if (Checked)
                {
                    using (SolidBrush b = new SolidBrush(Theme.Accent)) e.Graphics.FillPath(b, path);
                }
                else
                {
                    using (SolidBrush b = new SolidBrush(Theme.SubtleBtnBg)) e.Graphics.FillPath(b, path);
                    using (Pen p = new Pen(Theme.TextSecondary, 1f)) e.Graphics.DrawPath(p, path);
                }
            }

            float d = Height - 8f;
            float x = Checked ? (Width - d - 4f) : 4f;
            Color knobColor = Checked ? Theme.AccentText : Theme.TextSecondary;
            using (SolidBrush kb = new SolidBrush(knobColor))
            {
                e.Graphics.FillEllipse(kb, x, 4f, d, d);
            }
        }
    }

    public class FluentRecipeCard : Panel
    {
        private bool _hover;
        private readonly ThemePalette _theme;

        public FluentRecipeCard(ThemePalette theme)
        {
            _theme = theme;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = theme.WindowBg;
            Height = 66;
            Margin = new Padding(0, 0, 0, 6);
        }

        public void SetHover(bool hover)
        {
            if (_hover != hover)
            {
                _hover = hover;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = Win11Native.CreateRoundedRect(rect, 7f))
            {
                using (SolidBrush b = new SolidBrush(_hover ? _theme.CardHoverBg : _theme.CardBg))
                {
                    e.Graphics.FillPath(b, path);
                }
                using (Pen p = new Pen(_theme.CardBorder, 1f))
                {
                    e.Graphics.DrawPath(p, path);
                }
            }
        }
    }

    public class FluentMenuRenderer : ToolStripProfessionalRenderer
    {
        private readonly ThemePalette _theme;
        public FluentMenuRenderer(ThemePalette theme) : base(new FluentColorTable(theme)) { _theme = theme; }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(_theme.MenuBg))
            {
                e.Graphics.FillRectangle(b, e.AffectedBounds);
            }
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen p = new Pen(_theme.MenuBorder, 1f))
            {
                e.Graphics.DrawRectangle(p, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
            }
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF r = new RectangleF(4, 2, e.Item.Width - 8, e.Item.Height - 4);
                using (GraphicsPath path = Win11Native.CreateRoundedRect(r, 4f))
                using (SolidBrush b = new SolidBrush(_theme.NavHoverBg))
                {
                    e.Graphics.FillPath(b, path);
                }
            }
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = _theme.TextPrimary;
            base.OnRenderItemText(e);
        }
    }

    public class FluentColorTable : ProfessionalColorTable
    {
        private readonly ThemePalette _theme;
        public FluentColorTable(ThemePalette theme) { _theme = theme; }
        public override Color ToolStripDropDownBackground { get { return _theme.MenuBg; } }
        public override Color ImageMarginGradientBegin { get { return _theme.MenuBg; } }
        public override Color ImageMarginGradientMiddle { get { return _theme.MenuBg; } }
        public override Color ImageMarginGradientEnd { get { return _theme.MenuBg; } }
        public override Color SeparatorDark { get { return _theme.CardBorder; } }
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
                Size = new Size(460, 250);
                StartPosition = FormStartPosition.CenterScreen;
                BackColor = theme.CardBg;
                Load += (s, e) => Win11Native.ApplyWin11Frame(this, theme.IsDark);
            }

            BuildCard(title, message, category, iconPath);
        }

        private void BuildCard(string title, string message, string category, string iconPath)
        {
            int cardW = _fullscreen ? 560 : Width;
            int cardH = _fullscreen ? 310 : Height;

            Panel card = new Panel
            {
                Size = new Size(cardW, cardH),
                BackColor = _fullscreen ? _theme.OverlayDim : _theme.CardBg,
                Location = _fullscreen ? new Point((Width - cardW) / 2, (Height - cardH) / 2) : new Point(0, 0)
            };

            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                RectangleF r = new RectangleF(0.5f, 0.5f, card.Width - 1.5f, card.Height - 1.5f);
                using (GraphicsPath path = Win11Native.CreateRoundedRect(r, 10f))
                {
                    using (SolidBrush b = new SolidBrush(_theme.CardBg)) e.Graphics.FillPath(b, path);
                    using (Pen p = new Pen(_theme.CardBorder, 1f)) e.Graphics.DrawPath(p, path);
                }
            };

            int pad = _fullscreen ? 32 : 24;

            PictureBox pic = new PictureBox { Size = new Size(32, 32), Location = new Point(pad, pad), SizeMode = PictureBoxSizeMode.Zoom, BackColor = _theme.CardBg };
            if (File.Exists(iconPath))
            {
                try { using (var ms = new MemoryStream(File.ReadAllBytes(iconPath))) { pic.Image = Image.FromStream(ms); } } catch { }
            }

            Label lblBadge = new Label
            {
                Text = ("WINFLOW · " + (string.IsNullOrEmpty(category) ? "SHORTCUT" : category)).ToUpperInvariant(),
                ForeColor = _theme.Accent,
                BackColor = _theme.CardBg,
                Font = new Font("Segoe UI Semibold", 8.2F),
                AutoSize = true,
                Location = new Point(pad + 42, pad + 8)
            };

            Label lblTitle = new Label
            {
                Text = title,
                ForeColor = _theme.TextPrimary,
                BackColor = _theme.CardBg,
                Font = new Font("Segoe UI Semibold", _fullscreen ? 17F : 14F),
                Location = new Point(pad, pad + 48),
                Size = new Size(cardW - pad * 2, _fullscreen ? 38 : 32),
                AutoEllipsis = true
            };

            Label lblMsg = new Label
            {
                Text = message,
                ForeColor = _theme.TextSecondary,
                BackColor = _theme.CardBg,
                Font = new Font("Segoe UI", _fullscreen ? 11F : 10F),
                Location = new Point(pad, pad + (_fullscreen ? 92 : 84)),
                Size = new Size(cardW - pad * 2, _fullscreen ? 110 : 80)
            };

            FluentButton btnDone = new FluentButton
            {
                Text = _fullscreen ? "Acknowledge" : "Done",
                NormalColor = _theme.Accent,
                HoverColor = _theme.AccentHover,
                ForeColor = _theme.AccentText,
                Size = new Size(124, 34),
                Location = new Point(cardW - pad - 124, cardH - pad - 34),
                Font = new Font("Segoe UI Semibold", 9.2F)
            };
            btnDone.Click += (s, e) => Close();

            FluentButton btnSnooze = new FluentButton
            {
                Text = "Snooze 5m",
                NormalColor = _theme.SubtleBtnBg,
                HoverColor = _theme.SubtleBtnHoverBg,
                BorderColor = _theme.CardBorder,
                ShowBorder = true,
                ForeColor = _theme.TextPrimary,
                Size = new Size(106, 34),
                Location = new Point(cardW - pad - 240, cardH - pad - 34)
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
        private readonly List<FluentButton> _navButtons = new List<FluentButton>();
        private FluentButton _btnNavGeneral;
        private FluentButton _btnNavRecipes;
        private FluentButton _btnNavNotify;
        private FluentButton _btnNavHistory;
        private FluentButton _btnNavSettings;
        private FluentButton _btnHelp;
        private FluentButton _btnGitHub;

        private Panel _mainHost;
        private Panel _viewGeneral;
        private Panel _viewRecipes;
        private Panel _viewNotify;
        private Panel _viewHistory;
        private Panel _viewSettings;

        private FluentSearchBox _searchBox;
        private FluentButton _btnRefresh;
        private Label _lblCount;
        private FluentButton _btnCreate;
        private FlowLayoutPanel _cardsFlow;

        private TextBox _txtTitle;
        private TextBox _txtMessage;
        private ComboBox _cmbCategory;
        private ComboBox _cmbDisplayMode;
        private CheckBox _chkSilent;
        private FluentButton _btnSendQuick;

        private ListBox _historyList;
        private Label _lblGeneralStats;
        private ComboBox _cmbTheme;
        private CheckBox _chkStartup;

        private readonly Dictionary<string, System.Windows.Forms.Timer> _timers = new Dictionary<string, System.Windows.Forms.Timer>();
        private readonly List<Recipe> _recipes = new List<Recipe>();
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
            Text = "WinFlow";
            Size = new Size(960, 620);
            MinimumSize = new Size(820, 520);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5F);
            DoubleBuffered = true;

            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            Load += (s, e) => Win11Native.ApplyWin11Frame(this, _theme.IsDark);

            // Left Sidebar
            _sidebar = new Panel { Dock = DockStyle.Left, Width = 216 };

            PictureBox logoBox = new PictureBox { Size = new Size(32, 32), Location = new Point(16, 18), SizeMode = PictureBoxSizeMode.Zoom };
            if (File.Exists(_iconPngPath))
            {
                try { using (var ms = new MemoryStream(File.ReadAllBytes(_iconPngPath))) { logoBox.Image = Image.FromStream(ms); } } catch { }
            }

            _lblBrand = new Label { Text = "WinFlow", Font = new Font("Segoe UI Semibold", 12.5F), AutoSize = true, Location = new Point(56, 15) };
            _lblVersion = new Label { Text = "v1.0.0", Font = new Font("Segoe UI", 8.2F), AutoSize = true, Location = new Point(57, 36) };

            _btnNavGeneral = CreateNavButton("  General", 74, 0);
            _btnNavRecipes = CreateNavButton("  Shortcut Recipes", 114, 1);
            _btnNavNotify = CreateNavButton("  Quick Notification", 154, 2);
            _btnNavHistory = CreateNavButton("  History", 194, 3);
            _btnNavSettings = CreateNavButton("  Settings", 234, 4);

            _btnHelp = new FluentButton { Text = "  Help & feedback", TextAlign = ContentAlignment.MiddleLeft, Size = new Size(192, 34), Location = new Point(12, 496), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            _btnHelp.Click += (s, e) => Process.Start("https://github.com/atulnotaka/WinFlow/issues");

            _btnGitHub = new FluentButton { Text = "  GitHub", TextAlign = ContentAlignment.MiddleLeft, Size = new Size(192, 34), Location = new Point(12, 534), Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
            _btnGitHub.Click += (s, e) => Process.Start("https://github.com/atulnotaka/WinFlow");

            _sidebar.Controls.AddRange(new Control[]
            {
                logoBox, _lblBrand, _lblVersion,
                _btnNavGeneral, _btnNavRecipes, _btnNavNotify, _btnNavHistory, _btnNavSettings,
                _btnHelp, _btnGitHub
            });
            Controls.Add(_sidebar);

            _mainHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(26, 20, 26, 20) };
            Controls.Add(_mainHost);
            _mainHost.BringToFront();

            BuildGeneralView();
            BuildRecipesView();
            BuildNotifyView();
            BuildHistoryView();
            BuildSettingsView();

            SwitchTab(1);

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

        private FluentButton CreateNavButton(string text, int y, int tabIdx)
        {
            FluentButton btn = new FluentButton
            {
                Text = text,
                TextAlign = ContentAlignment.MiddleLeft,
                Size = new Size(192, 36),
                Location = new Point(12, y),
                Font = new Font("Segoe UI", 9.5F),
                CornerRadius = 6f
            };
            btn.Click += (s, e) => SwitchTab(tabIdx);
            _navButtons.Add(btn);
            return btn;
        }

        private void BuildGeneralView()
        {
            _viewGeneral = new Panel { Dock = DockStyle.Fill };
            Label h = new Label { Text = "General", Font = new Font("Segoe UI Semibold", 19F), AutoSize = true, Location = new Point(0, 0) };
            Label sub = new Label { Text = "Overview of your local Windows shortcuts and automations.", Font = new Font("Segoe UI", 9.5F), AutoSize = true, Location = new Point(2, 38) };
            _lblGeneralStats = new Label { Text = "Loading...", Font = new Font("Segoe UI", 10F), Location = new Point(2, 82), Size = new Size(620, 120) };
            _viewGeneral.Controls.AddRange(new Control[] { h, sub, _lblGeneralStats });
            _mainHost.Controls.Add(_viewGeneral);
        }

        private void BuildRecipesView()
        {
            _viewRecipes = new Panel { Dock = DockStyle.Fill };

            Panel toolbar = new Panel { Location = new Point(0, 0), Size = new Size(690, 42), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };

            _searchBox = new FluentSearchBox { Location = new Point(0, 4), Width = 280, Anchor = AnchorStyles.Top | AnchorStyles.Left };
            _searchBox.SearchChanged += (s, e) => RenderRecipeCards();

            _btnRefresh = new FluentButton { Text = "↻", Size = new Size(34, 34), Location = new Point(290, 4), ShowBorder = true, Font = new Font("Segoe UI", 11F) };
            _btnRefresh.Click += (s, e) => LoadRecipes();

            _lblCount = new Label { Text = "0 recipes", AutoSize = true, Location = new Point(336, 12), Font = new Font("Segoe UI", 9.2F) };

            _btnCreate = new FluentButton { Text = "+ Create recipe", Size = new Size(134, 34), Location = new Point(556, 4), Anchor = AnchorStyles.Top | AnchorStyles.Right, Font = new Font("Segoe UI Semibold", 9.2F) };
            _btnCreate.Click += (s, e) => ShowRecipeDialog(null);

            toolbar.Controls.AddRange(new Control[] { _searchBox, _btnRefresh, _lblCount, _btnCreate });

            _cardsFlow = new FlowLayoutPanel
            {
                Location = new Point(0, 52),
                Size = new Size(690, 480),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false
            };
            _cardsFlow.SizeChanged += (s, e) => ResizeCards();

            _viewRecipes.Controls.AddRange(new Control[] { toolbar, _cardsFlow });
            _mainHost.Controls.Add(_viewRecipes);
        }

        private void BuildNotifyView()
        {
            _viewNotify = new Panel { Dock = DockStyle.Fill };
            Label h = new Label { Text = "Quick Notification", Font = new Font("Segoe UI Semibold", 19F), AutoSize = true, Location = new Point(0, 0) };
            Label sub = new Label { Text = "Trigger a Center Popup, Full-Screen Focus overlay, or Windows Action Center Toast.", Font = new Font("Segoe UI", 9.5F), AutoSize = true, Location = new Point(2, 38) };

            Label l1 = new Label { Text = "Title", Location = new Point(2, 80), AutoSize = true, Font = new Font("Segoe UI Semibold", 9.2F) };
            _txtTitle = new TextBox { Location = new Point(2, 102), Width = 480, BorderStyle = BorderStyle.FixedSingle, Text = "Focus Check, {user}" };

            Label l2 = new Label { Text = "Message ({user}, {time}, {date}, {battery}, {computer})", Location = new Point(2, 140), AutoSize = true, Font = new Font("Segoe UI Semibold", 9.2F) };
            _txtMessage = new TextBox { Location = new Point(2, 162), Width = 480, Height = 76, Multiline = true, BorderStyle = BorderStyle.FixedSingle, Text = "Time is {time} · Battery is at {battery}." };

            Label l3 = new Label { Text = "Popup Style", Location = new Point(2, 254), AutoSize = true, Font = new Font("Segoe UI Semibold", 9.2F) };
            _cmbDisplayMode = new ComboBox { Location = new Point(2, 276), Width = 232, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbDisplayMode.Items.AddRange(new object[] { "Center Screen Popup", "Full-Screen (Dimmed Focus)", "Windows Action Center Toast" });
            _cmbDisplayMode.SelectedIndex = 0;

            Label l4 = new Label { Text = "Category", Location = new Point(250, 254), AutoSize = true, Font = new Font("Segoe UI Semibold", 9.2F) };
            _cmbCategory = new ComboBox { Location = new Point(250, 276), Width = 232, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbCategory.Items.AddRange(new object[] { "shortcut", "productivity", "health", "system", "special" });
            _cmbCategory.SelectedIndex = 0;

            _chkSilent = new CheckBox { Text = "Silent (no toast sound)", Location = new Point(2, 316), AutoSize = true };

            _btnSendQuick = new FluentButton { Text = "Send Notification", Size = new Size(160, 36), Location = new Point(2, 354), Font = new Font("Segoe UI Semibold", 9.2F) };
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
            Label h = new Label { Text = "History", Font = new Font("Segoe UI Semibold", 19F), AutoSize = true, Location = new Point(0, 0) };
            Label sub = new Label { Text = "Recent notifications and shortcut triggers from this session.", Font = new Font("Segoe UI", 9.5F), AutoSize = true, Location = new Point(2, 38) };
            _historyList = new ListBox { Location = new Point(0, 76), Size = new Size(670, 430), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, BorderStyle = BorderStyle.FixedSingle };
            _viewHistory.Controls.AddRange(new Control[] { h, sub, _historyList });
            _mainHost.Controls.Add(_viewHistory);
        }

        private void BuildSettingsView()
        {
            _viewSettings = new Panel { Dock = DockStyle.Fill };
            Label h = new Label { Text = "Settings", Font = new Font("Segoe UI Semibold", 19F), AutoSize = true, Location = new Point(0, 0) };
            Label sub = new Label { Text = "Customize Windows 11 appearance and startup behavior.", Font = new Font("Segoe UI", 9.5F), AutoSize = true, Location = new Point(2, 38) };

            Label lt = new Label { Text = "App Theme (Windows 11 Light / Dark)", Location = new Point(2, 86), AutoSize = true, Font = new Font("Segoe UI Semibold", 9.2F) };
            _cmbTheme = new ComboBox { Location = new Point(2, 110), Width = 240, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbTheme.Items.AddRange(new object[] { "Follow Windows System", "Windows 11 Light", "Windows 11 Dark" });
            _cmbTheme.SelectedIndex = 0;
            _cmbTheme.SelectedIndexChanged += (s, e) =>
            {
                _themePref = (ThemePreference)_cmbTheme.SelectedIndex;
                _theme = ThemePalette.Get(_themePref);
                ApplyTheme();
            };

            _chkStartup = new CheckBox { Text = "Start WinFlow automatically when signing into Windows", Location = new Point(2, 160), AutoSize = true, Checked = IsStartupEnabled() };
            _chkStartup.CheckedChanged += (s, e) => SetStartupEnabled(_chkStartup.Checked);

            _viewSettings.Controls.AddRange(new Control[] { h, sub, lt, _cmbTheme, _chkStartup });
            _mainHost.Controls.Add(_viewSettings);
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
                _navButtons[i].IsActiveNav = active;
                _navButtons[i].NormalColor = Color.Transparent;
                _navButtons[i].HoverColor = _theme.NavHoverBg;
                _navButtons[i].IndicatorColor = _theme.Accent;
                _navButtons[i].ForeColor = active ? _theme.TextPrimary : _theme.TextSecondary;
                _navButtons[i].Invalidate();
            }
        }

        private void ApplyTheme()
        {
            Win11Native.ApplyWin11Frame(this, _theme.IsDark);

            BackColor = _theme.WindowBg;
            ForeColor = _theme.TextPrimary;
            _sidebar.BackColor = _theme.SidebarBg;
            _lblBrand.ForeColor = _theme.TextPrimary;
            _lblVersion.ForeColor = _theme.TextSecondary;

            foreach (FluentButton b in new[] { _btnHelp, _btnGitHub })
            {
                b.NormalColor = Color.Transparent;
                b.HoverColor = _theme.NavHoverBg;
                b.ForeColor = _theme.TextSecondary;
                b.Invalidate();
            }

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

            _searchBox.ApplyPalette(_theme);
            _lblCount.ForeColor = _theme.TextSecondary;

            _btnRefresh.NormalColor = _theme.SubtleBtnBg;
            _btnRefresh.HoverColor = _theme.SubtleBtnHoverBg;
            _btnRefresh.BorderColor = _theme.CardBorder;
            _btnRefresh.ForeColor = _theme.TextPrimary;
            _btnRefresh.Invalidate();

            _btnCreate.NormalColor = _theme.Accent;
            _btnCreate.HoverColor = _theme.AccentHover;
            _btnCreate.ForeColor = _theme.AccentText;
            _btnCreate.Invalidate();

            _btnSendQuick.NormalColor = _theme.Accent;
            _btnSendQuick.HoverColor = _theme.AccentHover;
            _btnSendQuick.ForeColor = _theme.AccentText;
            _btnSendQuick.Invalidate();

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

            _lblCount.Text = string.Format("{0} recipes", _recipes.Count);
            RenderRecipeCards();
            RebuildTrayMenu();
            _lblGeneralStats.Text = string.Format("• Loaded Recipes: {0}\r\n• Active Background Schedules: {1}\r\n• Recipes Folder: {2}", _recipes.Count, _timers.Count, _recipesDir);
        }

        private void RenderRecipeCards()
        {
            if (_cardsFlow == null) return;
            _cardsFlow.SuspendLayout();
            _cardsFlow.Controls.Clear();

            string query = (_searchBox != null ? _searchBox.SearchText : "").Trim().ToLowerInvariant();
            int cardWidth = Math.Max(520, _cardsFlow.ClientSize.Width - 20);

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
            int cardWidth = Math.Max(520, _cardsFlow.ClientSize.Width - 20);
            foreach (Control c in _cardsFlow.Controls)
            {
                c.Width = cardWidth;
            }
        }

        private Panel CreateRecipeCard(Recipe r, int width)
        {
            FluentRecipeCard card = new FluentRecipeCard(_theme) { Width = width };

            string cat = string.IsNullOrEmpty(r.category) ? "shortcut" : r.category;
            string mode = string.IsNullOrEmpty(r.displayMode) ? "center" : r.displayMode;
            bool isEnabled = !r.enabled.HasValue || r.enabled.Value;

            Label lblName = new Label
            {
                Text = r.name,
                Font = new Font("Segoe UI Semibold", 10F),
                ForeColor = _theme.TextPrimary,
                BackColor = Color.Transparent,
                AutoSize = true,
                Location = new Point(18, 13)
            };

            string subText = string.Format("{0}  ·  {1}", r.message ?? r.title ?? "", char.ToUpper(cat[0]) + cat.Substring(1));
            Label lblSub = new Label
            {
                Text = subText,
                Font = new Font("Segoe UI", 8.6F),
                ForeColor = _theme.TextSecondary,
                BackColor = Color.Transparent,
                Location = new Point(18, 35),
                Size = new Size(width - 240, 18),
                AutoEllipsis = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            string metaTop = mode == "fullscreen" ? "Full-Screen" : (mode == "toast" ? "Win Toast" : "Center Popup");
            string metaBottom = r.intervalMinutes > 0 ? ("Every " + r.intervalMinutes + "m") : "Manual";

            Label lblMeta1 = new Label
            {
                Text = metaTop,
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = _theme.TextSecondary,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(92, 18),
                Location = new Point(width - 210, 13),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            Label lblMeta2 = new Label
            {
                Text = metaBottom,
                Font = new Font("Segoe UI", 8.2F),
                ForeColor = _theme.TextSecondary,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleRight,
                Size = new Size(92, 18),
                Location = new Point(width - 210, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            FluentToggle toggle = new FluentToggle
            {
                Checked = isEnabled,
                Theme = _theme,
                Location = new Point(width - 104, 23),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            toggle.CheckedChanged += (s, e) =>
            {
                r.enabled = toggle.Checked;
                SaveRecipe(r);
                LoadRecipes();
            };

            FluentButton btnMore = new FluentButton
            {
                Text = "•••",
                NormalColor = Color.Transparent,
                HoverColor = _theme.SubtleBtnHoverBg,
                ForeColor = _theme.TextSecondary,
                Size = new Size(34, 30),
                Location = new Point(width - 50, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Font = new Font("Segoe UI", 9F)
            };

            ContextMenuStrip menu = new ContextMenuStrip { Renderer = new FluentMenuRenderer(_theme), ShowImageMargin = false };
            menu.Items.Add("Run Now", null, (s, e) => TriggerNotification(r.name, r.title, r.message, cat, r.sound ?? "Default", mode));
            menu.Items.Add("Edit", null, (s, e) => ShowRecipeDialog(r));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Delete", null, (s, e) =>
            {
                if (MessageBox.Show("Delete recipe '" + r.name + "'?", "WinFlow", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    string path = Path.Combine(_recipesDir, r.name + ".json");
                    if (File.Exists(path)) File.Delete(path);
                    LoadRecipes();
                }
            });

            btnMore.Click += (s, e) => menu.Show(btnMore, new Point(0, btnMore.Height));

            EventHandler enter = (s, e) => card.SetHover(true);
            EventHandler leave = (s, e) => card.SetHover(false);
            card.MouseEnter += enter;
            card.MouseLeave += leave;
            card.DoubleClick += (s, e) => TriggerNotification(r.name, r.title, r.message, cat, r.sound ?? "Default", mode);

            card.Controls.AddRange(new Control[] { lblName, lblSub, lblMeta1, lblMeta2, toggle, btnMore });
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
                dlg.Text = isEdit ? "Edit Recipe" : "Create Recipe";
                dlg.Size = new Size(440, 410);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = _theme.WindowBg;
                dlg.ForeColor = _theme.TextPrimary;
                dlg.Load += (s, e) => Win11Native.ApplyWin11Frame(dlg, _theme.IsDark);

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

                FluentButton btnSave = new FluentButton { Text = "Save Recipe", NormalColor = _theme.Accent, HoverColor = _theme.AccentHover, ForeColor = _theme.AccentText, Size = new Size(130, 36), Location = new Point(274, 310), Font = new Font("Segoe UI Semibold", 9.2F) };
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
                };

                NotificationPopupForm popup = new NotificationPopupForm(title, message, category, _iconPngPath, _theme, isFullscreen, onSnooze);
                popup.Show();
                popup.Activate();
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
