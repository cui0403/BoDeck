# SignPath 代码签名申请材料

> 本文件是申请 [SignPath Foundation](https://signpath.org) 免费开源签名的准备材料，
> 表单内容可直接复制。提交入口：<https://signpath.org/apply>

## 1. 资格自查

| 条件 | 要求 | 本项目状态 |
|---|---|---|
| 公开仓库 | Public | ✅ `https://github.com/cui0403/BoDeck` |
| OSI 许可证 | 无商业双授权 | ✅ MIT |
| 无专有组件 | 全部开源 | ✅ ClosedXML(MIT) / .NET(MIT) |
| 项目在维护 | 近期有提交 | ✅ |
| 已发布 | 有 Release | ✅ v1.6.16 |
| 功能有文档 | README/文档页 | ✅ README + docs/ |
| 构建可验证 | CI 自动构建 | ✅ GitHub Actions |
| 代码签名政策 | README 固定段落 | ✅ 已包含 |
| MFA | GitHub 账号开启两步验证 | ⬜ 需确认 |
| 无恶意行为 | — | ✅ |
| 非黑客工具 | 见第 3 节说明 | ⚠️ 需在申请中主动说明 |
| 修改系统配置有提示 | — | ⚠️ 建议补确认弹窗 |

## 2. 申请表单（英文，可直接粘贴）

**Project name**

```
BoDeck
```

**Repository URL**

```
https://github.com/cui0403/BoDeck
```

**License**

```
MIT
```

**Short description**

```
A Windows desktop tool for industrial field engineers: one-click switching
between workstation network profiles (Wi-Fi + static IP + RDP), and LAN address
occupancy scanning.
```

**Long description**

```
BoDeck is a WinForms utility for industrial commissioning engineers. It manages
"workstation profiles": each profile stores a Wi-Fi SSID/password, a static IPv4
configuration, and an RDP target. Applying a profile connects the specified Wi-Fi
and configures the adapter IP address; a rollback action restores DHCP.

It also provides a LAN address occupancy scan: it derives the local subnet from
the selected adapter, sends ICMP echo requests, and cross-checks the system ARP
table to report which addresses are in use. Results can be exported to Excel.

A built-in environment self-check verifies administrator rights, the WLAN
AutoConfig service, wireless adapter state, netsh/WLAN permission (Windows 11
24H2 requires Location permission to read SSID information), configuration and
log writability, and gateway reachability.

The application stores all configuration and logs locally. It does not upload
any data to remote servers, does not auto-start, and does not install drivers.
```

**Why do you need code signing?**

```
Users are field engineers who download a single portable .exe. Without a
signature Windows SmartScreen and endpoint protection software block or warn on
the binary, which makes deployment on customer machines difficult. A signature
also lets users verify that the binary was built from this repository.
```

**Build instructions**

```
Built with the .NET 10 SDK on GitHub Actions (windows-latest) using the workflow
in .github/workflows/build.yml:

  dotnet publish src/WifiStationTool/WifiStationTool.csproj \
    -c Release -r win-x64 --self-contained true \
    -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true

Output: BoDeck.exe (single-file, self-contained).
```

## 3. 关于「IP 扫描」的合规说明（重要）

SignPath 条款禁止"发现漏洞的安全诊断工具"。本项目的扫描**只做地址占用检测**，
不扫端口、不探测漏洞。申请时建议主动加一段：

```
Clarification about the network scan feature:

The scanning feature only determines whether an IPv4 address in the local subnet
is currently in use, using ICMP echo (ping) and the operating system ARP table.
It does NOT perform port scanning, service/version detection, vulnerability
detection, credential testing, or any form of exploitation. It does not send
packets outside the local subnet. The UI requires the user to explicitly confirm
"I am authorized to scan this subnet" before scanning can start, and refuses
subnets larger than /22.
```

## 4. Artifact 配置（获批后在 SignPath 里填）

| 项 | 值 |
|---|---|
| Artifact name | `BoDeck.exe` |
| Artifact type | PE binary |
| 签名文件 | `publish/BoDeck.exe` |
| Metadata: ProductName | `崔渤的妙妙工具`（或改为 `BoDeck`，见下） |
| Metadata: ProductVersion | `1.6.16`（每次发布对应版本） |

> 建议可选改动：把 csproj 的 `<Product>` 改为 `BoDeck`，让签名元数据更通用；
> 若保留中文，请确保每次构建的 ProductName 完全一致（SignPath 会校验）。

## 5. GitHub Actions 接入（获批后改造）

在 `build.yml` 的 Publish 之后加一步（占位 ID 需替换为 SignPath 后台生成的值）：

```yaml
      - name: Upload unsigned artifact
        uses: actions/upload-artifact@v4
        with:
          name: BoDeck-unsigned
          path: publish/BoDeck.exe

      - name: Sign with SignPath
        uses: signpath/github-action-submit-signing-request@v1
        with:
          api-token: ${{ secrets.SIGNPATH_API_TOKEN }}
          organization-id: '<ORG_ID>'
          project-slug: 'bodeck'
          signing-policy-slug: 'release-signing'
          artifact-configuration-slug: 'bodeck-exe'
          github-artifact-id: ${{ steps.upload.outputs.artifact-id }}
          wait-for-completion: true
          output-artifact-directory: 'signed'
```

说明：

- `SIGNPATH_API_TOKEN` 存在仓库 Secrets 里
- 每次发布需要在 SignPath 后台**人工点 Approve**（防止签恶意产物）
- 签名后产物发布者显示为 **SignPath Foundation**

## 6. 申请流程

1. 确认 GitHub 账号已开启 **2FA**
2. （建议）先补「应用配置」确认弹窗（见第 1 节最后一行）
3. 打开 <https://signpath.org/apply>，用 GitHub 账号登录
4. 填写第 2 节内容，并附第 3 节的扫描说明
5. 提交后等待 1–4 周
6. 通过后：创建 Project → Artifact Configuration → 安装 GitHub App → 配置 Secrets
7. 打 tag 发版 → Actions 自动构建 → SignPath 后台 Approve → 下载签名产物

## 7. 可能被问到的问题

| 问题 | 回答要点 |
|---|---|
| 软件是否修改系统设置？ | 是，用户主动点击「应用配置」时修改网卡 IP 与 Wi-Fi 连接，界面会显示当前操作与结果 |
| 是否联网？ | 否，仅本机 |
| 为什么用单文件？ | 现场电脑常无 .NET 运行时，需要免安装 |
| 扫描是否越权？ | 仅本网段、需用户勾选授权、不扫端口、不检测漏洞 |