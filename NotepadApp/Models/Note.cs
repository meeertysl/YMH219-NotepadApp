using System.Text.Json.Serialization;

namespace NotepadApp.Models;

/// <summary>
/// Tek bir notu temsil eder. JSON olarak serileştirilir.
/// </summary>
public class Note
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    /// <summary>Listede gösterilen metin (serileştirilmez).</summary>
    [JsonIgnore]
    public string DisplayText => $"{Title}  ({UpdatedAt:dd.MM.yyyy HH:mm})";

    /// <summary>Başlık ve içeriği günceller, düzenleme tarihini yeniler.</summary>
    public void Update(string title, string content)
    {
        Title = title;
        Content = content;
        UpdatedAt = DateTime.Now;
    }

    /// <summary>Başlık ya da içerikte (büyük/küçük harf duyarsız) arama yapar.</summary>
    public bool Matches(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        return Title.Contains(query, StringComparison.CurrentCultureIgnoreCase)
            || Content.Contains(query, StringComparison.CurrentCultureIgnoreCase);
    }
}
