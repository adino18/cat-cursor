using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Button = System.Windows.Controls.Button;
using CheckBox = System.Windows.Controls.CheckBox;
using ComboBox = System.Windows.Controls.ComboBox;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Image = System.Windows.Controls.Image;
using Orientation = System.Windows.Controls.Orientation;
using TextBox = System.Windows.Controls.TextBox;
using Skin = global::Style;

/// The window where you pick, change and make characters: a display case, lit in the colour of whoever stands in it.
sealed class Studio : Window
{
    readonly Model model; readonly Animator anim = new Animator(); Act act = Act.idle; bool bones, filling; int tab;
    readonly Backdrop back = new Backdrop(); readonly Turntable table = new Turntable(); readonly Canvas set = new Canvas(); readonly Grid view = new Grid { Background = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.SizeWE, ClipToBounds = true };
    readonly Image stage = new Image { Stretch = Stretch.Fill, IsHitTestVisible = false }; readonly Trail glow = new Trail(); readonly ScaleTransform hop = new ScaleTransform(1, 1);
    readonly TextBlock name = new TextBlock { FontFamily = Theme.Display, FontWeight = FontWeights.SemiBold, FontSize = 36, TextTrimming = TextTrimming.CharacterEllipsis }, kind = new TextBlock { FontSize = 14, Margin = new Thickness(1, 1, 0, 0) }, state = new TextBlock { FontSize = 12.5, Margin = new Thickness(0, 2, 0, 0) };
    readonly StackPanel side = new StackPanel { Margin = new Thickness(20, 2, 14, 18) }, gallery = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(28, 0, 28, 12) };
    readonly ScrollViewer shelf = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false }, panel = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Margin = new Thickness(0, 8, 4, 0) };
    readonly CheckBox power = new CheckBox { VerticalAlignment = VerticalAlignment.Center }; readonly Button bone, delete, tabStyle, tabCursor; readonly TranslateTransform slide = new TranslateTransform(); readonly StackPanel bottom = new StackPanel(); readonly Rows wrap = new Rows { Margin = new Thickness(20, 0, 20, 10), VerticalAlignment = VerticalAlignment.Bottom };
    readonly Dictionary<Act, Button> moves = new Dictionary<Act, Button>(); readonly List<(string id, Button button)> tiles = new List<(string, Button)>(); readonly Dictionary<string, string> dressed = new Dictionary<string, string>(); readonly Picker picker = new Picker();
    WriteableBitmap frame; Surface canvas; readonly Powers powers = new Powers(); Act? cue; TimeSpan last; string shown = "", listed = "", form = "", standing = "";
    double u = 2, sharp = 1, dpi = 1; Point feet; readonly BitmapCache still = new BitmapCache();       // the turntable is only drawn again when it turns or changes colour
    readonly Lamp[] paint = Mood.Parts.Select(p => new Lamp()).ToArray(); Mood from, to, now; double turning = 1; bool placed, smooth;

    public Studio(Model m, int firstTab = 0)
    {
        model = m; tab = firstTab; Resources.MergedDictionaries.Add(Theme.Styles); foreach (var p in Mood.Parts) Resources[p.ToString()] = paint[(int)p].Brush; Resources["ring"] = new SolidColorBrush(Color.FromArgb(70, 255, 255, 255));
        Title = "Cat Cursor"; Width = 1120; Height = 800; MinWidth = 900; MinHeight = 680; FontFamily = Theme.Text; FontSize = 13.5; UseLayoutRounding = true;
        SetResourceReference(BackgroundProperty, "page"); SetResourceReference(ForegroundProperty, "ink"); TextOptions.SetTextFormattingMode(this, TextFormattingMode.Ideal);
        WindowStartupLocation = WindowStartupLocation.CenterScreen; MaxHeight = SystemParameters.WorkArea.Height; MaxWidth = Math.Max(1120, SystemParameters.WorkArea.Width);

        // The stage: turntable, power, character
        set.Children.Add(table); set.Children.Add(glow); set.Children.Add(stage); table.CacheMode = still; RenderOptions.SetBitmapScalingMode(set, BitmapScalingMode.NearestNeighbor); stage.RenderTransform = hop; view.Children.Add(set);
        double grab = 0; view.MouseLeftButtonDown += (o, e) => { grab = e.GetPosition(view).X; view.CaptureMouse(); }; view.MouseLeftButtonUp += (o, e) => view.ReleaseMouseCapture();
        view.MouseMove += (o, e) => { if (!view.IsMouseCaptured) return; double x = e.GetPosition(view).X; anim.heading = M.wrapAngle(anim.heading + (float)(x - grab) * 0.014f); grab = x; };
        kind.SetResourceReference(TextBlock.ForegroundProperty, "soft"); var title = new StackPanel { Margin = new Thickness(28, 14, 200, 0), VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left, IsHitTestVisible = false }; title.Children.Add(name); title.Children.Add(kind); view.Children.Add(title);
        bone = Make("Show bones", "move", () => { bones = !bones; bone.Tag = bones ? "on" : null; });
        var hint = new TextBlock { Text = "Drag to turn", FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0), IsHitTestVisible = false }; hint.SetResourceReference(TextBlock.ForegroundProperty, "soft");
        var corner = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 22, 14, 0) }; corner.Children.Add(hint); corner.Children.Add(bone); view.Children.Add(corner);
        foreach (Act a in Enum.GetValues(typeof(Act))) { var b = Make(Acts.Labels[(int)a], "move", () => { Play(a); model.Sound(a); }); b.Margin = new Thickness(1); moves[a] = b; wrap.Children.Add(b); }
        view.Children.Add(wrap); view.SizeChanged += (o, e) => placed = false; wrap.SizeChanged += (o, e) => placed = false; SizeChanged += (o, e) => placed = false;

        // The panel: the switch, then the style and cursor settings
        AutomationProperties.SetName(power, "Cat cursor"); power.Click += (o, e) => model.Toggle(power.IsChecked == true); state.SetResourceReference(TextBlock.ForegroundProperty, "soft");
        var head = new DockPanel { Margin = new Thickness(20, 16, 20, 14) }; DockPanel.SetDock(power, Dock.Right); head.Children.Add(power);
        var words = new StackPanel(); words.Children.Add(new TextBlock { Text = "Cat Cursor", FontSize = 15.5, FontWeight = FontWeights.SemiBold }); words.Children.Add(state); head.Children.Add(words);
        tabStyle = Make("Style", "seg", () => Tab(0)); tabCursor = Make("Cursor", "seg", () => Tab(1));
        var knob = new Border { CornerRadius = new CornerRadius(8), Margin = new Thickness(3), HorizontalAlignment = HorizontalAlignment.Left, Width = 148, RenderTransform = slide }; knob.SetResourceReference(Border.BackgroundProperty, "raised");
        var pair = new UniformGrid { Columns = 2 }; pair.Children.Add(tabStyle); pair.Children.Add(tabCursor); var both = new Grid(); both.Children.Add(knob); both.Children.Add(pair);
        var tabs = new Border { CornerRadius = new CornerRadius(11), Margin = new Thickness(20, 0, 20, 4), Child = both }; tabs.SetResourceReference(Border.BackgroundProperty, "page"); tabs.SizeChanged += (o, e) => { knob.Width = Math.Max(0, tabs.ActualWidth / 2 - 6); Knob(false); };
        delete = Make("Delete", "move", AskDelete); delete.Height = 34; var surprise = Make("Surprise me", "primary", () => model.Add(Skin.Surprise())); var copy = Make("Copy this style", "pill", model.Duplicate); copy.Margin = new Thickness(8, 0, 4, 0);
        var foot = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(20, 12, 10, 14) }; foreach (var b in new[] { surprise, copy, delete }) foot.Children.Add(b);
        var rule = new Border { Height = 1 }; rule.SetResourceReference(Border.BackgroundProperty, "line"); bottom.Children.Add(rule); bottom.Children.Add(foot);
        panel.Content = side; var stack = new DockPanel(); foreach (var (x, d) in new (UIElement, Dock)[] { (head, Dock.Top), (tabs, Dock.Top), (bottom, Dock.Bottom) }) { DockPanel.SetDock(x, d); stack.Children.Add(x); } stack.Children.Add(panel);
        var card = new Border { CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1), Child = stack, Margin = new Thickness(0, 12, 20, 6) }; card.SetResourceReference(Border.BackgroundProperty, "panel"); card.SetResourceReference(Border.BorderBrushProperty, "line");

        // The shelf
        shelf.Template = (ControlTemplate)Theme.Styles["shelf"]; shelf.Content = gallery; shelf.PreviewMouseWheel += (o, e) => { shelf.ScrollToHorizontalOffset(shelf.HorizontalOffset - e.Delta); e.Handled = true; }; shelf.Margin = new Thickness(0, 6, 0, 10);
        shelf.SizeChanged += (o, e) => { double k = Math.Min(0.2, 24 / Math.Max(1, shelf.ActualWidth)); var f = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(0, 0), EndPoint = new Point(shelf.ActualWidth, 0) }; foreach (var (c, at) in new[] { (Colors.Transparent, 0), (Colors.Black, k), (Colors.Black, 1 - k), (Colors.Transparent, 1) }) f.GradientStops.Add(new GradientStop(c, at)); f.Freeze(); ((UIElement)shelf.Template.FindName("edges", shelf)).OpacityMask = f; };

        var all = new Grid(); all.ColumnDefinitions.Add(new ColumnDefinition()); all.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(364) }); all.RowDefinitions.Add(new RowDefinition()); all.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetColumnSpan(back.View, 2); Grid.SetRowSpan(back.View, 2); Grid.SetColumn(card, 1); Grid.SetRow(shelf, 1); Grid.SetColumnSpan(shelf, 2); foreach (UIElement x in new UIElement[] { back.View, view, card, shelf, picker }) all.Children.Add(x); Content = all;
        Play(Act.idle); Light(Mood.Of(model.Current), false); Tab(tab); Refresh();
        model.Changed += Refresh; model.Toggled += Refresh; CompositionTarget.Rendering += Tick; SourceInitialized += (o, e) => Caption();
        Closed += (o, e) => { model.Changed -= Refresh; model.Toggled -= Refresh; CompositionTarget.Rendering -= Tick; canvas?.Dispose(); glow.Dispose(); model.Save(); };
    }

    static Button Make(string t, string look, Action a) { var b = new Button { Content = t, Style = (System.Windows.Style)Theme.Styles[look] }; b.Click += (o, e) => a(); return b; }
    void Play(Act a) { moves[act].Tag = null; act = a; moves[a].Tag = "on"; cue = a; anim.play(a, true); }
    void Tab(int i) { bool other = tab != i; tab = i; bottom.Visibility = i == 0 ? Visibility.Visible : Visibility.Collapsed; tabStyle.Tag = i == 0 ? "on" : null; tabCursor.Tag = i == 1 ? "on" : null; form = ""; Fill(); panel.ScrollToTop(); Knob(other); if (other) Ease(side, OpacityProperty, 0, 1, 0.18); }
    void Knob(bool move) { double x = tab == 0 ? 0 : ((FrameworkElement)tabStyle.Parent).ActualWidth / 2; if (move) Ease(slide, TranslateTransform.XProperty, null, x, 0.22); else { slide.BeginAnimation(TranslateTransform.XProperty, null); slide.X = x; } }
    static void Ease(IAnimatable o, DependencyProperty p, double? a, double b, double secs)
    {
        if (Theme.Still) { o.BeginAnimation(p, null); ((DependencyObject)o).SetValue(p, b); return; }
        o.BeginAnimation(p, new DoubleAnimation { From = a, To = b, Duration = TimeSpan.FromSeconds(secs), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
    }

    // ---- light
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int what, ref int value, int size);
    /// Windows 11 gives the title bar the window's own colour. Windows 10 only knows light and dark.
    void Caption()
    {
        var h = new System.Windows.Interop.WindowInteropHelper(this).Handle; if (h == IntPtr.Zero || now == null) return;
        int Bgr(Mood.Part p) { var c = now[p]; return c.R | c.G << 8 | c.B << 16; }
        int dark = 1, page = Bgr(Mood.Part.page), ink = Bgr(Mood.Part.ink); DwmSetWindowAttribute(h, 20, ref dark, 4); DwmSetWindowAttribute(h, 35, ref page, 4); DwmSetWindowAttribute(h, 34, ref page, 4); DwmSetWindowAttribute(h, 36, ref ink, 4);
    }
    /// The lights fade when somebody else steps on the stage. While a character is being changed they follow at once, and stay as they are when no colour changed.
    void Light(Mood m, bool slowly) { if (m.Same(to)) return; from = now ?? m; to = m; turning = slowly && !Theme.Still ? 0 : 1; if (turning == 1) Shine(m); }
    void Shine(Mood m) { now = m; foreach (var p in Mood.Parts) paint[(int)p].Color = m[p]; back.Paint(m[Mood.Part.page], m[Mood.Part.glow]); Caption(); }

    /// The character stands in the middle of the space that the moves leave free, as big as fits.
    void Place()
    {
        double w = view.ActualWidth, h = view.ActualHeight - wrap.ActualHeight - 14; if (w < 50 || h < 50) return; placed = true;
        u = Math.Max(1.3, Math.Min(2.9, Math.Min(w / 225, (h - 34) / 190))); feet = new Point(Math.Round(w / 2), Math.Round(h - 50 * u - Math.Max(0, h - 34 - 190 * u) / 2));
        // Every picture lies exactly on the screen's pixels, so none has to be stretched. Without a graphics card, stretching takes twice as long as everything else.
        dpi = VisualTreeHelper.GetDpi(this).DpiScaleX * sharp; double On(double v) => Math.Round(v * dpi) / dpi;
        stage.Width = (int)(Rig.CanvasW * u * dpi) / dpi; stage.Height = (int)(Rig.CanvasH * u * dpi) / dpi; Canvas.SetLeft(stage, On(feet.X - Rig.OriginX * u)); Canvas.SetTop(stage, On(feet.Y - (Rig.CanvasH - Rig.OriginY) * u)); hop.CenterX = Rig.OriginX * u; hop.CenterY = (Rig.CanvasH - Rig.OriginY) * u;
        foreach (var x in new FrameworkElement[] { glow, table }) { x.Width = view.ActualWidth; x.Height = view.ActualHeight; } still.RenderAtScale = dpi; var all = (FrameworkElement)Content; back.Place(all.ActualWidth, all.ActualHeight, feet, u, dpi); if (now != null) back.Paint(now[Mood.Part.page], now[Mood.Part.glow]);
    }

    /// Another screen, or the same one over Remote Desktop.
    protected override void OnDpiChanged(DpiScale a, DpiScale b) { base.OnDpiChanged(a, b); placed = false; }
    void Tick(object o, EventArgs e)
    {
        var t = ((RenderingEventArgs)e).RenderingTime; if (t == last || WindowState == WindowState.Minimized) return;
        float dt = last == TimeSpan.Zero ? 1 / 60f : M.clamp((float)(t - last).TotalSeconds, 0.001f, 0.05f); last = t; Draw(dt);
    }
    void Draw(float dt)
    {
        if (!placed) Place(); if (!placed) return;
        if (turning < 1) { turning = Math.Min(1, turning + dt / 0.5); Shine(turning == 1 ? to : Mood.Mix(from, to, turning * turning * (3 - 2 * turning))); }
        anim.gait = act == Act.run ? 2.7f : 1.5f; anim.step(dt); if (act.Duration() != null && anim.finished) Play(Act.idle);
        double z = u * dpi; int w = (int)(Rig.CanvasW * z), h = (int)(Rig.CanvasH * z);
        if (canvas == null || canvas.w != w || canvas.h != h) { canvas?.Dispose(); canvas = new Surface(w, h); frame = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null); stage.Source = frame; }
        Still.Live(canvas, anim, model.Current, (float)z, 0, 0, bones);
        Native.GdiFlush(); frame.WritePixels(new Int32Rect(0, 0, w, h), canvas.bits, w * h * 4, w * 4);
        if (hop.ScaleX != 1 != smooth) { smooth = !smooth; RenderOptions.SetBitmapScalingMode(stage, smooth ? BitmapScalingMode.LowQuality : BitmapScalingMode.NearestNeighbor); }
        table.Set(feet, u, anim.heading, now); Glow(dt);
    }
    /// The hero's power, behind the character and across the whole stage. The preview runs on the spot, so its trail is carried backwards instead.
    void Glow(float dt)
    {
        var s = model.Current; double t = anim.heading, v = anim.act == Act.run ? 420 : 0; var at = new P2(Rig.OriginX, Rig.OriginY);
        powers.Step(dt, s.animal == Animal.picture ? Power.none : s.hero, s, at, 1, anim.act, cue, new P2(at.x + Math.Cos(t) * 33, at.y + Math.Sin(t) * 14), new P2(-Math.Cos(t) * v, -Math.Sin(t) * v * 0.42), level: model.Level); cue = null;
        glow.Show(powers.Empty ? null : powers.Sparks(s, 1), feet, u, dpi);
    }

    static readonly Dictionary<string, BitmapSource> thumbs = new Dictionary<string, BitmapSource>();
    static BitmapSource Source(System.Drawing.Bitmap b)
    {
        using (b)
        {
            var d = b.LockBits(new System.Drawing.Rectangle(0, 0, b.Width, b.Height), System.Drawing.Imaging.ImageLockMode.ReadOnly, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            try { var s = BitmapSource.Create(b.Width, b.Height, 96, 96, PixelFormats.Pbgra32, null, d.Scan0, d.Stride * d.Height, d.Stride); s.Freeze(); return s; } finally { b.UnlockBits(d); }
        }
    }
    public static System.Drawing.Bitmap ThumbPicture(Style s, int px) => Still.Image(s, heading: -2.2f, scale: px / Still.ThumbArea(s).Width + 0.0001f, crop: Still.ThumbArea(s));
    static BitmapSource Thumb(Style s)
    {
        if (thumbs.TryGetValue(s.Key, out var hit)) return hit;
        if (thumbs.Count > 150) thumbs.Clear();
        return thumbs[s.Key] = Source(ThumbPicture(s, 168));
    }

    static string Kind(Skin s) => (s.animal == Animal.picture ? (s.imageFile == null ? "Emoji" : "Your own picture") : Skin.AnimalLabels[(int)s.animal] + (s.hero != Power.none ? $" with {Skin.PowerLabels[(int)s.hero].ToLowerInvariant()} powers" : s.pattern == Pattern.solid ? "" : ", " + Skin.PatternLabels[(int)s.pattern].ToLowerInvariant())) + (s.word.Trim() == "" ? "" : $". Says {s.word.Trim()}");
    void Refresh()
    {
        var s = model.Current; power.IsChecked = model.set.enabled; state.Text = model.set.enabled ? "On, and following your mouse" : "Off"; name.Text = s.name; kind.Text = Kind(s);
        delete.Visibility = s.IsBuiltin ? Visibility.Collapsed : Visibility.Visible; bone.IsEnabled = s.animal != Animal.picture;
        if (shown != s.Key) { shown = s.Key; Icon = Source(Still.Head(s, 64)); Light(Mood.Of(s), IsLoaded && standing != s.id); }
        var own = model.custom.AsEnumerable().Reverse().ToList(); string keys = string.Join("\n", own.Select(x => x.id)); bool rebuilt = listed != keys || tiles.Count == 0;
        if (rebuilt)
        {
            listed = keys; gallery.Children.Clear(); tiles.Clear(); dressed.Clear();
            Group("Yours", own); Group("Classics", Skin.Builtins.Where(x => !Skin.Marked(x.animal) && x.hero == Power.none).ToList()); Group("Creatures", Skin.Builtins.Where(x => Skin.Marked(x.animal)).ToList()); Group("Heroes", Skin.Builtins.Where(x => !Skin.Marked(x.animal) && x.hero != Power.none).ToList());
        }
        else foreach (var x in own) if (dressed[x.id] != x.Key) Dress(tiles.First(t => t.id == x.id).button, x);       // only the one that changed
        Button on = null; foreach (var (id, b) in tiles) { b.Tag = id == s.id ? "on" : null; if (id == s.id) on = b; }
        if (standing != s.id || rebuilt) on?.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => Reveal(on)));
        if (standing != s.id) { if (standing != "" && IsLoaded) { Ease(hop, ScaleTransform.ScaleXProperty, 0.9, 1, 0.32); Ease(hop, ScaleTransform.ScaleYProperty, 0.9, 1, 0.32); } standing = s.id; }
        Fill();
    }
    void Group(string title, List<Skin> list)
    {
        if (list.Count == 0) return;
        var row = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var x in list) row.Children.Add(Tile(x));
        var t = new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, Margin = new Thickness(2, 0, 0, 9) }; var g = new StackPanel { Margin = new Thickness(gallery.Children.Count == 0 ? 0 : 18, 0, 0, 0) }; g.Children.Add(t); g.Children.Add(row); gallery.Children.Add(g);
    }
    /// One place on the shelf, lit in the character's own colour.
    Button Tile(Skin x)
    {
        var b = new Button { Style = (System.Windows.Style)Theme.Styles["tile"], Margin = new Thickness(0, 0, 8, 0), Cursor = System.Windows.Input.Cursors.Hand };
        string id = x.id; b.Click += (o, e) => model.Select(id); tiles.Add((id, b)); Dress(b, x); return b;
    }
    void Dress(Button b, Skin x)
    {
        dressed[x.id] = x.Key; var m = Mood.Of(x); var fill = new LinearGradientBrush(m[Mood.Part.raised], m[Mood.Part.panel], 90); fill.Freeze();
        var pool = new System.Windows.Shapes.Ellipse { Width = 84, Height = 58, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 2), Fill = new RadialGradientBrush(Color.FromArgb(150, m[Mood.Part.glow].R, m[Mood.Part.glow].G, m[Mood.Part.glow].B), Color.FromArgb(0, m[Mood.Part.glow].R, m[Mood.Part.glow].G, m[Mood.Part.glow].B)) }; pool.Fill.Freeze();
        var pic = new Grid { Height = 82 }; pic.Children.Add(pool); pic.Children.Add(new Image { Source = Thumb(x), Width = 80, Height = 80 });
        var c = new StackPanel { Width = 96, Margin = new Thickness(0, 6, 0, 9) }; c.Children.Add(pic); c.Children.Add(new TextBlock { Text = x.name, FontSize = 12.5, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(6, 3, 6, 0) });
        b.Content = c; b.Background = fill; AutomationProperties.SetName(b, x.name);
    }
    void Reveal(Button b)
    {
        if (!b.IsDescendantOf(gallery)) return; double x = b.TransformToAncestor(gallery).Transform(new Point()).X + gallery.Margin.Left, w = b.ActualWidth;
        if (x - 44 < shelf.HorizontalOffset) shelf.ScrollToHorizontalOffset(x - 44); else if (x + w + 44 > shelf.HorizontalOffset + shelf.ViewportWidth) shelf.ScrollToHorizontalOffset(x + w + 44 - shelf.ViewportWidth);
    }
    void AskDelete()
    {
        var s = model.Current;
        if (System.Windows.MessageBox.Show(this, "Delete “" + s.name + "”? You can't get it back.", "Delete style", MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel) == MessageBoxResult.OK) model.Remove(s);
    }

    // ---- the form on the right. It is only rebuilt when different rows are needed, so typing and dragging keep their place.
    readonly List<Action<Style>> updates = new List<Action<Style>>();
    void Fill()
    {
        var s = model.Current;
        string need = tab == 1 ? "cursor" : $"{s.animal} {s.pattern == Pattern.solid} {s.pattern >= Pattern.suit} {s.accessory == Accessory.none} {s.hero == Power.none}";
        if (need != form) { form = need; side.Children.Clear(); updates.Clear(); if (tab == 0) StyleForm(s); else CursorForm(); }
        filling = true; foreach (var u in updates) u(s); filling = false;
    }
    void Head(string t) => side.Children.Add(new TextBlock { Text = t, FontSize = 14.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, side.Children.Count == 0 ? 8 : 20, 0, 6) });
    TextBlock Note(string t) { var b = new TextBlock { Text = t, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 6), LineHeight = 18 }; b.SetResourceReference(TextBlock.ForegroundProperty, "soft"); side.Children.Add(b); return b; }
    void Row(string t, FrameworkElement e, double label = 116)
    {
        var d = new DockPanel { Margin = new Thickness(0, 0, 0, 4), MinHeight = 34 }; var l = new TextBlock { Text = t, VerticalAlignment = VerticalAlignment.Center, Width = label };
        AutomationProperties.SetName(e, t); e.VerticalAlignment = VerticalAlignment.Center; d.Children.Add(l); d.Children.Add(e); side.Children.Add(d);
    }
    void Words(string t, Func<Style, string> get, Action<Style, string> put, int max = 40)
    {
        var b = new TextBox { MaxLength = max }; b.TextChanged += (o, e) => { if (!filling) model.Edit(s => put(s, b.Text)); };
        updates.Add(s => { if (b.Text != get(s)) b.Text = get(s); }); Row(t, b);
    }
    void Pick(string t, string[] names, Func<Style, int> get, Action<Style, int> put)
    {
        var b = new ComboBox { ItemsSource = names }; b.SelectionChanged += (o, e) => { if (!filling && b.SelectedIndex >= 0) model.Edit(s => put(s, b.SelectedIndex)); };
        updates.Add(s => b.SelectedIndex = get(s)); Row(t, b);
    }
    void Slide(string t, double lo, double hi, Func<Style, double> get, Action<Style, double> put)
    {
        var b = new Slider { Minimum = lo, Maximum = hi, SmallChange = (hi - lo) / 50, LargeChange = (hi - lo) / 10 }; b.ValueChanged += (o, e) => { if (!filling) model.Edit(s => put(s, b.Value)); };
        updates.Add(s => { if (Math.Abs(b.Value - get(s)) > 1e-4) b.Value = get(s); }); Row(t, b);
    }
    void Tint(string t, Func<Style, string> get, Action<Style, string> put)
    {
        var chip = Theme.Chip(Colors.Black, 24); var code = new TextBlock { FontFamily = Theme.Mono, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
        var both = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 2) }; both.Children.Add(code); both.Children.Add(chip);
        var b = new Button { Content = both, HorizontalAlignment = HorizontalAlignment.Right, Style = (System.Windows.Style)Theme.Styles["bare"], Cursor = System.Windows.Input.Cursors.Hand };
        b.Click += (o, e) => { var s = model.Current; picker.Open(t, b, get(s), new[] { s.fur, s.fur2, s.inner, s.eye, s.pupil, s.accessoryColor, s.outline, s.accent }, h => model.Edit(x => put(x, h))); };
        updates.Add(s => { chip.Background = new SolidColorBrush(Mood.Of(get(s))); code.Text = "#" + get(s).ToUpperInvariant(); }); Row(t, b, 150);
    }
    CheckBox Check(string t, Func<bool> get, Action<bool> put)
    {
        var b = new CheckBox { Content = t, Margin = new Thickness(0, 0, 0, 4) }; b.Click += (o, e) => put(b.IsChecked == true);
        updates.Add(s => b.IsChecked = get()); side.Children.Add(b); return b;
    }

    void StyleForm(Style s)
    {
        Words("Name", x => x.name, (x, v) => x.name = v);
        Pick("Character", Skin.AnimalLabels, x => (int)x.animal, (x, i) => { var a = (Animal)i; if (x.word == Skin.Word(x.animal)) x.word = Skin.Word(a); if (a == Animal.fox) x.fluff = 2.4f; else if (x.animal == Animal.fox) x.fluff = 1; if (Skin.Marked(a)) x.pattern = Pattern.solid; x.animal = a; });
        var tip = Note("Change anything to start your own copy."); updates.Add(x => tip.Visibility = x.IsBuiltin ? Visibility.Visible : Visibility.Collapsed);
        if (s.animal == Animal.picture)
        {
            Head("Picture"); Words("Emoji", x => x.emoji, (x, v) => { x.emoji = Last(v); x.imageFile = null; });
            Note("Press the Windows key and the full stop key (.) for the emoji list.");
            var b = Make("Use my own picture…", "pill", ChoosePicture); b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(0, 6, 0, 0); side.Children.Add(b);
        }
        else
        {
            bool own = Skin.Marked(s.animal), bird = Skin.Bird(s.animal), drake = Skin.Drake(s.animal);       // these have markings of their own, and beaks or horns instead of ears
            Head("Coat"); Pick("Pattern", own ? Skin.PatternLabels.Select((x, i) => i == 0 ? "Natural" : x).ToArray() : Skin.PatternLabels, x => (int)x.pattern, (x, i) => x.pattern = (Pattern)i);
            Tint("Main colour", x => x.fur, (x, v) => x.fur = v);
            if (s.pattern != Pattern.solid || s.animal == Animal.bear || own) Tint("Second colour", x => x.fur2, (x, v) => x.fur2 = v);
            Tint(bird ? "Beak and feet" : drake ? "Horns" : "Inside of ears", x => x.inner, (x, v) => x.inner = v);
            Head("Face"); Tint("Eyes", x => x.eye, (x, v) => x.eye = v); Tint("Pupils", x => x.pupil, (x, v) => x.pupil = v);
            Slide("Eye size", 0.6, 1.4, x => x.eyeSize, (x, v) => x.eyeSize = (float)v); Slide("Pupil size", 0.3, 0.95, x => x.pupilSize, (x, v) => x.pupilSize = (float)v);
            if (s.animal == Animal.cat || s.animal == Animal.bunny || Skin.Bear(s.animal)) Check("Nose", () => model.Current.nose, v => model.Edit(x => x.nose = v));
            Head("Shape"); Slide("Body", 0.8, 1.35, x => x.chub, (x, v) => x.chub = (float)v); Slide("Head", 0.8, 1.25, x => x.head, (x, v) => x.head = (float)v);
            if (s.animal != Animal.penguin) Slide(s.animal == Animal.phoenix ? "Crest" : drake ? "Horns" : "Ears", 0.5, 1.5, x => x.ears, (x, v) => x.ears = (float)v);
            Slide("Tail", 0.4, 1.3, x => x.tail, (x, v) => x.tail = (float)v);
            if (s.animal != Animal.bunny && s.animal != Animal.penguin && !Skin.Bear(s.animal)) Slide(drake ? "Tail thickness" : "Tail fluff", 0.8, 3, x => x.fluff, (x, v) => x.fluff = (float)v);
            Head("Extras"); Pick("Wearing", Skin.AccessoryLabels, x => (int)x.accessory, (x, i) => x.accessory = (Accessory)i);
            bool worn = s.accessory != Accessory.none || s.pattern >= Pattern.suit; if (worn || drake || s.animal == Animal.phoenix) Tint(s.animal == Animal.dragon ? "Wings and spines" : s.animal == Animal.loong ? "Mane and spines" : worn ? "Its colour" : "Feather tips", x => x.accessoryColor, (x, v) => x.accessoryColor = v);
            Pick("Power", Skin.PowerLabels, x => (int)x.hero, (x, i) => x.hero = (Power)i);
        }
        Head("Sticker"); Tint("Edge colour", x => x.outline, (x, v) => x.outline = v); Slide("Edge width", 0, 2, x => x.outlineWidth, (x, v) => x.outlineWidth = (float)v);
        Words("Says", x => x.word, (x, v) => x.word = v, 10); Tint(s.hero == Power.none ? "Hearts and stars" : "Power colour", x => x.accent, (x, v) => x.accent = v);
    }
    static string Last(string v) { var e = System.Globalization.StringInfo.GetTextElementEnumerator(v); string l = ""; while (e.MoveNext()) { var t = e.GetTextElement(); l = l.EndsWith("\u200D") || t == "\uFE0F" || t == "\u200D" || t.StartsWith("\u200D") ? l + t : t; } return l; }
    void ChoosePicture()
    {
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Pick a picture. A PNG with a transparent background looks best.", Filter = "Pictures|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.tif;*.tiff" };
        if (d.ShowDialog(this) != true) return;
        try { using (System.Drawing.Image.FromFile(d.FileName)) { } model.UsePicture(d.FileName); }
        catch (Exception e) when (e is OutOfMemoryException || e is System.IO.IOException || e is UnauthorizedAccessException) { System.Windows.MessageBox.Show(this, "That picture can't be opened. Try a PNG or JPEG.", "Cat Cursor"); }
    }

    void CursorForm()
    {
        var c = model.set; Slider vol = null; CheckBox dot = null;
        Slider Level(string t, double lo, double hi, Func<double> get, Action<double> put, Func<double, string> say)
        {
            var b = new Slider { Minimum = lo, Maximum = hi, SmallChange = (hi - lo) / 50, LargeChange = (hi - lo) / 10 }; var n = new TextBlock { Width = 44, TextAlignment = TextAlignment.Right, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center }; n.SetResourceReference(TextBlock.ForegroundProperty, "soft");
            b.ValueChanged += (o, e) => { n.Text = say(b.Value); if (!filling) { put(b.Value); model.SaveSoon(); } }; updates.Add(s => { b.Value = get(); n.Text = say(b.Value); });
            var both = new DockPanel(); DockPanel.SetDock(n, Dock.Right); both.Children.Add(n); both.Children.Add(b); Row(t, both, 84); AutomationProperties.SetName(b, t); return b;
        }
        string Percent(double v) => Math.Round(v * 100) + "%";
        Head("On the screen"); Level("Size", 36, 150, () => c.size, v => c.size = v, v => Math.Round(v).ToString()); Level("Opacity", 0.3, 1, () => c.opacity, v => c.opacity = v, Percent);
        Head("Pointer"); Check("Hide the normal arrow", () => c.hidePointer, v => { c.hidePointer = v; dot.IsEnabled = v; model.SaveSoon(); });
        dot = Check("Show a dot where you click", () => c.showDot, v => { c.showDot = v; model.SaveSoon(); }); dot.IsEnabled = c.hidePointer;
        Head("Manners"); Check("Step aside while I type", () => c.hideTyping, v => { c.hideTyping = v; model.SaveSoon(); }); Check("Hide in full-screen apps", () => c.hideFull, v => { c.hideFull = v; model.SaveSoon(); }); Check("Nap when I'm away", () => c.naps, v => { c.naps = v; model.SaveSoon(); });
        Head("Powers"); var much = new ComboBox { ItemsSource = new[] { "Automatic", "Off", "Light", "Full" } }; much.SelectionChanged += (o, e) => { if (!filling && much.SelectedIndex >= 0) { c.powers = (PowerLevel)much.SelectedIndex; model.SaveSoon(); } };
        updates.Add(s => much.SelectedIndex = (int)c.powers); Row("Strength", much); Note("Automatic is light over Remote Desktop, and full everywhere else.");
        Head("Sound"); Check("Sound effects", () => c.sounds, v => { c.sounds = v; vol.IsEnabled = v; model.SaveSoon(); model.Sound(Act.meow); });
        vol = Level("Volume", 0.05, 1, () => c.soundVolume, v => { c.soundVolume = v; model.Sound(Act.meow); }, Percent); vol.IsEnabled = c.sounds;
        Head("Windows"); Check("Open when I sign in", () => model.AtLogin, v => { try { model.AtLogin = v; } catch (Exception e) when (e is UnauthorizedAccessException || e is System.Security.SecurityException) { System.Windows.MessageBox.Show(this, "Windows didn't allow that: " + e.Message, "Cat Cursor"); } Fill(); });
        Note("Turn the cat on or off from anywhere:").Margin = new Thickness(0, 6, 0, 6);
        var keys = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var k in new[] { "Ctrl", "Alt", "Shift", "C" }) { var cap = new Border { CornerRadius = new CornerRadius(7), Padding = new Thickness(10, 4, 10, 5), Margin = new Thickness(0, 0, 5, 0), BorderThickness = new Thickness(1, 1, 1, 2), Child = new TextBlock { Text = k, FontSize = 12.5 } }; cap.SetResourceReference(Border.BackgroundProperty, "field"); cap.SetResourceReference(Border.BorderBrushProperty, "raised"); keys.Children.Add(cap); } side.Children.Add(keys);
        Head("What it reacts to");
        foreach (var (when, does) in new[] { ("Click", "Taps with a paw"), ("Drag", "Pulls with both paws"), ("Scroll", "Rolls up"), ("Volume keys", "Talks"), ("Gentle shake", "Purrs"), ("Hard shake", "Gets dizzy"), ("An app opening", "Waits with you"), ("Left alone", "Sits, then sleeps") })
        {
            var d = new DockPanel { Margin = new Thickness(0, 0, 0, 7) }; var a = new TextBlock { Text = when, Width = 128 }; a.SetResourceReference(TextBlock.ForegroundProperty, "soft"); d.Children.Add(a); d.Children.Add(new TextBlock { Text = does }); side.Children.Add(d);
        }
    }

    // ---- for the tests
    public void Do(Act a, bool scroll) { Play(a); if (scroll) panel.ScrollToBottom(); }
    public Color Paint(Mood.Part p) => paint[(int)p].Color;
    public Picker OpenPicker() { foreach (var d in side.Children.OfType<DockPanel>()) foreach (var b in d.Children.OfType<Button>()) { b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); return picker; } return null; }
    /// A picture of the window's contents, `zoom` times as sharp as the screen.
    public void Snap(string path, double zoom = 1)
    {
        var root = (FrameworkElement)Content; if (zoom != 1) { sharp = zoom; placed = false; Draw(0.001f); UpdateLayout(); }
        Save(root, root.ActualWidth, root.ActualHeight, path, zoom); if (zoom != 1) { sharp = 1; placed = false; }
    }
    public void Save(FrameworkElement what, double w, double h, string path, double zoom)
    {
        var r = new RenderTargetBitmap((int)(w * zoom), (int)(h * zoom), 96 * zoom, 96 * zoom, PixelFormats.Pbgra32); var v = new DrawingVisual();
        using (var g = v.RenderOpen()) { var all = new Rect(0, 0, w, h); g.DrawRectangle(new SolidColorBrush(Paint(Mood.Part.page)), null, all); g.DrawRectangle(new VisualBrush(what) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top }, null, all); }
        r.Render(v); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(r)); using (var f = System.IO.File.Create(path)) e.Save(f);
    }
    public IEnumerable<string> ClickEverything()     // presses every move, tab and style
    {
        void Press(Button b) => b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
        foreach (var m in moves) { Press(m.Value); yield return "move " + m.Key; }
        Press(tabCursor); yield return "cursor tab"; Press(tabStyle); yield return "style tab"; Press(bone); yield return "bones on"; Press(bone); yield return "bones off";
        foreach (var t in tiles.ToList()) { Press(t.button); yield return "style " + model.Current.name; }
    }
}

/// Rows that wrap, each one centred and about as long as the others.
sealed class Rows : System.Windows.Controls.Panel
{
    Size Place(double width, bool put)
    {
        double y = 0; var row = new List<UIElement>(); double x = 0, sum = Children.Cast<UIElement>().Sum(c => c.DesiredSize.Width), even = sum / Math.Max(1, Math.Ceiling(sum / Math.Max(1, width - 40)));
        void Flush() { double h = 0, at = (width - x) / 2; foreach (var c in row) { if (put) c.Arrange(new Rect(new Point(at, y), c.DesiredSize)); at += c.DesiredSize.Width; h = Math.Max(h, c.DesiredSize.Height); } y += h; row.Clear(); x = 0; }
        foreach (UIElement c in Children) { if (row.Count > 0 && (x + c.DesiredSize.Width > width || x + c.DesiredSize.Width / 2 > even)) Flush(); row.Add(c); x += c.DesiredSize.Width; }
        Flush(); return new Size(width, y);
    }
    protected override Size MeasureOverride(Size s) { foreach (UIElement c in Children) c.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); return Place(double.IsInfinity(s.Width) ? 480 : s.Width, false); }
    protected override Size ArrangeOverride(Size s) { Place(s.Width, true); return s; }
}
