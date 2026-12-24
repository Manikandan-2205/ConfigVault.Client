using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;

namespace ConfigVault.ClientSdk.Caching;

/// <summary>
/// Encrypts cached settings on disk using Windows DPAPI (CurrentUser scope) and restricts file ACL
/// to the running Windows account. Always cleared immediately on 401/403 responses.
/// </summary>
public sealed class DpapiConfigCache : IConfigCache
{
    private readonly string _path;

    public DpapiConfigCache(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Cache path is required.", nameof(path));
        }

        _path = path;
    }

    public static string GetDefaultPath(string identifier)
    {
        var safeName = string.Concat(identifier.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_'));
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ConfigVault",
            "cache",
            $"{safeName}.cvcache");
    }

    public void Save(IReadOnlyDictionary<string, string> values)
    {
        var dir = Path.GetDirectoryName(_path);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.SerializeToUtf8Bytes(values);
        try
        {
            var protectedBytes = OperatingSystem.IsWindows()
                ? ProtectedData.Protect(json, null, DataProtectionScope.CurrentUser)
                : throw new PlatformNotSupportedException("DPAPI config caching requires Windows.");

            var tempPath = _path + ".tmp";
            File.WriteAllBytes(tempPath, protectedBytes);
            RestrictToCurrentUser(tempPath);
            File.Move(tempPath, _path, overwrite: true);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(json);
        }
    }

    public Dictionary<string, string>? Load(TimeSpan maxAge)
    {
        if (!File.Exists(_path))
        {
            return null;
        }

        var age = DateTime.UtcNow - File.GetLastWriteTimeUtc(_path);
        if (age > maxAge)
        {
            return null;
        }

        var protectedBytes = File.ReadAllBytes(_path);
        var json = OperatingSystem.IsWindows()
            ? ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser)
            : throw new PlatformNotSupportedException("DPAPI config caching requires Windows.");

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(json);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(json);
        }
    }

    public void Clear()
    {
        if (File.Exists(_path))
        {
            File.Delete(_path);
        }
    }

    private static void RestrictToCurrentUser(string filePath)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var identity = WindowsIdentity.GetCurrent();
        if (identity.User is null)
        {
            return;
        }

        var fileInfo = new FileInfo(filePath);
        var security = fileInfo.GetAccessControl();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        foreach (FileSystemAccessRule existing in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
        {
            security.RemoveAccessRule(existing);
        }

        security.AddAccessRule(new FileSystemAccessRule(
            identity.User,
            FileSystemRights.FullControl,
            AccessControlType.Allow));
        fileInfo.SetAccessControl(security);
    }
}
