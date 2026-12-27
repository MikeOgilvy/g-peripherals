<p align="center">
  <a href="g-peripherals.svg"><img src="g-peripherals.svg" width="112" height="112" alt="G Peripherals" /></a>
</p>

<h1 align="center">G Peripherals</h1>

<p align="center">
  <strong>在 Linux 上管理 ASUS、ROG 和 Logitech 外设</strong><br />
  查看电量、切换配置、调整灯效。无需安装 G-Helper，也不限定电脑品牌。
</p>

<p align="center"><strong>简体中文</strong> &nbsp;·&nbsp; <a href="README.md">English</a></p>

<p align="center">
  <a href="https://github.com/MikeOgilvy/g-peripherals/releases/latest/download/G-Peripherals-linux-x64.tar.gz"><strong>↓ 下载 x86-64</strong></a>
  &nbsp;&nbsp;·&nbsp;&nbsp;
  <a href="https://github.com/MikeOgilvy/g-peripherals/releases/latest/download/G-Peripherals-linux-arm64.tar.gz"><strong>↓ 下载 ARM64</strong></a>
  &nbsp;&nbsp;·&nbsp;&nbsp;
  <a href="https://github.com/MikeOgilvy/g-peripherals/releases/latest">发行说明</a>
</p>

<p align="center">
  <a href="main.png"><img src="main.png" width="520" alt="设备列表显示键盘连接状态、电量和充电状态" /></a>
</p>

<p align="center"><a href="#下载与运行">快速开始</a> &nbsp;·&nbsp; <a href="#支持范围">支持设备</a> &nbsp;·&nbsp; <a href="#设备权限">设备权限</a> &nbsp;·&nbsp; <a href="#从源码构建">源码构建</a> &nbsp;·&nbsp; <a href="#跟随上游更新">更新</a></p>

## 下载与运行

运行 `uname -m` 查看处理器架构。选择对应的压缩包，并将 [SHA256SUMS](https://github.com/MikeOgilvy/g-peripherals/releases/latest/download/SHA256SUMS) 下载到同一目录。

| 架构 | 文件 |
| --- | --- |
| x86_64（Intel / AMD） | [G-Peripherals-linux-x64.tar.gz](https://github.com/MikeOgilvy/g-peripherals/releases/latest/download/G-Peripherals-linux-x64.tar.gz) |
| aarch64（ARM64） | [G-Peripherals-linux-arm64.tar.gz](https://github.com/MikeOgilvy/g-peripherals/releases/latest/download/G-Peripherals-linux-arm64.tar.gz) |

以下示例适用于 x86-64。ARM64 用户将 `x64` 换成 `arm64`。确认校验通过后再解压。

```bash
sha256sum --check --ignore-missing SHA256SUMS
mkdir -p ~/Applications/g-peripherals
tar -xzf G-Peripherals-linux-x64.tar.gz -C ~/Applications/g-peripherals
cd ~/Applications/g-peripherals
./g-peripherals-linux-x64
```

程序内置 .NET 运行时，适用于使用 glibc 的 Linux 桌面，需要 libudev、ICU、fontconfig 和 X11 或 XWayland。尚未适配 musl、无 XWayland 的纯 Wayland 环境及限制设备访问的容器。

**切换语言**　点击右上角的 **English** 或 **简体中文**，程序会记住选择。首次启动时，中文系统默认使用简体中文，其他系统使用英文。若部分选项仍显示原语言，请重新打开对应的设置窗口。

- `--list` 连接外设并列出检测结果，`--version` 显示对应的上游提交。
- 独立配置保存在 `~/.config/g-peripherals/`。请避免与 G-Helper 同时操作同一设备。
- 部分设置会立即写入设备。耳机音乐灯效需要 `parec` 或 `pw-record`，鼠标组合键需要相应的 input 和 uinput 权限。

## 支持范围

功能因设备型号和连接方式而异。

| 设备 | 可用功能 |
| --- | --- |
| ASUS / ROG 键盘 | 配置切换、灯效、按键绑定、休眠时间 |
| ASUS / ROG 鼠标 | DPI、灯效、按键映射和电量 |
| ASUS / ROG 耳机 | 电量、灯效和部分音频设置 |
| Logitech 设备及接收器 | HID++ 设备识别、电量、接收器管理及部分鼠标设置 |

本项目从 [G-Helper Linux](https://github.com/utajum/g-helper-linux) 提取外设模块，保留上游的设备协议和设置窗口。支持列表以[当前版本的设备实现](release/source/Peripherals)为准。笔记本性能、风扇、显卡和内置 Aura 联动不在本项目范围内。

已在 Fedora 44 x86-64 上通过 OMNI 接收器验证 ROG Strix Scope II 96 的识别、状态读取和设置窗口。ARM64 版已交叉编译，尚未实机验证。

<details>
<summary>查看键盘设置界面</summary>

<p align="center">
  <a href="keys.png"><img src="keys.png" width="770" alt="键盘配置、灯效、按键绑定和节能设置" /></a>
</p>

</details>

## 应用菜单图标

可选。在解压目录运行以下命令，为当前用户安装程序和独立图标。ARM64 用户请把 `x64` 改成 `arm64`。如果已有指向自动更新目录的 `~/.local/bin/g-peripherals` 链接，请跳过第二行以保留链接。

```bash
mkdir -p ~/.local/bin ~/.local/share/applications ~/.local/share/icons/hicolor/scalable/apps
install -m755 g-peripherals-linux-x64 ~/.local/bin/g-peripherals
install -m644 g-peripherals.svg ~/.local/share/icons/hicolor/scalable/apps/
sed "s|^Exec=.*|Exec=$HOME/.local/bin/g-peripherals|" g-peripherals.desktop > ~/.local/share/applications/g-peripherals.desktop
```

## 设备权限

如果设备未显示，请先唤醒无线设备，点击「重新扫描」。仍无法识别时，用 `ls -l /dev/hidraw*` 检查访问权限。

使用 systemd-logind 的桌面可以按需安装 [udev 规则](70-g-peripherals.rules)。规则允许本地活动会话访问匹配的 ASUS 和 Logitech HID 节点，可能覆盖同厂商的其他设备。请先查看规则内容，再从解压目录运行以下命令。

```bash
sudo install -m 644 70-g-peripherals.rules /etc/udev/rules.d/
sudo udevadm control --reload-rules
```

重新插拔设备，以普通用户运行程序。无需用 root 启动图形界面。

## 从源码构建

需要 Git、Bash、GNU coreutils 和 .NET 10 SDK。首次构建需要从 NuGet 获取依赖。

```bash
git clone https://github.com/MikeOgilvy/g-peripherals.git ~/src/g-peripherals
cd ~/src/g-peripherals
./build.sh
./dist/g-peripherals-linux-x64
```

ARM64 使用 `RID=linux-arm64 ./build.sh`。默认构建使用仓库中的[源码快照](release/source)，上游版本记录在 [REVISION](release/REVISION)。根目录的 `App.cs` 和 `Studio.axaml` 会覆盖快照中的对应文件。要从已有的 G-Helper Linux 检出目录重新提取，可运行 `./build.sh /path/to/g-helper-linux`。

## 跟随上游更新

下载的压缩包不会自动更新。想使用上游最新设备支持时，可以在源码仓库中运行 `./sync.sh`。该脚本获取上游 `master`，可能包含测试版，并以当前用户身份执行构建。它只更新本地 `dist/` 下的程序，不会修改 GitHub 发布版本。

每个架构独立构建，成功后替换对应文件并保留旧版为 `.previous`。上游接口发生变化时可能需要调整 `extract.sh` 或 `App.cs`。重启程序后新版本生效。

<details>
<summary>可选：用 systemd 用户定时器每日检查</summary>

附带的服务使用固定路径 `~/src/g-peripherals`。请先按上面的步骤克隆源码，并确保用户服务可以找到 .NET 10 SDK。

```bash
cd ~/src/g-peripherals
./sync.sh
mkdir -p ~/.config/systemd/user
cp g-peripherals-update.service g-peripherals-update.timer ~/.config/systemd/user/
systemctl --user daemon-reload
systemctl --user enable --now g-peripherals-update.timer
```

查看日志可运行 `journalctl --user -u g-peripherals-update.service`。停用时运行 `systemctl --user disable --now g-peripherals-update.timer`。

</details>

## 致谢与许可

本项目是独立维护的衍生版。感谢 [utajum/g-helper-linux](https://github.com/utajum/g-helper-linux/tree/6de3710b4969d5be39c72a6a9e39cace77fc8739) 和 [seerge/g-helper](https://github.com/seerge/g-helper) 的开发者及贡献者。

首版于 2026-12-26 基于上游 beta-739 提取外设代码，新增独立入口、简体中文设备列表、界面样式、独立配置和同步脚本。项目沿用 [GNU GPL v3](LICENSE)，第三方组件沿用各自许可。
