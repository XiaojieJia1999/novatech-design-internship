using System;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// Windows 原生文件选择对话框（仅 Windows 平台有效）。
/// </summary>
public static class NativeFileDialog
{
    // OPENFILENAME 结构体（CharSet.Auto 在 Windows 上等同于 Unicode）
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private class OpenFileName
    {
        public int    structSize    = 0;
        public IntPtr dlgOwner     = IntPtr.Zero;
        public IntPtr instance     = IntPtr.Zero;
        public string filter       = null;
        public string customFilter = null;
        public int    maxCustFilter = 0;
        public int    filterIndex  = 0;
        public string file         = null;
        public int    maxFile      = 0;
        public string fileTitle    = null;
        public int    maxFileTitle = 0;
        public string initialDir   = null;
        public string title        = null;
        public int    flags        = 0;
        public short  fileOffset   = 0;
        public short  fileExtension = 0;
        public string defExt       = null;
        public IntPtr custData     = IntPtr.Zero;
        public IntPtr hook         = IntPtr.Zero;
        public string templateName = null;
        public IntPtr reservedPtr  = IntPtr.Zero;
        public int    reservedInt  = 0;
        public int    flagsEx      = 0;
    }

    [DllImport("Comdlg32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern bool GetOpenFileName([In, Out] OpenFileName ofn);

    [DllImport("Comdlg32.dll", SetLastError = true, CharSet = CharSet.Auto)]
    private static extern bool GetSaveFileName([In, Out] OpenFileName ofn);

    private const int MaxPathLength = 260;
    private const int MaxFileTitleLength = 64;
    private const int OFN_OVERWRITEPROMPT = 0x00000002;
    private const int OFN_EXPLORER      = 0x00080000;
    private const int OFN_FILEMUSTEXIST = 0x00001000;
    private const int OFN_PATHMUSTEXIST = 0x00000800;
    private const int OFN_NOCHANGEDIR   = 0x00000008; // 防止对话框修改工作目录

    /// <summary>
    /// 弹出 Windows 原生图片文件选择对话框。
    /// 返回所选文件的完整路径，取消则返回 null。
    /// </summary>
    public static string OpenImageFile(string title = "选择图片")
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        var ofn = new OpenFileName();
        ofn.structSize   = Marshal.SizeOf(ofn);
        // 过滤字符串：显示名称\0扩展名\0...以\0结尾
        ofn.filter       = "图片文件\0*.png;*.jpg;*.jpeg;*.bmp\0所有文件\0*.*\0";
        ofn.file         = new string('\0', 260);
        ofn.maxFile      = 260;
        ofn.fileTitle    = new string('\0', 64);
        ofn.maxFileTitle = 64;
        ofn.initialDir   = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
        ofn.title        = title;
        ofn.flags        = OFN_EXPLORER | OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | OFN_NOCHANGEDIR;

        if (GetOpenFileName(ofn))
        {
            // 截断第一个 null 字符之后的内容
            int nullIdx = ofn.file.IndexOf('\0');
            return nullIdx >= 0 ? ofn.file.Substring(0, nullIdx) : ofn.file;
        }
        return null;
#else
        Debug.LogWarning("NativeFileDialog: 仅支持 Windows 平台。");
        return null;
#endif
    }

    /// <summary>
    /// Opens a Windows native PDF save dialog and returns the selected absolute path.
    /// Returns null when the user cancels or the platform is not supported.
    /// </summary>
    public static string SavePdfFile(string defaultFileName = "document.pdf", string title = "保存 PDF")
    {
        return SaveFile(title, "PDF 文件\0*.pdf\0所有文件\0*.*\0", "pdf", defaultFileName, Environment.SpecialFolder.MyDocuments);
    }

    public static string SaveFile(
        string title,
        string filter,
        string defaultExtension,
        string defaultFileName,
        Environment.SpecialFolder initialFolder = Environment.SpecialFolder.MyDocuments)
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        OpenFileName ofn = new OpenFileName();
        string fileName = EnsureDefaultExtension(defaultFileName, defaultExtension);
        if (fileName.Length >= MaxPathLength)
            fileName = fileName.Substring(0, MaxPathLength - 1);

        ofn.structSize = Marshal.SizeOf(ofn);
        ofn.filter = filter;
        ofn.file = fileName + new string('\0', MaxPathLength - fileName.Length);
        ofn.maxFile = MaxPathLength;
        ofn.fileTitle = new string('\0', MaxFileTitleLength);
        ofn.maxFileTitle = MaxFileTitleLength;
        ofn.initialDir = Environment.GetFolderPath(initialFolder);
        ofn.title = title;
        ofn.defExt = string.IsNullOrWhiteSpace(defaultExtension) ? null : defaultExtension.TrimStart('.');
        ofn.flags = OFN_EXPLORER | OFN_PATHMUSTEXIST | OFN_OVERWRITEPROMPT | OFN_NOCHANGEDIR;

        if (GetSaveFileName(ofn))
            return ExtractPath(ofn.file);

        return null;
#else
        Debug.LogWarning("NativeFileDialog: only Windows platforms are supported.");
        return null;
#endif
    }

    private static string ExtractPath(string fileBuffer)
    {
        if (string.IsNullOrEmpty(fileBuffer))
            return null;

        int nullIndex = fileBuffer.IndexOf('\0');
        return nullIndex >= 0 ? fileBuffer.Substring(0, nullIndex) : fileBuffer;
    }

    private static string EnsureDefaultExtension(string fileName, string extension)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            fileName = "document";

        if (string.IsNullOrWhiteSpace(extension))
            return fileName;

        string normalizedExtension = extension.TrimStart('.');
        return fileName.EndsWith("." + normalizedExtension, StringComparison.OrdinalIgnoreCase)
            ? fileName
            : fileName + "." + normalizedExtension;
    }
}
