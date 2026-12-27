using System.Net.Http;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using Ellipse = System.Windows.Shapes.Ellipse;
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

    public MainWindow()
    {
        InitializeComponent();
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

    private ImageSource? LoadLobbyCharacter()
    {
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri("pack://application:,,,/assets/lobby-purple.webp", UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();
            var crop = new CroppedBitmap(bitmap, new Int32Rect(270, 160, 700, 610));
            crop.Freeze();
            return crop;
        }
        catch { return null; }
    }

    private ImageSource? LoadLobbyCrop(Int32Rect rect)
    {
        try
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri("pack://application:,,,/assets/lobby-purple.webp", UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            var crop = new CroppedBitmap(bitmap, rect);
            crop.Freeze();
            return crop;
        }
        catch { return null; }
    }

    private void ShowHome()
    {
        var root = new Grid { Background = new SolidColorBrush(Color.FromRgb(55, 27, 119)) };
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(148) });
        var content = new Grid { Margin = new Thickness(18, 18, 18, 8) };
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        content.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(350) });
        var left = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
        left.Children.Add(CreateLobbyTile("МАГАЗИН", "Бонус ждёт", "◆", Color.FromRgb(204,44,66), Color.FromRgb(246,91,111)));
        left.Children.Add(CreateLobbyTile("МОЙ СКИН", "Загрузи свой", "▣", Color.FromRgb(22,111,178), Color.FromRgb(72,163,221)));
        left.Children.Add(CreateLobbyTile("ИГРАТЬ С ДРУЗЬЯМИ", "Сетевая игра", "♟", Color.FromRgb(40,35,83), Color.FromRgb(112,82,171)));
        Grid.SetColumn(left,0); content.Children.Add(left);
        var center = new Grid { ClipToBounds = true };
        center.Children.Add(new Border { Width=560, Height=560, CornerRadius=new CornerRadius(280), HorizontalAlignment=HorizontalAlignment.Center, VerticalAlignment=VerticalAlignment.Center,
            Background=new RadialGradientBrush(new GradientStopCollection { new GradientStop(Color.FromArgb(150,203,160,255),0), new GradientStop(Color.FromArgb(65,157,105,242),.58), new GradientStop(Color.FromArgb(0,100,50,180),1) }) });
        var viewport=CreateSkinViewport(); center.Children.Add(viewport);
        Grid.SetColumn(center,1); content.Children.Add(center);
        var right = new Grid { VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(12,0,0,0) };
        var promo = new Border { Background=new SolidColorBrush(Color.FromRgb(17,26,34)), BorderBrush=new SolidColorBrush(Color.FromRgb(6,12,20)), BorderThickness=new Thickness(5), Padding=new Thickness(9), CornerRadius=new CornerRadius(2), Effect=new System.Windows.Media.Effects.DropShadowEffect { BlurRadius=9, ShadowDepth=5, Opacity=.55 } };
        var promoGrid=new Grid(); promoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(112) }); promoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1,GridUnitType.Star) });
        var promoArt=new Border { Background=new LinearGradientBrush(Color.FromRgb(171,126,54),Color.FromRgb(47,76,53),45), Margin=new Thickness(0,0,10,0) };
        promoArt.Child = new Image { Source = LoadLobbyCrop(new Int32Rect(1375, 490, 155, 145)), Stretch = Stretch.UniformToFill };
        Grid.SetColumn(promoArt,0); promoGrid.Children.Add(promoArt);
        var promoText=new StackPanel { VerticalAlignment=VerticalAlignment.Center };
        promoText.Children.Add(new TextBlock { Text="ПОПРОБУЙ СЕГОДНЯ", Foreground=new SolidColorBrush(Color.FromRgb(255,215,72)), FontSize=11, FontWeight=FontWeights.Black });
        promoText.Children.Add(new TextBlock { Text="PULT Adventure", Foreground=Brushes.White, FontSize=19, FontWeight=FontWeights.Bold, Margin=new Thickness(0,2,0,1) });
        promoText.Children.Add(new TextBlock { Text="Свежая сборка • Java Edition", Foreground=new SolidColorBrush(Color.FromRgb(182,191,197)), FontSize=10 });
        var promoButton=new Button { Content="Подробнее  ›", HorizontalAlignment=HorizontalAlignment.Left, Margin=new Thickness(0,8,0,0), Padding=new Thickness(12,5,12,5), Background=new SolidColorBrush(Color.FromRgb(151,94,242)), Foreground=Brushes.Black, FontWeight=FontWeights.Bold, BorderThickness=new Thickness(0) };
        promoText.Children.Add(promoButton); Grid.SetColumn(promoText,1); promoGrid.Children.Add(promoText); promo.Child=promoGrid; right.Children.Add(promo);
        Grid.SetColumn(right,2); content.Children.Add(right);
        root.Children.Add(content);
        var bottomHost=new Grid { HorizontalAlignment=HorizontalAlignment.Center, VerticalAlignment=VerticalAlignment.Center, Width=900, Margin=new Thickness(0,0,0,8) };
        bottomHost.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(160) }); bottomHost.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1.35,GridUnitType.Star) }); bottomHost.ColumnDefinitions.Add(new ColumnDefinition { Width=new GridLength(1,GridUnitType.Star) });
        var iconTile=new Border { Background=new SolidColorBrush(Color.FromRgb(22,57,34)), BorderBrush=new SolidColorBrush(Color.FromRgb(10,25,53)), BorderThickness=new Thickness(5), Padding=new Thickness(12) };
        iconTile.Child = new Image { Source = LoadLobbyCrop(new Int32Rect(380, 955, 155, 155)), Stretch = Stretch.UniformToFill };
        Grid.SetColumn(iconTile,0); bottomHost.Children.Add(iconTile);
        var mode=new Border { Background=new SolidColorBrush(Color.FromRgb(32,83,151)), BorderBrush=new SolidColorBrush(Color.FromRgb(12,38,89)), BorderThickness=new Thickness(5), Padding=new Thickness(16,12,12,12) };
        var modeStack=new StackPanel { VerticalAlignment=VerticalAlignment.Center };
        modeStack.Children.Add(new TextBlock { Text="СЕГОДНЯ ИГРАЕМ", Foreground=new SolidColorBrush(Color.FromRgb(194,215,245)), FontSize=11, FontWeight=FontWeights.Bold });
        modeStack.Children.Add(new TextBlock { Text="Выживание", Foreground=Brushes.White, FontSize=25, FontWeight=FontWeights.Black });
        modeStack.Children.Add(new TextBlock { Text="Java • "+ifSelectedVersion(), Foreground=new SolidColorBrush(Color.FromRgb(205,222,243)), FontSize=11 });
        mode.Child=modeStack; Grid.SetColumn(mode,1); bottomHost.Children.Add(mode);
        var play=new Button { Content="▶  Играть", Background=new LinearGradientBrush(Color.FromRgb(174,123,255),Color.FromRgb(135,80,229),45), Foreground=new SolidColorBrush(Color.FromRgb(26,15,54)), BorderBrush=new SolidColorBrush(Color.FromRgb(77,43,139)), BorderThickness=new Thickness(5), FontSize=29, FontWeight=FontWeights.Black, Margin=new Thickness(5,0,0,0) };
        play.Click += (_,_) => MessageBox.Show("Установка и запуск Minecraft будут добавлены отдельным этапом. Для официального запуска потребуется вход Microsoft.", "PULT Launcher");
        Grid.SetColumn(play,2); bottomHost.Children.Add(play); Grid.SetRow(bottomHost,1); root.Children.Add(bottomHost);
        PageFrame.Content=new Page { Content=root };
        if (File.Exists(_skinPath)) ApplySkin(_skinPath);
    }
    private string ifSelectedVersion() => string.IsNullOrWhiteSpace(_selectedVersion) ? "последняя версия" : _selectedVersion;
    private Border CreateLobbyTile(string title,string subtitle,string symbol,Color dark,Color light)
    {
        var tile=new Border { Height=126, Margin=new Thickness(0,0,0,16), BorderBrush=new SolidColorBrush(Color.FromRgb(25,18,46)), BorderThickness=new Thickness(4), Background=new LinearGradientBrush(dark,light,25), Effect=new System.Windows.Media.Effects.DropShadowEffect { BlurRadius=5, ShadowDepth=4, Opacity=.5 } };
        var panel=new Grid(); panel.RowDefinitions.Add(new RowDefinition { Height=new GridLength(1,GridUnitType.Star) }); panel.RowDefinitions.Add(new RowDefinition { Height=new GridLength(43) });
        var art=new Border { Background=new LinearGradientBrush(light,dark,90), ClipToBounds=true };
        var crop = title.StartsWith("МАГАЗИН") ? new Int32Rect(18, 78, 220, 150) :
                   title.StartsWith("МОЙ СКИН") ? new Int32Rect(18, 245, 220, 150) :
                   new Int32Rect(18, 415, 220, 150);
        art.Child = new Image { Source = LoadLobbyCrop(crop), Stretch = Stretch.UniformToFill };
        panel.Children.Add(art);
        var label=new Border { Background=new SolidColorBrush(Color.FromArgb(235,26,22,39)), Padding=new Thickness(8,4,5,3) };
        var texts=new StackPanel();
        texts.Children.Add(new TextBlock { Text=title, FontSize=13, FontWeight=FontWeights.Black, Foreground=Brushes.White, TextTrimming=TextTrimming.CharacterEllipsis });
        texts.Children.Add(new TextBlock { Text=subtitle, FontSize=10, FontWeight=FontWeights.SemiBold, Foreground=new SolidColorBrush(Color.FromRgb(227,215,244)) });
        label.Child=texts; Grid.SetRow(label,1); panel.Children.Add(label); tile.Child=panel; return tile;
    }

    private Viewport3D CreateSkinViewport()
    {
        var view = new Viewport3D();
        view.Camera = new PerspectiveCamera(new Point3D(0,0.3,7.2),new Vector3D(0,-0.05,-7.2),new Vector3D(0,1,0),38);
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
        AddSkinBox(model,skin,0,1.52,0,.82,.82,.82,new[]{(8,8,8,8),(24,8,8,8),(0,8,8,8),(16,8,8,8),(8,0,8,8),(16,0,8,8)});
        AddSkinBox(model,skin,0,.48,0,.82,1.22,.42,new[]{(20,20,8,12),(32,20,8,12),(16,20,4,12),(28,20,4,12),(20,16,8,4),(28,16,8,4)});
        AddSkinBox(model,skin,-.62,.48,0,.4,1.22,.42,new[]{(44,20,4,12),(52,20,4,12),(40,20,4,12),(48,20,4,12),(44,16,4,4),(48,16,4,4)});
        AddSkinBox(model,skin,.62,.48,0,.4,1.22,.42,new[]{(44,20,4,12),(52,20,4,12),(40,20,4,12),(48,20,4,12),(44,16,4,4),(48,16,4,4)});
        AddSkinBox(model,skin,-.21,-.78,0,.4,1.28,.42,new[]{(4,20,4,12),(12,20,4,12),(0,20,4,12),(8,20,4,12),(4,16,4,4),(8,16,4,4)});
        AddSkinBox(model,skin,.21,-.78,0,.4,1.28,.42,new[]{(4,20,4,12),(12,20,4,12),(0,20,4,12),(8,20,4,12),(4,16,4,4),(8,16,4,4)});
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