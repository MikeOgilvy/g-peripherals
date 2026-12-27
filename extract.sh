#!/bin/bash
design=$(dirname "$(realpath "$0")")
set -euo pipefail
src=$1/src
out=$2
mkdir -p "$out"
out=$(realpath "$out")
cd "$src"
cp -r --parents App.axaml Peripherals AnimeMatrix/Communication I18n Input/{MouseCombos,OskUinput,EvdevInterop}.cs USB/{AuraModes,HidIdleClose}.cs Helpers/{AudioVisualizer,AppConfig,Logger,OrderedQueue,ColorPicker,ColorUtilities,WindowPositioner}.cs UI/{Assets/Fonts,Assets/Icons,Styles,ComboItems.cs,HoverHelp.cs,LabelExtension.cs,KeyboardPreview.cs} UI/Controls/{Icon,IconSets,KeyGrid,KnobControl}.cs UI/Views/{Mouse,Headset,Keyboard,Receiver}Window* "$out"
sed -i 's/".config", "ghelper"/".config", "g-peripherals"/' "$out/Helpers/AppConfig.cs"
sed -e '/LiveChartsCore/d' -e '/EmbeddedResource Include=.*CHANGELOG/,/<\/Target>/c\  </ItemGroup>' -e 's/<PublishAot>true/<PublishAot>false/' -e 's/<StackTraceSupport>false/<StackTraceSupport>true/' GHelper.Linux.csproj > "$out/Control.csproj"
sed -i '/Mode-aware Get\/Set/,/private static string EscapeJsonString/{
/private static string EscapeJsonString/!d
}' "$out/Helpers/AppConfig.cs"
sed -i 's/Helpers.AppConfig.IsAlly() ? AllyBottomInset : //g' "$out/Helpers/WindowPositioner.cs"
sed -i 's/name = LaptopLayouts.FirstOrDefault.*;/name = "Strix15";/' "$out/Peripherals/Keyboard/AuraKeyboardLayouts.cs"
sed -i 's/Platform.Linux.PlasmaPanels.GetWorkArea(screen) ?? //' "$out/Helpers/WindowPositioner.cs"
sed -i 's/rowSyncAura.IsVisible = asus;/asus; rowSyncAura.IsVisible = false;/' "$out/UI/Views/MouseWindow.Asus.cs"
sed -i '/x:Name="check.*SyncAura"/s/<CheckBox /<CheckBox IsVisible="False" /' "$out"/UI/Views/*axaml
sed -i -E '/(_modelShort|_model|_bios)( = null|;)/d;s@\.config/ghelper/@.config/g-peripherals/@' "$out/Helpers/AppConfig.cs"
grep -q '".config", "g-peripherals"' "$out/Helpers/AppConfig.cs"
! grep -q 'gpu-block-helper' "$out/Control.csproj" || exit 1
# Apply local presentation after every upstream extraction.
cp "$design/Studio.axaml" "$out/UI/Styles/"
sed -i '/StyleInclude .*GHelperTheme/a\        <StyleInclude Source="avares://ghelper/UI/Styles/Studio.axaml" />' "$out/App.axaml"
sed -i 's/Background="#1C1C1C"/Background="#202022"/;s/ Margin="12" Spacing="6"/ Margin="16" Spacing="10"/;s/^        Width="420"/        Width="500"/;s/^        Width="720"/        Width="770"/;s/^        Width="460"/        Width="510"/' "$out"/UI/Views/*.axaml
sed -i 's/string detected = DetectLocale();/string detected = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? "zh-cn" : "en";/;s/!string.IsNullOrEmpty(saved) \&\& LanguageLoaders.ContainsKey(saved)/saved is "en" or "zh-cn"/' "$out/I18n/Labels.cs"
sed -i 's@<ctrl:KeyGrid x:Name="keyGrid" HorizontalAlignment="Left" />@<Viewbox Stretch="Uniform" StretchDirection="DownOnly" Margin="0,6"><ctrl:KeyGrid x:Name="keyGrid" /></Viewbox>@' "$out/UI/Views/KeyboardWindow.axaml"
# The shared Window style supplies the application icon for every dialog.
[[ "$out" == "$design/release/source" ]] || cp "$design/release/source/UI/Assets/g-peripherals.png" "$out/UI/Assets/"
sed -i -E 's@Icon="avares://ghelper/UI/Assets/[^"]+\.ico"@@g' "$out"/UI/Views/*.axaml
