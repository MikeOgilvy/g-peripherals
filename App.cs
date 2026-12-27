using Avalonia.Media;

using Avalonia.Automation;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using GHelper.Linux.Helpers;
using GHelper.Linux.Peripherals;
using GHelper.Linux.Peripherals.Headset;
using GHelper.Linux.Peripherals.Keyboard;
using GHelper.Linux.UI.Views;
using P = GHelper.Linux.Peripherals.PeripheralsProvider;

namespace GHelper.Linux;

public partial class App : Application
{
    public static Window? MainWindowInstance { get; private set; }
    public static string IconSet => UI.Controls.IconSets.Default;
    public static event EventHandler? IconSetChanged { add {} remove {} }
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Contains("--version")) {
            Console.WriteLine("G Peripherals " + typeof(App).Assembly.GetCustomAttributes(false)
                .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().First().InformationalVersion);
            return 0;
        }
        if (args.Contains("--list")) {
            I18n.Labels.Initialize();
            P.DetectAllMice();
            var devices = P.SnapshotDevices();
            Console.WriteLine($"Devices: {devices.Count}");
            foreach(var d in devices) Console.WriteLine(d.GetDisplayName());
            return 0;
        }
        return AppBuilder.Configure<App>().UsePlatformDetect().StartWithClassicDesktopLifetime(args);
    }

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        I18n.Labels.Initialize();
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) {
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
            desktop.MainWindow = MainWindowInstance = new DeviceWindow();
            desktop.Exit += (_,_) => AppConfig.Flush();
        }
        base.OnFrameworkInitializationCompleted();
    }
}

sealed class DeviceWindow : Window
{
    const string Muted = "#B5B5B8";
    static IBrush Ink(string hex) => Brush.Parse(hex);
    static TextBlock Label(string text, double size=13, string color=Muted, bool bold=false) => new() {
        Text=text, Foreground=Ink(color), FontSize=size,
        FontWeight=bold ? FontWeight.SemiBold : FontWeight.Normal,
        VerticalAlignment=VerticalAlignment.Center, TextWrapping=TextWrapping.Wrap
    };
    readonly StackPanel list = new() { Spacing=6 };
    readonly TextBlock count = Label("设备",18,"#F5F5F5",true);
    readonly Button refresh = new() { Classes={"ghelper"}, Content="重新扫描", Height=32, Padding=new Thickness(13,0) };
    readonly DispatcherTimer timer = new() { Interval=TimeSpan.FromSeconds(30) };
    readonly Dictionary<IPeripheral,Window> windows = new();
    bool scanning;
    bool initialLayout=true;
    public DeviceWindow()
    {
        Title="G Peripherals";
        Width=520; Height=174; MinWidth=360; MinHeight=174;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        var header=new DockPanel { Margin=new Thickness(0,0,0,14) };
        DockPanel.SetDock(refresh,Dock.Right);
        header.Children.Add(refresh);
        header.Children.Add(count);
        var body=new DockPanel { Margin=new Thickness(18) };
        DockPanel.SetDock(header,Dock.Top);
        body.Children.Add(header);
        body.Children.Add(new ScrollViewer { Content=list });
        Content=body;
        refresh.Click += async (_,_) => await Scan(true);
        timer.Tick += async (_,_) => await Scan(false);
        Opened += async (_,_) => { timer.Start(); await Scan(true); };
        Closed += (_,_) => timer.Stop();
        P.DeviceChanged += Changed;
        KeyboardList.Changed += Changed;
        HeadsetList.Changed += Changed;
        KeyboardList.Updated += Changed;
        HeadsetList.Updated += Changed;
        P.RegisterForDeviceEvents();
    }
    void Changed() => Dispatcher.UIThread.Post(RenderList);
    async Task Scan(bool full)
    {
        if(scanning) return;
        scanning=true; refresh.IsEnabled=false;
        if(full) refresh.Content="扫描中…";
        try {
            await Task.Run(() => {
                if(full) P.DetectAllMice();
                P.RefreshBatteryForAllDevices();
            });
            if(initialLayout) {
                var n=P.SnapshotDevices().Count;
                var target=174+Math.Clamp(n-1,0,5)*88+(P.ReceiverPlugged?48:0);
                var screen=Screens.ScreenFromWindow(this);
                if(target>174 && screen!=null) {
                    Height=Math.Min(target,screen.WorkingArea.Height/screen.Scaling-90);
                    Position=new PixelPoint(Position.X,screen.WorkingArea.Y+(int)((screen.WorkingArea.Height-Height*screen.Scaling)/2));
                }
                initialLayout=false;
            }
            RenderList();
        } catch(Exception e) {
            count.Text="扫描失败";
            ToolTip.SetTip(count,e.Message);
            Logger.WriteLine("Scan failed",e);
        } finally { scanning=false; refresh.IsEnabled=true; refresh.Content="重新扫描"; }
    }
    Button DeviceRow(IPeripheral d)
    {
        string category=d.DeviceType() switch {
            PeripheralType.Keyboard=>"键盘", PeripheralType.Headset=>"耳机", _=>"鼠标"
        };
        var ready=d.IsDeviceReady;
        var text=category+"  ·  "+(ready?"已连接":"等待唤醒");
        if(ready && d.HasBattery() && d.Battery>=0)
            text+=$"  ·  {d.Battery}%"+(d.Charging?"  充电中":"");
        var details=new StackPanel { Spacing=5, VerticalAlignment=VerticalAlignment.Center };
        details.Children.Add(Label(d.GetDisplayName(),15,"#F2F2F2",true));
        details.Children.Add(Label(text));
        var grid=new DockPanel();
        var settings=Label("设置  ›",14,"#D4D4D6");
        settings.Margin=new Thickness(14,0,0,0);
        DockPanel.SetDock(settings,Dock.Right);
        grid.Children.Add(settings);
        grid.Children.Add(details);
        var button=new Button { Classes={"device"}, Content=grid, MinHeight=82 };
        AutomationProperties.SetName(button,d.GetDisplayName()+" "+text+" 设备设置");
        button.Click += (_,_) => Open(d);
        return button;
    }
    void RenderList()
    {
        var devices=P.SnapshotDevices();
        var previous=list.Children.OfType<Button>().ToList().FindIndex(b=>b.IsKeyboardFocusWithin);
        list.Children.Clear();
        count.Text="我的设备";
        ToolTip.SetTip(count,null);
        foreach(var d in devices) list.Children.Add(DeviceRow(d));
        if(P.ReceiverPlugged) {
            var receiver=new Button { Classes={"ghelper"}, Content="管理 Logitech 接收器", MinHeight=42 };
            receiver.Click += (_,_) => ReceiverWindow.ShowOrActivate();
            list.Children.Add(receiver);
        }
        if(list.Children.Count==0) {
            list.Children.Add(Label("未发现设备。请检查连接和 hidraw 权限，然后重新扫描。"));
        }
        if(previous>=0 && previous<list.Children.Count) list.Children[previous].Focus();
    }
    void Open(IPeripheral device)
    {
        if(windows.TryGetValue(device, out var existing)) { existing.Activate(); return; }
        Window window = device switch {
            AsusKeyboard k => new KeyboardWindow(k),
            AsusHeadset h => new HeadsetWindow(h),
            IMousePeripheral m => new MouseWindow(m),
            _ => throw new NotSupportedException()
        };
        windows[device] = window;
        window.Closed += (_,_) => windows.Remove(device);
        window.Show(this);
    }
}

