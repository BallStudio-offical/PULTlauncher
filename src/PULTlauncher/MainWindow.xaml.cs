using System.Net.Http;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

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
        root.Children.Add(new TextBlock { Text = subtitle, Foreground = (Brush)FindResource("TextMuted"), Margin = new Thickness(0,0,0,22) });
        return root;
    }

    private Border MakePanel(UIElement child) => new()
    {
        Background = (Brush)FindResource("Panel"),
        BorderBrush = new SolidColorBrush(Color.FromRgb(38,52,76)),
        BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16),
        Padding = new Thickness(24), Child = child, Margin = new Thickness(0,0,0,16)
    };

    private void ShowHome()
    {
        var root = PageShell("Главная", "Всё необходимое для управления Minecraft — в одном месте.");
        var content = new StackPanel();
        content.Children.Add(new TextBlock { Text = "Твой Minecraft.\nТвои правила.", FontSize = 36, FontWeight = FontWeights.ExtraBold, Margin = new Thickness(0,0,0,12) });
        content.Children.Add(new TextBlock { Text = "Выбирай версии и настраивай игровые профили.", Foreground = (Brush)FindResource("TextMuted"), Margin = new Thickness(0,0,0,22) });
        content.Children.Add(new TextBlock { Text = "Версия Minecraft" });
        var combo = new ComboBox { ItemsSource = _versions, SelectedItem = _selectedVersion };
        combo.SelectionChanged += (_, _) => { if (combo.SelectedItem is string s) { _selectedVersion = s; SaveSettings(); } };
        content.Children.Add(combo);
        var play = new Button { Content = "УСТАНОВИТЬ / ЗАПУСТИТЬ", Background = (Brush)FindResource("Accent"), FontWeight = FontWeights.Bold, Padding = new Thickness(22,14,22,14), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0,18,0,0) };
        play.Click += (_, _) => MessageBox.Show("Установка и запуск будут добавлены следующим этапом. Для запуска потребуется официальный вход Microsoft.", "PULT Launcher");
        content.Children.Add(play);
        root.Children.Add(MakePanel(content));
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