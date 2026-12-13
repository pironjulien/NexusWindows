# Windows pages map

What NexusWindows does on every useful Windows surface, measured in a disposable Windows Sandbox by the bench's
pages campaign (`bench/README.md`, suite `pages`; catalog `bench/pages.json`, raw results in
`bench/results/`). Per page: opened with `launch` (or by the bench when only a gesture opens it), read with `look`,
and for the pages with a representative setting, changed with `act`, checked by its real effect (the registry value or
file attribute it writes), then put back with `act`. The person's mouse, keyboard and foreground are watched during
the read and the change.

Engine: NexusWindows 3.19.0; Windows 24H2 26100.10253, display language of the host (French).

Verdicts: **background** read (and changed, when tried) with no mouse, keyboard or foreground taken; **brief flash** done
in the background, but the page's own window came in front for a moment while handling it and the engine gave the user's
window back at once; **needs real
input** a step has no background route, so the engine returns the standard hand-off sentence; **intrusive** the
user's input or foreground was touched; **too slow** a call took more than the bench's 300 s; **fails** not read or not
changed; **not available** the page does not exist
in the sandbox (no hardware, no network, Windows edition). **Elevation**: the page's program runs as administrator on a
PC with UAC (its manifest asks for it), so NexusWindows drives it through its elevated helper (NexusFree installed);
the elevated route column is the same page driven by an engine below the page's integrity level.

The **equivalent command** is documentation for the agent, used with its own shell tools when it has them: NexusWindows
itself has no shell, registry or file tool (a rejected idea).

## Summary

| Category | Pages | background | brief flash | needs real input | intrusive | too slow | fails | not available | bench error | Elevation | Setting changed and restored |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Settings (ms-settings:) | 127 | 84 | 0 | 0 | 0 | 0 | 0 | 43 | 0 | 0 | 8/8 |
| Control Panel | 55 | 46 | 0 | 0 | 0 | 0 | 0 | 9 | 0 | 3 | 1/1 |
| MMC consoles | 19 | 18 | 0 | 0 | 0 | 1 | 0 | 0 | 0 | 19 | 0/1 |
| System tools | 36 | 34 | 0 | 0 | 0 | 0 | 1 | 1 | 0 | 22 | 1/2 |
| Explorer and properties dialogs | 9 | 8 | 1 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 2/2 |
| Common dialogs | 6 | 5 | 0 | 0 | 0 | 0 | 0 | 1 | 0 | 0 | 0/0 |
| **All** | **252** | **195** | **1** | **0** | **0** | **1** | **1** | **54** | **0** | **44** | **12/14** |

## Settings (ms-settings:)

| Page | Verdict | Elevation | Setting tried | Elevated route | Equivalent command |
|---|---|---|---|---|---|
| `settings:about` | background | no |  |  | `Get-ComputerInfo; Rename-Computer (admin)` |
| `settings:activation` | background | no |  |  | `slmgr.vbs /dli` |
| `settings:appsfeatures` | background | no |  |  | `winget list / winget uninstall; Get-AppxPackage; Get-Package` |
| `settings:appsforwebsites` | background | no |  |  | none |
| `settings:defaultapps` | background | no |  |  | `No supported per-user API (UserChoice is hash-protected); Dism /Export\|/Import-DefaultAppAssociations (admin, new profiles)` |
| `settings:optionalfeatures` | not available | no |  |  | `Get-WindowsCapability -Online / Add-WindowsCapability (admin)` |
| `settings:maps` | not available | no |  |  | none |
| `settings:startupapps` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run and ...\Explorer\StartupApproved\Run` |
| `settings:videoplayback` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\VideoSettings` |
| `settings:backup` | not available | no |  |  | none |
| `settings:family-group` | not available | no |  |  | none |
| `settings:otherusers` | not available | no |  |  | `Get-LocalUser / New-LocalUser (admin)` |
| `settings:signinoptions` | not available | no |  |  | `Policies only (HKLM\SOFTWARE\Policies\Microsoft\Windows\System)` |
| `settings:sync` | not available | no |  |  | none |
| `settings:workplace` | background | no |  |  | none |
| `settings:yourinfo` | background | no |  |  | none |
| `settings:emailandaccounts` | background | no |  |  | none |
| `settings:dateandtime` | background | no |  |  | `Set-TimeZone -Id ...; w32tm /resync; HKLM\SYSTEM\CurrentControlSet\Services\W32Time\Parameters Type (admin)` |
| `settings:regionformatting` | background | no |  |  | `Set-Culture; HKCU\Control Panel\International` |
| `settings:regionlanguage` | background | no |  |  | `Get-WinUserLanguageList / Set-WinUserLanguageList` |
| `settings:speech` | background | no |  |  | none |
| `settings:keyboard` | background | no |  |  | `Set-WinDefaultInputMethodOverride; Set-WinUserLanguageList` |
| `settings:gaming-gamebar` | not available | no |  |  | `HKCU\Software\Microsoft\GameBar` |
| `settings:gaming-gamemode` | background | no |  |  | `HKCU\Software\Microsoft\GameBar AutoGameModeEnabled` |
| `settings:gaming-captures` | not available | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\GameDVR AppCaptureEnabled` |
| `settings:easeofaccess-display` | background | no |  |  | `HKCU\Control Panel\Accessibility DynamicScrollbars; HKCU\Software\Microsoft\Accessibility TextScaleFactor` |
| `settings:easeofaccess-visualeffects` | background | no | Always show scrollbars: changed, restored |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize EnableTransparency; SystemParametersInfo(SPI_SETCLIENTAREAANIMATION); HKCU\Control Panel\Accessibility DynamicScrollbars, MessageDuration` |
| `settings:easeofaccess-mousepointer` | background | no |  |  | `HKCU\Control Panel\Cursors CursorBaseSize, then SystemParametersInfo(SPI_SETCURSORS)` |
| `settings:easeofaccess-cursor` | background | no |  |  | `HKCU\Control Panel\Desktop CaretWidth; SPI_SETCARETWIDTH` |
| `settings:easeofaccess-magnifier` | background | no |  |  | `magnify.exe; HKCU\Software\Microsoft\ScreenMagnifier` |
| `settings:easeofaccess-colorfilter` | background | no | Color filters: changed, restored |  | `HKCU\Software\Microsoft\ColorFiltering Active, FilterType` |
| `settings:easeofaccess-highcontrast` | background | no |  |  | `SystemParametersInfo(SPI_SETHIGHCONTRAST); a .theme file` |
| `settings:easeofaccess-narrator` | background | no |  |  | `narrator.exe; HKCU\Software\Microsoft\Narrator` |
| `settings:easeofaccess-audio` | background | no |  |  | `HKCU\Software\Microsoft\Multimedia\Audio AccessibilityMonoMixState` |
| `settings:easeofaccess-closedcaptioning` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\ClosedCaptioning` |
| `settings:easeofaccess-speechrecognition` | background | no |  |  | none |
| `settings:easeofaccess-keyboard` | background | no |  |  | `HKCU\Control Panel\Accessibility\StickyKeys Flags (and ToggleKeys, FilterKeys); SPI_SETSTICKYKEYS` |
| `settings:easeofaccess-mouse` | background | no |  |  | `HKCU\Control Panel\Accessibility\MouseKeys Flags; SPI_SETMOUSEKEYS` |
| `settings:easeofaccess-eyecontrol` | background | no |  |  | none |
| `settings:privacy` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo Enabled` |
| `settings:privacy-general` | background | no | Advertising ID: changed, restored |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo Enabled; ...\Explorer\Advanced Start_TrackProgs` |
| `settings:privacy-speech` | background | no |  |  | `HKCU\Software\Microsoft\Speech_OneCore\Settings\OnlineSpeechPrivacy HasAccepted` |
| `settings:privacy-speechtyping` | background | no |  |  | `HKCU\Software\Microsoft\InputPersonalization` |
| `settings:privacy-activityhistory` | not available | no |  |  | `Policy PublishUserActivities (HKLM\SOFTWARE\Policies\Microsoft\Windows\System, admin)` |
| `settings:privacy-location` | not available | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\location Value (Allow/Deny)` |
| `settings:privacy-webcam` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\webcam Value (Allow/Deny)` |
| `settings:privacy-microphone` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone Value (Allow/Deny)` |
| `settings:privacy-notifications` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\userNotificationListener Value (Allow/Deny)` |
| `settings:privacy-accountinfo` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\userAccountInformation Value (Allow/Deny)` |
| `settings:privacy-contacts` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\contacts Value (Allow/Deny)` |
| `settings:privacy-calendar` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\appointments Value (Allow/Deny)` |
| `settings:privacy-callhistory` | not available | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\phoneCallHistory Value (Allow/Deny)` |
| `settings:privacy-email` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\email Value (Allow/Deny)` |
| `settings:privacy-tasks` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\userDataTasks Value (Allow/Deny)` |
| `settings:privacy-messaging` | not available | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\chat Value (Allow/Deny)` |
| `settings:privacy-radios` | not available | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\radios Value (Allow/Deny)` |
| `settings:privacy-customdevices` | not available | no |  |  | none |
| `settings:privacy-feedback` | background | no |  |  | `HKCU\Software\Microsoft\Siuf\Rules NumberOfSIUFInPeriod` |
| `settings:privacy-backgroundapps` | not available | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications GlobalUserDisabled` |
| `settings:privacy-appdiagnostics` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\appDiagnostics Value (Allow/Deny)` |
| `settings:privacy-automaticfiledownloads` | not available | no |  |  | none |
| `settings:privacy-documents` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\documentsLibrary Value (Allow/Deny)` |
| `settings:privacy-pictures` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\picturesLibrary Value (Allow/Deny)` |
| `settings:privacy-videos` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\videosLibrary Value (Allow/Deny)` |
| `settings:privacy-broadfilesystemaccess` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\broadFileSystemAccess Value (Allow/Deny)` |
| `settings:privacy-diagnostics` | not available | no |  |  | `Policy AllowTelemetry (HKLM\SOFTWARE\Policies\Microsoft\Windows\DataCollection, admin)` |
| `settings:search-permissions` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\SearchSettings SafeSearchMode, IsDeviceSearchHistoryEnabled` |
| `settings:cortana-windowssearch` | background | no |  |  | `Indexer COM API (ISearchManager); HKLM\SOFTWARE\Microsoft\Windows Search` |
| `settings:display` | not available | no |  |  | `ChangeDisplaySettingsEx (API); brightness: Get-CimInstance -Namespace root\wmi WmiMonitorBrightnessMethods` |
| `settings:display-advanced` | not available | no |  |  | `ChangeDisplaySettingsEx (API, refresh rate)` |
| `settings:nightlight` | not available | no |  |  | `No supported API (CloudStore binary blob)` |
| `settings:sound` | background | no |  |  | `Get-CimInstance Win32_SoundDevice; default device: Core Audio API (IMMDeviceEnumerator)` |
| `settings:sound-devices` | background | no |  |  | `Get-PnpDevice -Class AudioEndpoint` |
| `settings:apps-volume` | background | no |  |  | `Core Audio API (IAudioSessionManager2, per-app volume)` |
| `settings:notifications` | background | no | Notifications: changed, restored |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\PushNotifications ToastEnabled` |
| `settings:quiethours` | background | no |  |  | none |
| `settings:powersleep` | not available | no |  |  | `powercfg /change monitor-timeout-ac\|standby-timeout-ac <minutes>` |
| `settings:batterysaver` | not available | no |  |  | `powercfg /setdcvalueindex SCHEME_CURRENT SUB_ENERGYSAVER ESBATTTHRESHOLD <percent>` |
| `settings:storagesense` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy 01` |
| `settings:storagepolicies` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\StorageSense\Parameters\StoragePolicy` |
| `settings:multitasking` | background | no |  |  | `HKCU\Control Panel\Desktop WindowArrangementActive; ...\Explorer\Advanced SnapAssist` |
| `settings:project` | not available | no |  |  | `DisplaySwitch.exe /internal\|/clone\|/extend\|/external` |
| `settings:crossdevice` | background | no |  |  | none |
| `settings:clipboard` | background | no | Clipboard history: changed, restored |  | `HKCU\Software\Microsoft\Clipboard EnableClipboardHistory` |
| `settings:remotedesktop` | not available | no |  |  | `HKLM\SYSTEM\CurrentControlSet\Control\Terminal Server fDenyTSConnections (admin)` |
| `settings:deviceencryption` | not available | no |  |  | `manage-bde -status (admin)` |
| `settings:bluetooth` | not available | no |  |  | `Get-PnpDevice -Class Bluetooth; Windows.Devices.Radios (WinRT)` |
| `settings:connecteddevices` | not available | no |  |  | `Get-PnpDevice` |
| `settings:printers` | background | no |  |  | `Get-Printer / Set-Printer / Remove-Printer` |
| `settings:mousetouchpad` | background | no | Scroll inactive windows on hover: changed, restored |  | `HKCU\Control Panel\Mouse SwapMouseButtons, MouseSpeed; SwapMouseButton(), SPI_SETMOUSESPEED; HKCU\Control Panel\Desktop MouseWheelRouting` |
| `settings:devices-touchpad` | not available | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\PrecisionTouchPad` |
| `settings:typing` | background | no | Autocorrect misspelled words: changed, restored |  | `HKCU\Software\Microsoft\TabletTip\1.7 EnableAutocorrection, EnableSpellchecking` |
| `settings:pen` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\Pen` |
| `settings:autoplay` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers DisableAutoplay` |
| `settings:usb` | background | no |  |  | `HKCU\Software\Microsoft\Shell\USB NotifyOnUsbErrors` |
| `settings:mobile-devices` | not available | no |  |  | none |
| `settings:network-status` | background | no |  |  | `Get-NetIPConfiguration; Get-NetConnectionProfile` |
| `settings:network-ethernet` | not available | no |  |  | `Get-NetAdapter; Set-NetIPInterface / Set-DnsClientServerAddress (admin)` |
| `settings:network-wifi` | not available | no |  |  | `netsh wlan show profiles\|interfaces; netsh wlan connect name=...` |
| `settings:network-vpn` | background | no |  |  | `Get-VpnConnection / Add-VpnConnection` |
| `settings:network-mobilehotspot` | not available | no |  |  | `Windows.Networking.NetworkOperators.NetworkOperatorTetheringManager (WinRT)` |
| `settings:network-airplanemode` | not available | no |  |  | `Windows.Devices.Radios (WinRT)` |
| `settings:network-proxy` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\Internet Settings ProxyEnable, ProxyServer; netsh winhttp` |
| `settings:network-dialup` | not available | no |  |  | `rasdial; Get-VpnConnection` |
| `settings:network-advancedsettings` | background | no |  |  | `Get-NetAdapter / Disable-NetAdapter / Enable-NetAdapter (admin)` |
| `settings:datausage` | background | no |  |  | `Get-NetAdapterStatistics` |
| `settings:personalization` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize` |
| `settings:personalization-background` | background | no |  |  | `HKCU\Control Panel\Desktop Wallpaper, then SystemParametersInfo(SPI_SETDESKWALLPAPER)` |
| `settings:personalization-colors` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize AppsUseLightTheme, SystemUsesLightTheme, EnableTransparency; HKCU\Software\Microsoft\Windows\DWM ColorPrevalence` |
| `settings:lockscreen` | background | no |  |  | `Windows.System.UserProfile.LockScreen (WinRT, packaged apps)` |
| `settings:themes` | background | no |  |  | `Start-Process <file>.theme` |
| `settings:fonts` | background | no |  |  | `Copy to %LOCALAPPDATA%\Microsoft\Windows\Fonts + HKCU\Software\Microsoft\Windows NT\CurrentVersion\Fonts` |
| `settings:personalization-start` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced Start_TrackProgs, Start_TrackDocs, Start_Layout` |
| `settings:personalization-start-places` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\Start VisiblePlaces` |
| `settings:taskbar` | background | no | Taskbar alignment (combo box): changed, restored |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced TaskbarAl, ShowTaskViewButton, TaskbarBadges; ...\Search SearchboxTaskbarMode` |
| `settings:windowsupdate` | not available | no |  |  | `UsoClient StartScan (admin); Get-HotFix; PSWindowsUpdate module` |
| `settings:windowsupdate-history` | not available | no |  |  | `Get-HotFix; Get-WinEvent -ProviderName Microsoft-Windows-WindowsUpdateClient` |
| `settings:windowsupdate-options` | not available | no |  |  | `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings (admin)` |
| `settings:windowsupdate-restartoptions` | not available | no |  |  | `HKLM\SOFTWARE\Microsoft\WindowsUpdate\UX\Settings ActiveHoursStart, ActiveHoursEnd (admin)` |
| `settings:windowsupdate-optionalupdates` | not available | no |  |  | `PSWindowsUpdate module (admin)` |
| `settings:delivery-optimization` | not available | no |  |  | `Get-DeliveryOptimizationStatus; Get-DOConfig` |
| `settings:troubleshoot` | background | no |  |  | none |
| `settings:recovery` | not available | no |  |  | `reagentc /info (admin); systemreset.exe` |
| `settings:findmydevice` | background | no |  |  | none |
| `settings:developers` | background | no |  |  | `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock AllowDevelopmentWithoutDevLicense (admin)` |
| `settings:windowsinsider` | not available | no |  |  | none |
| `settings:windowsdefender` | background | no |  |  | `Get-MpComputerStatus; Set-MpPreference (admin)` |

## Control Panel

| Page | Verdict | Elevation | Setting tried | Elevated route | Equivalent command |
|---|---|---|---|---|---|
| `control:AdministrativeTools` | background | no |  |  | `The .msc consoles directly (mmc <name>.msc)` |
| `control:AutoPlay` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers` |
| `control:BackupAndRestore` | background | no |  |  | `wbadmin (admin)` |
| `control:ColorManagement` | background | no |  |  | `Windows Color System API (WcsGetDefaultColorProfile...)` |
| `control:CredentialManager` | background | no |  |  | `cmdkey /list (never the secrets)` |
| `control:DateAndTime` | background | no |  |  | `Set-TimeZone; Set-Date (admin)` |
| `control:DefaultPrograms` | background | no |  |  | `See settings:defaultapps` |
| `control:DeviceManager` | background | yes |  |  | `Get-PnpDevice; pnputil /enum-devices; Disable-PnpDevice (admin)` |
| `control:DevicesAndPrinters` | background | no |  |  | `Get-PnpDevice; Get-Printer` |
| `control:EaseOfAccessCenter` | background | no |  |  | `The SystemParametersInfo accessibility settings (SPI_SET*)` |
| `control:FileExplorerOptions` | not available | ? |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced HideFileExt, Hidden, ShowSuperHidden` |
| `control:FileHistory` | background | no |  |  | none |
| `control:Fonts` | background | no |  |  | `See settings:fonts` |
| `control:IndexingOptions` | background | no |  |  | `Indexer COM API (ISearchManager, ISearchCrawlScopeManager)` |
| `control:InternetOptions` | background | no |  |  | `HKCU\Software\Microsoft\Internet Explorer\Main; ...\Internet Settings` |
| `control:Keyboard` | background | no |  |  | `HKCU\Control Panel\Keyboard KeyboardDelay, KeyboardSpeed; SPI_SETKEYBOARDSPEED` |
| `control:Mouse` | background | no | Swap primary and secondary buttons (Apply): changed, restored |  | `HKCU\Control Panel\Mouse DoubleClickSpeed, SwapMouseButtons; SetDoubleClickTime(), SwapMouseButton()` |
| `control:NetworkAndSharingCenter` | background | no |  |  | `Get-NetConnectionProfile; Set-NetConnectionProfile (admin)` |
| `control:PhoneAndModem` | background | no |  |  | none |
| `control:PowerOptions` | background | no |  |  | `powercfg /list, /setactive <GUID>` |
| `control:ProgramsAndFeatures` | background | no |  |  | `winget list/uninstall; HKLM\|HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall` |
| `control:RecoveryDrive` | not available | ? |  |  | none |
| `control:RegionAndLanguage` | background | no |  |  | `Set-Culture; Set-WinHomeLocation; HKCU\Control Panel\International` |
| `control:RemoteAppAndDesktopConnections` | background | no |  |  | none |
| `control:SecurityAndMaintenance` | not available | ? |  |  | `Get-MpComputerStatus; Get-CimInstance -Namespace root\SecurityCenter2 AntiVirusProduct` |
| `control:Sound` | background | no |  |  | `HKCU\AppEvents\Schemes; Core Audio API` |
| `control:SpeechRecognition` | not available | ? |  |  | none |
| `control:StorageSpaces` | not available | ? |  |  | `Get-StoragePool; New-VirtualDisk (admin)` |
| `control:SyncCenter` | background | no |  |  | none |
| `control:System` | background | no |  |  | `Get-ComputerInfo` |
| `control:TaskbarAndStartMenu` | background | no |  |  | `See settings:taskbar` |
| `control:Troubleshooting` | background | no |  |  | none |
| `control:UserAccounts` | background | no |  |  | `Get-LocalUser; Set-LocalUser (admin)` |
| `control:WindowsDefender` | not available | ? |  |  | `Get-MpComputerStatus` |
| `control:WindowsFirewall` | background | no |  |  | `Get-NetFirewallProfile; Set-NetFirewallProfile (admin)` |
| `control:WindowsMobilityCenter` | not available | ? |  |  | none |
| `control:WorkFolders` | not available | ? |  |  | none |
| `control:home` | background | no |  |  | none |
| `cpl:appwiz` | background | no |  | background | `winget list/uninstall; Uninstall registry keys` |
| `cpl:bthprops` | not available | ? |  |  | `Get-PnpDevice -Class Bluetooth` |
| `cpl:desk` | background | no |  |  | `ChangeDisplaySettingsEx (API)` |
| `cpl:firewall` | background | no |  |  | `Get-NetFirewallProfile; Set-NetFirewallProfile (admin)` |
| `cpl:hdwwiz` | background | yes |  |  | `pnputil /add-driver (admin)` |
| `cpl:inetcpl` | background | no |  |  | `HKCU\Software\Microsoft\Internet Explorer\Main Start Page; ...\Internet Settings` |
| `cpl:intl` | background | no |  |  | `Set-Culture; HKCU\Control Panel\International sShortDate, sTimeFormat` |
| `cpl:joy` | background | no |  |  | `Get-PnpDevice -Class HIDClass` |
| `cpl:main` | background | no |  |  | `HKCU\Control Panel\Mouse; SwapMouseButton(), SetDoubleClickTime()` |
| `cpl:mmsys` | background | no |  |  | `Core Audio API; HKCU\AppEvents\Schemes` |
| `cpl:ncpa` | background | no |  |  | `Get-NetAdapter; Rename-NetAdapter / Disable-NetAdapter (admin)` |
| `cpl:powercfg` | background | no |  |  | `powercfg /list, /setactive` |
| `cpl:sysdm` | background | yes |  |  | `Get-ComputerInfo; Rename-Computer, Add-Computer (admin)` |
| `cpl:tabletpc` | background | no |  |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\Pen` |
| `cpl:telephon` | background | no |  |  | none |
| `cpl:timedate` | background | no |  |  | `Set-TimeZone; Set-Date (admin)` |
| `cpl:wscui` | background | no |  |  | `Get-MpComputerStatus` |

## MMC consoles

| Page | Verdict | Elevation | Setting tried | Elevated route | Equivalent command |
|---|---|---|---|---|---|
| `mmc:azman` | background | yes |  | background | `AzMan COM (AzRoles.AzAuthorizationStore)` |
| `mmc:certlm` | background | yes |  | background | `Get-ChildItem Cert:\LocalMachine; Import-Certificate (admin)` |
| `mmc:certmgr` | background | yes |  | background | `Get-ChildItem Cert:\CurrentUser; Import-Certificate` |
| `mmc:comexp` | background | yes |  | background | `COMAdmin.COMAdminCatalog (COM)` |
| `mmc:compmgmt` | background | yes |  | background | `The cmdlets of its parts (Get-WinEvent, Get-Service, Get-Disk, Get-LocalUser, Get-SmbShare)` |
| `mmc:devmgmt` | background | yes |  | background | `Get-PnpDevice; pnputil; Disable-PnpDevice (admin)` |
| `mmc:diskmgmt` | background | yes |  | background | `Get-Disk, Get-Partition, Get-Volume; New-Partition, Resize-Partition (admin)` |
| `mmc:eventvwr` | background | yes |  | background | `Get-WinEvent -LogName ... -MaxEvents N` |
| `mmc:fsmgmt` | background | yes |  | background | `Get-SmbShare, Get-SmbSession, Get-SmbOpenFile (admin)` |
| `mmc:gpedit` | background | yes |  | background | `Local policy registry (HKLM\|HKCU\SOFTWARE\Policies) or LGPO.exe (admin)` |
| `mmc:lusrmgr` | background | yes |  | background | `Get-LocalUser, Get-LocalGroup, Add-LocalGroupMember (admin)` |
| `mmc:perfmon` | background | yes |  | background | `Get-Counter; logman` |
| `mmc:rsop` | background | yes |  | background | `gpresult /r, /h <file>` |
| `mmc:secpol` | background | yes |  | background | `secedit /export /cfg <file>; secedit /configure (admin)` |
| `mmc:services` | too slow (Read in 85 s (1,658 elements of the Services list in this virtual machine); a change needs several reads and passed the bench's 300 s per call. Agent route meanwhile: Set-Service) | yes | Startup type of a service (properties dialog, Apply): not changed | too slow | `Get-Service; Set-Service -StartupType (admin); sc.exe config` |
| `mmc:taskschd` | background | yes |  | background | `Get-ScheduledTask; Register-ScheduledTask; Disable-ScheduledTask` |
| `mmc:tpm` | background | yes |  | background | `Get-Tpm (admin)` |
| `mmc:wf` | background | yes |  | background | `Get-NetFirewallRule; New-NetFirewallRule (admin)` |
| `mmc:wmimgmt` | background | yes |  | background | `Get-CimInstance; Set-CimInstance` |

## System tools

| Page | Verdict | Elevation | Setting tried | Elevated route | Equivalent command |
|---|---|---|---|---|---|
| `system:taskmgr` | background | yes |  | background | `Get-Process; Stop-Process; Get-Counter` |
| `system:regedit` | fails (Reading and the address bar's text work; the Enter posted to the address bar is not taken in the background (regedit did not navigate), so the value could not be reached. Agent route meanwhile: the equivalent command) | yes | Edit a string value (address bar, Modify dialog): not changed | fails | `Get-ItemProperty / Set-ItemProperty / New-Item; reg.exe query\|add` |
| `system:msconfig` | background | yes |  | background | `bcdedit (admin); Get-CimInstance Win32_StartupCommand` |
| `system:msinfo32` | background | no |  | background | `Get-ComputerInfo; msinfo32 /report <file>` |
| `system:resmon` | background | yes |  | background | `Get-Counter; Get-NetTCPConnection; Get-Process` |
| `system:perfmon-rel` | background | no |  | background | `Get-CimInstance Win32_ReliabilityRecords` |
| `system:dxdiag` | background | no |  | background | `dxdiag /t <file>` |
| `system:cleanmgr` | background | yes |  | background | `cleanmgr /sageset:n then /sagerun:n (admin)` |
| `system:dfrgui` | background | yes |  | background | `Optimize-Volume -DriveLetter C (admin)` |
| `system:charmap` | background | no |  | background | `[char]0x2014 in PowerShell; the clipboard tool` |
| `system:winver` | background | no |  | background | `(Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion').DisplayVersion` |
| `system:netplwiz` | background | yes |  | background | `Get-LocalUser; Winlogon AutoAdminLogon (admin)` |
| `system:sysprop-computername` | background | yes |  | background | `Rename-Computer (admin)` |
| `system:sysprop-advanced` | background | yes |  | background | `HKCU\Control Panel\Desktop UserPreferencesMask; ...\Explorer\VisualEffects VisualFXSetting` |
| `system:sysprop-performance` | background | yes |  | background | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects VisualFXSetting; SPI_SETDRAGFULLWINDOWS` |
| `system:sysprop-protection` | background | yes |  | background | `Enable-ComputerRestore; Checkpoint-Computer (admin)` |
| `system:sysprop-remote` | background | yes |  | background | `HKLM\SYSTEM\CurrentControlSet\Control\Terminal Server fDenyTSConnections (admin)` |
| `system:envvars` | background | no | New user variable (OK): changed, restored | background | `[Environment]::SetEnvironmentVariable(name, value, 'User'); HKCU\Environment` |
| `system:colorcpl` | background | no |  | background | `Windows Color System API` |
| `system:cttune` | background | no |  | background | none |
| `system:iscsicpl` | background | yes |  | background | `Get-IscsiTarget; Connect-IscsiTarget (admin)` |
| `system:odbcad32` | background | yes |  | background | `Get-OdbcDsn; Add-OdbcDsn` |
| `system:sigverif` | background | no |  | background | `Get-AuthenticodeSignature` |
| `system:fsquirt` | background | yes |  | background | none |
| `system:eudcedit` | background | yes |  | background | none |
| `system:credwiz` | background | no |  | background | none |
| `system:rekeywiz` | background | no |  | background | `cipher /r` |
| `system:dpapimig` | background | no |  | background | none |
| `system:printui` | background | yes |  | background | `Get-Printer; Set-Printer; printui /? commands` |
| `system:wfs` | not available | ? |  | not available | none |
| `system:msra` | background | yes |  | background | none |
| `system:mdsched` | background | yes |  | background | `mdsched.exe (restarts the PC)` |
| `system:recoverydrive` | background | yes |  | background | none |
| `system:dccw` | background | yes |  | background | none |
| `system:tabcal` | background | no |  | background | none |
| `system:verifiergui` | background | yes |  | background | `verifier.exe /query (admin)` |

## Explorer and properties dialogs

| Page | Verdict | Elevation | Setting tried | Elevated route | Equivalent command |
|---|---|---|---|---|---|
| `explorer:thispc` | background | no |  |  | `Get-PSDrive -PSProvider FileSystem; Get-Volume` |
| `explorer:folder` | background | no |  |  | `Get-ChildItem; Copy-Item; Move-Item` |
| `explorer:recyclebin` | background | no |  |  | `(New-Object -ComObject Shell.Application).Namespace(10).Items(); Clear-RecycleBin` |
| `explorer:network` | background | no |  |  | `Get-SmbMapping; net view` |
| `explorer:quickaccess` | background | no |  |  | `(New-Object -ComObject Shell.Application).Namespace('shell:::{679f85cb-0220-4080-b29b-5540cc05aab6}').Items()` |
| `explorer:file-properties` | brief flash (the page's window came in front for a moment, the user's window was given back) | no | Read-only attribute (Apply): changed, restored |  | `Get-Item \| Select Attributes, Length, LastWriteTime; Set-ItemProperty -Name IsReadOnly; Get-Acl / Set-Acl` |
| `explorer:folder-properties` | background | no |  |  | `Get-ChildItem -Recurse \| Measure-Object Length -Sum; Get-Acl` |
| `explorer:drive-properties` | background | no |  |  | `Get-Volume; Set-Volume -NewFileSystemLabel (admin)` |
| `explorer:folder-options` | background | no | Show recently used files (Apply): changed, restored |  | `HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced HideFileExt, Hidden` |

## Common dialogs

| Page | Verdict | Elevation | Setting tried | Elevated route | Equivalent command |
|---|---|---|---|---|---|
| `dialog:run` | background | no |  |  | `Start-Process` |
| `dialog:notepad-open` | background | no |  |  | `Its File name field takes a full path (setValue), then Open` |
| `dialog:notepad-saveas` | background | no |  |  | `Its File name field takes a full path (setValue), then Save` |
| `dialog:notepad-font` | background | no |  |  | `HKCU\Software\Microsoft\Notepad lfFaceName, iPointSize (read at Notepad's start)` |
| `dialog:notepad-pagesetup` | not available | ? |  |  | `HKCU\Software\Microsoft\Notepad szHeader, szTrailer, iMarginTop...` |
| `dialog:notepad-savechanges` | background | no |  |  | none |
