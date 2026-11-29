namespace YMH219_NotepadApp;

/// <summary>Tek bir not: başlık, içerik ve tarih bilgileri.</summary>
public class Not
{
    /// <summary>Notu benzersiz tanımlar (liste sıralanıp filtrelense bile doğru notu bulmak için).</summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;

    /// <summary>Notun ilk oluşturulduğu tarih.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>Notun son düzenlendiği tarih.</summary>
    public DateTime ModifiedAt { get; set; } = DateTime.Now;

    /// <summary>JSON dosyasından yüklerken kullanılır.</summary>
    public Not()
    {
    }

    /// <summary>Yeni not oluşturur. Oluşturma ve düzenleme tarihi aynı andır.</summary>
    public Not(string title, string content)
    {
        Title = title;
        Content = content;
        ModifiedAt = CreatedAt;
    }

    /// <summary>Başlığı ve içeriği günceller, düzenleme tarihini şimdiye çeker.</summary>
    public void Update(string title, string content)
    {
        Title = title.Trim();
        Content = content;
        ModifiedAt = DateTime.Now;
    }

    public override string ToString()
    {
        return string.IsNullOrWhiteSpace(Title) ? "(Başlıksız not)" : Title;
    }
}