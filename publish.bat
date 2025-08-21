@echo off
chcp 65001 > nul
echo 正在发布桌面管理器...

REM 创建exeHis目录（如果不存在）
if not exist exeHis (
    mkdir exeHis
    echo 创建exeHis目录成功
) else (
    echo exeHis目录已存在
)

REM 设置输出目录路径
set OUTPUT_DIR=bin\Release\net6.0-windows\win-x64\publish
set OUTPUT_EXE=%OUTPUT_DIR%\DesktopManager.exe
set BACKUP_FILE=exeHis
set BACKUP_EXE=%BACKUP_FILE%\DesktopManager_last.exe
echo 输出目录路径：%OUTPUT_DIR%
echo 输出exe文件路径：%OUTPUT_EXE%

REM 检查当前exe文件是否存在（上一个版本）
if exist %OUTPUT_EXE% (

    echo 备份当前版本exe文件到 %BACKUP_EXE%
    copy "%OUTPUT_EXE%" "%BACKUP_EXE%"
    if errorlevel 1 (
        echo 备份失败，请检查文件路径和权限
    ) else (
        echo 备份成功，文件已保存到: %BACKUP_EXE%
        dir exeHis
    )
) else (
    echo 未找到当前版本exe文件: %OUTPUT_EXE%，将直接发布新版本
)

REM 执行发布
echo 正在执行发布操作...
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true

echo 发布完成，输出目录: %OUTPUT_DIR%
pause
