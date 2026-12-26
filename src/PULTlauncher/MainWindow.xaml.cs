using System.Net.Http;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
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
        Background = (Brush)FindResource("Panel"),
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

    private void ShowHome()
    {
        var root = PageShell("Главная", "Твой Minecraft. Твой образ. Твои правила.");
        var grid = new Grid { Height = 520 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.05, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0.95, GridUnitType.Star) });

        var hero = new Border { CornerRadius = new CornerRadius(18), Margin = new Thickness(0,0,12,0),
            BorderThickness = new Thickness(1.5), BorderBrush = new SolidColorBrush(Color.FromRgb(178,120,255)),
            Background = new LinearGradientBrush(new GradientStopCollection {
                new GradientStop(Color.FromRgb(123,63,193),0), new GradientStop(Color.FromRgb(69,43,123),0.5),
                new GradientStop(Color.FromRgb(24,20,43),1)}, 35), ClipToBounds = true };
        var heroGrid = new Grid();
        var particles = new Canvas { IsHitTestVisible = false };
        for (int i=0;i<42;i++)
        {
            double x=(i*79)%560, y=(i*53)%500, s=i%6==0?5:2.5;
            particles.Children.Add(new Ellipse { Width=s, Height=s, Fill=new SolidColorBrush(Color.FromArgb((byte)(80+i%4*30),226,194,255)),
                RenderTransform=new TranslateTransform(x,y) });
        }
        heroGrid.Children.Add(particles);
        var heroText = new StackPanel { VerticalAlignment=VerticalAlignment.Center, Margin=new Thickness(28,0,24,0), MaxWidth=360 };
        heroText.Children.Add(new TextBlock { Text="PULT • PURPLE EDITION", Foreground=new SolidColorBrush(Color.FromRgb(239,213,255)), FontWeight=FontWeights.Bold, FontSize=11, Margin=new Thickness(0,0,0,14) });
        heroText.Children.Add(new TextBlock { Text="ТВОЙ МИР.\nТВОЙ СТИЛЬ.", Foreground=Brushes.White, FontSize=36, FontWeight=FontWeights.Black, TextWrapping=TextWrapping.Wrap });
        heroText.Children.Add(new TextBlock { Text="Настрой персонажа, загрузи собственный скин и выбери версию Minecraft.", Foreground=new SolidColorBrush(Color.FromRgb(239,227,255)), FontSize=14, TextWrapping=TextWrapping.Wrap, Margin=new Thickness(0,14,0,0) });
        heroGrid.Children.Add(heroText); hero.Child=heroGrid; Grid.SetColumn(hero,0); grid.Children.Add(hero);

        var right = new StackPanel();
        var avatar = new Border { CornerRadius=new CornerRadius(18), Padding=new Thickness(14), BorderThickness=new Thickness(1.5),
            BorderBrush=new SolidColorBrush(Color.FromRgb(149,100,202)), Background=new LinearGradientBrush(Color.FromRgb(48,32,76),Color.FromRgb(23,18,40),90) };
        var avatarStack = new StackPanel();
        var header = new DockPanel { Margin=new Thickness(0,0,0,8) };
        header.Children.Add(new TextBlock { Text="3D-ПЕРСОНАЖ", Foreground=Brushes.White, FontWeight=FontWeights.Bold, FontSize=14, VerticalAlignment=VerticalAlignment.Center });
        var upload = new Button { Content="ЗАГРУЗИТЬ СКИН", Padding=new Thickness(9,6,9,6), FontSize=10,
            Background=new SolidColorBrush(Color.FromRgb(139,83,207)), Foreground=Brushes.White };
        upload.Click += (_,_) => ChooseSkin();
        DockPanel.SetDock(upload,Dock.Right); header.Children.Add(upload); avatarStack.Children.Add(header);
        var viewBack = new Grid { Height=330, Background=new LinearGradientBrush(Color.FromRgb(55,38,86),Color.FromRgb(23,20,43),90), ClipToBounds=true };
        var viewport = CreateSkinViewport(); viewBack.Children.Add(viewport); avatarStack.Children.Add(viewBack);
        avatarStack.Children.Add(new TextBlock { Text="Зажми левую кнопку мыши и двигай для вращения", Foreground=new SolidColorBrush(Color.FromRgb(198,180,222)), FontSize=10, HorizontalAlignment=HorizontalAlignment.Center, Margin=new Thickness(0,7,0,0) });
        avatar.Child=avatarStack; right.Children.Add(avatar);

        var versionBox = new StackPanel();
        versionBox.Children.Add(new TextBlock { Text="ВЕРСИЯ MINECRAFT", Foreground=new SolidColorBrush(Color.FromRgb(220,198,246)), FontWeight=FontWeights.Bold, FontSize=11 });
        var combo = new ComboBox { ItemsSource=_versions, SelectedItem=_selectedVersion, Margin=new Thickness(0,8,0,8), Padding=new Thickness(8) };
        combo.SelectionChanged += (_,_) => { if(combo.SelectedItem is string s){_selectedVersion=s;SaveSettings();} };
        versionBox.Children.Add(combo);
        var versionPanel=MakePanel(versionBox); versionPanel.Margin=new Thickness(0,12,0,8); right.Children.Add(versionPanel);
        var play = new Button { Content="▶   ИГРАТЬ", Background=new LinearGradientBrush(Color.FromRgb(194,130,255),Color.FromRgb(118,62,205),0),
            Foreground=Brushes.White, BorderBrush=new SolidColorBrush(Color.FromRgb(225,193,255)), BorderThickness=new Thickness(1.5),
            FontSize=20, FontWeight=FontWeights.Black, Padding=new Thickness(16,14,16,14) };
        play.Click += (_,_) => MessageBox.Show("Установка и запуск Minecraft будут добавлены отдельным этапом. Для официального запуска потребуется вход Microsoft.", "PULT Launcher");
        right.Children.Add(play); Grid.SetColumn(right,1); grid.Children.Add(right);
        root.Children.Add(grid); PageFrame.Content = new Page { Content=root };
        if (File.Exists(_skinPath)) ApplySkin(_skinPath);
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
        BuildPlayer(_skinModel,MakeSkinBrush(_skinPath));
        scene.Children.Add(_skinModel);
        view.Children.Add(new ModelVisual3D { Content=scene });
        view.MouseLeftButtonDown += (_,e)=>{_rotating=true;_lastDrag=e.GetPosition(view);view.CaptureMouse();};
        view.MouseLeftButtonUp += (_,_)=>{_rotating=false;view.ReleaseMouseCapture();};
        view.MouseMove += (_,e)=>{if(_rotating && _skinRotation!=null){var p=e.GetPosition(view);_skinRotation.Angle+=(p.X-_lastDrag.X)*0.8;_lastDrag=p;}};
        return view;
    }

    private BitmapSource DefaultSkin()
    {
        var d=new DrawingVisual();
        using(var dc=d.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(224,174,132)),null,new Rect(0,0,64,64));
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(69,115,157)),null,new Rect(0,20,64,44));
            dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(82,49,35)),null,new Rect(8,8,8,2));
            dc.DrawRectangle(Brushes.White,null,new Rect(9,10,2,2));dc.DrawRectangle(Brushes.White,null,new Rect(13,10,2,2));
            dc.DrawRectangle(Brushes.Black,null,new Rect(10,10,1,1));dc.DrawRectangle(Brushes.Black,null,new Rect(14,10,1,1));
        }
        var bmp=new RenderTargetBitmap(64,64,96,96,PixelFormats.Pbgra32);bmp.Render(d);bmp.Freeze();return bmp;
    }

    private ImageBrush MakeSkinBrush(string path)
    {
        BitmapSource bitmap=DefaultSkin();
        try { if(File.Exists(path)){var b=new BitmapImage();b.BeginInit();b.UriSource=new Uri(path);b.CacheOption=BitmapCacheOption.OnLoad;b.EndInit();bitmap=b;} }
        catch {}
        var brush=new ImageBrush(bitmap){Stretch=Stretch.Fill};brush.Freeze();return brush;
    }

    private void BuildPlayer(Model3DGroup model,ImageBrush skin)
    {
        AddSkinBox(model,skin,0,1.52,0,.82,.82,.82,new[]{(8,8,8,8),(24,8,8,8),(0,8,8,8),(16,8,8,8),(8,0,8,8),(16,0,8,8)});
        AddSkinBox(model,skin,0,.48,0,.82,1.22,.42,new[]{(20,20,8,12),(32,20,8,12),(16,20,4,12),(28,20,4,12),(20,16,8,4),(28,16,8,4)});
        AddSkinBox(model,skin,-.62,.48,0,.4,1.22,.42,new[]{(44,20,4,12),(52,20,4,12),(40,20,4,12),(48,20,4,12),(44,16,4,4),(48,16,4,4)});
        AddSkinBox(model,skin,.62,.48,0,.4,1.22,.42,new[]{(44,20,4,12),(52,20,4,12),(40,20,4,12),(48,20,4,12),(44,16,4,4),(48,16,4,4)});
        AddSkinBox(model,skin,-.21,-.78,0,.4,1.28,.42,new[]{(4,20,4,12),(12,20,4,12),(0,20,4,12),(8,20,4,12),(4,16,4,4),(8,16,4,4)});
        AddSkinBox(model,skin,.21,-.78,0,.4,1.28,.42,new[]{(4,20,4,12),(12,20,4,12),(0,20,4,12),(8,20,4,12),(4,16,4,4),(8,16,4,4)});
    }

    private void AddSkinBox(Model3DGroup model,ImageBrush brush,double cx,double cy,double cz,double w,double h,double d,(int x,int y,int rw,int rh)[] uv)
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
            var r=uv[i];var mesh=new MeshGeometry3D();
            foreach(var p in faces[i])mesh.Positions.Add(p);
            mesh.TextureCoordinates.Add(new Point(r.x/64.0,r.y/64.0));
            mesh.TextureCoordinates.Add(new Point((r.x+r.rw)/64.0,r.y/64.0));
            mesh.TextureCoordinates.Add(new Point((r.x+r.rw)/64.0,(r.y+r.rh)/64.0));
            mesh.TextureCoordinates.Add(new Point(r.x/64.0,(r.y+r.rh)/64.0));
            mesh.TriangleIndices.Add(0);mesh.TriangleIndices.Add(1);mesh.TriangleIndices.Add(2);mesh.TriangleIndices.Add(0);mesh.TriangleIndices.Add(2);mesh.TriangleIndices.Add(3);
            var material=new DiffuseMaterial(brush);model.Children.Add(new GeometryModel3D(mesh,material){BackMaterial=material});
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
        if(_skinModel==null)return;_skinModel.Children.Clear();BuildPlayer(_skinModel,MakeSkinBrush(path));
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