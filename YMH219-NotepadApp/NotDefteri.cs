namespace YMH219_NotepadApp;

/// <summary>
/// Notların koleksiyonunu (List&lt;Not&gt;) yöneten sınıf: ekleme, düzenleme, silme ve arama.
/// Arayüzden bağımsızdır; bir değişiklik olunca Changed olayıyla haber verir.
/// </summary>
public class NotDefteri
{
    public const int MaxTitleLength = 100;

    private readonly List<Not> _notes = new List<Not>();

    /// <summary>Notlar (dışarıdan sadece okunur, değiştirmek için aşağıdaki metotlar kullanılır).</summary>
    public IReadOnlyList<Not> Notes => _notes;

    public int Count => _notes.Count;

    /// <summary>Bir not eklendi, düzenlendi veya silindi.</summary>
    public event Action? Changed;

    /// <summary>Yeni not ekler. Başlık geçersizse false döner ve sebebi errorMessage'a yazar.</summary>
    public bool TryAdd(string title, string content, out Not? note, out string errorMessage)
    {
        note = null;

        if (!IsValidTitle(title, out errorMessage))
        {
            return false;
        }

        note = new Not(title.Trim(), content);
        _notes.Add(note);
        Changed?.Invoke();
        return true;
    }

    /// <summary>Var olan notu günceller.</summary>
    public bool TryUpdate(Guid id, string title, string content, out string errorMessage)
    {
        if (!IsValidTitle(title, out errorMessage))
        {
            return false;
        }

        Not? note = GetById(id);
        if (note == null)
        {
            errorMessage = "Not bulunamadı (silinmiş olabilir).";
            return false;
        }

        note.Update(title, content);
        Changed?.Invoke();
        return true;
    }

    /// <summary>Notu siler. Not bulunamazsa false döner.</summary>
    public bool Remove(Guid id)
    {
        Not? note = GetById(id);
        if (note == null)
        {
            return false;
        }

        _notes.Remove(note);
        Changed?.Invoke();
        return true;
    }

    public Not? GetById(Guid id)
    {
        return _notes.FirstOrDefault(n => n.Id == id);
    }

    /// <summary>
    /// Başlıkta veya içerikte aranan metni geçen notları döndürür (büyük/küçük harf fark etmez).
    /// Metin boşsa bütün notlar gelir. Sonuç, en son düzenlenen not başta olacak şekilde sıralanır.
    /// </summary>
    public List<Not> Search(string text)
    {
        string query = text.Trim();

        IEnumerable<Not> result = query.Length == 0
            ? _notes
            : _notes.Where(n =>
                n.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase) ||
                n.Content.Contains(query, StringComparison.CurrentCultureIgnoreCase));

        return result.OrderByDescending(n => n.ModifiedAt).ToList();
    }

    /// <summary>
    /// Bütün notları verilen listeyle değiştirir (dosyadan yükleme sonrası kullanılır).
    /// Bozuk veya eksik kayıtları düzeltir. Changed olayını tetiklemez.
    /// </summary>
    public void ReplaceAll(IEnumerable<Not> notes)
    {
        _notes.Clear();

        foreach (Not note in notes)
        {
            if (note == null)
            {
                continue;   // Dosyada boş kayıt varsa atla
            }

            note.Title ??= string.Empty;
            note.Content ??= string.Empty;

            if (note.Id == Guid.Empty)
            {
                note.Id = Guid.NewGuid();
            }

            _notes.Add(note);
        }
    }

    /// <summary>Başlık kuralı: boş olamaz, en fazla 100 karakter.</summary>
    public static bool IsValidTitle(string title, out string errorMessage)
    {
        string trimmed = title.Trim();

        if (trimmed.Length == 0)
        {
            errorMessage = "Başlık boş olamaz.";
            return false;
        }

        if (trimmed.Length > MaxTitleLength)
        {
            errorMessage = $"Başlık en fazla {MaxTitleLength} karakter olabilir.";
            return false;
        }

        errorMessage = string.Empty;
        return true;
    }
}