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
[assembly: AssemblyVersion("1.2.0.0")]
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
        const string AE = "After Effects";
        readonly ComboBox versions, product;
        string app = AE;
        string executable { get { return app == AE ? "AfterFX.exe" : AdobeFiles.Executable(app); } }
        BitmapSource source;
        IDictionary themes;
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
            product = Find<ComboBox>("Product");
            foreach (string label in new[] { AE, AdobeFiles.PS, AdobeFiles.PR, AdobeFiles.AI })
                product.Items.Add(new ComboBoxItem { Content = label });
            product.SelectedIndex = 0;
            product.SelectionChanged += delegate { ChangeApp((string)((ComboBoxItem)product.SelectedItem).Content); };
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
                if (busy || product.IsKeyboardFocusWithin || product.IsDropDownOpen || credit.IsKeyboardFocusWithin || versions.IsKeyboardFocusWithin ||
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
                string target = app == AE ? "" : "?app=" + Uri.EscapeDataString(app);
                try { Process.Start(new ProcessStartInfo("https://sparksabhi.github.io/splashcut/" + target + "#studio") { UseShellExecute = true }); }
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

        void ChangeApp(string next) {
            app = next;
            versions.Items.Clear();
            active = null;
            rail.Children.Clear();
            source = null;
            pictures = null;
            design = null;
            Find<Image>("Art").Source = null;
            var aeOnly = app == AE ? Visibility.Visible : Visibility.Collapsed;
            var toggle = Find<CheckBox>("ShowText");
            toggle.Visibility = Find<Border>("SwitchDivider").Visibility = aeOnly;
            Find<Canvas>("Overlay").Visibility = app == AE && toggle.IsChecked == true ? Visibility.Visible : Visibility.Hidden;
            Find<TextBlock>("VersionLabel").Text = app + " version";
            Action("Browse").ToolTip = "Select " + executable;
            Action("Import").ToolTip = app == AE ? "Open a .splashcut file" : "Open a finished 3:2 PNG";
            Scan();
        }

        // The gallery has a baked-in AE title. Draw the product badge once for
        // both preview and export. Imported PNGs carry their own branding.
        ImageSource Branded(BitmapSource image, string id, string name) {
            if (app == AE || id == "custom") return image;
            var drawing = new DrawingGroup();
            var ink = new SolidColorBrush(Color.FromRgb(15,17,28));
            var color = new SolidColorBrush(app == AdobeFiles.PS ? Color.FromRgb(63,176,255) :
                app == AdobeFiles.PR ? Color.FromRgb(169,152,255) : Color.FromRgb(255,164,56));
            string mark = app == AdobeFiles.PS ? "Ps" : app == AdobeFiles.PR ? "Pr" : "Ai";
            bool reze = id == "reze";
            using (var dc = drawing.Open()) {
                if (reze) {
                    var fade = new RadialGradientBrush { MappingMode = BrushMappingMode.Absolute,
                        Center = new Point(695,58), GradientOrigin = new Point(695,58), RadiusX = 108, RadiusY = 94 };
                    fade.GradientStops.Add(new GradientStop(Colors.Transparent,.58));
                    fade.GradientStops.Add(new GradientStop(Colors.Black,1));
                    dc.PushOpacityMask(fade);
                }
                dc.DrawImage(image,new Rect(0,0,766,516));
                if (reze) dc.Pop();
                dc.PushTransform(new TranslateTransform(26,reze ? 21 : 42));
                dc.DrawRoundedRectangle(ink,new Pen(new SolidColorBrush(Color.FromRgb(69,73,94)),1),new Rect(0,0,246,78),13,13);
                dc.DrawRoundedRectangle(color,null,new Rect(12,13,52,52),10,10);
                dc.DrawText(Label(mark,29,ink),new Point(22,18));
                dc.DrawText(Label("Adobe",13,color),new Point(76,5));
                dc.DrawText(Label(app,23,Brushes.White),new Point(75,18));
                var by = Label("Artwork by " + name,11,Brushes.WhiteSmoke);
                double ratio = Math.Min(1,160 / by.Width);
                dc.PushTransform(new ScaleTransform(ratio,ratio,76,58));
                dc.DrawText(by,new Point(76,50));
                dc.Pop();
                dc.Pop();
            }
            drawing.Freeze();
            return new DrawingImage(drawing);
        }

        static FormattedText Label(string value, double size, Brush brush) {
            return new FormattedText(value,System.Globalization.CultureInfo.CurrentCulture,FlowDirection.LeftToRight,
                new Typeface("Segoe UI Semibold"),size,brush,1.0);
        }

        BitmapSource RenderDesign() {
            if (design == "custom") return source;
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
                dc.DrawImage(Find<Image>("Art").Source,new Rect(0,0,1532,1032));
            var rendered = new RenderTargetBitmap(1532,1032,96,96,PixelFormats.Pbgra32);
            rendered.Render(visual);
            rendered.Freeze();
            return rendered;
        }

        void Choose(Button tile, string title, string id, byte[][] pack) {
            if (tile == active) return;
            byte[][] images = pack ?? Installer.Pictures(id);
            source = images.Length == 1 ? AdobeFiles.ReadPng(images[0]) : Decode(images[1], 1532);
            Find<Image>("Art").Source = source;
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
            var thumbnail = new Image { Height = 78, Source = Branded(Decode(images[0], 320),id,"Splashcut") };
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
            this.themes = themes;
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
            string year = Regex.Match((info.ProductName ?? "") + " " + Path.GetDirectoryName(path), @"\b20\d\d\b").Value;
            var option = new ComboBoxItem { Tag = path, ToolTip = path,
                Content = (app + " " + year).Trim() + "   ·   " + (info.FileVersion ?? "Unknown build") };
            versions.Items.Add(option);
            if (select) versions.SelectedItem = option;
        }

        void Browse() {
            var file = new OpenFileDialog { Title = "Find " + app,
                Filter = app == AE ? "After Effects (AfterFX.exe or AfterFXLib.dll)|AfterFX.exe;AfterFXLib.dll" : app + "|" + executable };
            if (file.ShowDialog(Window) != true) return;
            try {
                if (app != AE) {
                    if (!String.Equals(Path.GetFileName(file.FileName),executable,StringComparison.OrdinalIgnoreCase))
                        throw new IOException("Choose " + executable + ".");
                    AddInstall(file.FileName,true);
                    return;
                }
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
                if (app == AE || themes == null) {
                    var catalog = await Task.Run(() => Installer.Catalog());
                    themes = (IDictionary)catalog.Properties["Themes"].Value;
                    if (app == AE) Populate(themes, (string[])catalog.Properties["Paths"].Value);
                }
                if (app != AE) Populate(themes,await Task.Run(() => AdobeFiles.Discover(app)));
            } catch (Exception ex) { Report(ex); }
            finally { SetBusy(false); }
        }

        async void Import() {
            var file = new OpenFileDialog { Title = "Import a design for " + app,
                Filter = app == AE ? "Splashcut pack|*.splashcut" : "Landscape PNG (3:2)|*.png" };
            if (file.ShowDialog(Window) != true) return;
            string path = file.FileName;
            SetBusy(true, "Checking design…");
            try {
                if (app != AE) {
                    if (new FileInfo(path).Length > 48*1024*1024) throw new IOException("Use a PNG up to 48 MB.");
                    var bytes = await Task.Run(() => File.ReadAllBytes(path));
                    AdobeFiles.ReadPng(bytes);
                    AddTile(Path.GetFileNameWithoutExtension(path), "custom", new[] { bytes });
                    return;
                }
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
                versions.Items.Count == 0 ? "Browse for " + executable + "." : "Choose which installation to change.";
            folder.ToolTip = path;
            string name = credit.Text.Trim();
            int bytes = Encoding.UTF8.GetByteCount(name);
            bool png = app != AE && design == "custom";
            bool valid = png || (bytes > 0 && bytes <= 32 && !Regex.IsMatch(name, @"[\p{C}=$]"));
            Find<DockPanel>("CreditLabel").Visibility = Find<Border>("Field").Visibility =
                Find<TextBlock>("ReviewCredit").Visibility = png ? Visibility.Collapsed : Visibility.Visible;
            var hint = Find<TextBlock>("FormatHint");
            hint.Visibility = app == AE ? Visibility.Collapsed : Visibility.Visible;
            hint.Text = png ? "Your PNG will be resized without adding a logo or credit." :
                "Experimental · Gallery or 3:2 PNG";
            if (app != AE && source != null)
                Find<Image>("Art").Source = Branded(source,design,valid ? name : "…");
            var count = Find<TextBlock>("Count");
            count.Text = bytes + " / 32 bytes";
            count.Foreground = valid ? muted : accent;
            Find<Border>("Field").BorderBrush = valid && !credit.IsKeyboardFocusWithin ? line : accent;
            Find<TextBlock>("Byline").Text = "Artwork by " + name;
            Action("Apply").IsEnabled = Action("Check").IsEnabled = valid && design != null && path != null;
            bool canRestore = path != null && (app == AE ? File.Exists(Path.Combine(Path.GetDirectoryName(path), "Splashcut.original"))
                : AdobeFiles.CanRestore(app,path));
            Action("Restore").IsEnabled = canRestore;
            Action("Restore").ToolTip = canRestore ? "Restore this installation’s verified backup." : "Available after your first switch.";
            ToolTipService.SetShowOnDisabled(Action("Restore"), true);
            if (!valid) Status("Use 1–32 UTF-8 bytes. Avoid control characters, = and $.", accent);
            else if (path == null) Status("Choose your " + app + " installation to test or apply this design.");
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
            if (app != AE) Find<TextBlock>("ReviewNote").Text = "Close " + app + " first. " +
                (restore ? "Restore this build’s saved resources." :
                "Experimental support. Splashcut will back up and replace the " +
                (app == AdobeFiles.PS ? "Photoshop icon archives and index." : "splash PNG files.") +
                " Check startup and open a document before continuing.");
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
                if (app != AE) {
                    var art = restore ? null : RenderDesign();
                    int files = await Task.Run(() => AdobeFiles.Execute(app,path,art,test,restore));
                    Update();
                    Status(test ? files + " files checked in memory. Startup still needs testing." :
                        restore ? "Saved files verified and restored." : "Files verified. Open " + app + " to check startup.",
                        Brushes.MediumAquamarine);
                    return;
                }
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
            } catch (UnauthorizedAccessException) {
                Status("Windows denied access. Close the app and run Splashcut as administrator.",accent);
            } catch (Exception ex) { Report(ex); }
            finally { SetBusy(false); }
        }
    }
}
