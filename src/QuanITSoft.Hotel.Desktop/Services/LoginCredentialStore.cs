using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using QuanITSoft.Hotel.Infrastructure.Data;
using Serilog;

namespace QuanITSoft.Hotel.Desktop.Services;

public sealed record SavedLoginCredentials(string Username, string Password);

public sealed class LoginCredentialStore
{
    private const string FileName = "login-state.json";
    private readonly string _filePath;

    public LoginCredentialStore(DatabaseOptions databaseOptions)
    {
        ArgumentNullException.ThrowIfNull(databaseOptions);

        var dataDirectory = Path.GetDirectoryName(databaseOptions.DatabasePath);
        if (string.IsNullOrWhiteSpace(dataDirectory))
        {
            dataDirectory = Path.Combine(AppContext.BaseDirectory, "Data");
        }

        _filePath = Path.Combine(dataDirectory, FileName);
    }

    public SavedLoginCredentials? Load()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return null;
            }

            var json = File.ReadAllText(_filePath, Encoding.UTF8);
            var state = JsonSerializer.Deserialize<PersistedLoginState>(json);

            if (state is null ||
                string.IsNullOrWhiteSpace(state.Username) ||
                string.IsNullOrWhiteSpace(state.ProtectedPassword))
            {
                return null;
            }

            var password = Decrypt(state.ProtectedPassword);
            if (password is null)
            {
                return null;
            }

            return new SavedLoginCredentials(state.Username, password);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Không thể đọc thông tin đăng nhập đã lưu, bỏ qua trạng thái cũ");
            return null;
        }
    }

    public void Save(string username, string password)
    {
        try
        {
            var directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var state = new PersistedLoginState
            {
                Username = username.Trim(),
                ProtectedPassword = Encrypt(password)
            };

            var json = JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_filePath, json, Encoding.UTF8);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Không thể lưu thông tin đăng nhập cục bộ");
        }
    }

    public void Clear()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                File.Delete(_filePath);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Không thể xóa file thông tin đăng nhập đã lưu");
        }
    }

    private static byte[] DeriveLocalKey()
    {
        var entropy = $"{Environment.MachineName}|{Environment.UserName}|QuanITSoft.Hotel.LoginState.v1";
        return SHA256.HashData(Encoding.UTF8.GetBytes(entropy));
    }

    private static string Encrypt(string plainText)
    {
        using var aes = Aes.Create();
        aes.Key = DeriveLocalKey();
        aes.GenerateIV();

        using var encryptor = aes.CreateEncryptor();
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        var combined = new byte[aes.IV.Length + cipherBytes.Length];
        Buffer.BlockCopy(aes.IV, 0, combined, 0, aes.IV.Length);
        Buffer.BlockCopy(cipherBytes, 0, combined, aes.IV.Length, cipherBytes.Length);

        return Convert.ToBase64String(combined);
    }

    private static string? Decrypt(string protectedText)
    {
        try
        {
            var combined = Convert.FromBase64String(protectedText);
            if (combined.Length <= 16)
            {
                return null;
            }

            using var aes = Aes.Create();
            aes.Key = DeriveLocalKey();

            var iv = new byte[16];
            var cipherBytes = new byte[combined.Length - 16];
            Buffer.BlockCopy(combined, 0, iv, 0, 16);
            Buffer.BlockCopy(combined, 16, cipherBytes, 0, cipherBytes.Length);

            aes.IV = iv;

            using var decryptor = aes.CreateDecryptor();
            var plainBytes = decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch
        {
            return null;
        }
    }

    private sealed class PersistedLoginState
    {
        public string Username { get; set; } = string.Empty;
        public string ProtectedPassword { get; set; } = string.Empty;
    }
}
