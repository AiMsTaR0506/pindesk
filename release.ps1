# 一键发版（照知鸟学习助手那套）：
#   改 Program.cs 里的程序集版本号 -> 编译 -> 提交推送 -> 建 GitHub Release -> 上传 pindesk.exe
# 用法：
#   .\release.ps1 -Ver 4.2 -Note "修了xxx"
#   .\release.ps1 -Ver 4.2 -Note "修了xxx" -NoPush     # 只编译不推送
#
# 令牌来源：优先 .github-token 文件（一行 token），没有就用 git 已存的 GitHub 凭据，
# 所以平时不用把 token 落盘。
param(
    [Parameter(Mandatory = $true)][string]$Ver,
    [string]$Note = "",
    [string]$Repo = "AiMsTaR0506/pindesk",
    [switch]$NoPush
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$cs = Join-Path $root "Program.cs"
$exeName = "桌面钉板.exe"
$exe = Join-Path $root $exeName
$assetName = "pindesk.exe"          # 附件名必须 ASCII：GitHub 会把中文附件名压成 default.exe
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$git = "C:\Program Files\Git\cmd\git.exe"

# 1) 版本号：AssemblyVersion / AssemblyFileVersion 各一份，保持一致
$old = ([regex]::Match((Get-Content -LiteralPath $cs -Raw), 'AssemblyVersion\("([\d\.]+)"\)')).Groups[1].Value
$txt = Get-Content -LiteralPath $cs -Raw
$txt = $txt -replace 'AssemblyVersion\("[\d\.]+"\)', "AssemblyVersion(`"$Ver.0`")"
$txt = $txt -replace 'AssemblyFileVersion\("[\d\.]+"\)', "AssemblyFileVersion(`"$Ver.0`")"
[IO.File]::WriteAllText($cs, $txt, (New-Object Text.UTF8Encoding $false))
Write-Host "版本 $old -> $Ver"

# 2) 编译（先停掉正在跑的，否则 CS0016 文件被占用）
Get-Process -Name ([IO.Path]::GetFileNameWithoutExtension($exeName)) -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 600
& $csc /nologo /codepage:65001 /target:winexe /platform:anycpu /out:$exe `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll $cs
if ($LASTEXITCODE -ne 0) { throw "编译失败，未发版" }
$size = (Get-Item -LiteralPath $exe).Length
Write-Host "编译完成 $size 字节"

# 3) 提交推送
if (-not $NoPush) {
    & $git -C $root add -A
    & $git -C $root -c user.name=AiMsTaR0506 -c user.email=AiMsTaR0506@users.noreply.github.com `
        commit -m "v$Ver $Note"
    & $git -C $root push origin main
    Write-Host "已推送 main"
}

# 4) 取令牌
$tok = ""
$tf = Join-Path $root ".github-token"
if (Test-Path -LiteralPath $tf) { $tok = (Get-Content -LiteralPath $tf -Raw).Trim() }
if (-not $tok) {
    $out = ("protocol=https`nhost=github.com`n`n" | & $git credential fill 2>$null)
    $tok = ($out | Where-Object { $_ -like 'password=*' }) -replace '^password=', ''
}
if (-not $tok) { throw "没有可用的 GitHub 令牌：写一个 .github-token 文件，或先让 git 记住凭据" }
$h = @{ Authorization = "token $tok"; 'User-Agent' = 'pindesk-release' }

# 5) 建 Release（tag 由 API 自动创建，指向默认分支 HEAD）
if (-not $Note) { $Note = "v$Ver" }
$body = @{ tag_name = "v$Ver"; name = "v$Ver $Note"; body = $Note; draft = $false; prerelease = $false } | ConvertTo-Json
$rel = Invoke-RestMethod -Uri "https://api.github.com/repos/$Repo/releases" -Method Post -Headers $h `
    -Body $body -ContentType 'application/json; charset=utf-8' -TimeoutSec 60
Write-Host "Release v$Ver 已创建（id=$($rel.id)）"

# 6) 传附件：必须叫 pindesk.exe，客户端按这个名字精确匹配
$up = "https://uploads.github.com/repos/$Repo/releases/$($rel.id)/assets?name=$assetName"
$asset = (& curl.exe -sS -X POST -H "Authorization: token $tok" -H "Content-Type: application/octet-stream" `
        --data-binary "@$exe" $up 2>&1) | ConvertFrom-Json
Write-Host "附件 $($asset.name) 已上传 $($asset.size) 字节"
Write-Host "发布页 https://github.com/$Repo/releases/latest"
