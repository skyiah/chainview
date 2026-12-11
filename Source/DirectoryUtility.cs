using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace ChainView;

public static class DirectoryUtility
{
    static readonly DirectoryInfo RootDir;

    static DirectoryUtility()
    {
        RootDir = new DirectoryInfo("dat/");
        if (!RootDir.Exists)
        {
            RootDir.Create();
        }
    }

    public static FileInfo[] GetMediaList(string subdir)
    {
        var dir = RootDir.CreateSubdirectory(subdir);

        return dir.GetFiles();
    }

    public static bool Remove(string subdir, string fileName)
    {
        try
        {
            var path = Path.Combine(RootDir.FullName, subdir, fileName);

            File.Delete(path);

            return true;
        }
        catch
        {
            return false;
        }
    }

    public static string GetMediaDir(string subdir)
    {
        return Path.Combine(RootDir.FullName, subdir);
    }

    public static string GetMediaPath(string orgid, string fileName)
    {
        return Path.Combine(RootDir.FullName, orgid, fileName);
    }


    public static void SetCustomAttribute(string filePath, string attributeName, string attributeValue)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            SetCustomAttributeWindows(filePath, attributeName, attributeValue);
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            SetCustomAttributeLinux(filePath, attributeName, attributeValue);
        }
        else
        {
            throw new NotSupportedException("Unsupported operating system.");
        }
    }

    public static string GetCustomAttribute(string filePath, string attributeName)
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return GetCustomAttributeWindows(filePath, attributeName);
        }
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
        {
            return GetCustomAttributeLinux(filePath, attributeName);
        }
        else
        {
            throw new NotSupportedException("Unsupported operating system.");
        }
    }

    private static void SetCustomAttributeWindows(string filePath, string attributeName, string attributeValue)
    {
        string adsPath = $"{filePath}:{attributeName}";
        using (var fs = new FileStream(adsPath, FileMode.OpenOrCreate, FileAccess.Write))
        using (var writer = new StreamWriter(fs))
        {
            writer.Write(attributeValue);
        }
    }

    private static string GetCustomAttributeWindows(string filePath, string attributeName)
    {
        string adsPath = $"{filePath}:{attributeName}";
        using (var fs = new FileStream(adsPath, FileMode.Open, FileAccess.Read))
        using (var reader = new StreamReader(fs))
        {
            return reader.ReadToEnd();
        }
    }

    private static void SetCustomAttributeLinux(string filePath, string attributeName, string attributeValue)
    {
        byte[] valueBytes = Encoding.UTF8.GetBytes(attributeValue);
        int result = setxattr(filePath, attributeName, valueBytes, valueBytes.Length, 0);
        if (result != 0)
        {
            throw new InvalidOperationException("Failed to set custom attribute.");
        }
    }

    private static string GetCustomAttributeLinux(string filePath, string attributeName)
    {
        byte[] buffer = new byte[1024];
        int result = getxattr(filePath, attributeName, buffer, buffer.Length, 0);
        if (result < 0)
        {
            throw new InvalidOperationException("Failed to get custom attribute.");
        }

        return Encoding.UTF8.GetString(buffer, 0, result);
    }

    // P/Invoke declarations for Linux

    [DllImport("libext4.so", EntryPoint = "ext4_setxattr", CharSet = CharSet.Ansi)]
    public static extern int setxattr(string path, string name, byte[] value, int size, int flags);

    [DllImport("libext4.so", EntryPoint = "ext4_getxattr", CharSet = CharSet.Ansi)]
    public static extern int getxattr(string path, string name, byte[] value, int size, int flags);
}