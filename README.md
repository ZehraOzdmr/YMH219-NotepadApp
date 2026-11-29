# YMH219-NotepadApp# YMH219 Not Defteri

Notları bilgisayarda kalıcı olarak saklayan bir Windows Forms uygulamasıdır. Notlar JSON dosyasına serileştirilir ve uygulama her açıldığında otomatik geri yüklenir. Bu proje "Nesne Tabanlı Programlama (YMH 219)" dersi Not Defteri ek uygulama ödevi için hazırlanmıştır.

## Kullanılan Teknolojiler

- C# ve .NET (Windows Forms)
- Visual Studio
- `System.Text.Json` ile serileştirme (ek NuGet paketi gerekmez)
- `System.IO` ile dosya işlemleri
- Git ve GitHub

## Kurulum ve Çalıştırma

1. Depoyu indirin: Code > Download ZIP ya da `git clone` ile kopyalayın.
2. Klasördeki çözüm dosyasını Visual Studio ile açın.
3. `F5` tuşuna basarak uygulamayı çalıştırın.
4. Notlar, `%LocalAppData%\YMH219-NotepadApp\notes.json` dosyasına kaydedilir. Bu dosya ilk not kaydedildiğinde otomatik oluşturulur.

## Temel Özellikler

- Başlık ve içerikten oluşan not ekleme, listeleme, düzenleme ve silme
- Her notun oluşturma ve son düzenleme tarihinin tutulması
- Notların JSON dosyasına otomatik kaydedilmesi ve uygulama açılırken geri yüklenmesi
- Başlığa veya içeriğe göre arama (büyük/küçük harf fark etmez), sonuçlar son düzenlenene göre sıralanır
- Seçili notu `.txt` dosyası olarak dışa aktarma
- Kaydedilmemiş değişiklik varken not değiştirilirse veya uygulama kapatılırsa onay sorulması
- Silmeden önce onay istenmesi
- Hata yönetimi:
  - Kayıt dosyası yoksa uygulama boş bir defterle başlar.
  - Kayıt dosyası bozuksa dosya `notes.bozuk-tarih.json` adıyla yedeklenir, kullanıcı uyarılır ve uygulama çökmez.
  - Dosya okuma/yazma hataları kullanıcıya mesajla bildirilir.
  - Boş veya 100 karakterden uzun başlık kabul edilmez.

## Sınıf Yapısı

| Sınıf | Görevi |
|-------|--------|
| `Not` | Tek bir notu temsil eder (Id, Title, Content, CreatedAt, ModifiedAt). |
| `NotDefteri` | Not listesini yönetir: ekleme, güncelleme, silme, arama. Değişiklikte `Changed` olayı tetikler. |
| `NoteStorage` | JSON'a kaydetme, yükleme, `.txt` dışa aktarma ve bozuk dosyayı yedekleme işlerini yapar. |
| `Form1` | Windows Forms arayüzü. İş mantığını `NotDefteri` ve `NoteStorage` sınıflarına bırakır. |

## Ekran Görüntüleri

Ana ekran (örnek notlarla):

<img width="891" height="617" alt="Ekran görüntüsü 2026-11-29 082436" src="https://github.com/user-attachments/assets/5b4359ee-7ab4-401d-a7cb-06838b2dd1fc" />


## Bilinen Sınırlamalar ve Geliştirme Notları

- Tüm notlar tek bir JSON dosyasında tutulur, çok fazla not olursa bu yöntem yavaşlayabilir.
- Not içeriği düz metindir, biçimlendirme (kalın, italik vb.) desteklenmez.
- Kategori veya etiket desteği yoktur.
- Bozuk dosya yedeklenir ama otomatik onarılmaz.
- Geliştirme fikri: kategori/etiket, zengin metin (RichTextBox) ve tüm notları tek seferde dışa aktarma.

## Öğrenci Bilgileri

- Ad Soyad: Zehra Özdemir
- Öğrenci No: 250541082
- Ders: Nesne Tabanlı Programlama (YMH 219)
- GitHub: https://github.com/250541082-Zehra
