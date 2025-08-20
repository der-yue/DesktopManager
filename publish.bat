@echo off
echo 正在发布桌面管理器...
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true
echo 发布完成，输出目录: bin\Release\net6.0-windows\win-x64\publish\
pause