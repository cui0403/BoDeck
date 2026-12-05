# BoDeck（崔渤的妙妙工具）

工控现场用的 Windows 桌面小工具：**一键切工位网络** + **网段 IP 占用扫描**。

- 单文件绿色版，无需安装 .NET
- 需要管理员权限（连接 WiFi、修改 IP）

![主界面](docs/images/01-main.png)

![环境自检](docs/images/02-env-check.png)

![深色主题](docs/images/03-dark.png)

## 文档

- [快速上手](docs/QUICKSTART.md)
- [常见问题](docs/FAQ.md)
- [更新日志](CHANGELOG.md)

## 功能

### 工位配置

- 一条配置 = 一个工位：WiFi + 静态 IP + 远程桌面地址
- 「应用配置」：自动连接指定 WiFi、设置静态 IP
- 「回滚 IP」：恢复为 DHCP
- 支持 Excel 导入 / 导出配置
- 「添加当前 WiFi」：把当前网络一键存成配置

### IP 占用扫描

- 自动推导本机网段
- Ping + ARP 两阶段扫描（可发现禁 Ping 设备）
- 结果含状态、置信度、延迟、MAC、厂商、判定依据
- 可导出 Excel
- 右键可对单个 IP 连续 Ping

### 环境自检

- 检查管理员权限、WlanSvc、无线网卡、`netsh` 读取、周边 WiFi 扫描、位置权限、配置目录可写、网关连通性等 14 项
- 可复制报告或导出 txt，便于远程排查

## 环境要求

| 项 | 要求 |
|---|---|
| 系统 | Windows 10 / 11 x64 |
| 权限 | 管理员 |
| 运行时 | 无（自包含单文件） |
| 构建 | .NET 10 SDK |

> Windows 11 24H2 起，读取 WiFi 信息需要开启「位置」权限（设置 → 隐私和安全性 → 位置）。

## 构建

```powershell
git clone https://github.com/cui0403/BoDeck.git
cd BoDeck

# 编译
dotnet build src\WifiStationTool\WifiStationTool.csproj -c Release

# 发布单文件
dotnet publish src\WifiStationTool\WifiStationTool.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true
```

产物在 `src\WifiStationTool\bin\Release\net10.0-windows\win-x64\publish\BoDeck.exe`。

## 目录结构

```
BoDeck/
├─ src/WifiStationTool/     主程序（WinForms）
├─ tools/诊断/              WiFi 诊断脚本
├─ docs/                    文档与截图（QUICKSTART / FAQ / images）
├─ .github/workflows/       CI 构建
├─ LICENSE                  MIT
├─ CHANGELOG.md             更新日志
└─ README.md
```

## 配置文件

程序目录下的 `config.json` 保存：

- 工位配置（含**明文 WiFi 密码**）
- 主题、窗口位置、Ping 历史

**请勿把 `config.json` 发给他人或提交到仓库**（已在 `.gitignore` 中忽略）。

## 隐私

详见 [docs/PRIVACY.md](docs/PRIVACY.md)（英文）。


本程序不向任何服务器上传数据。所有配置与日志仅保存在本机。

## 代码签名政策

Free code signing provided by [SignPath.io](https://about.signpath.io),
certificate by [SignPath Foundation](https://signpath.org).

- Committers and reviewers: [@cui0403](https://github.com/cui0403)
- Approvers: [@cui0403](https://github.com/cui0403)

## 已知限制

- 部分设备禁 Ping，需开启「使用 ARP 查询」才能发现
- 网段大于 /22（约 1000 个地址）时拒绝扫描
- 扫描前必须勾选「我已获授权扫描该网段」

## 许可证

[MIT](LICENSE)