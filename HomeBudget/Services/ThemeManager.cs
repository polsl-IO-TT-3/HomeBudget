using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;

namespace HomeBudget.Services
{
    public enum TrybMotywu
    {
        Jasny,
        Ciemny
    }

    public static class ThemeManager
    {
        private const int DwmwaUseImmersiveDarkMode = 20;
        private const int DwmwaUseImmersiveDarkModeBefore20H1 = 19;

        private static readonly string ConfigDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HomeBudget");

        private static readonly string ConfigFile = Path.Combine(ConfigDir, "app_config.json");
        private static readonly JsonSerializerOptions PrettyJsonOptions = new() { WriteIndented = true };

        private static bool _initialized;

        public static TrybMotywu CurrentMode { get; private set; } = TrybMotywu.Jasny;
        public static bool IsDarkTheme => CurrentMode == TrybMotywu.Ciemny;

        public static event EventHandler? ThemeChanged;

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static void Initialize()
        {
            if (_initialized) return;
            _initialized = true;

            CurrentMode = LoadSavedMode();

            // Automatycznie dopasuj pasek tytułowy Windows dla każdego nowo otwieranego okna
            EventManager.RegisterClassHandler(
                typeof(Window),
                FrameworkElement.LoadedEvent,
                new RoutedEventHandler((s, _) =>
                {
                    if (s is Window w)
                        ApplyWindowTitleBarTheme(w, IsDarkTheme);
                }));

            ApplyCurrentTheme();
        }

        public static void SetMode(TrybMotywu mode)
        {
            if (CurrentMode == mode && _initialized)
                return;

            CurrentMode = mode;
            SaveMode(mode);
            ApplyCurrentTheme();
        }

        public static void ToggleTheme()
        {
            SetMode(IsDarkTheme ? TrybMotywu.Jasny : TrybMotywu.Ciemny);
        }

        public static string GetQuickToggleLabel() => IsDarkTheme ? "🌙 Nocny" : "☀️ Dzienny";

        private static void ApplyCurrentTheme()
        {
            bool dark = IsDarkTheme;

            var app = Application.Current;
            if (app != null)
            {
                string targetUri = dark
                    ? "Themes/DarkTheme.xaml"
                    : "Themes/LightTheme.xaml";

                var newDict = new ResourceDictionary
                {
                    Source = new Uri(targetUri, UriKind.Relative)
                };

                var merged = app.Resources.MergedDictionaries;
                var existing = merged.FirstOrDefault(d =>
                    d.Source != null &&
                    (d.Source.OriginalString.EndsWith("LightTheme.xaml", StringComparison.OrdinalIgnoreCase) ||
                     d.Source.OriginalString.EndsWith("DarkTheme.xaml", StringComparison.OrdinalIgnoreCase)));

                if (existing != null)
                {
                    int idx = merged.IndexOf(existing);
                    merged[idx] = newDict;
                }
                else
                {
                    merged.Insert(0, newDict);
                }

                foreach (Window window in app.Windows)
                {
                    ApplyWindowTitleBarTheme(window, dark);
                }
            }

            ThemeChanged?.Invoke(null, EventArgs.Empty);
        }

        public static void ApplyWindowTitleBarTheme(Window window, bool dark)
        {
            try
            {
                var hwnd = new WindowInteropHelper(window).Handle;
                if (hwnd == IntPtr.Zero) return;

                int useDark = dark ? 1 : 0;
                if (DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref useDark, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkModeBefore20H1, ref useDark, sizeof(int));
                }
            }
            catch
            {
                // Ignoruj na starszych wersjach Windows bez wsparcia DWM
            }
        }

        private static TrybMotywu LoadSavedMode()
        {
            try
            {
                if (File.Exists(ConfigFile))
                {
                    string json = File.ReadAllText(ConfigFile);
                    var cfg = JsonSerializer.Deserialize<KonfiguracjaAplikacji>(json);
                    if (!string.IsNullOrWhiteSpace(cfg?.TrybMotywu) &&
                        Enum.TryParse<TrybMotywu>(cfg.TrybMotywu, ignoreCase: true, out var parsed))
                    {
                        return parsed;
                    }
                }
            }
            catch
            {
                // Domyślnie tryb dzienny
            }

            return TrybMotywu.Jasny;
        }

        private static void SaveMode(TrybMotywu mode)
        {
            try
            {
                Directory.CreateDirectory(ConfigDir);
                KonfiguracjaAplikacji cfg = new();
                if (File.Exists(ConfigFile))
                {
                    try
                    {
                        cfg = JsonSerializer.Deserialize<KonfiguracjaAplikacji>(File.ReadAllText(ConfigFile))
                              ?? new KonfiguracjaAplikacji();
                    }
                    catch
                    {
                        cfg = new KonfiguracjaAplikacji();
                    }
                }

                cfg.TrybMotywu = mode.ToString();
                File.WriteAllText(ConfigFile, JsonSerializer.Serialize(cfg, PrettyJsonOptions));
            }
            catch
            {
                // Ignoruj ewentualny błąd zapisu konfiguracji
            }
        }
    }
}
