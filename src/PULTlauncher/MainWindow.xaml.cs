using System.Net.Http;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using Ellipse = System.Windows.Shapes.Ellipse;
using Polygon = System.Windows.Shapes.Polygon;
using Microsoft.Win32;

namespace PULTlauncher;

public partial class MainWindow : Window
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private readonly string _dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PULTlauncher");
    private string _settingsPath = "";
    private List<string> _versions = [];
    private string _selectedVersion = "";
    private int _ramGb = 4;
    private string _skinPath = "";
    private Model3DGroup? _skinModel;
    private AxisAngleRotation3D? _skinRotation;
    private bool _rotating;
    private Point _lastDrag;
    private BitmapSource? _uiAtlas;

    public MainWindow()
    {
        InitializeComponent();
        _uiAtlas = LoadUiAtlas();
        if (_uiAtlas != null) TopSettingsButton.Content = AtlasImage(new Int32Rect(772, 455, 68, 70), 28, 28);
        _settingsPath = Path.Combine(_dataDir, "settings.json");
        LoadSettings();
        ShowHome();
        _ = LoadVersionsAsync();
    }

    private void LoadSettings()
    {
        try
        {
            Directory.CreateDirectory(_dataDir);
            if (!File.Exists(_settingsPath)) return;
            using var doc = JsonDocument.Parse(File.ReadAllText(_settingsPath));
            if (doc.RootElement.TryGetProperty("version", out var v)) _selectedVersion = v.GetString() ?? "";
            if (doc.RootElement.TryGetProperty("ram_gb", out var r)) _ramGb = Math.Clamp(r.GetInt32(), 2, 32);
            if (doc.RootElement.TryGetProperty("skin", out var sk)) _skinPath = sk.GetString() ?? "";
        }
        catch { _selectedVersion = ""; _ramGb = 4; }
    }

    private void SaveSettings()
    {
        Directory.CreateDirectory(_dataDir);
        File.WriteAllText(_settingsPath, JsonSerializer.Serialize(new { version = _selectedVersion, ram_gb = _ramGb, skin = _skinPath }, new JsonSerializerOptions { WriteIndented = true }));
    }

    private async Task LoadVersionsAsync()
    {
        try
        {
            StatusText.Text = "Загружаем официальный каталог Mojang…";
            using var stream = await Http.GetStreamAsync("https://piston-meta.mojang.com/mc/game/version_manifest_v2.json");
            using var doc = await JsonDocument.ParseAsync(stream);
            _versions = doc.RootElement.GetProperty("versions").EnumerateArray()
                .Where(x => x.GetProperty("type").GetString() == "release")
                .Select(x => x.GetProperty("id").GetString() ?? "")
                .Where(x => x.Length > 0).ToList();
            StatusText.Text = $"Каталог загружен • релизов: {_versions.Count}";
            if (PageFrame.Content is Page page && page.Content is Panel panel) RefreshVersionControls(panel);
        }
        catch { StatusText.Text = "Не удалось загрузить каталог. Проверь интернет."; }
    }

    private void RefreshVersionControls(Panel panel)
    {
        foreach (var combo in FindVisualChildren<ComboBox>(panel))
        {
            combo.ItemsSource = _versions;
            combo.SelectedItem = _versions.Contains(_selectedVersion) ? _selectedVersion : _versions.FirstOrDefault();
        }
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject dep) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(dep); i++)
        {
            var child = VisualTreeHelper.GetChild(dep, i);
            if (child is T t) yield return t;
            foreach (var nested in FindVisualChildren<T>(child)) yield return nested;
        }
    }

    private StackPanel PageShell(string title, string subtitle)
    {
        var root = new StackPanel();
        root.Children.Add(new TextBlock { Text = title, FontSize = 26, FontWeight = FontWeights.Bold, Margin = new Thickness(0,0,0,6) });
        root.Children.Add(new TextBlock { Text = subtitle, Foreground = (Brush)FindResource("TextMuted"), Margin = new Thickness(0,0,0,18) });
        return root;
    }

    private Border MakePanel(UIElement child) => new()
    {
        Background = (Brush)FindResource("PurplePanelTexture"),
        BorderBrush = new SolidColorBrush(Color.FromRgb(91,59,126)),
        BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(10),
        Padding = new Thickness(18), Child = child, Margin = new Thickness(0,0,0,14)
    };

    private void ShowHome()
    {
        // Lobby is rebuilt from native WPF shapes; no screenshot crops or stretched bitmap fragments.
        var root = new Grid { Background = new SolidColorBrush(Color.FromRgb(55, 27, 119)), ClipToBounds = true };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(132) });

        var content = new Grid { Margin = new Thickness(18, 18, 18, 8) };
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(194) });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(360) });

        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
        left.Children.Add(CreateLobbyTile("МАГАЗИН", "Бонус ждёт", Color.FromRgb(190, 38, 58), Color.FromRgb(245, 89, 105), 0));
        left.Children.Add(CreateLobbyTile("МОЙ СКИН", "Загрузи свой", Color.FromRgb(20, 104, 170), Color.FromRgb(77, 165, 221), 1));
        left.Children.Add(CreateLobbyTile("ИГРАТЬ С ДРУЗЬЯМИ", "Сетевая игра", Color.FromRgb(43, 35, 83), Color.FromRgb(116, 83, 171), 2));
        Grid.SetColumn(left, 0);
        content.Children.Add(left);

        var center = new Grid { ClipToBounds = true };
        center.Children.Add(new Border
        {
            Width = 650, Height = 650, CornerRadius = new CornerRadius(325),
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Background = new RadialGradientBrush(new GradientStopCollection {
                new GradientStop(Color.FromArgb(155, 206, 166, 255), 0),
                new GradientStop(Color.FromArgb(78, 159, 107, 244), .52),
                new GradientStop(Color.FromArgb(0, 87, 43, 160), 1) })
        });
        center.Children.Add(CreateSkinViewport());
        Grid.SetColumn(center, 1);
        content.Children.Add(center);

        var promo = new Border {
            Width = 350, Height = 132, VerticalAlignment = VerticalAlignment.Center,
            Background = new SolidColorBrush(Color.FromRgb(15, 25, 32)),
            BorderBrush = new SolidColorBrush(Color.FromRgb(5, 12, 19)),
            BorderThickness = new Thickness(5), Padding = new Thickness(8),
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 8, ShadowDepth = 4, Opacity = .5 }
        };
        var promoGrid = new Grid();
        promoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(106) });
        promoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        var promoArt = new Border { Background = new LinearGradientBrush(Color.FromRgb(190, 154, 77), Color.FromRgb(46, 75, 49), 45), Margin = new Thickness(0,0,9,0) };
        promoArt.Child = CreateMiniBlockScene();
        Grid.SetColumn(promoArt, 0);
        promoGrid.Children.Add(promoArt);
        var promoText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        promoText.Children.Add(new TextBlock { Text = "ПОПРОБУЙ СЕГОДНЯ", Foreground = new SolidColorBrush(Color.FromRgb(255, 215, 72)), FontSize = 10, FontWeight = FontWeights.Black });
        promoText.Children.Add(new TextBlock { Text = "Arcana 1.4.3", Foreground = Brushes.White, FontSize = 18, FontWeight = FontWeights.Bold, Margin = new Thickness(0,2,0,1) });
        promoText.Children.Add(new TextBlock { Text = "fabric • 1.20.1 • ★ 4 920", Foreground = new SolidColorBrush(Color.FromRgb(184, 194, 200)), FontSize = 9 });
        var promoButton = new Button { Content = "Попробовать  ›", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0,7,0,0), Padding = new Thickness(11,4,11,4), Background = new SolidColorBrush(Color.FromRgb(151,94,242)), Foreground = Brushes.Black, FontWeight = FontWeights.Bold, BorderThickness = new Thickness(0), FontSize = 10 };
        promoText.Children.Add(promoButton);
        Grid.SetColumn(promoText, 1);
        promoGrid.Children.Add(promoText);
        promo.Child = promoGrid;
        Grid.SetColumn(promo, 2);
        content.Children.Add(promo);

        root.Children.Add(content);
        var bottomHost = new Grid { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Width = 900, Margin = new Thickness(0,0,0,7) };
        bottomHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(160) });
        bottomHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.35, GridUnitType.Star) });
        bottomHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var block = new Border { Background = new SolidColorBrush(Color.FromRgb(21, 57, 34)), BorderBrush = new SolidColorBrush(Color.FromRgb(8, 31, 75)), BorderThickness = new Thickness(5), Padding = new Thickness(10) };
        block.Child = CreateGrassBlock();
        Grid.SetColumn(block, 0);
        bottomHost.Children.Add(block);

        var mode = new Border { Background = new SolidColorBrush(Color.FromRgb(32,83,151)), BorderBrush = new SolidColorBrush(Color.FromRgb(12,38,89)), BorderThickness = new Thickness(5), Padding = new Thickness(16,10,12,10) };
        var modeStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        modeStack.Children.Add(new TextBlock { Text = "СЕГОДНЯ ИГРАЕМ", Foreground = new SolidColorBrush(Color.FromRgb(194,215,245)), FontSize = 10, FontWeight = FontWeights.Bold });
        modeStack.Children.Add(new TextBlock { Text = "Выживание", Foreground = Brushes.White, FontSize = 24, FontWeight = FontWeights.Black });
        modeStack.Children.Add(new TextBlock { Text = "Java • " + ifSelectedVersion(), Foreground = new SolidColorBrush(Color.FromRgb(205,222,243)), FontSize = 10 });
        mode.Child = modeStack;
        Grid.SetColumn(mode, 1);
        bottomHost.Children.Add(mode);

        var play = new Button { Content = _uiAtlas != null ? AtlasImage(new Int32Rect(28, 394, 677, 196), 320, 128) : new TextBlock { Text = "▶  Играть", FontSize = 28, FontWeight = FontWeights.Black, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0), Margin = new Thickness(5,0,0,0), HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        play.Click += (_,_) => MessageBox.Show("Установка и запуск Minecraft будут добавлены отдельным этапом. Для официального запуска потребуется вход Microsoft.", "PULT Launcher");
        Grid.SetColumn(play, 2);
        bottomHost.Children.Add(play);
        Grid.SetRow(bottomHost, 1);
        root.Children.Add(bottomHost);

        PageFrame.Content = new Page { Content = root };
        if (File.Exists(_skinPath)) ApplySkin(_skinPath);
    }

    private BitmapSource? LoadUiAtlas()
    {
        try
        {
            var uri = new Uri("pack://application:,,,/assets/pult-ui-atlas.png", UriKind.Absolute);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = uri;
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch { return null; }
    }

    private Image AtlasImage(Int32Rect crop, double width, double height)
    {
        if (_uiAtlas == null) return new Image { Width = width, Height = height };
        var bitmap = new CroppedBitmap(_uiAtlas, crop);
        bitmap.Freeze();
        var image = new Image { Source = bitmap, Width = width, Height = height, Stretch = Stretch.Fill };
        RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
        return image;
    }

    private string ifSelectedVersion() => string.IsNullOrWhiteSpace(_selectedVersion) ? "последняя версия" : _selectedVersion;

    private Border CreateLobbyTile(string title, string subtitle, Color dark, Color light, int kind)
    {
        var tile = new Border { Height = 142, Margin = new Thickness(0,0,0,15), BorderBrush = new SolidColorBrush(Color.FromRgb(22,16,42)), BorderThickness = new Thickness(4), Background = new SolidColorBrush(dark), Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 5, ShadowDepth = 4, Opacity = .45 } };
        var panel = new Grid();
        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        panel.RowDefinitions.Add(new RowDefinition { Height = new GridLength(43) });
        var art = new Border { Background = new LinearGradientBrush(light, dark, 90), ClipToBounds = true, Padding = new Thickness(5) };
        art.Child = CreateTileCharacter(kind);
        panel.Children.Add(art);
        var label = new Border { Background = new SolidColorBrush(Color.FromArgb(242, 25, 21, 39)), Padding = new Thickness(7,3,5,2) };
        var texts = new StackPanel();
        texts.Children.Add(new TextBlock { Text = title, FontSize = 11, FontWeight = FontWeights.Black, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis });
        texts.Children.Add(new TextBlock { Text = subtitle, FontSize = 9, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(227,215,244)) });
        label.Child = texts;
        Grid.SetRow(label, 1);
        panel.Children.Add(label);
        tile.Child = panel;
        return tile;
    }

    private UIElement CreateTileCharacter(int kind)
    {
        // Original pixel-art thumbnails, drawn at native WPF resolution (not enlarged screenshot crops).
        var canvas = new Canvas { Width = 150, Height = 88, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        void Pixel(double x, double y, double w, double h, Color color)
        {
            var rect = new System.Windows.Shapes.Rectangle
            {
                Width = w, Height = h, Fill = new SolidColorBrush(color),
                Stroke = new SolidColorBrush(Color.FromArgb(90, 15, 12, 27)), StrokeThickness = .6,
                RadiusX = 0, RadiusY = 0
            };
            canvas.Children.Add(rect);
            Canvas.SetLeft(rect, x); Canvas.SetTop(rect, y);
        }
        void Person(double x, double y, Color hair, Color shirt, Color pants, bool cap, bool second)
        {
            Pixel(x+8,y,27,25,Color.FromRgb(222,166,126));
            Pixel(x+6,y-3,31,9,hair);
            Pixel(x+6,y+5,7,9,hair); Pixel(x+30,y+5,7,8,hair);
            Pixel(x+13,y+10,5,5,Colors.White); Pixel(x+25,y+10,5,5,Colors.White);
            Pixel(x+15,y+11,2,4,Color.FromRgb(30,35,43)); Pixel(x+27,y+11,2,4,Color.FromRgb(30,35,43));
            Pixel(x+14,y+20,15,3,Color.FromRgb(116,65,58));
            Pixel(x+4,y+27,35,27,shirt); Pixel(x+1,y+29,7,23,shirt); Pixel(x+35,y+29,7,23,shirt);
            Pixel(x+7,y+54,13,24,pants); Pixel(x+24,y+54,13,24,pants);
            Pixel(x+5,y+76,17,5,Color.FromRgb(28,27,34)); Pixel(x+22,y+76,17,5,Color.FromRgb(28,27,34));
            if(cap){Pixel(x+3,y-8,37,7,Color.FromRgb(224,190,88));Pixel(x+10,y-13,24,7,Color.FromRgb(239,205,111));}
            if(second){Pixel(x+17,y+34,8,7,Color.FromRgb(238,238,238));Pixel(x+20,y+34,3,18,Color.FromRgb(238,238,238));}
        }
        if(kind==0)
        {
            // Store: explorer with goggles and leather jacket.
            Person(54,13,Color.FromRgb(91,53,31),Color.FromRgb(47,93,67),Color.FromRgb(54,51,48),false,false);
            Pixel(59,10,12,7,Color.FromRgb(67,112,137)); Pixel(61,11,8,4,Color.FromRgb(190,218,224));
            Pixel(69,13,7,4,Color.FromRgb(67,112,137));
        }
        else if(kind==1)
        {
            // Skin card: blue-haired character.
            Person(54,13,Color.FromRgb(33,53,105),Color.FromRgb(225,225,222),Color.FromRgb(38,42,58),false,false);
            Pixel(61,10,25,5,Color.FromRgb(32,48,92)); Pixel(57,18,5,12,Color.FromRgb(32,48,92));
        }
        else
        {
            // Friends: two distinct pixel characters.
            Person(28,20,Color.FromRgb(205,174,103),Color.FromRgb(47,61,83),Color.FromRgb(38,39,50),true,false);
            Person(78,17,Color.FromRgb(117,57,32),Color.FromRgb(49,58,77),Color.FromRgb(33,34,43),false,true);
            Pixel(111,13,7,17,Color.FromRgb(222,43,43)); Pixel(114,8,4,7,Color.FromRgb(255,215,100));
        }
        return canvas;
    }

    private UIElement CreateMiniBlockScene()
    {
        var grid = new Grid();
        var cube = new Grid { Width = 58, Height = 58, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var top = new Polygon { Points = new PointCollection { new Point(29,0), new Point(57,14), new Point(29,29), new Point(1,14) }, Fill = new SolidColorBrush(Color.FromRgb(101,164,67)) };
        var front = new Polygon { Points = new PointCollection { new Point(1,14), new Point(29,29), new Point(29,57), new Point(1,42) }, Fill = new SolidColorBrush(Color.FromRgb(105,75,48)) };
        var side = new Polygon { Points = new PointCollection { new Point(29,29), new Point(57,14), new Point(57,42), new Point(29,57) }, Fill = new SolidColorBrush(Color.FromRgb(78,55,38)) };
        cube.Children.Add(front); cube.Children.Add(side); cube.Children.Add(top);
        grid.Children.Add(cube);
        return grid;
    }

    private UIElement CreateGrassBlock()
    {
        var grid = new Grid();
        var cube = new Grid { Width = 105, Height = 94, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        cube.Children.Add(new Polygon { Points = new PointCollection { new Point(52,0), new Point(103,25), new Point(52,50), new Point(1,25) }, Fill = new SolidColorBrush(Color.FromRgb(94,159,61)) });
        cube.Children.Add(new Polygon { Points = new PointCollection { new Point(1,25), new Point(52,50), new Point(52,92), new Point(1,67) }, Fill = new SolidColorBrush(Color.FromRgb(111,77,47)) });
        cube.Children.Add(new Polygon { Points = new PointCollection { new Point(52,50), new Point(103,25), new Point(103,67), new Point(52,92) }, Fill = new SolidColorBrush(Color.FromRgb(83,58,39)) });
        grid.Children.Add(cube);
        return grid;
    }

    private Viewport3D CreateSkinViewport()
    {
        var view = new Viewport3D();
        view.Camera = new PerspectiveCamera(new Point3D(0,0.25,6.1),new Vector3D(0,-0.04,-6.1),new Vector3D(0,1,0),34);
        RenderOptions.SetBitmapScalingMode(view, BitmapScalingMode.NearestNeighbor);
        var scene = new Model3DGroup();
        scene.Children.Add(new AmbientLight(Color.FromRgb(145,140,165)));
        scene.Children.Add(new DirectionalLight(Colors.White,new Vector3D(-1,-2,-3)));
        scene.Children.Add(new DirectionalLight(Color.FromRgb(185,130,255),new Vector3D(2,1,2)));
        _skinModel = new Model3DGroup();
        _skinRotation = new AxisAngleRotation3D(new Vector3D(0,1,0),-20);
        _skinModel.Transform = new RotateTransform3D(_skinRotation);
        BuildPlayer(_skinModel,MakeSkinBitmap(_skinPath));
        scene.Children.Add(_skinModel);
        view.Children.Add(new ModelVisual3D { Content=scene });
        view.MouseLeftButtonDown += (_,e)=>{_rotating=true;_lastDrag=e.GetPosition(view);view.CaptureMouse();};
        view.MouseLeftButtonUp += (_,_)=>{_rotating=false;view.ReleaseMouseCapture();};
        view.MouseMove += (_,e)=>{if(_rotating && _skinRotation!=null){var p=e.GetPosition(view);_skinRotation.Angle+=(p.X-_lastDrag.X)*0.8;_lastDrag=p;}};
        return view;
    }

    private BitmapSource MakeSkinBitmap(string path)
    {
        if (File.Exists(path))
        {
            try
            {
                var b = new BitmapImage();
                b.BeginInit(); b.UriSource = new Uri(path);
                b.CacheOption = BitmapCacheOption.OnLoad; b.EndInit(); b.Freeze();
                return b;
            }
            catch { }
        }
        var target = new RenderTargetBitmap(64, 64, 96, 96, PixelFormats.Pbgra32);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
            dc.DrawRectangle((Brush)FindResource("DefaultSkinAtlas"), null, new Rect(0, 0, 64, 64));
        target.Render(visual); target.Freeze();
        return target;
    }

    private void BuildPlayer(Model3DGroup model,BitmapSource skin)
    {
        // Base layer: each cuboid samples its own correct Minecraft 64x64 atlas region.
        AddSkinBox(model,skin,0,1.52,0,.82,.82,.82,new[]{(8,8,8,8),(24,8,8,8),(0,8,8,8),(16,8,8,8),(8,0,8,8),(16,0,8,8)});
        AddSkinBox(model,skin,0,.48,0,.82,1.22,.42,new[]{(20,20,8,12),(32,20,8,12),(16,20,4,12),(28,20,4,12),(20,16,8,4),(28,16,8,4)});
        // Classic right and left arms use different atlas regions.
        AddSkinBox(model,skin,-.62,.48,0,.4,1.22,.42,new[]{(44,20,4,12),(52,20,4,12),(40,20,4,12),(48,20,4,12),(44,16,4,4),(48,16,4,4)});
        AddSkinBox(model,skin,.62,.48,0,.4,1.22,.42,new[]{(36,52,4,12),(44,52,4,12),(32,52,4,12),(40,52,4,12),(36,48,4,4),(40,48,4,4)});
        AddSkinBox(model,skin,-.21,-.78,0,.4,1.28,.42,new[]{(4,20,4,12),(12,20,4,12),(0,20,4,12),(8,20,4,12),(4,16,4,4),(8,16,4,4)});
        AddSkinBox(model,skin,.21,-.78,0,.4,1.28,.42,new[]{(20,52,4,12),(28,52,4,12),(16,52,4,12),(24,52,4,12),(20,48,4,4),(24,48,4,4)});

        // Outer/second skin layer. Slightly enlarged cuboids preserve transparent jacket, sleeves, trousers and hat.
        AddSkinBox(model,skin,0,1.52,0,.88,.88,.88,new[]{(40,8,8,8),(56,8,8,8),(32,8,8,8),(48,8,8,8),(40,0,8,8),(48,0,8,8)});
        AddSkinBox(model,skin,0,.48,0,.88,1.28,.48,new[]{(20,36,8,12),(32,36,8,12),(16,36,4,12),(28,36,4,12),(20,32,8,4),(28,32,8,4)});
        AddSkinBox(model,skin,-.62,.48,0,.46,1.28,.48,new[]{(44,36,4,12),(52,36,4,12),(40,36,4,12),(48,36,4,12),(44,32,4,4),(48,32,4,4)});
        AddSkinBox(model,skin,.62,.48,0,.46,1.28,.48,new[]{(36,52,4,12),(44,52,4,12),(32,52,4,12),(40,52,4,12),(36,48,4,4),(40,48,4,4)});
        AddSkinBox(model,skin,-.21,-.78,0,.46,1.34,.48,new[]{(4,36,4,12),(12,36,4,12),(0,36,4,12),(8,36,4,12),(4,32,4,4),(8,32,4,4)});
        AddSkinBox(model,skin,.21,-.78,0,.46,1.34,.48,new[]{(20,52,4,12),(28,52,4,12),(16,52,4,12),(24,52,4,12),(20,48,4,4),(24,48,4,4)});
    }

    private void AddSkinBox(Model3DGroup model,BitmapSource atlas,double cx,double cy,double cz,double w,double h,double d,(int x,int y,int rw,int rh)[] uv)
    {
        double x=w/2,y=h/2,z=d/2;
        Point3D[][] faces={
            new[]{new Point3D(cx-x,cy+y,cz+z),new Point3D(cx+x,cy+y,cz+z),new Point3D(cx+x,cy-y,cz+z),new Point3D(cx-x,cy-y,cz+z)},
            new[]{new Point3D(cx+x,cy+y,cz-z),new Point3D(cx-x,cy+y,cz-z),new Point3D(cx-x,cy-y,cz-z),new Point3D(cx+x,cy-y,cz-z)},
            new[]{new Point3D(cx-x,cy+y,cz-z),new Point3D(cx-x,cy+y,cz+z),new Point3D(cx-x,cy-y,cz+z),new Point3D(cx-x,cy-y,cz-z)},
            new[]{new Point3D(cx+x,cy+y,cz+z),new Point3D(cx+x,cy+y,cz-z),new Point3D(cx+x,cy-y,cz-z),new Point3D(cx+x,cy-y,cz+z)},
            new[]{new Point3D(cx-x,cy+y,cz-z),new Point3D(cx+x,cy+y,cz-z),new Point3D(cx+x,cy+y,cz+z),new Point3D(cx-x,cy+y,cz+z)},
            new[]{new Point3D(cx-x,cy-y,cz+z),new Point3D(cx+x,cy-y,cz+z),new Point3D(cx+x,cy-y,cz-z),new Point3D(cx-x,cy-y,cz-z)}};
        for(int i=0;i<6;i++)
        {
            var r=uv[i];
            if (r.x < 0 || r.y < 0 || r.rw <= 0 || r.rh <= 0 ||
                r.x + r.rw > atlas.PixelWidth || r.y + r.rh > atlas.PixelHeight) continue;
            var crop = new CroppedBitmap(atlas, new Int32Rect(r.x, r.y, r.rw, r.rh));
            crop.Freeze();
            var mesh=new MeshGeometry3D();
            foreach(var p in faces[i])mesh.Positions.Add(p);
            mesh.TextureCoordinates.Add(new Point(0,0));
            mesh.TextureCoordinates.Add(new Point(1,0));
            mesh.TextureCoordinates.Add(new Point(1,1));
            mesh.TextureCoordinates.Add(new Point(0,1));
            mesh.TriangleIndices.Add(0);mesh.TriangleIndices.Add(1);mesh.TriangleIndices.Add(2);mesh.TriangleIndices.Add(0);mesh.TriangleIndices.Add(2);mesh.TriangleIndices.Add(3);
            var faceBrush = new ImageBrush(crop) { Stretch = Stretch.Fill };
            RenderOptions.SetBitmapScalingMode(faceBrush, BitmapScalingMode.NearestNeighbor);
            faceBrush.Freeze();
            var material=new DiffuseMaterial(faceBrush);
            model.Children.Add(new GeometryModel3D(mesh,material){BackMaterial=material});
        }
    }

    private void ChooseSkin()
    {
        var dialog=new OpenFileDialog{Title="Выбери скин Minecraft",Filter="PNG-скин (*.png)|*.png",CheckFileExists=true};
        if(dialog.ShowDialog(this)!=true)return;
        try
        {
            var bmp=new BitmapImage(new Uri(dialog.FileName));
            if(bmp.PixelWidth!=64 || bmp.PixelHeight!=64){MessageBox.Show("Поддерживается стандартный PNG-скин Minecraft размером 64×64 пикселя.","Неверный размер");return;}
            Directory.CreateDirectory(_dataDir);_skinPath=Path.Combine(_dataDir,"player-skin.png");
            File.Copy(dialog.FileName,_skinPath,true);SaveSettings();ApplySkin(_skinPath);StatusText.Text="Скин загружен и сохранён.";
        }
        catch(Exception ex){MessageBox.Show("Не удалось загрузить скин: "+ex.Message,"Ошибка");}
    }

    private void ApplySkin(string path)
    {
        if(_skinModel==null)return;_skinModel.Children.Clear();BuildPlayer(_skinModel,MakeSkinBitmap(path));
    }

    private void ShowVersions()
    {
        var root = PageShell("Версии Minecraft", "Список релизов загружается из официального манифеста Mojang.");
        var content = new StackPanel();
        content.Children.Add(new TextBlock { Text = $"Доступно релизов: {_versions.Count}", FontSize = 20, FontWeight = FontWeights.Bold });
        var combo = new ComboBox { ItemsSource = _versions, SelectedItem = _selectedVersion };
        combo.SelectionChanged += (_, _) => { if (combo.SelectedItem is string s) { _selectedVersion = s; SaveSettings(); } };
        content.Children.Add(combo);
        var refresh = new Button { Content = "Обновить список", HorizontalAlignment = HorizontalAlignment.Left };
        refresh.Click += async (_, _) => await LoadVersionsAsync();
        content.Children.Add(refresh);
        root.Children.Add(MakePanel(content));
        PageFrame.Content = new Page { Content = root };
    }

    private void ShowSettings()
    {
        var root = PageShell("Настройки", "Параметры сохраняются локально на этом компьютере.");
        var content = new StackPanel();
        content.Children.Add(new TextBlock { Text = "Оперативная память", FontSize = 20, FontWeight = FontWeights.Bold });
        var value = new TextBlock { Text = $"{_ramGb} ГБ", Foreground = (Brush)FindResource("TextMuted") };
        var slider = new Slider { Minimum = 2, Maximum = 32, TickFrequency = 1, IsSnapToTickEnabled = true, Value = _ramGb, Margin = new Thickness(0,16,0,16) };
        slider.ValueChanged += (_, _) => { _ramGb = (int)slider.Value; value.Text = $"{_ramGb} ГБ"; SaveSettings(); };
        content.Children.Add(value); content.Children.Add(slider);
        content.Children.Add(new TextBlock { Text = "Java, профили загрузчиков и аргументы JVM будут добавлены далее.", Foreground = (Brush)FindResource("TextMuted"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,18,0,0) });
        root.Children.Add(MakePanel(content));
        PageFrame.Content = new Page { Content = root };
    }

    private void Home_Click(object sender, RoutedEventArgs e) => ShowHome();
    private void Versions_Click(object sender, RoutedEventArgs e) => ShowVersions();
    private void Settings_Click(object sender, RoutedEventArgs e) => ShowSettings();
}