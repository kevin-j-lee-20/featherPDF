# Feather PDF

A lightweight PDF reader and editor built with WPF and .NET 8.

## Features

- **View PDFs**: Open and view PDF documents with zoom and rotation controls
- **Digital Signatures**: Create, place, and manage digital signatures on PDFs
- **Save & Export**: Save modified PDFs with signatures and annotations
- **Print Support**: Print PDF documents directly from the application

## Building from Source

### Prerequisites
- Visual Studio 2022 or later
- .NET 8.0 SDK
- Windows 10/11

### Build Steps

1. Clone or download the repository
2. Open `PdfReader.sln` in Visual Studio
3. Restore NuGet packages
4. Build the solution (F6)

### Creating a Distributable Executable

To create a self-contained single-file executable:

```bash
cd src/PdfReaderApp
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

The executable will be located at:
`src/PdfReaderApp/bin/Release/net8.0-windows/win-x64/publish/PdfReaderApp.exe`

This file can be renamed to `FeatherPDF.exe` and distributed as a standalone application (~170 MB).

## Usage

### Opening a PDF
- **File → Open** (Ctrl+O)
- Select a PDF file from your system

### Viewing Controls
- **View → Rotate Left/Right**: Rotate the document
- **View → Zoom**: Adjust zoom level (75% - 200%)
- **Mouse Wheel**: Scroll through pages or zoom (with Ctrl)

### Digital Signatures
1. **Signature → New Signature**: Create a new signature by drawing
2. **Signature → Place Signature**: Click to place signature on the PDF
3. **Signature → Signature Size**: Adjust signature size before placing
4. **Signature → Clear All Signatures**: Remove all signatures from the document

### Saving
- **File → Save** (Ctrl+S): Save changes to the current file
- **File → Save As** (Ctrl+Shift+S): Save to a new file

### Printing
- **File → Print** (Ctrl+P): Print the current PDF

## Dependencies

- **PdfiumViewer**: PDF rendering engine
- **PdfSharp**: PDF manipulation and editing
- **System.Drawing.Common**: Graphics support

## Known Issues

- Menu alignment fix applied for systems with Korean or RTL locale settings
- Some older PDF formats may have limited support

## License

This is a personal project. Contact the author for licensing information.

## Technical Notes

### Menu Alignment Fix
The application includes a fix for a known WPF bug where `SystemParameters.MenuDropAlignment` causes menus to right-align on systems with certain regional settings. This is handled via reflection in `MainWindow.xaml.cs`.

### Icon
The application icon is located at `icon.ico` in the root directory. To update:
1. Replace `icon.ico` with your new icon file
2. Rebuild the project

## Project Structure

```
pdfreader/
├── src/
│   └── PdfReaderApp/
│       ├── MainWindow.xaml          # Main application window
│       ├── MainWindow.xaml.cs       # Main window logic
│       ├── Models/                  # Data models
│       ├── Services/                # Business logic services
│       └── Views/                   # UI components
├── icon.ico                         # Application icon
└── README.md                        # This file
```
