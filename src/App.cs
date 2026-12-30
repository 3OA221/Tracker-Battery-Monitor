using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.Windows.Shapes.Path;

[assembly: AssemblyTitle("Tracker Battery Monitor")]
[assembly: AssemblyProduct("Tracker Battery Monitor")]
[assembly: AssemblyVersion("1.1.0.0")]
// Shown in the .exe's Properties. The font asks for this line, nothing else in here is someone else's work.
[assembly: AssemblyCopyright("Geist font: Copyright 2024 The Geist Project Authors (https://github.com/vercel/geist-font), SIL Open Font License 1.1, https://openfontlicense.org")]

namespace TBM
{
    public static class Look
    {
        public static readonly Brush Win = B("#141518"), Ink = B("#F6F7F8"), Text = B("#CFD2D6"), Soft = B("#8D9299"), Box = B("#4B4F56"), Line = B("#292C31"), Hover = B("#202327"), Press = B("#2B2E33"),
            Blue = B("#3FB0EA"), Amber = B("#F5A93A"), White = B("#E6E8EA"), White2 = B("#A6ABB1");
        public static readonly FontFamily Geist = new FontFamily(new Uri("pack://application:,,,/"), "./fonts/#Geist, Segoe UI");
        static ResourceDictionary styles;

        static Brush B(string c) { var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(c)); b.Freeze(); return b; }
        public static Style Style(string key) { if (styles == null) using (Stream s = Res("styles.xaml")) styles = (ResourceDictionary)XamlReader.Load(s); return (Style)styles[key]; }
        public static Stream Res(string name) { return Assembly.GetExecutingAssembly().GetManifestResourceStream(name); }

        // Every hover note in the app's own look, quick, and beside what it is about. Windows would keep it open all the way from the text to the note, so also over the value between them.
        // So the app opens and closes its notes itself.
        public static void Tips(Application app)
        {
            var s = new Style(typeof(ToolTip), Style("Tip")); s.Setters.Add(new Setter(Control.FontFamilyProperty, Geist)); app.Resources[typeof(ToolTip)] = s;
            ToolTipService.InitialShowDelayProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(150));
            EventManager.RegisterClassHandler(typeof(FrameworkElement), ToolTipService.ToolTipOpeningEvent, new ToolTipEventHandler((o, e) => { if (o == e.Source) { e.Handled = true; Note((FrameworkElement)o); } }));
            app.Deactivated += (o, e) => Hide();
        }

        public static ToolTip Shown; static FrameworkElement about;
        public static void Note(FrameworkElement e)
        {
            Hide(); Beside(e); about = e;
            Shown = new ToolTip { Content = e.ToolTip, PlacementTarget = ToolTipService.GetPlacementTarget(e) ?? e, Placement = ToolTipService.GetPlacement(e), HorizontalOffset = ToolTipService.GetHorizontalOffset(e), IsOpen = true };
            e.MouseLeave += Left; e.PreviewMouseDown += Left; e.LostKeyboardFocus += Left; e.Unloaded += Left;
        }
        static void Left(object o, RoutedEventArgs e) { Hide(); }
        static void Hide()
        {
            if (Shown == null) return;
            Shown.IsOpen = false; Shown = null; about.MouseLeave -= Left; about.PreviewMouseDown -= Left; about.LostKeyboardFocus -= Left; about.Unloaded -= Left;
        }

        // Snug to the right of the text or field. A row's icon has its note on the left, or it would cover the name.
        public static void Beside(FrameworkElement e)
        {
            var about = (FrameworkElement)(ToolTipService.GetPlacementTarget(e) ?? e); bool left = about is Border; var src = PresentationSource.FromVisual(about);
            if (!left && src != null) // no room on the right of the screen. Windows would flip it too, but over the field
            {
                Point end = about.PointToScreen(new Point(about.ActualWidth, 0)); var area = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point((int)end.X - 1, (int)end.Y)).WorkingArea;
                left = end.X + 312 * src.CompositionTarget.TransformToDevice.M11 > area.Right;
            }
            ToolTipService.SetPlacement(e, left ? PlacementMode.Left : PlacementMode.Right); ToolTipService.SetHorizontalOffset(e, left ? -6 : 6);
        }

        public static TextBlock T(string text, Brush color, double size = 14, bool bold = false)
        {
            return new TextBlock { Text = text, Foreground = color, FontSize = size, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center };
        }

        // Root of every window: Geist, tabular figures and the same frame.
        public static Border Frame(UIElement child, Brush line)
        {
            var b = new Border { Background = Win, BorderBrush = line, BorderThickness = new Thickness(1), Child = child, UseLayoutRounding = true, SnapsToDevicePixels = true };
            System.Windows.Documents.TextElement.SetFontFamily(b, Geist);
            System.Windows.Documents.TextElement.SetFontSize(b, 14);
            System.Windows.Documents.Typography.SetNumeralAlignment(b, FontNumeralAlignment.Tabular);
            TextOptions.SetTextFormattingMode(b, TextFormattingMode.Ideal);
            b.MouseLeftButtonDown += (s, e) => Leave(b);
            return b;
        }

        // The colour never changes, only the State text does.
        public static FrameworkElement Icon(string[] icon, double size)
        {
            var c = new Canvas { Width = 24, Height = 24 };
            if (icon[3] != "") c.Children.Add(Lines(icon[3], 24, 1.9, White2));
            c.Children.Add(new Path { Data = Geometry.Parse(icon[2]), Fill = White });
            if (icon[5] != "") c.Children.Add(new Path { Data = Geometry.Parse(icon[5]), Fill = B(icon[6]) });
            var box = new Viewbox { Width = size, Height = size, Child = c, RenderTransformOrigin = new Point(0.5, 0.5) };
            if (icon[4] != "") box.RenderTransform = new ScaleTransform(-1, 1);
            return box;
        }

        public static Path Lines(string data, double size, double width, Brush color)
        {
            return new Path { Data = Geometry.Parse(data), Stroke = color, StrokeThickness = width, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, Width = size, Height = size };
        }

        public const string Cross = "M4 4 14 14M14 4 4 14", Dash = "M4 9H14", Info = "M9 1.5A7.5 7.5 0 1 1 9 16.5A7.5 7.5 0 1 1 9 1.5M9 8.3V12.6M9 5.4V5.5", More = "M7 4.5 11.5 9 7 13.5", Back = "M4 3.8V7.3H7.5M4.3 7.1A5.6 5.6 0 1 1 3.7 10.6",
            Again = "M15.3 3V7H11.3M15.29 7A6.6 6.6 0 0 0 3.59 5.21M2.7 15V11H6.7M2.71 11A6.6 6.6 0 0 0 14.41 12.79", Swap = "M1.5 4H10.5M7.8 1.3 10.5 4M10.5 8H1.5M4.2 10.7 1.5 8", // Swap is 12 wide
            Before = "M11 4.5 6.5 9 11 13.5", YearBefore = "M8.5 4.5 4 9 8.500 13.5M13.5 4.5 9 9 13.5 13.5", YearAfter = "M4.5 4.5 9 9 4.5 13.5M9.5 4.5 14 9 9.5 13.5", Month = "M3 4.5H15V15H3ZM3 8H15M6 2.5V5.5M12 2.5V5.5", Tune = "M2.5 5.5H9.5M13.5 5.5H15.5M11.5 3.5A2 2 0 1 1 11.5 7.5A2 2 0 1 1 11.5 3.5M2.5 12.5H4.5M8.5 12.5H15.5M6.5 10.5A2 2 0 1 1 6.5 14.5A2 2 0 1 1 6.5 10.5";

        // Clicking into a field, or tabbing to it, selects all of it, so typing replaces it. A second click in a name puts the cursor there.
        public static TextBox Field(string name, bool number = false)
        {
            var t = new TextBox { Style = Style("Field") }; AutomationProperties.SetName(t, name);
            if (number) { t.Width = 44; t.Padding = new Thickness(0); t.TextAlignment = TextAlignment.Center; }
            t.PreviewMouseLeftButtonDown += (s, e) => { if (number || !t.IsKeyboardFocusWithin) { e.Handled = true; t.Focus(); t.SelectAll(); } }; // a full number field without a selection takes no digits
            t.ContextMenu = null; // it would take the focus, and that saves the field
            t.GotKeyboardFocus += (s, e) => t.SelectAll();
            return t;
        }
        public static void Fill(TextBox t, string text) { t.Tag = text; if (t.Text != text) { t.Text = text; t.CaretIndex = text.Length; } }
        public static bool Typed(TextBox t) { return t.Text != (string)t.Tag; }
        // Leaves the field, as clicking next to it does.
        public static void Leave(DependencyObject o) { Window w = System.Windows.Window.GetWindow(o); if (w == null) return; FocusManager.SetFocusedElement(w, w); Keyboard.Focus(w); }

        public static Button Glyph(string data, string name, Action click)
        {
            Button b = Button(Lines(data, 18, 1.6, Ink), Ink, new Thickness(0), click); b.Width = 34; b.Height = 32; b.HorizontalContentAlignment = HorizontalAlignment.Center;
            AutomationProperties.SetName(b, name); if (data != Cross && data != Dash) b.ToolTip = name; return b;
        }

        // A calendar that drops down from a button. Today is the last day it offers.
        public static Popup Calendar(Button under, Func<DateTime?> get, Action<DateTime> pick)
        {
            var p = new Popup { PlacementTarget = under, Placement = PlacementMode.Bottom, VerticalOffset = 4, StaysOpen = false, AllowsTransparency = true };
            var title = T("", Ink, 14, true); title.HorizontalAlignment = HorizontalAlignment.Center; var days = new UniformGrid { Columns = 7, Rows = 7 };
            DateTime month = DateTime.Today; int start = (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek; Button focus = null; Action close = () => { p.IsOpen = false; under.Focus(); };
            Action<DateTime> show = to =>
            {
                DateTime now = DateTime.Today, first = new DateTime(2010, 1, 1); month = to > now ? now : to < first ? first : to; month = month.AddDays(1 - month.Day);
                DateTime? chosen = get(); title.Text = month.ToString("MMMM yyyy", CultureInfo.InvariantCulture); days.Children.Clear(); focus = null;
                for (int i = 0; i < 7; i++) { var t = T(((DayOfWeek)((start + i) % 7)).ToString().Substring(0, 2), Soft, 12); t.HorizontalAlignment = HorizontalAlignment.Center; days.Children.Add(t); }
                for (int i = ((int)month.DayOfWeek - start + 7) % 7; i > 0; i--) days.Children.Add(new Border());
                for (DateTime x = month; x.Month == month.Month; x = x.AddDays(1))
                {
                    DateTime day = x; Button b = Button(day.Day.ToString(), day > now ? Box : day == chosen ? Ink : Text, new Thickness(0), () => { close(); pick(day); });
                    b.Width = 34; b.Height = 32; b.HorizontalContentAlignment = HorizontalAlignment.Center; b.IsEnabled = day <= now; AutomationProperties.SetName(b, day.ToString("d MMMM yyyy", CultureInfo.InvariantCulture));
                    if (day == chosen) { b.Background = Press; b.BorderBrush = Box; b.BorderThickness = new Thickness(1); }
                    if (focus == null || day == chosen) focus = b; days.Children.Add(b);
                }
            };
            var top = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            Action<string, string, int, Dock> arrow = (data, name, months, side) => { Button b = Glyph(data, name, () => show(month.AddMonths(months))); b.ToolTip = null; DockPanel.SetDock(b, side); top.Children.Add(b); };
            arrow(YearBefore, "Previous year", -12, Dock.Left); arrow(Before, "Previous month", -1, Dock.Left); arrow(YearAfter, "Next year", 12, Dock.Right); arrow(More, "Next month", 1, Dock.Right); top.Children.Add(title);
            var all = new StackPanel { Margin = new Thickness(10) }; all.Children.Add(top); all.Children.Add(days);
            Border frame = Frame(all, Box); frame.CornerRadius = new CornerRadius(6); p.Child = frame;
            frame.MouseLeftButtonDown += (s, e) => { e.Handled = true; focus.Focus(); }; // or it would drag the window, and Esc would close the details
            frame.KeyDown += (s, e) => { if (e.Key == Key.Escape) { e.Handled = true; close(); } };
            p.Opened += (s, e) => { under.IsHitTestVisible = false; focus.Focus(); }; p.Closed += (s, e) => under.IsHitTestVisible = true; // a click on the button closes it instead of opening it again
            under.Click += (s, e) => { show(get() ?? DateTime.Today); p.IsOpen = true; };
            return p;
        }

        public static Button Button(object content, Brush color, Thickness pad, Action click)
        {
            var b = new Button { Content = content, Style = Style("Flat"), Foreground = color, Padding = pad };
            b.Click += (s, e) => click();
            return b;
        }

        [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(IntPtr h, int attribute, ref int value, int size);

        public static void Window(Window w)
        {
            w.WindowStyle = WindowStyle.None; w.ResizeMode = ResizeMode.CanMinimize; w.Background = Win;
            w.SourceInitialized += (s, e) => { int round = 2; DwmSetWindowAttribute(new WindowInteropHelper(w).Handle, 33, ref round, 4); }; // rounded corners on Windows 11, ignored before
        }
    }

    class Row
    {
        public string Id; public Border Root, Icon; public TextBox Name; public TextBlock Hint, State, Level, Left, Full; public Button More;
    }

    public class Main
    {
        public readonly Border Root;
        public readonly Reader Reader;
        public string Problem;
        public Func<Border, string, bool, Action> Show; // opens a dialog, in the middle or where the last one that stays was put, and returns how to close it
        public Action Reload; public readonly Button Again; bool spinning;
        // The refresh icon turns while the app reads, and finishes its half turn, after which it looks the same.
        public void Spin(bool on)
        {
            if (on == spinning) return;
            spinning = on; bool moves = SystemParameters.ClientAreaAnimation; Again.Opacity = on && !moves ? 0.5 : 1; if (!moves) return;
            var turn = (RotateTransform)((Path)Again.Content).RenderTransform; DependencyProperty angle = RotateTransform.AngleProperty;
            if (on) { turn.BeginAnimation(angle, new System.Windows.Media.Animation.DoubleAnimation(0, 360, TimeSpan.FromSeconds(0.9)) { RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever }); return; }
            double to = Math.Ceiling(turn.Angle / 180) * 180; var end = new System.Windows.Media.Animation.DoubleAnimation(to, TimeSpan.FromSeconds((to - turn.Angle) / 400));
            end.Completed += (s, e) => { if (!spinning) turn.BeginAnimation(angle, null); }; turn.BeginAnimation(angle, end);
        }
        public Action Close = () => { }, Minimize = () => { }, Drag = () => { };
        readonly string file;
        readonly StackPanel list = new StackPanel();
        readonly TextBlock note = Look.T("", Look.Soft, 13), doing = Look.T("", Look.Soft, 13), session = Look.T("", Look.Soft, 13);
        readonly Dictionary<string, Row> rows = new Dictionary<string, Row>();
        TextBlock last; readonly TextBlock swapName = Look.T("", Look.Soft, 13); Button swap; bool playing; // the last column's name, to click on, or plain while no device is seen
        string down; // the row the mouse button went down on

        public Main(Reader reader, string file)
        {
            Reader = reader; this.file = file;
            var all = new StackPanel();
            var top = new DockPanel { Margin = new Thickness(23, 16, 14, 0), Background = Brushes.Transparent };
            Again = Look.Glyph(Look.Again, "Refresh", () => { if (Reload != null) Reload(); }); var arrows = (Path)Again.Content; arrows.RenderTransform = new RotateTransform(); arrows.RenderTransformOrigin = new Point(0.5, 0.5);
            foreach (var b in new[] { Look.Glyph(Look.Cross, "Close", () => Close()), Look.Glyph(Look.Dash, "Minimise", () => Minimize()), Look.Glyph(Look.Info, "Battery care and information", () => Open(InfoSheet, "Information")), Again }) { DockPanel.SetDock(b, Dock.Right); top.Children.Add(b); }
            top.Children.Add(Look.T("Tracker Battery Monitor", Look.Ink, 18, true));
            top.MouseLeftButtonDown += (s, e) => Drag();
            all.Children.Add(top);
            var head = Cells(); string[] names = { "", "Device", "State", "Battery", "Time left", "To full" };
            for (int i = 1; i < names.Length; i++) { var t = Look.T(names[i], Look.Soft, 13); string tip; if (Tips.TryGetValue(names[i], out tip)) t.ToolTip = tip; t.HorizontalAlignment = HorizontalAlignment.Left; t.Margin = new Thickness(i == 1 ? 11 : 14, 0, 0, 0); Put(head, t, i); last = t; }
            var both = new StackPanel { Orientation = Orientation.Horizontal }; both.Children.Add(swapName); Path two = Look.Lines(Look.Swap, 12, 1, Look.Text); two.Margin = new Thickness(6, 1, 0, 0); both.Children.Add(two);
            swap = Look.Button(both, Look.Soft, new Thickness(2), () => { if (playing) Reader.Store.ToFull = !Reader.Store.ToFull; else Reader.Store.FullAt = !Reader.Store.FullAt; Save(); Refresh(); });
            swap.HorizontalAlignment = HorizontalAlignment.Left; swap.Margin = new Thickness(12, -2, -24, -2); swap.Style = Look.Style("Plain"); Put(head, swap, 5);
            head.Margin = new Thickness(14, 18, 14, 0);
            all.Children.Add(head); all.Children.Add(new Border { Height = 1, Background = Look.Line, Margin = new Thickness(0, 11, 0, 8) }); list.Margin = new Thickness(14, 0, 14, 0); all.Children.Add(list); Ghosts.Margin = list.Margin; all.Children.Add(Ghosts);
            note.Margin = new Thickness(23, 10, 23, 0); note.TextWrapping = TextWrapping.Wrap; all.Children.Add(note);
            var bar = new DockPanel { Margin = new Thickness(23, 11, 23, 12) }; DockPanel.SetDock(session, Dock.Right); bar.Children.Add(session); bar.Children.Add(doing);
            doing.HorizontalAlignment = HorizontalAlignment.Left; doing.ToolTip = "The app reads again every 30 seconds while it's open."; session.ToolTip = "When your devices were last connected in VR and for how long, from SteamVR's log.";
            all.Children.Add(new Border { Child = bar, BorderBrush = Look.Line, BorderThickness = new Thickness(0, 1, 0, 0), Margin = new Thickness(0, 14, 0, 0) });
            Root = Look.Frame(all, Look.Line); Root.Width = 612;
            Root.PreviewMouseLeftButtonDown += (s, e) => down = null;
            Refresh();
        }

        static Grid Cells()
        {
            var g = new Grid();
            foreach (double w in new double[] { 50, 0, 100, 78, 90, 82, 34 }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = w == 0 ? new GridLength(1, GridUnitType.Star) : new GridLength(w) });
            return g;
        }
        // Placeholder rows while there is no device yet, laid out like the real ones, with a light gliding over them.
        public readonly Canvas Ghosts = Waiting();
        static Canvas Waiting()
        {
            var all = new Canvas { Width = 584, Height = 132, IsHitTestVisible = false }; var move = new TranslateTransform(); double[] fade = { 1, 0.6, 0.3 };
            Color dim = (Color)ColorConverter.ConvertFromString("#222529"), lit = (Color)ColorConverter.ConvertFromString("#3F434B");
            for (int i = 0; i < fade.Length; i++)
            {
                var row = new Canvas { Opacity = fade[i] }; Canvas.SetTop(row, i * 44); all.Children.Add(row);
                Action<Rectangle, double, double> put = (r, x, y) => { Canvas.SetLeft(r, x); Canvas.SetTop(r, y); row.Children.Add(r); };
                put(new Rectangle { Width = 146, Height = 32, RadiusX = 5, RadiusY = 5, Stroke = Look.Line }, 54, 5);
                foreach (double[] at in new[] { new double[] { 9, 8, 26, 26, 8 }, new double[] { 65, 15, 92, 12, 4 }, new double[] { 214, 15, 64, 12, 4 }, new double[] { 314, 15, 34, 12, 4 }, new double[] { 392, 15, 52, 12, 4 }, new double[] { 482, 15, 52, 12, 4 } })
                {
                    var light = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, SpreadMethod = GradientSpreadMethod.Repeat, StartPoint = new Point(-at[0], 0), EndPoint = new Point(900 - at[0], 0), Transform = move };
                    light.GradientStops.Add(new GradientStop(dim, 0.25)); light.GradientStops.Add(new GradientStop(lit, 0.5)); light.GradientStops.Add(new GradientStop(dim, 0.75));
                    put(new Rectangle { Width = at[2], Height = at[3], RadiusX = at[4], RadiusY = at[4], Fill = light }, at[0], at[1]);
                }
            }
            var glide = new System.Windows.Media.Animation.DoubleAnimation(-450, 450, TimeSpan.FromSeconds(1.8)) { RepeatBehavior = System.Windows.Media.Animation.RepeatBehavior.Forever }; System.Windows.Media.Animation.Timeline.SetDesiredFrameRate(glide, 30);
            all.IsVisibleChanged += (s, e) => move.BeginAnimation(TranslateTransform.XProperty, all.IsVisible && SystemParameters.ClientAreaAnimation ? glide : null); // still, if Windows has its animations off
            return all;
        }
        static void Put(Grid g, UIElement e, int col, int row = 0) { Grid.SetColumn(e, col); Grid.SetRow(e, row); g.Children.Add(e); }

        // Where each number comes from, shown when you hover over it.
        static readonly Dictionary<string, string> Tips = new Dictionary<string, string> {
            { "Battery", "Read from the device itself. With a ~ it's an estimate." },
            { "Time left", "Playtime until it shuts off, based on how long its full charge lasts." },
            { "To full", "Charging time until 100%, based on how long its full charge takes." },
            { "Lasts until", "The time of day it shuts off if you keep playing." },
            { "Full at", "The time of day it reaches 100% if you keep it charging." },
            { "Full charge lasts", "Playtime from 100% until it shuts off. Blue means the app measured it in VR. You can type your own time, and the next measurement replaces it. The reset button brings back the app's." },
            { "Full charge takes", "Charging time from where it shuts off up to 100%. Blue means the app measured it. Until then it's what the maker says, or the speed of a VIVE Tracker 3.0 on a PC." },
            { "Shuts off at", "The charge at which the device turns itself off. Usually 5 to 7% when it's new, and 13 to 15% after a few years. Set it to what you see yourself, and the reset button brings back the app's guess." },
            { "Measured playtime", "How long a full charge really lasts, measured by the app: the level before you play, the time you played from SteamVR's log, and the level when you plug it in again. Open the app before and after playing, and once while playing if you want it exact." },
            { "Measured charging", "How long a full charge really takes, measured by the app. Keep it open while charging, or open it twice with at least 15% in between." },
            { "Battery condition", "How long a full charge lasts now, compared to a new one." },
            { "New one lasts", "Playtime of a brand new one with a full charge, as the maker states it." },
            { "Battery type", "The kind of battery inside. Lithium-ion ones are built in, so changing one means opening the device." },
            { "Battery capacity", "How much the battery holds when it's new. Look for the same number when you buy a replacement." },
            { "Loses per year", "The playtime it has lost since it was new, divided by its age. Shown once it's a year old." },
            { "Full charge in a year", "How long a full charge should last a year from now, if it keeps losing the same amount." },
            { "Manufacturer Date", "The day the tracker was put together at the factory. It's stored in the tracker, and SteamVR keeps a copy that the app reads." },
            { "Pick a date", "This device doesn't report a date, so pick it yourself. The day you bought it is close enough. The app uses it to work out how long a full charge lasts." },
            { "Model", "The name it gives itself in SteamVR." },
            { "Dongle ID", "The USB receiver it last connected to, from SteamVR's log." },
            { "Firmware", "The date of the software on it. The app can only read this over a USB cable." },
            { "Charging limits", "The fastest it lets itself charge and the voltage it stops at. Set in the factory, read from SteamVR's copy." },
        };

        static readonly string[] Care = {
                "What wears a battery most is sitting full, especially somewhere warm. A year at 100% costs it about 20% of its capacity, a year at 40% only about 4%.",
                "If you're going away for a few weeks, leave your devices at around 80%. For half a year or longer, around 50% is better. Turn them off, and recharge them every six months or so.",
                "Recharging your devices often does no harm. Charging them up from 40% is easier on the battery than draining it completely." },
            Know = {
                "It's normal for devices to turn off before they reach 0%. New ones usually do at 5 to 7%, older ones at 13 to 15%. A device that turns off above 20% has a very worn battery, which is probably due for a replacement.",
                "The app learns your real times, shown in blue. Have it open before and after you play, and for at least 20 minutes while you charge, so it can work out your playtime and charging time.",
                "Some devices can only be read while SteamVR is running. Otherwise the app estimates their charge from your last session and marks it with a ~.",
                "“Not seen” means a device is either off or out of reach. Start SteamVR, or plug the device into your PC. Most USB hubs work too, as long as the port and cable can transfer data." };

        public Border InfoSheet(Func<Action> close)
        {
            var notify = new CheckBox { Style = Look.Style("Tick"), Content = "Notify when all trackers are charged", IsChecked = Reader.Store.Notify, ToolTip = "Works while the app is open or minimised.", HorizontalAlignment = HorizontalAlignment.Left };
            notify.Click += (s, e) => { Reader.Store.Notify = notify.IsChecked == true; Save(); Refresh(); };
            var p = new StackPanel { Margin = new Thickness(0, 0, 8, -8) }; p.Children.Add(Split());
            foreach (string[] part in new[] { Care, Know })
            {
                var h = Look.T(part == Care ? "Battery Care" : "Knowledge base", Look.Ink, 16, true); h.Margin = new Thickness(0, part == Care ? 0 : 14, 0, 12); p.Children.Add(h);
                foreach (string s in part) { var t = Look.T(s, Look.Text); t.TextWrapping = TextWrapping.Wrap; t.LineHeight = 20; t.Margin = new Thickness(0, 0, 0, 8); p.Children.Add(t); }
            }
            return Sheet(null, notify, p, 500, close);
        }
        // Only once. Closing it leaves the notification as it is.
        public void Welcome() { Reader.Store.Asked = true; Save(); Open(WelcomeSheet, "Notifications"); }
        public Border WelcomeSheet(Func<Action> close)
        {
            var p = new StackPanel { Margin = new Thickness(0, 0, 8, -4) }; var t = Look.T("Get a Windows notification once all your trackers are charged. It works while the app is open or minimised, and you can change it later under the info icon.", Look.Text); t.TextWrapping = TextWrapping.Wrap; t.LineHeight = 20; p.Children.Add(t);
            var both = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) }; p.Children.Add(both);
            foreach (bool x in new[] { false, true })
            {
                bool on = x; Button b = Look.Button(on ? "Notify me" : "Not now", on ? Look.Ink : Look.Text, new Thickness(14, 0, 14, 0), () => { Reader.Store.Notify = on; Save(); close()(); });
                b.Height = 32; b.BorderBrush = Look.Box; b.BorderThickness = new Thickness(1); b.Margin = new Thickness(8, 0, 0, 0); if (on) b.Background = Look.Press; both.Children.Add(b);
            }
            return Sheet("Notifications", null, p, 400, close);
        }

        static Border Split() { return new Border { Height = 1, Background = Look.Line, Margin = new Thickness(0, 0, 0, 16) }; }

        public void Save()
        {
            if (file == null) return;
            try { lock (Reader.Gate) Reader.Store.Save(file); if (Problem == NoSave) Problem = null; }
            catch (IOException) { Problem = NoSave; }
            catch (UnauthorizedAccessException) { Problem = NoSave; }
        }
        const string NoSave = "Can't save next to the app. Move it to a folder you can write to.";

        Saved Dev(string id) { return Reader.Store.Devices[id]; }

        // Trackers first, then controllers, each by its full name.
        public void Refresh() { lock (Reader.Gate) { Draw(); if (shown != null) shown(); } }
        Action shown; // keeps open details up to date

        void Draw()
        {
            foreach (string id in rows.Keys.ToList()) if (!Reader.Store.Devices.ContainsKey(id)) rows.Remove(id);
            foreach (string id in Reader.Store.Devices.Keys.ToList()) if (!rows.ContainsKey(id)) rows[id] = NewRow(id);
            var order = rows.Values.OrderBy(r => Reader.IsTracker(Dev(r.Id)) ? 0 : 1).ThenBy(r => Dev(r.Id).Model).ThenBy(r => r.Id, StringComparer.Ordinal).ToList();
            if (!order.Select(r => (UIElement)r.Root).SequenceEqual(list.Children.Cast<UIElement>())) { list.Children.Clear(); foreach (Row r in order) list.Children.Add(r.Root); }
            playing = Reader.Status.Values.Any(s => s.Level.HasValue && !s.Charging);
            string name = playing ? (Reader.Store.ToFull ? "To full" : "Lasts until") : Reader.Store.FullAt ? "Full at" : "To full"; swapName.Text = name; AutomationProperties.SetName(swap, name); swap.ToolTip = Tips[name] + (name != "To full" ? " Click to see the time to full instead." : playing ? " Click to see until when it lasts instead." : " Click to see when it's full instead.");
            bool seen = Reader.Status.Values.Any(s => s.Level.HasValue); swap.Visibility = seen ? Visibility.Visible : Visibility.Collapsed; last.Visibility = seen ? Visibility.Collapsed : Visibility.Visible;
            foreach (Row r in order) Fill(r);
            Session vr = Reader.Last(); doing.Text = Reader.Doing; session.Text = vr == null ? "" : vr.Open ? "In VR for " + Calc.Time((int)(vr.End - vr.Start).TotalMinutes) : "Last VR session " + When(vr);
            note.Text = Problem ?? (rows.Count == 0 ? "Waiting for your first device. Plug in a tracker or start SteamVR." : ""); Ghosts.Visibility = rows.Count == 0 && Problem == null ? Visibility.Visible : Visibility.Collapsed;
            note.Visibility = note.Text == "" ? Visibility.Collapsed : Visibility.Visible;
        }

        static string When(Session s) { return s.Start.ToString("d MMM", CultureInfo.InvariantCulture) + ", " + Calc.Time((int)(s.End - s.Start).TotalMinutes); }

        void Fill(Row r)
        {
            Saved d = Dev(r.Id); Status s; if (!Reader.Status.TryGetValue(r.Id, out s)) s = new Status { Busy = true };
            r.Icon.Child = Look.Icon(Icons.For(d), 26);
            DateTime now = DateTime.Now; string est = s.Estimated ? "~" : "";
            r.State.Text = !s.Level.HasValue ? (s.Busy ? "Reading…" : "Not seen") : s.Full ? "Charged" : s.Charging ? "Charging" : s.Low ? "Low" : "On battery";
            r.State.Foreground = !s.Level.HasValue ? Look.Soft : s.Full ? Look.Ink : s.Charging ? Look.Blue : s.Low ? Look.Amber : Look.Text;
            r.Level.Text = s.Level.HasValue ? est + s.Level + "%" : "–";
            r.Level.Foreground = s.Level.HasValue ? Look.Ink : Look.Soft;
            r.Left.Text = s.Level.HasValue ? est + Calc.Time(Calc.Left(s.Level.Value, Calc.Life(d, now), Calc.Shut(d, now))) : "–";
            Func<int> toFull = () => Calc.ToFull(s.Level.Value, Calc.Take(d, now), Calc.Shut(d, now));
            r.Full.Text = !s.Level.HasValue ? "–" : s.Level >= Calc.FullAt ? "Full" : Calc.Swaps(d) ? "–" : est + (!playing && Reader.Store.FullAt ? Calc.Until(now, toFull()) : Calc.Time(toFull()));
            bool charging = s.Level.HasValue && s.Charging;
            r.Left.Foreground = !s.Level.HasValue || (charging && !s.Full) ? Look.Soft : Look.Text;
            r.Full.Foreground = charging && !s.Full ? Look.Text : Look.Soft;
            if (!playing || Reader.Store.ToFull) return;
            bool used = s.Level.HasValue && !s.Charging; r.Full.Foreground = used ? Look.Text : Look.Soft;
            r.Full.Text = used ? Calc.Until(now, Calc.Left(s.Level.Value, Calc.Life(d, now), Calc.Shut(d, now))) : "–";
        }

        Row NewRow(string id)
        {
            var r = new Row { Id = id, Icon = new Border { Width = 36, Height = 32, CornerRadius = new CornerRadius(5), Background = Brushes.Transparent, Focusable = true, FocusVisualStyle = Look.Style("Ring"), ToolTip = "Choose an icon" }, State = Look.T("", Look.Text), Level = Look.T("", Look.Ink, 14, true), Left = Look.T("", Look.Text), Full = Look.T("", Look.Text) };
            var g = Cells();
            Put(g, r.Icon, 0); AutomationProperties.SetName(r.Icon, "Icon of " + id);
            r.Icon.HorizontalAlignment = HorizontalAlignment.Left;
            r.Icon.MouseEnter += (s, e) => r.Icon.Background = Look.Press; r.Icon.MouseLeave += (s, e) => r.Icon.Background = Brushes.Transparent;
            r.Icon.KeyDown += (s, e) => { if (e.Key == Key.Enter || e.Key == Key.Space) { e.Handled = true; ChooseIcon(id); } };
            r.Name = Look.Field("Name of " + id); r.Name.Text = Dev(id).Name ?? ""; r.Name.MaxLength = 24; r.Name.FontWeight = FontWeights.Medium;
            r.Hint = Look.T(id, Look.Ink); r.Hint.FontWeight = FontWeights.Medium; r.Hint.Margin = new Thickness(11, 0, 0, 0); r.Hint.IsHitTestVisible = false;
            Action named = () => { bool none = r.Name.Text == ""; r.Hint.Visibility = none ? Visibility.Visible : Visibility.Hidden; r.Name.ToolTip = none ? null : id; }; named(); // the full name only needs a note once it is covered
            r.Name.TextChanged += (s, e) => named();
            r.Name.LostKeyboardFocus += (s, e) => Rename(r);
            r.Name.KeyDown += (s, e) => { if (e.Key == Key.Enter) { Rename(r); Look.Leave(r.Name); } };
            // Tab goes down to the next name, Shift+Tab up. At either end it moves on as usual.
            r.Name.PreviewKeyDown += (s, e) =>
            {
                if (e.Key != Key.Tab) return;
                int to = list.Children.IndexOf(r.Root) + (Keyboard.Modifiers == ModifierKeys.Shift ? -1 : 1); if (to < 0 || to >= list.Children.Count) return;
                e.Handled = true; rows.Values.First(x => x.Root == list.Children[to]).Name.Focus();
            };
            Put(g, r.Name, 1); Put(g, r.Hint, 1);
            int col = 2;
            foreach (TextBlock t in new[] { r.State, r.Level, r.Left, r.Full })
            {
                t.Margin = new Thickness(14, 0, 0, 0); Put(g, t, col++);
            }
            r.Full.Margin = new Thickness(14, 0, -12, 0); // room for a time like ~12:40 p. m.
            r.More = Look.Glyph(Look.More, "Details of " + id, () => Details(id)); r.More.Width = r.More.Height = 28; r.More.Opacity = 0.45; r.More.ToolTip = null; Put(g, r.More, 6);
            r.Root = new Border { Child = g, CornerRadius = new CornerRadius(7), Padding = new Thickness(4, 5, 0, 5), Margin = new Thickness(0, 0, 0, 2), Background = Brushes.Transparent, Cursor = Cursors.Hand };
            r.Root.MouseEnter += (s, e) => { r.Root.Background = Look.Hover; r.More.Opacity = 1; };
            r.Root.MouseLeave += (s, e) => { r.Root.Background = Brushes.Transparent; r.More.Opacity = 0.45; };
            // One click anywhere that is not a field or a button. Those keep the click to themselves.
            r.Root.MouseLeftButtonDown += (s, e) => down = id;
            r.Root.MouseLeftButtonUp += (s, e) =>
            {
                if (down != id) return;
                down = null; var at = e.OriginalSource as Visual;
                if (at != null && r.Icon.IsAncestorOf(at)) ChooseIcon(id); else Details(id);
            };
            return r;
        }

        void Rename(Row r)
        {
            if (!Reader.Store.Devices.ContainsKey(r.Id)) return; // it just left the list
            string name = r.Name.Text.Trim(); if (r.Name.Text != name) r.Name.Text = name;
            if (name == (Dev(r.Id).Name ?? "")) return;
            Dev(r.Id).Name = name == "" ? null : name; Save(); Refresh();
        }

        Border Sheet(string title, FrameworkElement icon, UIElement body, double width, Func<Action> close, Button extra = null, string id = null)
        {
            var top = new DockPanel { Margin = new Thickness(0, 0, 0, 18), Background = Brushes.Transparent };
            var x = Look.Glyph(Look.Cross, "Close", () => close()()); DockPanel.SetDock(x, Dock.Right); top.Children.Add(x); if (extra != null) { DockPanel.SetDock(extra, Dock.Right); top.Children.Add(extra); }
            if (icon != null) { icon.Margin = new Thickness(0, 0, 11, 0); top.Children.Add(icon); }
            if (title != null)
            {
                TextBlock t = Look.T(title, Look.Ink, 17, true); t.TextTrimming = TextTrimming.CharacterEllipsis; top.Children.Add(t);
                if (id != null) t.Inlines.Add(new System.Windows.Documents.Run("   " + id) { FontSize = 13, FontWeight = FontWeights.Normal, Foreground = Look.Soft });
            }
            var p = new StackPanel { Margin = new Thickness(26, 20, 18, 26) }; p.Children.Add(top); p.Children.Add(body);
            var b = Look.Frame(p, Look.Box); b.Width = width; return b;
        }

        void Open(Func<Func<Action>, Border> build, string title, bool stays = false) { Action done = () => { }; Border b = build(() => done); done = Show(b, title, stays); }

        public void Details(string id) { Open(c => DetailsSheet(id, c), id, true); }
        public void ChooseIcon(string id) { Open(c => IconSheet(id, c), id); }
        public Border IconSheet(string id, Func<Action> close)
        {
            Saved d = Dev(id); string now = Icons.For(d)[0]; var g = new UniformGrid { Columns = 5, Margin = new Thickness(-6, 0, 2, 0) };
            foreach (string[] icon in Icons.All)
            {
                string[] me = icon;
                var p = new StackPanel(); p.Children.Add(Look.Icon(icon, 40));
                var t = Look.T(icon[1], icon[0] == now ? Look.Ink : Look.Soft, 13); t.TextWrapping = TextWrapping.Wrap; t.TextAlignment = TextAlignment.Center; t.Height = 34; t.Margin = new Thickness(0, 10, 0, 0); p.Children.Add(t);
                // Choosing the icon that fits the model anyway leaves it on automatic.
                var b = Look.Button(p, Look.Text, new Thickness(4, 14, 4, 8), () => { d.Icon = me[0] == Icons.Auto(d.Model ?? "") ? null : me[0]; Save(); Refresh(); close()(); });
                b.HorizontalContentAlignment = HorizontalAlignment.Center; b.Margin = new Thickness(3); AutomationProperties.SetName(b, icon[1]);
                if (icon[0] == now) b.Background = Look.Hover;
                g.Children.Add(b);
            }
            return Sheet("Choose an icon", null, g, 560, close);
        }

        // Two columns, each value under its label. Only the label shows the note, beside the value so it covers neither.
        static Grid Pairs() { var g = new Grid { Margin = new Thickness(0, 0, 6, -16) }; foreach (double x in new[] { 1.0, 0, 1 }) g.ColumnDefinitions.Add(new ColumnDefinition { Width = x == 0 ? new GridLength(24) : new GridLength(1, GridUnitType.Star) }); return g; }
        static void Add(Grid g, string label, FrameworkElement value, bool tall)
        {
            int n = g.Children.Count; if (n % 2 == 0) g.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            string tip = Tips[label == "Manufacturer Date" && value is Panel ? "Pick a date" : label]; TextBlock t = Look.T(label, Look.Soft, 13); value.HorizontalAlignment = HorizontalAlignment.Left;
            var line = new Border { Background = Brushes.Transparent, ToolTip = tip, HorizontalAlignment = HorizontalAlignment.Left, Child = t }; AutomationProperties.SetHelpText(value, tip); ToolTipService.SetPlacementTarget(line, value);
            var cell = new StackPanel { Margin = new Thickness(0, 0, 0, 16) }; cell.Children.Add(line); cell.Children.Add(new Border { Height = tall ? 32 : 22, Margin = new Thickness(0, 4, 0, 0), Child = value });
            Put(g, cell, n % 2 * 2, n / 2);
        }

        bool advanced; // stays open for the next device, while the app runs
        public Border DetailsSheet(string id, Func<Action> close)
        {
            Saved d = Dev(id); Grid g = Pairs(), battery = Pairs(), device = Pairs(); Action fill = null;
            TextBox shut = Look.Field("Shuts off at, percent", true); shut.MaxLength = 2;
            var values = new Dictionary<string, TextBlock>(); var read = Look.T("", Look.Ink);
            // White when there is something to bring back, otherwise grey.
            Func<Panel, string, string, Action, Path> reset = (p, label, note, clear) =>
            {
                Button b = Look.Glyph(Look.Back, note, () => { clear(); Save(); Refresh(); fill(); }); AutomationProperties.SetName(b, "Reset " + label);
                b.Width = b.Height = 32; b.Margin = new Thickness(p.Children[p.Children.Count - 1] is Button ? 2 : -4, 0, 0, 0); p.Children.Add(b); return (Path)b.Content;
            };
            const string own = "Back to the app's own"; Path resetMade = null; TextBlock made = Look.T("", Look.Ink);
            FrameworkElement day = read;
            if (!d.MadeRead)
            {
                var inside = new DockPanel(); Path small = Look.Lines(Look.Month, 18, 1.4, Look.Soft); DockPanel.SetDock(small, Dock.Right); inside.Children.Add(small); inside.Children.Add(made);
                Button date = Look.Button(inside, Look.Ink, new Thickness(10, 0, 8, 0), () => { }); date.Width = 158; date.Height = 32; date.HorizontalContentAlignment = HorizontalAlignment.Stretch; date.BorderBrush = Look.Box; date.BorderThickness = new Thickness(1); AutomationProperties.SetName(date, "Manufacturer Date");
                var pick = new StackPanel { Orientation = Orientation.Horizontal }; pick.Children.Add(date); day = pick;
                resetMade = reset(pick, "Manufacturer Date", "Clear the date", () => { d.Made = null; Own.Follow(d, DateTime.Now); });
                pick.Children.Add(Look.Calendar(date, () => Calc.Made(d), at => { d.Made = at.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); Own.Follow(d, DateTime.Now); Save(); Refresh(); fill(); }));
            }
            Action<Grid, string, bool> line = (to, label, tall) => Add(to, label, values[label] = Look.T("", Look.Ink), tall);
            TextBox h = Look.Field("Full charge lasts, hours", true), min = Look.Field("Full charge lasts, minutes", true); h.MaxLength = min.MaxLength = 2;
            Action setLife = () =>
            {
                int a, b; string hours = h.Text.Trim(), minutes = min.Text.Trim();
                if (!Look.Typed(h) && !Look.Typed(min)) return;
                if (hours + minutes == "") d.Life = null;
                else if (int.TryParse(hours == "" ? "0" : hours, out a) && int.TryParse(minutes == "" ? "0" : minutes, out b) && a >= 0 && a <= 50 && b >= 0 && b < 60 && a * 60 + b >= 30 && a * 60 + b != Calc.Life(d, DateTime.Now)) { d.Life = a * 60 + b; d.LifeAt = d.OwnLife.HasValue ? Own.Text(DateTime.Now) : null; }
                Save(); Refresh(); fill();
            };
            foreach (TextBox t in new[] { h, min })
            {
                TextBox me = t, other = t == h ? min : h;
                me.LostKeyboardFocus += (s, e) => { if (e.NewFocus != other) setLife(); }; // wait until both halves are typed
                me.KeyDown += (s, e) => { if (e.Key == Key.Enter) { setLife(); Look.Leave(me); } };
            }
            var lasts = new StackPanel { Orientation = Orientation.Horizontal }; lasts.Children.Add(h); lasts.Children.Add(Unit("h")); lasts.Children.Add(min); lasts.Children.Add(Unit("m"));
            Path resetLife = reset(lasts, "Full charge lasts", own, () => d.Life = null); Add(g, "Full charge lasts", lasts, true);
            line(g, "New one lasts", true); line(g, "Battery condition", false); line(g, "Full charge takes", false); Add(g, "Manufacturer Date", day, !d.MadeRead); line(g, "Battery type", !d.MadeRead);
            Action<int?> shutAt = v => { d.Shut = v; Own.Follow(d, DateTime.Now); };
            Action setShut = () =>
            {
                int v; string text = shut.Text.Trim(); if (!Look.Typed(shut)) return;
                if (text == "") shutAt(null); else if (int.TryParse(text, out v) && v >= 0 && v <= 50) shutAt(v);
                Save(); Refresh(); fill();
            };
            shut.LostKeyboardFocus += (s, e) => setShut(); shut.KeyDown += (s, e) => { if (e.Key == Key.Enter) { setShut(); Look.Leave(shut); } };
            var off = new StackPanel { Orientation = Orientation.Horizontal }; off.Children.Add(shut); off.Children.Add(Unit("%"));
            Path resetShut = reset(off, "Shuts off at", own, () => shutAt(null)); Add(battery, "Shuts off at", off, true); line(battery, "Battery capacity", true);
            foreach (string label in new[] { "Loses per year", "Full charge in a year", "Measured playtime", "Measured charging" }) line(battery, label, false);
            foreach (string label in new[] { "Model", "Firmware", "Dongle ID", "Charging limits" }) line(device, label, false);
            // The rest unfolds below, and the top of the window stays where it is.
            var rest = new StackPanel(); Button more = null; Border one = Split(), two = Split(); one.Margin = two.Margin = new Thickness(0, 18, 6, 18); rest.Children.Add(one); rest.Children.Add(battery); rest.Children.Add(two); rest.Children.Add(device);
            Action unfold = () => { rest.Visibility = advanced ? Visibility.Visible : Visibility.Collapsed; more.Background = advanced ? Look.Press : Brushes.Transparent; };
            more = Look.Glyph(Look.Tune, "Advanced details", () => { advanced = !advanced; unfold(); }); unfold();
            var all = new StackPanel(); all.Children.Add(g); all.Children.Add(rest);
            fill = () =>
            {
                DateTime now = DateTime.Now, m; DateTime? at = Calc.Made(d); int life = Calc.Life(d, now), fresh, wear; double? loss = Calc.LossPerYear(d, now);
                read.Text = at.HasValue ? at.Value.ToString("d MMM yyyy", CultureInfo.InvariantCulture) : ""; made.Text = at.HasValue ? read.Text : "Pick a date"; made.Foreground = at.HasValue ? Look.Ink : Look.Soft; Look.Fill(shut, Calc.Shut(d, now).ToString()); Look.Fill(h, (life / 60).ToString()); Look.Fill(min, (life % 60).ToString());
                values["Full charge takes"].Text = Calc.Swaps(d) ? "–" : (d.OwnTake.HasValue ? "" : "~") + Calc.Time(Calc.Take(d, now));
                values["Measured playtime"].Text = d.OwnLife.HasValue ? Calc.Time(d.OwnLife.Value) : "Not yet"; values["Measured charging"].Text = d.OwnTake.HasValue ? Calc.Time(d.OwnTake.Value) : "Not yet";
                bool known = Calc.Spec(d, out fresh, out wear); values["New one lasts"].Text = known ? Calc.Time(fresh) : "–"; values["Battery condition"].Text = known ? Math.Min(100, life * 100 / fresh) + "%" : "–";
                int? holds = Calc.Holds(d); values["Battery type"].Text = Calc.Type(d) ?? "–"; values["Battery capacity"].Text = holds.HasValue ? holds + " mAh" : "–";
                values["Loses per year"].Text = loss.HasValue ? "~" + Math.Round(loss.Value) + " min" : "–"; values["Full charge in a year"].Text = loss.HasValue ? "~" + Calc.Time(Math.Max(0, Calc.Five(life - loss.Value))) : "–";
                values["Model"].Text = d.Model ?? "–"; values["Dongle ID"].Text = d.Dongle ?? "–"; values["Charging limits"].Text = d.Limits ?? "–";
                values["Firmware"].Text = DateTime.TryParseExact(d.Firmware, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out m) ? m.ToString("MMMM yyyy", CultureInfo.InvariantCulture) : "–";
                h.Foreground = min.Foreground = d.OwnLife.HasValue && !d.Life.HasValue ? Look.Blue : Look.Ink; values["Full charge takes"].Foreground = d.OwnTake.HasValue && !Calc.Swaps(d) ? Look.Blue : Look.Ink; // measured
                if (resetMade != null) resetMade.Stroke = at.HasValue ? Look.Ink : Look.Soft;
                resetLife.Stroke = d.Life.HasValue ? Look.Ink : Look.Soft; resetShut.Stroke = d.Shut.HasValue ? Look.Ink : Look.Soft;
            };
            fill();
            // Not while a field is being typed in, and no longer once the pop-up is closed.
            shown = () => { if (PresentationSource.FromVisual(all) == null) shown = null; else if (!(all.IsKeyboardFocusWithin && Keyboard.FocusedElement is TextBox)) fill(); };
            return Sheet(d.Name ?? id, Look.Icon(Icons.For(d), 26), all, 480, close, more, d.Name == null ? null : id);
        }

        static TextBlock Unit(string u) { var t = Look.T(u, Look.Text); t.Margin = new Thickness(6, 0, 7, 0); return t; }
    }

    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            string file = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TrackerBatteryMonitor.json");
            // Two copies would overwrite each other's settings, so starting it again shows the one that is already open.
            bool first; var only = new System.Threading.Mutex(true, "TrackerBatteryMonitor " + file.ToLowerInvariant().Replace('\\', '/'), out first);
            if (!first) { ShowOther(); return; }
            var reader = new Reader(); string problem = null; // a file that could not be read is never written
            try { reader.Store = Store.Load(file); }
            catch (IOException) { file = null; problem = "TrackerBatteryMonitor.json can't be read right now, so names and times are missing."; }
            catch (UnauthorizedAccessException) { file = null; problem = "TrackerBatteryMonitor.json can't be read right now, so names and times are missing."; }
            bool found = Source.Find();
            if (found) reader.Clean(Source.Known());
            else { problem = "SteamVR isn't installed on this PC. The app reads the batteries through it."; reader.Doing = "Not reading."; }

            var app = new Application(); Look.Tips(app);
            var main = new Main(reader, file) { Problem = problem }; main.Save(); main.Refresh(); // the settings file is there from the first start
            var w = new Window { Title = "Tracker Battery Monitor", Content = main.Root, SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.CenterScreen };
            Look.Window(w);
            main.Close = w.Close; main.Minimize = () => w.WindowState = WindowState.Minimized; main.Drag = () => { if (Mouse.LeftButton == MouseButtonState.Pressed) w.DragMove(); };
            // Never blocks the main window: it can be used, minimised and closed. Opening one pop-up closes the other.
            Store kept = reader.Store; Window open = null; Point? spot = null; // where the user last moved the details, so the next ones open there
            if (kept.DetailsLeft.HasValue && kept.DetailsTop.HasValue) spot = new Point(kept.DetailsLeft.Value, kept.DetailsTop.Value);
            if (kept.Left.HasValue && kept.Top.HasValue)
            {
                w.WindowStartupLocation = WindowStartupLocation.Manual; w.Left = kept.Left.Value; w.Top = kept.Top.Value;
                w.Loaded += (s, e) => { if (!OnScreen(w)) { Rect area = SystemParameters.WorkArea; w.Left = area.Left + (area.Width - w.ActualWidth) / 2; w.Top = area.Top + (area.Height - w.ActualHeight) / 2; } };
            }
            main.Show = (content, title, stays) =>
            {
                if (open != null) { Window old = open; open = null; old.Close(); }
                var d = new Window { Title = title, Content = content, Owner = w, ShowInTaskbar = false, SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.CenterOwner };
                Look.Window(d);
                // The details start level with the top of the app, so there is room to unfold.
                Func<Point> level = () => new Point(w.Left + (w.ActualWidth - content.Width) / 2, w.Top); Action<Point> put = p => { d.Left = p.X; d.Top = p.Y; };
                if (stays) { d.WindowStartupLocation = WindowStartupLocation.Manual; put(spot ?? level()); }
                d.KeyDown += (s, e) => { if (e.Key == Key.Escape) d.Close(); }; // an open calendar takes the first Esc
                d.MouseLeftButtonDown += (s, e) => { if (Mouse.LeftButton == MouseButtonState.Pressed) d.DragMove(); };
                d.Closing += (s, e) => { Keyboard.ClearFocus(); };
                d.Closed += (s, e) => { if (open == d) { open = null; w.Activate(); } };
                open = d; d.Show();
                if (stays && spot.HasValue && !OnScreen(d)) { spot = null; put(level()); } // that screen is gone
                bool fitting = false; if (stays) d.LocationChanged += (s, e) => { if (!fitting) spot = new Point(d.Left, d.Top); };
                Action fit = () => // unfolded near the bottom of the screen, it moves up to stay on it
                {
                    var src = PresentationSource.FromVisual(d); if (src == null) return;
                    System.Drawing.Rectangle area = System.Windows.Forms.Screen.FromHandle(new WindowInteropHelper(d).Handle).WorkingArea; Matrix m = src.CompositionTarget.TransformFromDevice;
                    double top = area.Top * m.M22, over = d.Top + d.ActualHeight - area.Bottom * m.M22; if (over <= 0) return;
                    fitting = true; d.Top = Math.Max(top, d.Top - over); fitting = false;
                };
                if (stays) { fit(); d.SizeChanged += (s, e) => fit(); }
                return d.Close;
            };
            // A name still being typed is saved too.
            w.Closing += (s, e) =>
            {
                open = null; Keyboard.ClearFocus(); bool up = w.WindowState == WindowState.Normal; Rect at = up ? new Rect(w.Left, w.Top, 1, 1) : w.RestoreBounds;
                if (!at.IsEmpty) { kept.Left = Math.Round(at.Left); kept.Top = Math.Round(at.Top); }
                kept.DetailsLeft = spot.HasValue ? Math.Round(spot.Value.X) : (double?)null; kept.DetailsTop = spot.HasValue ? Math.Round(spot.Value.Y) : (double?)null; main.Save();
            };

            var watch = new ChargeWatch(); bool busy = false, more = false; Action<bool> round = null; var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
            // A click while it reads is kept, so it reads once more: a device may have been unplugged just after it looked. Any number of clicks count as one, and a round by hand takes at least a second.
            round = async click =>
            {
                if (!found) return;
                if (click) main.Spin(true);
                if (busy) { more |= click; return; }
                busy = true; timer.Stop(); timer.Start(); Task pause = Task.Delay(click ? 1000 : 0);
                try
                {
                    await Task.Run(() => reader.Round(() => w.Dispatcher.Invoke(main.Refresh)));
                    main.Save(); main.Refresh(); // what it measured survives switching the PC off, and a failed save shows at once
                    if (watch.Update(reader.OnUsb) && reader.Store.Notify) Toast("Your trackers are charged", reader.OnUsb.Count == 1 ? "It is at " + Calc.FullAt + "% or more." : "All " + reader.OnUsb.Count + " are at " + Calc.FullAt + "% or more.");
                }
                catch (Exception e) { string was = main.Problem; main.Problem = "Reading failed, trying again: " + e.Message; main.Refresh(); main.Problem = was; }
                await pause; busy = false;
                if (more) { more = false; round(true); } else main.Spin(false);
            };
            timer.Tick += (s, e) => round(false); w.Loaded += (s, e) => round(false);
            main.Reload = () => round(true); if (!found) main.Again.Visibility = Visibility.Collapsed;
            if (found && file != null && !reader.Store.Asked) w.ContentRendered += (s, e) => main.Welcome();
            // The list may have grown or shrunk while minimised, and only then the window doesn't follow.
            w.StateChanged += (s, e) => { if (w.WindowState == WindowState.Normal) { w.SizeToContent = SizeToContent.Manual; w.SizeToContent = SizeToContent.WidthAndHeight; } };
            app.Run(w); Source.Stop(); GC.KeepAlive(only);
        }

        // Whether the middle of its title can be seen and grabbed.
        static bool OnScreen(Window w)
        {
            Point p = PresentationSource.FromVisual(w).CompositionTarget.TransformToDevice.Transform(new Point(w.Left + w.ActualWidth / 2, w.Top + 20));
            return System.Windows.Forms.Screen.AllScreens.Any(s => s.Bounds.Contains((int)p.X, (int)p.Y));
        }
        [DllImport("user32")] static extern bool ShowWindow(IntPtr h, int how);
        [DllImport("user32")] static extern bool SetForegroundWindow(IntPtr h);
        static void ShowOther()
        {
            var me = System.Diagnostics.Process.GetCurrentProcess();
            foreach (var p in System.Diagnostics.Process.GetProcessesByName(me.ProcessName))
                try { if (p.Id != me.Id && p.MainModule.FileName == me.MainModule.FileName) { ShowWindow(p.MainWindowHandle, 9); SetForegroundWindow(p.MainWindowHandle); } }
                catch (System.ComponentModel.Win32Exception) { } // started as administrator
                catch (InvalidOperationException) { } // just closed
        }

        static void Toast(string title, string text)
        {
            var n = new System.Windows.Forms.NotifyIcon { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location), Text = "Tracker Battery Monitor", Visible = true };
            n.ShowBalloonTip(10000, title, text, System.Windows.Forms.ToolTipIcon.None);
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
            t.Tick += (s, e) => { t.Stop(); n.Dispose(); }; t.Start(); Application.Current.Exit += (s, e) => n.Dispose();
        }
    }
}
