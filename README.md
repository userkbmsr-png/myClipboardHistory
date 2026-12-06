# my Clipboard History

A lightweight Windows clipboard history utility written in Visual Basic .NET. It runs in the system tray and can save selected clipboard content as text files with optional timestamps.

## Requirements

- Windows
- .NET Framework 4 or later for running the application
- Visual Studio or the Microsoft .NET Framework 4.x VB compiler for building from source

## Installation

### Option 1: Run the prebuilt executable

1. Download or clone this repository:

   ```cmd
   git clone https://github.com/userkbmsr-png/myClipboardHistory.git
   cd myClipboardHistory
   ```

2. Double-click `MyCH.exe`, or start it from Command Prompt:

   ```cmd
   MyCH.exe
   ```

The application runs in the system tray and only allows one instance at a time.

### Option 2: Build from source

Open Command Prompt in the repository directory and run:

```cmd
build.cmd
```

The script looks for the 64-bit or 32-bit Visual Basic compiler in the Windows .NET Framework 4 installation and creates `MyCH.exe` in the repository directory.

You can also build manually:

```cmd
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\vbc.exe" /nologo /target:winexe /out:MyCH.exe /win32icon:MyCH.ico /optimize+ /debug- /optionstrict+ /optionexplicit+ /optioninfer+ /reference:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Xml.dll MyCH.vb
```

## Usage

1. Start `MyCH.exe`.
2. Select text or another supported clipboard item in another application.
3. Press **Ctrl + Caps Lock** to capture it.
4. The application saves the captured content to the `my Clipboard History` folder on your Desktop.
5. Open the tray menu to:
   - Pause or resume monitoring
   - Change settings
   - Open the HTML journal
   - Exit the application

Left-click the tray icon to open Settings.

## Settings

The Settings window lets you:

- Choose Romanian or English
- Enable or disable notifications
- Insert the date and time in saved text
- Start the application with Windows

Settings are stored in:

```text
%APPDATA%\my Clipboard History\my Clipboard History.ini
```

## Saved files and log

- Saved text files are stored on the Desktop in:

  ```text
  %USERPROFILE%\Desktop\my Clipboard History\
  ```

- The HTML journal is stored in your Documents folder:

  ```text
  %USERPROFILE%\Documents\my Clipboard History Log.htm
  ```

## Troubleshooting

- If Windows prevents the executable from running, unblock it in its file properties or confirm that it is from a trusted source.
- If `build.cmd` reports an error, verify that .NET Framework 4 or later is installed and that `vbc.exe` is available.
- If the hotkey is not available, make sure another instance is not already running and that monitoring is enabled.
- The tray menu is available in the Windows notification area; right-click the icon for application actions.

## License

No license has been specified for this repository.
