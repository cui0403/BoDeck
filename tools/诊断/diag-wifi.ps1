# BoDeck WiFi 诊断脚本
# 作用：把排查所需的系统信息一次性收集到一个 txt 文件里（只读，不修改任何系统设置）
# 用法：双击同目录下的 run-diag.bat

$ErrorActionPreference = "Continue"

$computer = $env:COMPUTERNAME
$stamp  = Get-Date -Format "yyyyMMdd-HHmmss"
$outFile = Join-Path ([Environment]::GetFolderPath("Desktop")) "BoDeck-diag-$computer-$stamp.txt"

$lines = New-Object System.Collections.Generic.List[string]
function W([string]$s = "") { $lines.Add($s) }
function Run([string]$title, [string]$cmd) {
    W ""
    W "=== $title ==="
    W "> $cmd"
    try {
        $r = (& cmd.exe /c "$cmd" 2>&1 | Out-String).TrimEnd()
        if ([string]::IsNullOrWhiteSpace($r)) { W "(无输出)" } else { W $r }
    } catch {
        W ("执行失败: " + $_.Exception.Message)
    }
}

W "BoDeck 诊断报告"
W "生成时间: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
W "计算机名: $computer"
W "当前用户: $env:USERDOMAIN\$env:USERNAME"
W ""

# --- 是否管理员 ---
$isAdmin = $false
try {
    $id = [Security.Principal.WindowsIdentity]::GetCurrent()
    $p  = New-Object Security.Principal.WindowsPrincipal($id)
    $isAdmin = $p.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
} catch {}
W "是否管理员运行: $isAdmin"

# --- 系统版本 ---
try {
    $os = Get-CimInstance Win32_OperatingSystem
    W "系统: $($os.Caption) 版本 $($os.Version) 内部版本 $($os.BuildNumber)"
} catch { W "系统: (读取失败)" }

# --- 程序版本（若脚本与 BoDeck.exe 同目录或上一级） ---
$exe = Get-ChildItem -Path $PSScriptRoot, (Split-Path $PSScriptRoot -Parent) -Filter "BoDeck.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
if ($exe) {
    W "BoDeck 位置: $($exe.FullName)"
    W "BoDeck 版本: $($exe.VersionInfo.ProductVersion)"
} else {
    W "BoDeck 版本: (未在脚本目录找到 BoDeck.exe)"
}

Run "UAC 设置 (EnableLUA=0 表示 UAC 已关闭)" 'reg query "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System" /v EnableLUA'
Run "WLAN 服务状态" 'sc query WlanSvc'
Run "无线接口 (关键：看有没有 SSID 行、状态是什么)" 'netsh wlan show interfaces'
Run "无线驱动" 'netsh wlan show drivers'
Run "已保存的 WiFi 配置" 'netsh wlan show profiles'
Run "网卡列表" 'powershell -NoProfile -Command "Get-NetAdapter | Format-Table Name,InterfaceDescription,Status,MediaType -AutoSize"'
Run "当前网络连接" 'powershell -NoProfile -Command "Get-NetConnectionProfile | Format-List Name,InterfaceAlias,NetworkCategory"'
Run "IP 配置" 'ipconfig /all'

# --- 程序日志（最近 80 行） ---
try {
    $logDir = Join-Path (Split-Path $PSScriptRoot -Parent) "logs"
    if (-not (Test-Path $logDir)) { $logDir = Join-Path $PSScriptRoot "logs" }
    $log = Get-ChildItem $logDir -Filter "app-*.log" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
    W ""
    W "=== 程序日志（最后 80 行） ==="
    if ($log) {
        W "文件: $($log.FullName)"
        W ((Get-Content $log.FullName -Tail 80 -Encoding UTF8) -join "`r`n")
    } else {
        W "(未找到 logs\app-*.log)"
    }
} catch {
    W "日志读取失败: $($_.Exception.Message)"
}

# --- 自动结论 ---
W ""
W "=== 自动判断 ==="
$interfaces = ""
try { $interfaces = (& cmd.exe /c "netsh wlan show interfaces" 2>&1 | Out-String) } catch {}
if ($interfaces -match "(?m)^\s*SSID\s*:") {
    W "结论: netsh 输出中存在 SSID 行 → 软件应能读到；若软件仍报未检测，属于解析/编码问题。"
} elseif ($interfaces -match "没有运行|not running") {
    W "结论: WLAN AutoConfig 服务未运行 → 需要先启动 WlanSvc。"
} elseif ($interfaces -match "没有无线接口|no wireless") {
    W "结论: 系统未识别到无线接口 → 检查网卡驱动/是否被禁用。"
} elseif ([string]::IsNullOrWhiteSpace($interfaces)) {
    W "结论: netsh 无输出 → 命令异常，需要进一步排查。"
} else {
    W "结论: 有无线接口但没有 SSID 行 → 当前未连接 WiFi（或正在连接），请确认任务栏是否为 Wi-Fi 图标。"
}

$text = ($lines -join "`r`n")
[System.IO.File]::WriteAllText($outFile, $text, (New-Object System.Text.UTF8Encoding($true)))

Write-Host ""
Write-Host "诊断完成，文件已保存到桌面：" -ForegroundColor Green
Write-Host "  $outFile"
Write-Host ""
Write-Host "请把这个 txt 文件发给对方（或直接打开复制内容）。" -ForegroundColor Yellow
Write-Host ""
Start-Process notepad.exe $outFile
