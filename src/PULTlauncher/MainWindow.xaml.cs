using System.Net.Http;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace PULTlauncher;

public partial class MainWindow : Window
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private readonly string _dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PULTlauncher");
    private string _settingsPath = "";
    private List<string> _versions = [];
    private string _selectedVersion = "";
    private int _ramGb = 4;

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
        }
        catch { _selectedVersion = ""; _ramGb = 4; }
    }

    private void SaveSettings()
    {
        Directory.CreateDirectory(_dataDir);
        File.WriteAllText(_settingsPath, JsonSerializer.Serialize(new { version = _selectedVersion, ram_gb = _ramGb }, new JsonSerializerOptions { WriteIndented = true }));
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
        var root = PageShell("Главная", "Добро пожаловать в PULT Launcher.");
        var hero = new Grid { Height = 350, ClipToBounds = true };
        hero.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(12),
            Background = new LinearGradientBrush(Color.FromRgb(117, 65, 190), Color.FromRgb(44, 27, 83), 35),
            BorderBrush = new SolidColorBrush(Color.FromRgb(123, 80, 171)),
            BorderThickness = new Thickness(2)
        });
        var character = new Image
        {
            Source = LoadLobbyCharacter(),
            Width = 430,
            Height = 350,
            Stretch = System.Windows.Media.Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 12, 0),
            IsHitTestVisible = false
        };
        hero.Children.Add(character);
        var heroText = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(26, 0, 0, 0), MaxWidth = 390 };
        heroText.Children.Add(new TextBlock { Text = "ТВОЙ МИР", FontSize = 13, FontWeight = FontWeights.Bold, Foreground = Brushes.White, Margin = new Thickness(0,0,0,8) });
        heroText.Children.Add(new TextBlock { Text = "Играй по\nсвоим правилам", FontSize = 34, FontWeight = FontWeights.ExtraBold, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap });
        heroText.Children.Add(new TextBlock { Text = "Выбирай версию Minecraft и готовься к приключениям.", FontSize = 13, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,12,0,0) });
        hero.Children.Add(heroText);
        root.Children.Add(hero);

        var lower = new Grid { Margin = new Thickness(0, 14, 0, 0) };
        lower.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        lower.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
        var versionContent = new StackPanel();
        versionContent.Children.Add(new TextBlock { Text = "СЕГОДНЯ ИГРАЕМ", FontSize = 11, FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("TextMuted") });
        versionContent.Children.Add(new TextBlock { Text = "Выбери версию Minecraft", FontSize = 20, FontWeight = FontWeights.Bold, Margin = new Thickness(0,4,0,4) });
        var combo = new ComboBox { ItemsSource = _versions, SelectedItem = _selectedVersion, HorizontalAlignment = HorizontalAlignment.Stretch };
        combo.SelectionChanged += (_, _) => { if (combo.SelectedItem is string s) { _selectedVersion = s; SaveSettings(); } };
        versionContent.Children.Add(combo);
        var versionPanel = MakePanel(versionContent);
        versionPanel.Margin = new Thickness(0,0,10,0);
        Grid.SetColumn(versionPanel, 0);
        lower.Children.Add(versionPanel);

        var play = new Button
        {
            Content = "▶  ИГРАТЬ",
            Background = (Brush)FindResource("Accent"),
            BorderBrush = (Brush)FindResource("AccentBright"),
            Foreground = Brushes.Black,
            FontSize = 22,
            FontWeight = FontWeights.ExtraBold,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            Margin = new Thickness(0,0,0,14)
        };
        play.Click += (_, _) => MessageBox.Show("Установка и запуск будут добавлены следующим этапом. Для запуска потребуется официальный вход Microsoft.", "PULT Launcher");
        Grid.SetColumn(play, 1);
        lower.Children.Add(play);
        root.Children.Add(lower);
        PageFrame.Content = new Page { Content = root };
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