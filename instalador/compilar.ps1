param([string]$Versao='1.0.0',[switch]$Teste)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
if($Versao -notmatch '^\d+\.\d+\.\d+$'){throw 'Versão inválida'}
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$wpf="$fx\WPF"
$name="AOT3-PTBR-v$Versao.exe"
$out="..\Distribuicao\$name"
$flags=@("/target:winexe","/main:Tela")
if($Teste){$out='build\Teste.exe';$flags=@('/target:exe','/main:Teste','/define:TEST','Teste.cs')}
"static class Release {public const string Number=""$Versao"";}" | Set-Content build\Release.cs -Encoding utf8
& "$fx\csc.exe" /nologo /codepage:65001 /optimize+ /win32icon:muralha.ico /platform:x64 "/out:$out" @flags "/r:$wpf\PresentationFramework.dll" "/r:$wpf\WindowsBase.dll" "/r:$wpf\PresentationCore.dll" /r:System.Xaml.dll /resource:build\patch.gz,patch.gz /resource:Tela.xaml,Tela.xaml /resource:muralha.png,muralha.png Motor.cs Tela.cs build\Release.cs
if($LASTEXITCODE){throw "Falha na compilação"}
Get-FileHash $out | Format-List Hash,Path



