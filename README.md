<p align="center">
  <a href="g-peripherals.svg"><img src="g-peripherals.svg" width="112" height="112" alt="G Peripherals" /></a>
</p>

<h1 align="center">G Peripherals</h1>

<p align="center">
  <strong>Manage ASUS, ROG and Logitech peripherals on Linux</strong><br />
  Check battery levels, switch profiles and adjust lighting on any PC brand. No G-Helper installation required.
</p>

<p align="center"><a href="README.zh-CN.md">简体中文</a> &nbsp;·&nbsp; <strong>English</strong></p>

<p align="center">
  <a href="https://github.com/MikeOgilvy/g-peripherals/releases/latest/download/G-Peripherals-linux-x64.tar.gz"><strong>↓ Download x86-64</strong></a>
  &nbsp;&nbsp;·&nbsp;&nbsp;
  <a href="https://github.com/MikeOgilvy/g-peripherals/releases/latest/download/G-Peripherals-linux-arm64.tar.gz"><strong>↓ Download ARM64</strong></a>
  &nbsp;&nbsp;·&nbsp;&nbsp;
  <a href="https://github.com/MikeOgilvy/g-peripherals/releases/latest">Release notes</a>
</p>

<p align="center">
  <a href="main-en.png"><img src="main-en.png" width="520" alt="Device list showing keyboard connectivity, battery level and charging status" /></a>
</p>

<p align="center"><a href="#download-and-run">Quick start</a> &nbsp;·&nbsp; <a href="#supported-devices">Devices</a> &nbsp;·&nbsp; <a href="#device-permissions">Permissions</a> &nbsp;·&nbsp; <a href="#build-from-source">Build</a> &nbsp;·&nbsp; <a href="#track-upstream-changes">Updates</a></p>

## Download and run

Run `uname -m` to check your CPU architecture. Download the matching archive and save [SHA256SUMS](https://github.com/MikeOgilvy/g-peripherals/releases/latest/download/SHA256SUMS) in the same directory.

| Architecture | Archive |
| --- | --- |
| x86_64 (Intel / AMD) | [G-Peripherals-linux-x64.tar.gz](https://github.com/MikeOgilvy/g-peripherals/releases/latest/download/G-Peripherals-linux-x64.tar.gz) |
| aarch64 (ARM64) | [G-Peripherals-linux-arm64.tar.gz](https://github.com/MikeOgilvy/g-peripherals/releases/latest/download/G-Peripherals-linux-arm64.tar.gz) |

The example below uses x86-64. For ARM64, replace `x64` with `arm64`. Check that the archive passes verification before extracting it.

```bash
sha256sum --check --ignore-missing SHA256SUMS
mkdir -p ~/Applications/g-peripherals
tar -xzf G-Peripherals-linux-x64.tar.gz -C ~/Applications/g-peripherals
cd ~/Applications/g-peripherals
./g-peripherals-linux-x64
```

The archive includes the .NET runtime. You need a glibc-based Linux desktop with libudev, ICU, fontconfig and X11 or XWayland. Systems using musl, Wayland sessions without XWayland and containers with restricted device access are unsupported.

**Language** — Choose **English** or **简体中文** in the top-right corner. The app remembers your choice. On first launch, Chinese locales default to Simplified Chinese and all others to English. Reopen the settings window if any options still use the previous language.

- Use `--list` to connect to detected devices and list them. Use `--version` to print the upstream commit.
- Settings are stored in `~/.config/g-peripherals/`. Avoid controlling the same device from G-Helper and G Peripherals at the same time.
- Some changes are written to the device immediately. Music-reactive headset lighting requires `parec` or `pw-record`. Mouse key combinations require access to the relevant input and uinput devices.

## Supported devices

Features vary by model and connection type.

| Device | Available controls |
| --- | --- |
| ASUS / ROG keyboards | Profiles, lighting, key bindings and sleep timers |
| ASUS / ROG mice | DPI, lighting, button mapping and battery status |
| ASUS / ROG headsets | Battery status, lighting and selected audio settings |
| Logitech devices and receivers | HID++ detection, battery status, receiver management and selected mouse settings |

G Peripherals uses the device protocols and settings windows from [G-Helper Linux](https://github.com/utajum/g-helper-linux). See the [device implementations](release/source/Peripherals) for model support. Laptop performance controls, fans, GPU switching and lighting sync with built-in Aura hardware are outside the scope of this project.

Device detection, status reporting and the settings window were tested on Fedora 44 x86-64 with a ROG Strix Scope II 96 connected via an OMNI receiver. The ARM64 build was cross-compiled and has not been tested on ARM hardware.

<details>
<summary>View keyboard settings</summary>

<p align="center">
  <a href="keys-en.png"><img src="keys-en.png" width="770" alt="Keyboard profiles, lighting, key bindings and power settings" /></a>
</p>

</details>

## Desktop icon

Optionally run these commands in the extracted directory to install the app and launcher for your user. Replace `x64` with `arm64` on ARM64. Skip the second command if `~/.local/bin/g-peripherals` already links to your auto-updated build.

```bash
mkdir -p ~/.local/bin ~/.local/share/applications ~/.local/share/icons/hicolor/scalable/apps
install -m755 g-peripherals-linux-x64 ~/.local/bin/g-peripherals
install -m644 g-peripherals.svg ~/.local/share/icons/hicolor/scalable/apps/
sed "s|^Exec=.*|Exec=$HOME/.local/bin/g-peripherals|" g-peripherals.desktop > ~/.local/share/applications/g-peripherals.desktop
```

## Device permissions

Select a device row to open **Settings**. If a wireless device is missing, wake it up and click **Rescan**. If it still does not appear, check permissions with `ls -l /dev/hidraw*`.

On desktops using systemd-logind, you can install the optional [udev rules](70-g-peripherals.rules). These grant the active local session access to matching ASUS and Logitech HID nodes, which can include other devices from those vendors. Review the rules before running these commands from the extracted directory.

```bash
sudo install -m 644 70-g-peripherals.rules /etc/udev/rules.d/
sudo udevadm control --reload-rules
```

Unplug and reconnect the device. Launch the application as your regular user.

## Build from source

Install Git, Bash, GNU coreutils and the .NET 10 SDK. The first build downloads dependencies from NuGet.

```bash
git clone https://github.com/MikeOgilvy/g-peripherals.git ~/src/g-peripherals
cd ~/src/g-peripherals
./build.sh
./dist/g-peripherals-linux-x64
```

For ARM64, build with `RID=linux-arm64 ./build.sh` and run `./dist/g-peripherals-linux-arm64`. The default build uses the [source snapshot](release/source) pinned in [REVISION](release/REVISION). The top-level `App.cs` and `Studio.axaml` override their counterparts in the snapshot. To extract the modules from an existing G-Helper Linux checkout, run `./build.sh /path/to/g-helper-linux`.

## Track upstream changes

Downloaded releases do not update automatically. To pick up new upstream device support, run `./sync.sh` from the repository. The script fetches the upstream `master` branch, which may include beta changes, and runs the build as your user. It updates local binaries in `dist/` without publishing a GitHub release.

Each architecture builds independently. A successful build replaces the corresponding executable and saves the previous one with a `.previous` suffix. Upstream API changes may require edits to `extract.sh` or `App.cs`. Restart the application to use the updated binary.

<details>
<summary>Optional daily checks with a systemd user timer</summary>

The included service expects the repository at `~/src/g-peripherals`. Clone it as shown above and make sure the user service can find the .NET 10 SDK.

```bash
cd ~/src/g-peripherals
./sync.sh
mkdir -p ~/.config/systemd/user
cp g-peripherals-update.service g-peripherals-update.timer ~/.config/systemd/user/
systemctl --user daemon-reload
systemctl --user enable --now g-peripherals-update.timer
```

View logs with `journalctl --user -u g-peripherals-update.service`. Disable the timer with `systemctl --user disable --now g-peripherals-update.timer`.

</details>

## Credits and license

G Peripherals is an independently maintained derivative. Thanks to the developers and contributors of [utajum/g-helper-linux](https://github.com/utajum/g-helper-linux/tree/6de3710b4969d5be39c72a6a9e39cace77fc8739) and [seerge/g-helper](https://github.com/seerge/g-helper).

The first release extracted peripheral support from upstream beta-739 on December 26, 2026. It adds a standalone launcher, a Simplified Chinese device list, custom styling, separate configuration and update scripts. The project uses the [GNU GPL v3](LICENSE). Third-party components retain their respective licenses.
