# AOT3 PT-BR offline installer 1.0.0

Source for Nexus Mods game attackontitan3, mod 99, file 351.

## Build the submitted executable

Use Windows x64 with .NET Framework 4.8, WPF and PowerShell 7. Extract this entire source archive into a writable directory and open PowerShell there.

```powershell
New-Item -ItemType Directory -Force Distribuicao | Out-Null
./instalador/compilar.ps1 -Versao 1.0.0
```

Output is Distribuicao/AOT3-PTBR-v1.0.0.exe. The script generates Release.cs and invokes the Microsoft .NET Framework x64 C# compiler. No game installation, package downloads or credentials are required to build. Do not use -Teste for the release.

## Review scope

Motor.cs implements archive verification, backup, patch application, rollback and restoration. Tela.cs and Tela.xaml implement the WPF interface. The launcher reads the Steam path from the current user's registry for game discovery and checks whether AOT3 is running. The application does not need network access. Teste.cs is excluded from release compilation.

The embedded build/patch.gz is a prebuilt data delta, not executable code. The reader in Motor.Patch uses the original archives to reconstruct the translated archives. The installer verifies the expected hashes before replacement. The source bundle includes this exact resource and both artwork files. It does not include the separate translation production pipeline or the original game. The optional test harness requires separate, locally supplied originals in originais and is not necessary for compilation.

## Verification

Submitted EXE SHA-256
648951c51693a0d33a5b1d9e93751cc8277916af5b740da4db3c34d57d1f3a9d

Embedded patch.gz SHA-256
ac84ef771f2ae97420511cb3a11b366b4978bc7b05c8da080ca75db30fb174f4

This release is unsigned. The compiler generates a new PE timestamp and module GUID per build. A SHA-256 difference between compilations is expected. Source comparison is not a security certification.
