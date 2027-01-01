using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

[assembly: AssemblyTitle("Splashcut")]
[assembly: AssemblyVersion("1.1.0.0")]
namespace Splashcut {
    public class Desktop {
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [STAThread]
        public static void Main() {
            try {
                var app = new Application();
                var ui = new Desktop();
                ui.Window.SourceInitialized += delegate {
                    int dark = 1;
                    DwmSetWindowAttribute(new WindowInteropHelper(ui.Window).Handle, 20, ref dark, 4);
                };
                ui.Window.Loaded += delegate { ui.Scan(); };
                app.Run(ui.Window);
            } catch (Exception ex) {
                MessageBox.Show(ex.GetBaseException().Message, "Splashcut could not start", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public readonly Window Window;
        readonly ComboBox versions;
        readonly TextBox credit;
        readonly UniformGrid rail;
        readonly Brush accent, muted, line;
        readonly GradientStop glowColor = new GradientStop(Colors.Transparent, 0);
        Button active;
        byte[][] pictures;
        string design;
        bool busy;
        bool restoring;
        string selected { get { return versions.SelectedItem == null ? null : (string)((ComboBoxItem)versions.SelectedItem).Tag; } }

        T Find<T>(string name) where T : class { return (T)Window.FindName(name); }
        Button Action(string name) { return Find<Button>(name); }

        public Desktop() {
            using (Stream xaml = typeof(Desktop).Assembly.GetManifestResourceStream("Window.xaml"))
                Window = (Window)XamlReader.Load(xaml);
            Window.Height = Math.Min(Window.Height, SystemParameters.WorkArea.Height);
            Window.Width = Math.Min(Window.Width, SystemParameters.WorkArea.Width);
            versions = Find<ComboBox>("Versions");
            credit = Find<TextBox>("Credit");
            rail = Find<UniformGrid>("Rail");
            accent = (Brush)Window.Resources["Accent"];
            muted = (Brush)Window.Resources["Muted"];
            line = (Brush)Window.Resources["Line"];

            Backgrounds();
            Action("Previous").Click += delegate { Step(-1); };
            Action("Next").Click += delegate { Step(1); };
            Window.PreviewKeyDown += (s, e) => {
                if (Find<Grid>("Review").Visibility == Visibility.Visible) {
                    if (e.Key == Key.Escape) { CloseReview(); e.Handled = true; }
                    return;
                }
                if (busy || credit.IsKeyboardFocusWithin || versions.IsKeyboardFocusWithin ||
                    versions.IsDropDownOpen || Keyboard.Modifiers != ModifierKeys.None) return;
                if (e.Key == Key.Left || e.Key == Key.Right) {
                    Step(e.Key == Key.Left ? -1 : 1);
                    e.Handled = true;
                }
            };
            var overlay = Find<Canvas>("Overlay");
            Find<CheckBox>("ShowText").Unchecked += delegate { overlay.Visibility = Visibility.Hidden; };
            Find<CheckBox>("ShowText").Checked += delegate {
                overlay.Visibility = Visibility.Visible;
                Reveal(overlay, 130);
            };
            Action("Refresh").Click += delegate { Scan(); };
            Action("Browse").Click += delegate { Browse(); };
            Action("Import").Click += delegate { Import(); };
            Action("Studio").Click += delegate {
                try { Process.Start(new ProcessStartInfo("https://sparksabhi.github.io/splashcut/#studio") { UseShellExecute = true }); }
                catch (Exception e) { Report(e); }
            };
            versions.SelectionChanged += delegate { Update(); };
            credit.TextChanged += delegate { Update(); };
            credit.GotKeyboardFocus += delegate {
                credit.SelectAll();
                Find<Border>("Field").BorderBrush = accent;
            };
            credit.LostKeyboardFocus += delegate {
                Find<Border>("Field").BorderBrush = Find<TextBlock>("Count").Foreground == muted ? line : accent;
            };
            Action("Apply").Click += delegate { Review(false); };
            Action("Restore").Click += delegate { Review(true); };
            Action("Cancel").Click += delegate { CloseReview(); };
            Action("Confirm").Click += delegate {
                CloseReview();
                Run(restoring, false);
            };
            Action("Check").Click += delegate { Run(false, true); };
            Window.Closing += (s, e) => { e.Cancel = busy; };
            Update();
        }

        void Step(int delta) {
            if (active == null) return;
            int index = (rail.Children.IndexOf(active) + delta + rail.Children.Count) % rail.Children.Count;
            var next = (Button)rail.Children[index];
            next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (rail.IsKeyboardFocusWithin) next.Focus();
        }

        static bool Motion { get { return SystemParameters.ClientAreaAnimation && !SystemParameters.HighContrast; } }

        static void Reveal(UIElement element, int duration) {
            if (!Motion || !element.IsVisible) return;
            var animation = new DoubleAnimation(.34, 1, TimeSpan.FromMilliseconds(duration)) {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }, FillBehavior = FillBehavior.Stop
            };
            element.BeginAnimation(UIElement.OpacityProperty, animation);
        }

        static Color Tint(string id) {
            switch (id) {
                case "wall": return Color.FromRgb(144, 59, 44);
                case "august": return Color.FromRgb(69, 112, 158);
                case "velvet": return Color.FromRgb(134, 56, 91);
                case "midnight": return Color.FromRgb(112, 63, 109);
                case "reze": return Color.FromRgb(54, 114, 115);
                case "overdrive": return Color.FromRgb(54, 80, 150);
                case "goldfish": return Color.FromRgb(34, 100, 140);
                default: return Color.FromRgb(93, 79, 122);
            }
        }

        void Backgrounds() {
            var stage = Find<Border>("Stage");
            var list = Find<StackPanel>("Swatches");
            var glow = new RadialGradientBrush {
                Center = new Point(.64,.5), GradientOrigin = new Point(.64,.5), RadiusX = .62, RadiusY = .9
            };
            glow.GradientStops.Add(glowColor);
            glow.GradientStops.Add(new GradientStop(Color.FromRgb(28,28,34), 1));
            var checker = (DrawingBrush)Window.Resources["Checker"];
            var brushes = new Brush[] { glow, checker, Brushes.WhiteSmoke, Brushes.Black };
            var labels = new[] { "Artwork glow", "Transparency grid", "Light", "Black" };
            for (int i = 0; i < brushes.Length; i++) {
                var brush = brushes[i];
                var circle = new System.Windows.Shapes.Ellipse { Width = 18, Height = 18, Fill = brush, Stroke = Brushes.DimGray };
                if (brush == glow)
                    circle.Fill = new LinearGradientBrush(Color.FromRgb(254,151,83), Color.FromRgb(105,43,121), 65);
                if (brush == checker) {
                    var swatch = checker.Clone();
                    swatch.Viewport = new Rect(0, 0, 8, 8);
                    ((GeometryDrawing)((DrawingGroup)swatch.Drawing).Children[1]).Brush = Brushes.SlateGray;
                    circle.Fill = swatch;
                }
                var b = new Button { Padding = new Thickness(3), Margin = new Thickness(3,0,3,0),
                    Background = Brushes.Transparent, Content = circle, ToolTip = labels[i] };
                AutomationProperties.SetName(b, labels[i] + " background");
                b.Click += delegate {
                    foreach (Button other in list.Children) other.BorderBrush = Brushes.Transparent;
                    if (brush != stage.Background) Reveal(stage, 150);
                    stage.Background = brush;
                    b.BorderBrush = accent;
                };
                list.Children.Add(b);
                if (i == 0) {
                    stage.Background = brush;
                    b.BorderBrush = accent;
                } else b.BorderBrush = Brushes.Transparent;
            }
        }

        static BitmapImage Decode(byte[] data, int width) {
            using (var stream = new MemoryStream(data, false)) {
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.DecodePixelWidth = width;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                return image;
            }
        }

        void Choose(Button tile, string title, string id, byte[][] pack) {
            if (tile == active) return;
            byte[][] images = pack ?? Installer.Pictures(id);
            Find<Image>("Art").Source = Decode(images[1], 1532);
            Find<TextBlock>("Title").Text = title;
            Find<TextBlock>("Title").ToolTip = title;
            var oldTint = glowColor.Color;
            glowColor.Color = Tint(id);
            var frame = Find<Grid>("Frame");
            if (active != null && Motion && frame.IsVisible) {
                glowColor.BeginAnimation(GradientStop.ColorProperty, new ColorAnimation(oldTint, Tint(id),
                    TimeSpan.FromMilliseconds(230)) { FillBehavior = FillBehavior.Stop });
                Reveal(frame, 210);
                Reveal(Find<TextBlock>("Title"), 155);
            }
            design = id;
            pictures = images;
            if (active != null) {
                active.BorderBrush = Brushes.Transparent;
                active.Foreground = muted;
            }
            active = tile;
            active.BorderBrush = accent;
            active.Foreground = Brushes.White;
            Update();
        }

        static void Lift(Button tile, double offset) {
            var shift = tile.RenderTransform as TranslateTransform;
            if (shift == null) tile.RenderTransform = shift = new TranslateTransform();
            if (!Motion) { shift.Y = 0; return; }
            shift.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(offset, TimeSpan.FromMilliseconds(145)) {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            });
        }

        void AddTile(string title, string id, byte[][] pack = null) {
            var images = pack ?? Installer.Pictures(id);
            var panel = new StackPanel();
            var tint = Tint(id);
            var wash = new RadialGradientBrush(tint, Color.FromRgb(34,34,40)) {
                Center = new Point(.7,.44), GradientOrigin = new Point(.7,.44), RadiusX = .73, RadiusY = .95
            };
            var thumbnail = new Image { Height = 78, Source = Decode(images[0], 320) };
            RenderOptions.SetBitmapScalingMode(thumbnail, BitmapScalingMode.HighQuality);
            panel.Children.Add(new Border { Background = wash, CornerRadius = new CornerRadius(6), Child = thumbnail });
            panel.Children.Add(new TextBlock { Text = title, TextAlignment = TextAlignment.Center, FontSize = 12,
                Margin = new Thickness(0,7,0,0), TextTrimming = TextTrimming.CharacterEllipsis });
            var button = new Button { Content = panel, Tag = id, ToolTip = title, Margin = new Thickness(5,0,5,0),
                Background = Brushes.Transparent, Foreground = muted,
                BorderThickness = new Thickness(2), BorderBrush = Brushes.Transparent, Padding = new Thickness(4) };
            AutomationProperties.SetName(button, title);
            button.Click += delegate { Choose(button, title, id, pack); };
            button.MouseEnter += delegate { Lift(button, -3); };
            button.MouseLeave += delegate { Lift(button, 0); };
            if (pack != null && rail.Children.Count > 0 && (string)((Button)rail.Children[rail.Children.Count-1]).Tag == "custom")
                rail.Children.RemoveAt(rail.Children.Count-1);
            rail.Children.Add(button);
            rail.Columns = rail.Children.Count;
            if (active == null || pack != null) Choose(button, title, id, pack);
        }

        public void Populate(IDictionary themes, string[] paths) {
            if (rail.Children.Count == 0)
                foreach (DictionaryEntry entry in themes) AddTile((string)entry.Value, (string)entry.Key);
            string previous = selected;
            versions.Items.Clear();
            foreach (string path in paths) AddInstall(path, path == previous || paths.Length == 1);
            Update();
        }

        void AddInstall(string path, bool select) {
            foreach (ComboBoxItem item in versions.Items)
                if (String.Equals((string)item.Tag, path, StringComparison.OrdinalIgnoreCase)) {
                    versions.SelectedItem = item;
                    return;
                }
            var info = FileVersionInfo.GetVersionInfo(path);
            string year = Regex.Match(info.ProductName ?? "", @"\b20\d\d\b").Value;
            var option = new ComboBoxItem { Tag = path, ToolTip = path,
                Content = ("After Effects " + year).Trim() + "   ·   " + (info.FileVersion ?? "Unknown build") };
            versions.Items.Add(option);
            if (select) versions.SelectedItem = option;
        }

        void Browse() {
            var file = new OpenFileDialog { Title = "Find After Effects in Support Files",
                Filter = "After Effects (AfterFX.exe or AfterFXLib.dll)|AfterFX.exe;AfterFXLib.dll" };
            if (file.ShowDialog(Window) != true) return;
            try {
                string folder = Path.GetDirectoryName(file.FileName);
                string dll = Path.Combine(folder, "AfterFXLib.dll");
                if (!File.Exists(dll) || !File.Exists(Path.Combine(folder, "AfterFX.exe")))
                    throw new IOException("Choose the Support Files folder containing both AfterFX.exe and AfterFXLib.dll.");
                AddInstall(dll, true);
            } catch (Exception e) { Report(e); }
        }

        async void Scan() {
            SetBusy(true, "Looking for installations…");
            try {
                var catalog = await Task.Run(() => Installer.Catalog());
                Populate((IDictionary)catalog.Properties["Themes"].Value, (string[])catalog.Properties["Paths"].Value);
            } catch (Exception ex) { Report(ex); }
            finally { SetBusy(false); }
        }

        async void Import() {
            var file = new OpenFileDialog { Title = "Import a design", Filter = "Splashcut pack|*.splashcut" };
            if (file.ShowDialog(Window) != true) return;
            string path = file.FileName;
            SetBusy(true, "Checking all three sizes…");
            try {
                var pack = await Task.Run(() => Installer.ReadPack(path));
                Decode(pack[1], 1532);
                AddTile(Path.GetFileNameWithoutExtension(path), "custom", pack);
            } catch (Exception ex) { Report(ex); Update(); }
            finally { SetBusy(false); }
        }

        void Status(string message, Brush color = null) {
            var state = Find<TextBlock>("State");
            state.Foreground = color ?? muted;
            Find<System.Windows.Shapes.Path>("Info").Stroke = state.Foreground;
            if (state.Text != message) Reveal(state, 130);
            state.Text = message;
            state.ToolTip = message;
        }

        void Update() {
            string path = selected;
            var folder = Find<TextBlock>("Folder");
            folder.Text = path != null ? Path.GetDirectoryName(path) :
                versions.Items.Count == 0 ? "Click Browse to find AfterFX.exe." : "Choose which installation to change.";
            folder.ToolTip = path;
            string name = credit.Text.Trim();
            int bytes = Encoding.UTF8.GetByteCount(name);
            bool valid = bytes > 0 && bytes <= 32 && !Regex.IsMatch(name, @"[\p{C}=$]");
            var count = Find<TextBlock>("Count");
            count.Text = bytes + " / 32 bytes";
            count.Foreground = valid ? muted : accent;
            Find<Border>("Field").BorderBrush = valid && !credit.IsKeyboardFocusWithin ? line : accent;
            Find<TextBlock>("Byline").Text = "Artwork by " + name;
            Action("Apply").IsEnabled = Action("Check").IsEnabled = valid && design != null && path != null;
            bool canRestore = path != null && File.Exists(Path.Combine(Path.GetDirectoryName(path), "Splashcut.original"));
            Action("Restore").IsEnabled = canRestore;
            Action("Restore").ToolTip = canRestore ? "Restore this installation’s verified backup." : "Available after your first switch.";
            ToolTipService.SetShowOnDisabled(Action("Restore"), true);
            if (!valid) Status("Use 1–32 UTF-8 bytes. Avoid control characters, = and $.", accent);
            else if (path == null) Status("Choose your After Effects installation to test or apply this design.");
            else Status("Test compatibility first. Splashcut saves a backup when you apply.");
        }

        void SetBusy(bool value, string message = null) {
            busy = value;
            var progress = Find<ProgressBar>("Progress");
            progress.IsIndeterminate = value && Motion;
            progress.Visibility = value ? Visibility.Visible : Visibility.Hidden;
            Find<Grid>("Workspace").IsEnabled = !value;
            if (message != null) Status(message, accent);
        }

        void Report(Exception ex) {
            string message = ex.GetBaseException().Message;
            Status(message, accent);
            MessageBox.Show(Window, message, "Splashcut", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        string ChooseOriginal(string path) {
            var choice = MessageBox.Show(Window,
                "Splashcut couldn’t verify an original Adobe file for the selected After Effects installation.\n\n" +
                "If you saved the original before customizing the splash, choose Yes to select that file. " +
                "Splashcut will check that it belongs to this exact build.\n\n" +
                "If you don’t have a backup, open Adobe Creative Cloud, reinstall After Effects, then select the reinstalled version in Splashcut.\n\n" +
                "Choose an original file now?",
                "After Effects original needed", MessageBoxButton.YesNo, MessageBoxImage.Information, MessageBoxResult.No);
            if (choice != MessageBoxResult.Yes) return null;
            string folder = Path.GetDirectoryName(path);
            string existing = Path.Combine(folder, "Splashcut.original");
            var file = new OpenFileDialog {
                Title = "Choose your original After Effects backup",
                InitialDirectory = File.Exists(existing) ? folder : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                FileName = File.Exists(existing) ? "Splashcut.original" : "",
                Filter = "After Effects backups|*.dll;*.original;*.bak|All files|*.*",
                CheckFileExists = true
            };
            return file.ShowDialog(Window) == true ? file.FileName : null;
        }

        void Review(bool restore) {
            if (busy || selected == null) return;
            restoring = restore;
            Find<TextBlock>("ReviewTitle").Text = restore ? "Restore the Adobe original?" : "Apply this splash screen?";
            Find<Grid>("Selection").Visibility = restore ? Visibility.Collapsed : Visibility.Visible;
            Find<TextBlock>("ReviewVersion").Text = versions.Text;
            Find<TextBlock>("ReviewPath").Text = selected;
            Find<TextBlock>("ReviewNote").Text = restore
                ? "Close After Effects and any renders first. Splashcut will restore this version’s verified Adobe backup."
                : "Close After Effects and any renders first. Splashcut keeps the original for you. The customized DLL will be unsigned.";
            Action("Confirm").Content = restore ? "Restore original" : "Apply splash";
            Find<ScrollViewer>("ContentScroll").IsEnabled = false;
            var review = Find<Grid>("Review");
            review.Visibility = Visibility.Visible;
            Action("Cancel").Focus();
            Reveal(review, 160);
        }

        void CloseReview() {
            Find<Grid>("Review").Visibility = Visibility.Collapsed;
            Find<ScrollViewer>("ContentScroll").IsEnabled = true;
            Action(restoring ? "Restore" : "Apply").Focus();
        }

        async void Run(bool restore, bool test) {
            string path = selected;
            string name = credit.Text.Trim();
            string id = restore ? "restore" : design;
            byte[][] images = restore ? null : pictures;
            if (busy || path == null) return;
            SetBusy(true, test ? "Testing a temporary copy…" : restore ? "Restoring original…" : "Applying and verifying…");
            try {
                string original = null;
                try {
                    await Task.Run(() => Installer.Execute(path, id, name, images, test));
                } catch (OriginalRequiredException) {
                    Status("Choose your original backup or reinstall After Effects in Creative Cloud.", accent);
                    original = ChooseOriginal(path);
                    if (original == null) return;
                }
                if (original != null) {
                    SetBusy(true, test ? "Checking your original on a temporary copy…" : "Verifying your original and applying the change…");
                    await Task.Run(() => Installer.Execute(path, id, name, images, test, original));
                }
                Update();
                Status(test ? "Test passed. The installation is unchanged." :
                    restore ? "Original verified and restored." : "Splash applied and verified. Open After Effects to see it.",
                    Brushes.MediumAquamarine);
            } catch (Exception ex) { Report(ex); }
            finally { SetBusy(false); }
        }
    }
}
