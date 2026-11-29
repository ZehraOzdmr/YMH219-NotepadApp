using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace YMH219_NotepadApp;

/// <summary>Yükleme sonucunun türü.</summary>
public enum LoadStatus
{
    Loaded,         // Başarıyla yüklendi
    FileNotFound,   // Dosya yok (ilk çalıştırma)
    Corrupted,      // Dosya bozuk
    Error           // Dosya okunamadı (erişim hatası vb.)
}

/// <summary>Dosyadan yükleme sonucu: notlar, durum ve kullanıcıya gösterilecek mesaj.</summary>
public class LoadResult
{
    public LoadStatus Status { get; init; }
    public List<Not> Notes { get; init; } = new List<Not>();
    public string Message { get; init; } = string.Empty;
}

/// <summary>Notları JSON olarak kaydeder/yükler ve tek bir notu .txt olarak dışa aktarır.</summary>
public static class NoteStorage
{
    // Türkçe karakterler dosyada \u0131 gibi değil, okunur halde yazılsın
    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>Varsayılan kayıt dosyası: %LocalAppData%\YMH219-NotepadApp\notes.json</summary>
    public static string DefaultFilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "YMH219-NotepadApp",
        "notes.json");

    // ---------- Yükleme ----------
    /// <summary>Notları dosyadan yükler. Dosya yoksa veya bozuksa çökmez, durumu LoadResult ile bildirir.</summary>
    public static LoadResult Load(string? filePath = null)
    {
        string path = filePath ?? DefaultFilePath;

        if (!File.Exists(path))
        {
            return new LoadResult
            {
                Status = LoadStatus.FileNotFound,
                Message = "Kayıt dosyası bulunamadı, boş bir not defteriyle başlandı. Not ekledikçe dosya otomatik oluşturulur."
            };
        }

        try
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            List<Not>? notes = JsonSerializer.Deserialize<List<Not>>(json);

            if (notes == null)
            {
                throw new JsonException("Dosya içeriği geçerli bir not listesi değil.");
            }

            return new LoadResult { Status = LoadStatus.Loaded, Notes = notes };
        }
        catch (JsonException ex)
        {
            // Bozuk dosyayı sakla: sonraki otomatik kayıt üzerine yazıp bozuk veriyi kaybettirmesin
            string? backupPath = TryBackupCorruptedFile(path);
            string backupInfo = backupPath != null
                ? $"Bozuk dosya silinmedi, şu adla yedeklendi:\n{backupPath}"
                : "Bozuk dosya yedeklenemedi.";

            return new LoadResult
            {
                Status = LoadStatus.Corrupted,
                Message = $"Not dosyası bozuk olduğu için okunamadı.\n\n{backupInfo}\n\nBoş bir not defteriyle devam ediliyor.\n\nDetay: {ex.Message}"
            };
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new LoadResult
            {
                Status = LoadStatus.Error,
                Message = $"Not dosyası okunamadı: {ex.Message}"
            };
        }
    }

    // ---------- Kaydetme ----------
    /// <summary>Notları JSON olarak kaydeder. Olmazsa false döner ve sebebi errorMessage'a yazar.</summary>
    public static bool TrySave(IEnumerable<Not> notes, out string errorMessage, string? filePath = null)
    {
        string path = filePath ?? DefaultFilePath;
        errorMessage = string.Empty;

        try
        {
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(notes.ToList(), JsonOptions);

            // Önce geçici dosyaya yaz, sonra asıl dosyayla değiştir:
            // yazma sırasında hata olsa bile eski dosya bozulmaz
            string tempPath = path + ".tmp";
            File.WriteAllText(tempPath, json, new UTF8Encoding(false));
            File.Move(tempPath, path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            errorMessage = $"Notlar kaydedilemedi: {ex.Message}";
            return false;
        }
    }

    // ---------- Dışa aktarma ----------
    /// <summary>Tek bir notu düz metin (.txt) dosyası olarak dışa aktarır.</summary>
    public static bool TryExportText(Not note, string filePath, out string errorMessage)
    {
        errorMessage = string.Empty;

        try
        {
            string text =
                $"Başlık: {note.Title}{Environment.NewLine}" +
                $"Oluşturma tarihi: {note.CreatedAt:dd.MM.yyyy HH:mm}{Environment.NewLine}" +
                $"Son düzenleme: {note.ModifiedAt:dd.MM.yyyy HH:mm}{Environment.NewLine}" +
                Environment.NewLine +
                note.Content;

            File.WriteAllText(filePath, text, new UTF8Encoding(true));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException)
        {
            errorMessage = $"Not dışa aktarılamadı: {ex.Message}";
            return false;
        }
    }

    /// <summary>Başlıktan, dosya adında kullanılabilecek güvenli bir ad üretir.</summary>
    public static string GetSafeFileName(string title)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        string safe = string.Concat(title.Trim().Select(c => invalid.Contains(c) ? '_' : c));
        return string.IsNullOrWhiteSpace(safe) ? "not" : safe;
    }

    // ---------- Yardımcılar ----------
    private static string? TryBackupCorruptedFile(string path)
    {
        try
        {
            string directory = Path.GetDirectoryName(path) ?? string.Empty;
            string name = Path.GetFileNameWithoutExtension(path);
            string extension = Path.GetExtension(path);
            string backupPath = Path.Combine(directory, $"{name}.bozuk-{DateTime.Now:yyyyMMdd-HHmmss}{extension}");

            File.Move(path, backupPath);
            return backupPath;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}