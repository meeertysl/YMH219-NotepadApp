# YMH219-NotepadApp — Not Defteri

[![Build](https://github.com/meeertysl/YMH219-NotepadApp/actions/workflows/build.yml/badge.svg)](https://github.com/meeertysl/YMH219-NotepadApp/actions/workflows/build.yml)

Notları bilgisayarda kalıcı olarak saklayan bir Windows Forms not defteri uygulaması.
Notlar **JSON** dosyasına serileştirilir, uygulama her açıldığında otomatik yüklenir.
Nesne Tabanlı Programlama (YMH 219) dersi ek uygulama ödevidir.

**Öğrenci:** İsmet Mert Uysal — **No:** 250542017

## Kullanılan Teknolojiler
- C# / .NET 8 (Windows Forms)
- `System.Text.Json` (serileştirme)
- `System.IO` (dosya işlemleri)
- Harici NuGet paketi kullanılmamıştır.

## Kurulum ve Çalıştırma
Gereksinimler: Windows, Visual Studio 2022 (".NET masaüstü geliştirme" iş yükü) veya .NET 8 SDK.

```bash
git clone https://github.com/meeertysl/YMH219-NotepadApp.git
cd YMH219-NotepadApp
dotnet run --project NotepadApp
```

Visual Studio ile: `NotepadApp.sln` dosyasını açın ve **F5** ile çalıştırın.

## Özellikler
- Başlık ve içerikten oluşan not ekleme, listeleme, düzenleme ve silme
- Notlar `Note` sınıfı ve `List<Note>` koleksiyonu ile yönetilir
- Her notun oluşturma ve son düzenleme tarihi tutulur
- JSON olarak kaydetme; uygulama açılırken otomatik yükleme
- Notları başka bir notla geçerken, kapanırken ve işlem yapıldığında otomatik kaydetme
- Seçili notu düz metin (`.txt`) olarak dışa aktarma
- Başlığa veya içeriğe göre arama/filtreleme
- Hata yönetimi: dosya yoksa boş başlar; dosya bozuksa yedeklenir ve kullanıcı uyarılır; yazma/okuma hatalarında uygulama kapanmadan mesaj gösterilir

Kısayollar: `Ctrl+N` yeni not, `Ctrl+S` kaydet, `Ctrl+R` dosyadan yeniden yükle, `Ctrl+E` dışa aktar.

Notlar şu dosyada saklanır: `%AppData%\NotepadApp\notes.json`

## Proje Yapısı
```
NotepadApp/
├── Models/Note.cs                      # Not sınıfı
├── Services/NoteRepository.cs          # JSON kaydet/yükle, .txt dışa aktarma
├── Services/NoteStorageException.cs    # Depolama hataları
├── MainForm.cs                         # Arayüz ve olay yönetimi
└── Program.cs
```

## Ekran Görüntüleri
![Ana ekran](NotepadApp/ekran1.png)
![Not düzenleme](NotepadApp/ekran2.png)

## Bilinen Sınırlamalar / Geliştirme Notları
- Arayüz kod ile oluşturulduğundan Visual Studio tasarımcısında görsel olarak düzenlenemez.
- Kategori/etiket ve zengin metin biçimlendirme eklenmemiştir.
- Kaydedilmemiş değişiklikler için geri alma (undo) yalnızca metin kutusunun kendi `Ctrl+Z` desteğiyle sınırlıdır.
