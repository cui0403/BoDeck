using System.Text.Json;
using ClosedXML.Excel;

namespace WifiStationTool;

/// <summary>
/// 负责把工位配置列表读写到本地 JSON 文件（config.json），实现数据持久化。
/// </summary>
public static class ConfigStore
{
    /// <summary>配置文件在磁盘上的绝对路径（与可执行文件同目录）。</summary>
    private static readonly string ConfigPath =
        Path.Combine(AppContext.BaseDirectory, "config.json");

    /// <summary>JSON 序列化选项：缩进输出，便于人工查看与编辑。</summary>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
    };

    /// <summary>Ping 历史最多保留的条数。</summary>
    private const int MaxPingHistory = 10;

    /// <summary>内存中的 Ping 历史地址（最新在最前）；随 config.json 一起持久化。</summary>
    private static readonly List<string> PingHistory = new();

    /// <summary>内存中的窗口位置与尺寸；随 config.json 一起持久化，下次启动据此还原。</summary>
    private static WindowPlacement? _windowPlacement;

    /// <summary>内存中的界面主题；随 config.json 一起持久化（首次运行默认浅色）。</summary>
    private static ThemeMode _themeMode = ThemeMode.Light;

    /// <summary>IO 点表窗口的位置与尺寸（null 表示首次打开，使用居中默认值）。</summary>
    private static WindowPlacement? _pdfIoWindow;

    /// <summary>IO 点表的「图纸约定」预设名。</summary>
    private static string? _pdfIoPreset;

    /// <summary>IO 点表的版式模板名（Auto/Standard/Compact/Loose）。</summary>
    private static string? _pdfIoLayout;

    /// <summary>IO 点表是否启用激进多策略。</summary>
    private static bool _pdfIoAggressive;

    /// <summary>IO 点表使用的版式模板名（空表示不使用模板）。</summary>
    private static string? _pdfIoTemplate;

    /// <summary>IO 点表要导出的字段名（null 表示默认全部）。</summary>
    private static List<string>? _pdfIoFields;

    /// <summary>
    /// 从本地 config.json 加载配置列表。文件不存在或内容损坏时返回空列表，不抛出异常。
    /// </summary>
    /// <returns>配置列表；读取失败或文件不存在时返回空列表。</returns>
    public static List<StationConfig> Load()
    {
        // 每次加载都先重置内存中的历史与窗口状态，避免残留上一次的数据
        PingHistory.Clear();
        _windowPlacement = null;
        _pdfIoWindow = null;
        _pdfIoFields = null;

        // 文件不存在时直接返回空列表，避免首次运行时崩溃
        if (!File.Exists(ConfigPath))
        {
            return [];
        }

        try
        {
            string json = File.ReadAllText(ConfigPath);
            string trimmed = json.TrimStart();

            // 空文件：既无配置也无历史
            if (trimmed.Length == 0)
            {
                return [];
            }

            // 依据首个非空白字符判定文件格式：
            //   '[' —— 旧格式（裸配置数组）。向后兼容：仅还原配置，历史保持为空。
            //   '{' —— 新格式（对象：configs + pingHistory）。
            if (trimmed[0] == '[')
            {
                return JsonSerializer.Deserialize<List<StationConfig>>(json, JsonOptions) ?? [];
            }

            if (trimmed[0] == '{')
            {
                ConfigFile? file = JsonSerializer.Deserialize<ConfigFile>(json, JsonOptions);
                if (file is null)
                {
                    return [];
                }

                // 还原历史（若非 null），最新在最前
                if (file.PingHistory is not null)
                {
                    PingHistory.AddRange(file.PingHistory);
                }
                // 还原窗口位置与尺寸（旧版本文件没有该字段时为 null）
                _windowPlacement = file.Window;
                _pdfIoPreset = file.PdfIoPreset;
                _pdfIoLayout = file.PdfIoLayout;
                _pdfIoAggressive = file.PdfIoAggressive;
                _pdfIoTemplate = file.PdfIoTemplate;
                _pdfIoWindow = file.PdfIoWindow;
                _pdfIoFields = file.PdfIoFields;

                // 还原界面主题（旧版本文件没有该字段时默认浅色）
                _themeMode = string.Equals(file.Theme, "Dark", StringComparison.OrdinalIgnoreCase)
                    ? ThemeMode.Dark
                    : ThemeMode.Light;
                return file.Configs ?? [];
            }

            // 无法识别的格式
            return [];
        }
        catch (Exception ex)
        {
            AppLog.Exception("读取 config.json", ex);
            PingHistory.Clear();
            return [];
        }
    }

    /// <summary>
    /// 读取 IO 点表的导出字段名；null 表示尚未设置过（使用默认全部字段）。
    /// </summary>
    internal static List<string>? GetPdfIoFields() => _pdfIoFields;

    /// <summary>
    /// 保存 IO 点表的导出字段名（读改写，保留配置文件里的其它内容）。
    /// </summary>
    /// <param name="fields">字段名列表。</param>
    internal static void SavePdfIoFields(List<string> fields)
    {
        _pdfIoFields = fields;

        try
        {
            ConfigFile? file = null;
            if (File.Exists(ConfigPath))
            {
                string json = File.ReadAllText(ConfigPath);
                if (json.TrimStart().StartsWith('{'))
                {
                    file = JsonSerializer.Deserialize<ConfigFile>(json, JsonOptions);
                }
            }

            file ??= new ConfigFile();
            file.PdfIoFields = fields;
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(file, JsonOptions));
        }
        catch
        {
            // 写盘失败不影响功能
        }
    }

    /// <summary>
    /// 读取 IO 点表窗口上次关闭时的位置与尺寸。
    /// </summary>
    internal static WindowPlacement? GetPdfIoWindow() => _pdfIoWindow;

    /// <summary>
    /// 保存 IO 点表窗口的位置与尺寸。
    /// <para>采用"读改写"：只更新 PdfIoWindow 字段，保留配置列表、Ping 历史、主题与主窗口位置。</para>
    /// </summary>
    /// <param name="placement">窗口位置与尺寸。</param>
    internal static void SavePdfIoWindow(WindowPlacement placement)
    {
        _pdfIoWindow = placement;

        try
        {
            ConfigFile? file = null;
            if (File.Exists(ConfigPath))
            {
                string json = File.ReadAllText(ConfigPath);
                if (json.TrimStart().StartsWith('{'))
                {
                    file = JsonSerializer.Deserialize<ConfigFile>(json, JsonOptions);
                }
            }

            file ??= new ConfigFile();
            file.PdfIoWindow = placement;
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(file, JsonOptions));
        }
        catch
        {
            // 写盘失败不影响功能，下次打开只是位置不记忆
        }
    }

    /// <summary>
    /// 把配置列表保存到本地 config.json 文件。
    /// </summary>
    /// <param name="configs">要保存的配置列表。</param>
    public static void Save(List<StationConfig> configs)
    {
        // 升级后统一写为对象格式：configs 与 pingHistory 一起落盘
        var file = new ConfigFile
        {
            Configs = configs,
            PingHistory = PingHistory.ToList(),
            Window = _windowPlacement,
            PdfIoWindow = _pdfIoWindow,
            PdfIoFields = _pdfIoFields,
            Theme = _themeMode == ThemeMode.Light ? "Light" : "Dark",
            PdfIoPreset = _pdfIoPreset,
            PdfIoLayout = _pdfIoLayout,
            PdfIoAggressive = _pdfIoAggressive,
            PdfIoTemplate = _pdfIoTemplate,
        };
        string json = JsonSerializer.Serialize(file, JsonOptions);
        File.WriteAllText(ConfigPath, json);
    }

    /// <summary>
    /// 把一个地址记入 Ping 历史（去重、最新在前、最多保留 <see cref="MaxPingHistory"/> 条）。
    /// 仅更新内存中的历史，不直接落盘；由后续的 <see cref="Save"/> 一并写入文件。
    /// </summary>
    /// <param name="address">要记入历史的地址；为空时忽略。</param>
    public static void AddPingAddress(string address)
    {
        string trimmed = address.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return;
        }

        // 大小写不敏感去重：先移除同名的旧记录，再插入到最前（最新在前）
        PingHistory.RemoveAll(x => string.Equals(x, trimmed, StringComparison.OrdinalIgnoreCase));
        PingHistory.Insert(0, trimmed);

        // 超出上限时截断，只保留最新的 MaxPingHistory 条
        if (PingHistory.Count > MaxPingHistory)
        {
            PingHistory.RemoveRange(MaxPingHistory, PingHistory.Count - MaxPingHistory);
        }
    }

    /// <summary>
    /// 获取 Ping 历史的只读视图。
    /// </summary>
    /// <returns>Ping 历史地址列表（最新在最前，元素个数为 0 ~ <see cref="MaxPingHistory"/>）。</returns>
    public static IReadOnlyList<string> GetPingHistory()
    {
        return PingHistory;
    }

    /// <summary>
    /// config.json 的顶层数据结构：既承载配置列表，也承载 Ping 历史。
    /// 属性名即 JSON 字段名（configs / pingHistory）。
    /// </summary>
    private sealed class ConfigFile
    {
        /// <summary>配置列表。</summary>
        public List<StationConfig>? Configs { get; set; }

        /// <summary>Ping 历史地址列表（最新在最前）。</summary>
        public List<string>? PingHistory { get; set; }

        /// <summary>窗口位置与尺寸（旧版本文件无此字段，读取时为 null）。</summary>
        public WindowPlacement? Window { get; set; }

        /// <summary>IO 点表窗口的位置与尺寸。</summary>
        public WindowPlacement? PdfIoWindow { get; set; }

        /// <summary>IO 点表要导出的字段名（枚举名列表）；null 表示默认全部。</summary>
        public List<string>? PdfIoFields { get; set; }

        /// <summary>界面主题："Dark" 或 "Light"。</summary>
        public string? Theme { get; set; }

        /// <summary>IO 点表的图纸约定预设（Siemens/Mitsubishi/Omron/Rockwell）。</summary>
        public string? PdfIoPreset { get; set; }

        /// <summary>IO 点表的版式模板。</summary>
        public string? PdfIoLayout { get; set; }

        /// <summary>IO 点表是否启用激进多策略。</summary>
        public bool PdfIoAggressive { get; set; }

        /// <summary>IO 点表使用的版式模板名。</summary>
        public string? PdfIoTemplate { get; set; }
    }

    /// <summary>
    /// 设置当前界面主题并立即写盘，保证切换后即使异常退出也能记住选择。
    /// <para>采用"读改写"：只更新 Theme 字段，保留配置文件里的其它内容（配置列表、Ping 历史、窗口位置）。</para>
    /// </summary>
    /// <param name="mode">主题模式。</param>
    internal static void SaveThemeMode(ThemeMode mode)
    {
        _themeMode = mode;

        try
        {
            var file = new ConfigFile();

            if (File.Exists(ConfigPath))
            {
                string json = File.ReadAllText(ConfigPath);
                string trimmed = json.TrimStart();

                if (trimmed.Length > 0 && trimmed[0] == '{')
                {
                    file = JsonSerializer.Deserialize<ConfigFile>(json, JsonOptions) ?? new ConfigFile();
                }
                else if (trimmed.Length > 0 && trimmed[0] == '[')
                {
                    // 兼容旧格式（裸配置数组）：把配置读出来一起写回，避免丢数据
                    file.Configs = JsonSerializer.Deserialize<List<StationConfig>>(json, JsonOptions);
                }
            }

            file.Theme = mode == ThemeMode.Light ? "Light" : "Dark";
            File.WriteAllText(ConfigPath, JsonSerializer.Serialize(file, JsonOptions));
        }
        catch
        {
            // 写盘失败不影响界面切换，下次正常保存时仍会带上主题
        }
    }

    /// <summary>
    /// 在不改动其它内存状态的前提下，快速读取 config.json 中保存的主题模式。
    /// 供程序启动时（窗体创建之前）决定使用浅色还是深色；无记录时默认浅色。
    /// </summary>
    internal static ThemeMode PeekThemeMode()
    {
        try
        {
            if (!File.Exists(ConfigPath))
            {
                return ThemeMode.Light;
            }

            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(ConfigPath));
            if (document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("Theme", out JsonElement theme)
                && theme.ValueKind == JsonValueKind.String)
            {
                return string.Equals(theme.GetString(), "Dark", StringComparison.OrdinalIgnoreCase)
                    ? ThemeMode.Dark
                    : ThemeMode.Light;
            }
        }
        catch
        {
            // 文件损坏时回退到浅色
        }

        return ThemeMode.Light;
    }

    /// <summary>
    /// 读取上次保存的窗口位置与尺寸；没有记录时返回 null。
    /// </summary>
    /// <summary>读取 IO 点表的「图纸约定」预设名；未设置过时返回西门子。</summary>
    public static string GetPdfIoPreset() => _pdfIoPreset ?? "Siemens";

    /// <summary>读取 IO 点表的版式模板名；未设置过时返回 Auto。</summary>
    public static string GetPdfIoLayout() => _pdfIoLayout ?? "Auto";


    /// <summary>读取 IO 点表使用的模板名（空表示不使用模板）。</summary>
    public static string GetPdfIoTemplate() => _pdfIoTemplate ?? "";

    /// <summary>保存 IO 点表使用的模板名。</summary>
    public static void SavePdfIoTemplate(string name)
    {
        _pdfIoTemplate = name;
        ConfigStore.Save(Load());
    }

    /// <summary>保存 IO 点表的版式模板名。</summary>
    public static void SavePdfIoLayout(string layout)
    {
        _pdfIoLayout = layout;
        ConfigStore.Save(Load());
    }

    /// <summary>保存 IO 点表的「图纸约定」预设名。</summary>
    public static void SavePdfIoPreset(string preset)
    {
        _pdfIoPreset = preset;
        ConfigStore.Save(Load());
    }

    public static WindowPlacement? GetWindowPlacement()
    {
        return _windowPlacement;
    }

    /// <summary>
    /// 设置待保存的窗口位置与尺寸（仅在内存中，随下一次 <see cref="Save"/> 落盘）。
    /// </summary>
    /// <param name="placement">窗口位置与尺寸；null 表示不保存。</param>
    public static void SetWindowPlacement(WindowPlacement? placement)
    {
        _windowPlacement = placement;
    }

    /// <summary>
    /// 把配置列表导出为 Excel（xlsx）文件，第一行为表头，之后每行一条配置。
    /// </summary>
    /// <param name="configs">要导出的配置列表。</param>
    /// <param name="filePath">目标 xlsx 文件路径。</param>
    public static void Export(List<StationConfig> configs, string filePath)
    {
        using var workbook = new XLWorkbook();
        IXLWorksheet worksheet = workbook.Worksheets.Add("配置列表");

        // 表头（14 列，与 StationConfig 字段一一对应）
        string[] headers =
        {
            "配置名称", "WiFi名称", "WiFi密码", "网口", "IP地址", "子网掩码",
            "网关", "首选DNS", "备用DNS", "远程IP", "远程端口", "远程用户名", "分辨率", "备注",
        };
        for (int col = 0; col < headers.Length; col++)
        {
            worksheet.Cell(1, col + 1).Value = headers[col];
        }

        for (int i = 0; i < configs.Count; i++)
        {
            StationConfig cfg = configs[i];
            int row = i + 2;

            worksheet.Cell(row, 1).Value = cfg.Name;
            worksheet.Cell(row, 2).Value = cfg.Ssid;
            worksheet.Cell(row, 3).Value = cfg.WifiPassword;
            worksheet.Cell(row, 4).Value = cfg.AdapterName;
            worksheet.Cell(row, 5).Value = cfg.IpAddress;
            worksheet.Cell(row, 6).Value = cfg.SubnetMask;
            worksheet.Cell(row, 7).Value = cfg.Gateway;
            worksheet.Cell(row, 8).Value = cfg.Dns1;
            worksheet.Cell(row, 9).Value = cfg.Dns2;
            worksheet.Cell(row, 10).Value = cfg.RemoteIp;
            worksheet.Cell(row, 11).Value = cfg.RemotePort;
            worksheet.Cell(row, 12).Value = cfg.RemoteUser;
            worksheet.Cell(row, 13).Value = cfg.RemoteResolution;
            worksheet.Cell(row, 14).Value = cfg.Remark;
        }

        workbook.SaveAs(filePath);
    }

    /// <summary>
    /// 从 Excel（xlsx）文件导入配置列表。读取第一个工作表，跳过表头逐行还原配置。
    /// </summary>
    /// <param name="filePath">源 xlsx 文件路径。</param>
    /// <returns>导入的配置列表；文件无数据时返回空列表。</returns>
    public static List<StationConfig> Import(string filePath)
    {
        var result = new List<StationConfig>();

        using var workbook = new XLWorkbook(filePath);
        if (workbook.Worksheets.Count == 0)
        {
            return result;
        }

        IXLWorksheet worksheet = workbook.Worksheet(1);
        int lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 1;

        // 跳过表头（第 1 行），从第 2 行开始逐行解析
        for (int row = 2; row <= lastRow; row++)
        {
            result.Add(new StationConfig
            {
                Name = GetCellString(worksheet, row, 1),
                Ssid = GetCellString(worksheet, row, 2),
                WifiPassword = GetCellString(worksheet, row, 3),
                AdapterName = GetCellString(worksheet, row, 4),
                IpAddress = GetCellString(worksheet, row, 5),
                SubnetMask = GetCellString(worksheet, row, 6),
                Gateway = GetCellString(worksheet, row, 7),
                Dns1 = GetCellString(worksheet, row, 8),
                Dns2 = GetCellString(worksheet, row, 9),
                RemoteIp = GetCellString(worksheet, row, 10),
                // 端口解析失败时回退到默认 3389
                RemotePort = int.TryParse(GetCellString(worksheet, row, 11), out int port) ? port : 3389,
                RemoteUser = GetCellString(worksheet, row, 12),
                RemoteResolution = GetCellString(worksheet, row, 13),
                Remark = GetCellString(worksheet, row, 14),
            });
        }

        return result;
    }

    /// <summary>
    /// 安全读取指定单元格的文本内容。
    /// </summary>
    /// <param name="worksheet">工作表。</param>
    /// <param name="row">行号（从 1 开始）。</param>
    /// <param name="column">列号（从 1 开始）。</param>
    /// <returns>单元格文本；为空或读取异常时返回空字符串。</returns>
    private static string GetCellString(IXLWorksheet worksheet, int row, int column)
    {
        try
        {
            // GetString 对数字单元格也会返回其字符串表示（如 "3389"），可直接用于 int.TryParse
            return worksheet.Cell(row, column).GetString().Trim();
        }
        catch
        {
            return string.Empty;
        }
    }
}

/// <summary>
/// 窗口位置与尺寸（单位：设备像素），随 config.json 持久化，下次启动据此还原。
/// </summary>
public sealed class WindowPlacement
{
    /// <summary>窗口左边界（设备像素）。</summary>
    public int Left { get; set; }

    /// <summary>窗口上边界（设备像素）。</summary>
    public int Top { get; set; }

    /// <summary>窗口宽度（设备像素，含边框）。</summary>
    public int Width { get; set; }

    /// <summary>窗口高度（设备像素，含标题栏与边框）。</summary>
    public int Height { get; set; }

    /// <summary>保存时窗口是否处于最大化状态。</summary>
    public bool Maximized { get; set; }

    /// <summary>保存时的 DPI（96 = 100%）。缩放比例变化时据此换算尺寸。</summary>
    public int Dpi { get; set; } = 96;
}
