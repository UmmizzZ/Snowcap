---
name: snowcap
description: "开启圣诞帽、关闭圣诞帽、给 Codex 戴上圣诞帽、摘掉圣诞帽，或了解 Snowcap 用法。Show or hide the Snowcap Christmas hat, snow and frost on the Windows Codex composer."
---

# Snowcap

仅当用户明确要求开启或关闭 Codex 的圣诞装饰时才运行程序。用户询问安装方法、外观或功能时，只回答问题。用户的意图不明确时，先确认要开启还是关闭。用用户的语言回复。

## 运行条件

使用本机 Windows 10 或 11 的交互式桌面。装饰由独立的透明悬浮层绘制。云端、远程命令环境或其他系统无法在用户的本机桌面显示这层装饰。

从当前加载的 `SKILL.md` 的绝对路径定位程序。此文件在插件根目录的 `skills/snowcap/` 内，程序在插件根目录的 `Snowcap.exe`。将下面的占位符替换为实际绝对路径。路径中的单引号应写成两个单引号。确认文件存在，只运行插件自带的程序。文件缺失时提示用户重新解压完整安装包并重新安装插件。

## 开关

按宿主权限规则申请运行本机图形程序所需的权限。只执行与用户意图对应的一条 PowerShell 命令。重复开启不会创建多个实例。

开启

```powershell
Start-Process -FilePath '<插件根目录的绝对路径>\Snowcap.exe' -WindowStyle Hidden -ErrorAction Stop
```

关闭

```powershell
Start-Process -FilePath '<插件根目录的绝对路径>\Snowcap.exe' -ArgumentList '--stop' -WindowStyle Hidden -ErrorAction Stop
```

命令成功时简短告知用户已发出开启或关闭指令。未经观察，不要声称已看见装饰。权限被拒绝或命令失败时说明原因，不要修改系统设置、终止其他进程或尝试绕过权限。
