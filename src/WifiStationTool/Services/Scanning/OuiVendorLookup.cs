using System.IO.Compression;

namespace WifiStationTool;

/// <summary>
/// 按 MAC 前缀查厂商名。
/// <para>数据来源：IEEE 官方注册表（MA-L 24 位 / MA-M 28 位 / MA-S 36 位），
/// 打包为嵌入资源 <c>Resources\oui.dat</c>（Deflate 压缩，约 0.5 MB），首次使用时懒加载。</para>
/// <para>查找顺序 36 → 28 → 24：MA-L 中有不少前缀只登记为 "IEEE Registration Authority"，
/// 真正的厂商在 28/36 位子分配表里。</para>
/// <para>常见厂商显示为"中文（English）"，其余直接显示英文原名；查不到时区分
/// "随机/虚拟地址"（本地管理位为 1）与"未知"。</para>
/// </summary>
internal static class OuiVendorLookup
{
    private const string ResourceName = "WifiStationTool.Resources.oui.dat";

    private static readonly Lazy<Tables> Data = new(Load, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>常见厂商的中文名（命中关键字即显示"中文（English）"）。</summary>
    private static readonly (string Key, string Name)[] Aliases =
    [
        ("Siemens", "西门子"),
        ("Mitsubishi", "三菱"),
        ("Schneider", "施耐德"),
        ("Omron", "欧姆龙"),
        ("Rockwell", "罗克韦尔"),
        ("Allen-Bradley", "罗克韦尔"),
        ("Phoenix Contact", "菲尼克斯"),
        ("Beckhoff", "倍福"),
        ("Pilz", "皮尔兹"),
        ("SICK", "西克"),
        ("Pepperl+Fuchs", "倍加福"),
        ("WAGO", "万可"),
        ("Weidm", "魏德米勒"),
        ("Turck", "图尔克"),
        ("Balluff", "巴鲁夫"),
        ("Festo", "费斯托"),
        ("Lenze", "伦茨"),
        ("Rexroth", "博世力士乐"),
        ("HMS Industrial", "HMS"),
        ("IFM Electronic", "易福门"),
        ("Moxa", "摩莎"),
        ("Hirschmann", "赫斯曼"),
        ("Advantech", "研华"),
        ("ICP DAS", "泓格"),
        ("Delta Electronics", "台达"),
        ("Huawei", "华为"),
        ("H3C", "新华三"),
        ("Ruijie", "锐捷"),
        ("Hikvision", "海康威视"),
        ("Dahua", "大华"),
        ("Xiaomi", "小米"),
        ("Intel", "英特尔"),
        ("Apple", "苹果"),
        ("Samsung", "三星"),
        ("Dell", "戴尔"),
        ("Lenovo", "联想"),
        ("VMware", "威睿"),
        ("Realtek", "瑞昱"),
        ("Broadcom", "博通"),
    ];

    /// <summary>三张前缀表。</summary>
    private sealed class Tables
    {
        /// <summary>MA-L：24 位前缀。</summary>
        public Dictionary<uint, string> Prefix24 { get; } = new();

        /// <summary>MA-M：28 位前缀。</summary>
        public Dictionary<uint, string> Prefix28 { get; } = new();

        /// <summary>MA-S：36 位前缀。</summary>
        public Dictionary<ulong, string> Prefix36 { get; } = new();
    }

    /// <summary>
    /// 查询 MAC 对应的厂商名。
    /// </summary>
    /// <param name="mac">MAC 地址（支持 <c>AA-BB-CC-DD-EE-FF</c>、<c>AA:BB:...</c> 或连续 12 位）。</param>
    /// <returns>厂商显示名；查不到时返回"未知"或"随机/虚拟地址"。</returns>
    public static string Lookup(string? mac)
    {
        if (!TryParse(mac, out byte[] bytes))
        {
            return string.Empty;
        }

        Tables tables;
        try
        {
            tables = Data.Value;
        }
        catch
        {
            // 资源损坏或解压失败时退化为"未知"，不影响扫描本身
            return "未知";
        }

        ulong key36 = ((ulong)bytes[0] << 28)
                    | ((ulong)bytes[1] << 20)
                    | ((ulong)bytes[2] << 12)
                    | ((ulong)bytes[3] << 4)
                    | ((ulong)bytes[4] >> 4);

        uint key28 = ((uint)bytes[0] << 20)
                   | ((uint)bytes[1] << 12)
                   | ((uint)bytes[2] << 4)
                   | ((uint)bytes[3] >> 4);

        uint key24 = ((uint)bytes[0] << 16) | ((uint)bytes[1] << 8) | bytes[2];

        if (tables.Prefix36.TryGetValue(key36, out string? name) && IsVendor(name))
        {
            return Display(name!);
        }

        if (tables.Prefix28.TryGetValue(key28, out name) && IsVendor(name))
        {
            return Display(name!);
        }

        if (tables.Prefix24.TryGetValue(key24, out name) && IsVendor(name))
        {
            return Display(name!);
        }

        // 首字节第 2 位为 1 表示"本地管理地址"，手机/系统的随机 MAC 会落在这一类
        return (bytes[0] & 0x02) != 0 ? "随机/虚拟地址" : "未知";
    }

    /// <summary>过滤掉"不是真厂商"的登记项。</summary>
    private static bool IsVendor(string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && !name.StartsWith("IEEE Registration Authority", StringComparison.OrdinalIgnoreCase)
        && !name.StartsWith("Private", StringComparison.OrdinalIgnoreCase);

    /// <summary>把英文厂商名转成"中文（English）"或原样英文。</summary>
    private static string Display(string english)
    {
        foreach ((string key, string name) in Aliases)
        {
            if (english.Contains(key, StringComparison.OrdinalIgnoreCase))
            {
                string trimmed = english.Length > 40 ? english[..40].TrimEnd(' ', ',', '.') + "…" : english;
                return $"{name}（{trimmed}）";
            }
        }

        return english;
    }

    /// <summary>解析 MAC 为 6 字节。</summary>
    private static bool TryParse(string? mac, out byte[] bytes)
    {
        bytes = [];
        if (string.IsNullOrWhiteSpace(mac))
        {
            return false;
        }

        Span<char> hex = stackalloc char[12];
        int count = 0;

        foreach (char ch in mac)
        {
            if (ch is '-' or ':' or '.' or ' ')
            {
                continue;
            }

            if (!char.IsAsciiHexDigit(ch) || count >= 12)
            {
                return false;
            }

            hex[count++] = ch;
        }

        if (count != 12)
        {
            return false;
        }

        bytes = new byte[6];
        for (int i = 0; i < 6; i++)
        {
            bytes[i] = byte.Parse(
                hex.Slice(i * 2, 2),
                System.Globalization.NumberStyles.HexNumber,
                System.Globalization.CultureInfo.InvariantCulture);
        }

        return true;
    }

    /// <summary>从嵌入资源读取并解压整张表。</summary>
    private static Tables Load()
    {
        var tables = new Tables();

        using Stream? raw = typeof(OuiVendorLookup).Assembly.GetManifestResourceStream(ResourceName);
        if (raw is null)
        {
            return tables;
        }

        using var zlib = new ZLibStream(raw, CompressionMode.Decompress);
        using var buffer = new MemoryStream();
        zlib.CopyTo(buffer);
        byte[] data = buffer.ToArray();

        if (data.Length < 20
            || data[0] != 'O' || data[1] != 'U' || data[2] != 'I' || data[3] != 'D')
        {
            return tables;
        }

        int offset = 8;
        uint count24 = ReadUInt32(data, ref offset);
        uint count28 = ReadUInt32(data, ref offset);
        uint count36 = ReadUInt32(data, ref offset);

        ReadSection(data, ref offset, count24, 3, (key, name) => tables.Prefix24[(uint)key] = name);
        ReadSection(data, ref offset, count28, 4, (key, name) => tables.Prefix28[(uint)key] = name);
        ReadSection(data, ref offset, count36, 5, (key, name) => tables.Prefix36[key] = name);

        return tables;
    }

    /// <summary>读取一段前缀表。</summary>
    private static void ReadSection(byte[] data, ref int offset, uint count, int width, Action<ulong, string> add)
    {
        for (uint i = 0; i < count; i++)
        {
            if (offset + width + 1 > data.Length)
            {
                return;
            }

            ulong key = 0;
            for (int b = 0; b < width; b++)
            {
                key = (key << 8) | data[offset + b];
            }

            offset += width;
            int length = data[offset++];

            if (offset + length > data.Length)
            {
                return;
            }

            string name = System.Text.Encoding.UTF8.GetString(data, offset, length);
            offset += length;
            add(key, name);
        }
    }

    /// <summary>按大端读取 uint32。</summary>
    private static uint ReadUInt32(byte[] data, ref int offset)
    {
        uint value = ((uint)data[offset] << 24)
                   | ((uint)data[offset + 1] << 16)
                   | ((uint)data[offset + 2] << 8)
                   | data[offset + 3];
        offset += 4;
        return value;
    }
}
