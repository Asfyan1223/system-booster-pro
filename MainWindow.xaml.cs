#nullable disable

using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media; // This controls the new MediaPlayer!
using System.Windows.Threading;
using System.Runtime.InteropServices; 
using Microsoft.Win32;
using System.Collections.Generic;
using LiveCharts;
using System.Windows.Interop; 
using System.Windows.Media.Imaging;

namespace SystemBoosterWPF
{
    public class StartupApp {
        public string Name { get; set; }
        public string Status { get; set; }
        public string Path { get; set; }
        public string StatusColor { get; set; }
        public ImageSource Icon { get; set; }
    }

    public class InstalledApp {
        public string Name { get; set; }
        public string Version { get; set; }
        public string UninstallString { get; set; }
        public ImageSource Icon { get; set; }
    }

    public partial class MainWindow : Window
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct MEMORYSTATUSEX {
            public uint dwLength; public uint dwMemoryLoad; public ulong ullTotalPhys; public ulong ullAvailPhys;
            public ulong ullTotalPageFile; public ulong ullAvailPageFile; public ulong ullTotalVirtual; public ulong ullAvailVirtual; public ulong ullAvailExtendedVirtual;
        }
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        private PerformanceCounter cpuCounter;
        private DispatcherTimer timer;
        public ChartValues<double> CpuValues { get; set; } 
        public ChartValues<double> RamValues { get; set; } 

        // --- THE NEW AUDIO ENGINE ---
        private MediaPlayer clickSound = new MediaPlayer();

        private Dictionary<string, int> originalServiceStates = new Dictionary<string, int>();
        private string originalPowerPlanGuid = "";
        private readonly string[] allTweakedServices = { "Spooler", "XblAuthManager", "XblGameSave", "XboxNetApiSvc", "TermService", "UmRdpService", "RemoteRegistry", "Fax", "TapiSrv", "CscService", "WMPNetworkSvc", "SCardSvr", "ScDeviceEnum", "bthserv", "FrameServer", "wisvc", "DiagTrack", "lfsvc", "WSearch", "TabletInputService", "seclogon", "WerSvc", "DoSvc", "WdiServiceHost", "WdiSystemHost", "RetailDemo", "MapsBroker" };

        private string regRun = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private string regDisabled = @"Software\SystemBooster\DisabledStartup";

        public MainWindow()
        {
            InitializeComponent();
            this.MouseLeftButtonDown += (s, e) => this.DragMove();

            // Load the Sound File on Startup
            try {
                // Pointing to your exact path. Make sure the file is named "click.wav"!
                string soundPath = @"C:\Users\Asfyan\Documents\New folder\SystemBoosterWPF\assest\click.wav";
                clickSound.Open(new Uri(soundPath, UriKind.Absolute));
                clickSound.Volume = 1.0; // 1.0 is the absolute maximum allowed by WPF
            } catch { }

            cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
            cpuCounter.NextValue(); 
            CpuValues = new ChartValues<double>(); RamValues = new ChartValues<double>();
            for (int i = 0; i < 40; i++) { CpuValues.Add(0); RamValues.Add(0); }
            cpuSeries.Values = CpuValues; ramSeries.Values = RamValues;

            timer = new DispatcherTimer(); timer.Interval = TimeSpan.FromSeconds(1);
            timer.Tick += UpdateMetrics; timer.Start();

            ObserveDefaultState();
            Registry.CurrentUser.CreateSubKey(regDisabled); 
        }

        // --- Helper Function to Play Sound Instantly ---
        private void PlayMechanicalSound()
        {
            try {
                clickSound.Position = TimeSpan.Zero; // Resets sound so it can play rapidly
                clickSound.Play();
            } catch { }
        }

        private ImageSource GetIconFromPath(string path)
        {
            try {
                if (!string.IsNullOrEmpty(path)) {
                    string cleanPath = path.Replace("\"", "").Split(',')[0];
                    if (cleanPath.Contains(".exe", StringComparison.OrdinalIgnoreCase))
                        cleanPath = cleanPath.Substring(0, cleanPath.IndexOf(".exe", StringComparison.OrdinalIgnoreCase) + 4);

                    if (File.Exists(cleanPath)) {
                        using (System.Drawing.Icon sysicon = System.Drawing.Icon.ExtractAssociatedIcon(cleanPath)) {
                            if (sysicon != null) {
                                return Imaging.CreateBitmapSourceFromHIcon(
                                    sysicon.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                            }
                        }
                    }
                }
            } catch { }
            return null; 
        }

        private void ObserveDefaultState()
        {
            foreach(var svc in allTweakedServices) {
                try {
                    using (RegistryKey key = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Services\{svc}")) {
                        if (key != null) { object startVal = key.GetValue("Start"); if (startVal != null) originalServiceStates[svc] = (int)startVal; }
                    }
                } catch { }
            }
            try { using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes")) {
                    if (key != null) originalPowerPlanGuid = key.GetValue("ActivePowerScheme")?.ToString(); }
            } catch { }
        }

        private void UpdateMetrics(object sender, EventArgs e)
        {
            float cpuLoad = cpuCounter.NextValue();
            lblCpu.Text = $"CPU Load: {cpuLoad:F0}%";
            CpuValues.Add(cpuLoad); if (CpuValues.Count > 40) CpuValues.RemoveAt(0);

            MEMORYSTATUSEX memStatus = new MEMORYSTATUSEX(); memStatus.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            if (GlobalMemoryStatusEx(ref memStatus)) {
                lblRam.Text = $"RAM Load: {memStatus.dwMemoryLoad}%";
                RamValues.Add(memStatus.dwMemoryLoad); if (RamValues.Count > 40) RamValues.RemoveAt(0);
            }
        }

        private void BtnNav_Click(object sender, RoutedEventArgs e)
        {
            PlayMechanicalSound(); // Trigger sound!

            Button clickedBtn = (Button)sender;
            SolidColorBrush inactiveFg = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#A0A0AB"));
            
            btnNavDashboard.Background = Brushes.Transparent; btnNavDashboard.Foreground = inactiveFg;
            btnNavModes.Background = Brushes.Transparent; btnNavModes.Foreground = inactiveFg;
            btnNavJunk.Background = Brushes.Transparent; btnNavJunk.Foreground = inactiveFg;
            btnNavStartup.Background = Brushes.Transparent; btnNavStartup.Foreground = inactiveFg;
            btnNavUninstall.Background = Brushes.Transparent; btnNavUninstall.Foreground = inactiveFg;

            clickedBtn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C2E2FF"));
            clickedBtn.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#121212"));

            pageDashboard.Visibility = Visibility.Collapsed; pageModes.Visibility = Visibility.Collapsed;
            pageJunk.Visibility = Visibility.Collapsed; pageStartup.Visibility = Visibility.Collapsed; pageUninstall.Visibility = Visibility.Collapsed;

            if (clickedBtn == btnNavDashboard) { pageDashboard.Visibility = Visibility.Visible; lblPageTitle.Text = "Dashboard"; }
            else if (clickedBtn == btnNavModes) { pageModes.Visibility = Visibility.Visible; lblPageTitle.Text = "Performance Profiles"; }
            else if (clickedBtn == btnNavJunk) { pageJunk.Visibility = Visibility.Visible; lblPageTitle.Text = "Junk Scanner"; }
            else if (clickedBtn == btnNavStartup) { pageStartup.Visibility = Visibility.Visible; lblPageTitle.Text = "Startup Manager"; LoadStartupApps(); }
            else if (clickedBtn == btnNavUninstall) { pageUninstall.Visibility = Visibility.Visible; lblPageTitle.Text = "Software Uninstaller"; LoadPrograms(); }
        }

        private void BtnPerf_Click(object sender, RoutedEventArgs e) { PlayMechanicalSound(); try { Process.Start(new ProcessStartInfo("SystemPropertiesPerformance.exe") { UseShellExecute = true }); } catch { } }
        private void BtnDefrag_Click(object sender, RoutedEventArgs e) { PlayMechanicalSound(); try { Process.Start(new ProcessStartInfo("dfrgui.exe") { UseShellExecute = true }); } catch { } }

        private void LogMode(string text) { txtModeOutput.AppendText(text + "\n"); txtModeOutput.ScrollToEnd(); }
        private void CmdCommand(string command, string args) { try { Process.Start(new ProcessStartInfo(command, args) { CreateNoWindow = true, UseShellExecute = false })?.WaitForExit(); } catch { } }
        private void SetService(string service, string mode) { CmdCommand("sc.exe", $"config \"{service}\" start= {mode}"); if (mode == "disabled") CmdCommand("net.exe", $"stop \"{service}\" /y"); }

        private void BtnGaming_Click(object sender, RoutedEventArgs e) {
            PlayMechanicalSound();
            txtModeOutput.Clear(); LogMode("=== APPLYING ULTRA GAMING MODE ===");
            string[] disableList = { "Spooler", "XblAuthManager", "XblGameSave", "XboxNetApiSvc", "TermService", "UmRdpService", "RemoteRegistry", "Fax", "TapiSrv", "CscService", "WMPNetworkSvc", "SCardSvr", "ScDeviceEnum", "bthserv", "FrameServer", "wisvc", "DiagTrack", "lfsvc" };
            foreach (string svc in disableList) { SetService(svc, "disabled"); LogMode($"- Disabled Service: {svc}"); }
            CmdCommand("ipconfig", "/flushdns"); LogMode("- Flushed DNS Cache.");
            CmdCommand("powercfg", "-setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c"); LogMode("- High Performance Power Plan Set.\n✅ Done!");
        }

        private void BtnOffice_Click(object sender, RoutedEventArgs e) {
            PlayMechanicalSound();
            txtModeOutput.Clear(); LogMode("=== APPLYING OFFICE MODE ===");
            string[] disableList = { "XblAuthManager", "XblGameSave", "XboxNetApiSvc", "Fax", "TapiSrv", "wisvc", "WMPNetworkSvc", "SCardSvr", "CscService" };
            foreach (string svc in disableList) { SetService(svc, "disabled"); LogMode($"- Disabled Service: {svc}"); }
            string[] enableList = { "Spooler", "SysMain", "wuauserv" };
            foreach (string svc in enableList) { SetService(svc, "auto"); LogMode($"- Enabled: {svc}"); }
            CmdCommand("powercfg", "-setactive 381b4222-f694-41f0-9685-ff5bb260df2e"); LogMode("- Balanced Power Plan Set.\n✅ Done!");
        }

        private void BtnLowEnd_Click(object sender, RoutedEventArgs e) {
            PlayMechanicalSound();
            txtModeOutput.Clear(); LogMode("=== APPLYING LOW-END OPTIMIZATION ===");
            string[] disableList = { "Spooler", "XblAuthManager", "XblGameSave", "XboxNetApiSvc", "TermService", "UmRdpService", "RemoteRegistry", "Fax", "TapiSrv", "CscService", "WMPNetworkSvc", "SCardSvr", "ScDeviceEnum", "bthserv", "FrameServer", "wisvc", "DiagTrack", "lfsvc", "WSearch", "TabletInputService", "seclogon", "WerSvc", "DoSvc", "WdiServiceHost", "WdiSystemHost", "RetailDemo", "MapsBroker" };
            foreach (string svc in disableList) { SetService(svc, "disabled"); LogMode($"- Disabled Service: {svc}"); }
            CmdCommand("powercfg", "-setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c"); LogMode("- High Performance Power Plan Set.\n✅ Done!");
        }

        private void BtnDefault_Click(object sender, RoutedEventArgs e) {
            PlayMechanicalSound();
            txtModeOutput.Clear(); LogMode("=== RESTORING ORIGINAL DEFAULTS ===");
            foreach (var kvp in originalServiceStates) {
                string startType = kvp.Value == 2 ? "auto" : (kvp.Value == 3 ? "demand" : "disabled");
                SetService(kvp.Key, startType); LogMode($"- Restored {kvp.Key} to {startType}");
            }
            if (!string.IsNullOrEmpty(originalPowerPlanGuid)) { CmdCommand("powercfg", $"-setactive {originalPowerPlanGuid}"); LogMode("- Restored Power Plan."); }
            LogMode("\n✅ PC Restored successfully.");
        }

        private string[] GetJunkPaths() => new string[] { Environment.GetEnvironmentVariable("TEMP"), Environment.GetFolderPath(Environment.SpecialFolder.Windows) + @"\Temp", Environment.GetFolderPath(Environment.SpecialFolder.Windows) + @"\SoftwareDistribution\Download" };
        private void LogJunk(string text) { txtJunkOutput.AppendText(text + "\n"); txtJunkOutput.ScrollToEnd(); }
        
        private void BtnScan_Click(object sender, RoutedEventArgs e) {
            PlayMechanicalSound();
            txtJunkOutput.Clear(); LogJunk("=== SCANNING SYSTEM ===\n"); long totalBytes = 0; int fileCount = 0;
            foreach (string path in GetJunkPaths()) { if (Directory.Exists(path)) { try { string[] files = Directory.GetFiles(path, "*", SearchOption.AllDirectories); foreach (string file in files) { try { totalBytes += new FileInfo(file).Length; fileCount++; } catch { } } } catch { } } }
            LogJunk($"\nFound: {totalBytes / (1024.0 * 1024.0):F2} MB ({fileCount} files).\n");
        }

        private void BtnClean_Click(object sender, RoutedEventArgs e) {
            PlayMechanicalSound();
            txtJunkOutput.Clear(); LogJunk("=== NUKING JUNK ===\n"); long freedBytes = 0; int deletedCount = 0;
            foreach (string path in GetJunkPaths()) { if (Directory.Exists(path)) { try { string[] files = Directory.GetFiles(path, "*", SearchOption.AllDirectories); foreach (string file in files) { try { long size = new FileInfo(file).Length; File.Delete(file); freedBytes += size; deletedCount++; } catch { } } } catch { } } }
            LogJunk($"\nCleaned {deletedCount} files. Freed {freedBytes / (1024.0 * 1024.0):F2} MB!\n");
        }

        private void LoadStartupApps() {
            lvStartup.Items.Clear();
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(regRun, false)) {
                if (key != null) { foreach (string name in key.GetValueNames()) { 
                    string path = key.GetValue(name)?.ToString();
                    lvStartup.Items.Add(new StartupApp { Name = name, Status = "Enabled", Path = path, StatusColor = "#10B981", Icon = GetIconFromPath(path) }); } }
            }
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(regDisabled, false)) {
                if (key != null) { foreach (string name in key.GetValueNames()) { 
                    string path = key.GetValue(name)?.ToString();
                    lvStartup.Items.Add(new StartupApp { Name = name, Status = "Disabled", Path = path, StatusColor = "#E11D48", Icon = GetIconFromPath(path) }); } }
            }
        }

        private void BtnToggleStartup_Click(object sender, RoutedEventArgs e) {
            PlayMechanicalSound();
            if (lvStartup.SelectedItem != null) {
                StartupApp selected = (StartupApp)lvStartup.SelectedItem;
                try {
                    using (RegistryKey keyRun = Registry.CurrentUser.OpenSubKey(regRun, true))
                    using (RegistryKey keyDis = Registry.CurrentUser.OpenSubKey(regDisabled, true)) {
                        if (selected.Status == "Enabled") { keyDis.SetValue(selected.Name, selected.Path); keyRun.DeleteValue(selected.Name, false); }
                        else { keyRun.SetValue(selected.Name, selected.Path); keyDis.DeleteValue(selected.Name, false); }
                        LoadStartupApps(); 
                    }
                } catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); }
            }
        }

        private void LoadPrograms() {
            lvUninstall.Items.Clear();
            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")) {
                if (key != null) {
                    foreach (string subkey_name in key.GetSubKeyNames()) {
                        using (RegistryKey subkey = key.OpenSubKey(subkey_name)) {
                            string displayName = subkey?.GetValue("DisplayName")?.ToString();
                            string uninstallString = subkey?.GetValue("UninstallString")?.ToString();
                            string iconPath = subkey?.GetValue("DisplayIcon")?.ToString();

                            if (!string.IsNullOrEmpty(displayName) && !string.IsNullOrEmpty(uninstallString)) {
                                lvUninstall.Items.Add(new InstalledApp { Name = displayName, Version = subkey?.GetValue("DisplayVersion")?.ToString() ?? "Unknown", UninstallString = uninstallString, Icon = GetIconFromPath(iconPath) });
                            } } } } }
        }

        private void BtnRunUninstall_Click(object sender, RoutedEventArgs e) {
            PlayMechanicalSound();
            if (lvUninstall.SelectedItem != null) {
                InstalledApp selected = (InstalledApp)lvUninstall.SelectedItem;
                try { Process.Start(new ProcessStartInfo("cmd.exe", $"/c {selected.UninstallString}") { UseShellExecute = true }); } catch { }
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e) { Application.Current.Shutdown(); }
    }
}