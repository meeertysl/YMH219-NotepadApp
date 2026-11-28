using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using NotepadApp.Models;

namespace NotepadApp.Services;

/// <summary>
/// Notları JSON dosyasına kaydeder ve dosyadan yükler.
/// Varsayılan konum: %AppData%\NotepadApp\notes.json
/// </summary>
public class NoteRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        // Türkçe karakterler dosyada ü gibi kaçış dizisine dönüşmesin.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string FilePath { get; }

    public NoteRepository(string? filePath = null)
    {
        FilePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "NotepadApp",
            "notes.json");
    }

    /// <summary>
    /// Notları dosyadan yükler. Dosya yoksa boş liste döner.
    /// Dosya bozuksa yedeklenir ve <see cref="NoteStorageException"/> fırlatılır.
    /// </summary>
    public List<Note> Load()
    {
        if (!File.Exists(FilePath))
        {
            return new List<Note>();
        }

        try
        {
            string json = File.ReadAllText(FilePath, Encoding.UTF8);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<Note>();
            }

            var notes = JsonSerializer.Deserialize<List<Note>>(json, JsonOptions);
            return notes?.Where(n => n != null).ToList() ?? new List<Note>();
        }
        catch (JsonException ex)
        {
            string backup = BackupCorruptFile();
            throw new NoteStorageException(
                $"Not dosyası bozuk veya eksik olduğu için okunamadı. Dosya yedeklendi: {backup}", ex);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new NoteStorageException($"Not dosyası okunamadı: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Notları dosyaya yazar. Önce geçici dosyaya yazılır, böylece yazma yarıda
    /// kesilse bile mevcut dosya bozulmaz.
    /// </summary>
    public void Save(IEnumerable<Note> notes)
    {
        string tempPath = FilePath + ".tmp";
        try
        {
            string? directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(notes.ToList(), JsonOptions);
            File.WriteAllText(tempPath, json, Encoding.UTF8);
            File.Move(tempPath, FilePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new NoteStorageException($"Notlar kaydedilemedi: {ex.Message}", ex);
        }
    }

    /// <summary>Bir notu düz metin (.txt) olarak dışa aktarır.</summary>
    public void ExportToText(Note note, string path)
    {
        try
        {
            File.WriteAllText(path, BuildExportText(note), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new NoteStorageException($"Not dışa aktarılamadı: {ex.Message}", ex);
        }
    }

    /// <summary>Dışa aktarılacak metni üretir.</summary>
    public static string BuildExportText(Note note)
    {
        var sb = new StringBuilder();
        sb.AppendLine(note.Title);
        sb.AppendLine(new string('-', Math.Max(note.Title.Length, 3)));
        sb.AppendLine($"Oluşturma : {note.CreatedAt:dd.MM.yyyy HH:mm}");
        sb.AppendLine($"Düzenleme : {note.UpdatedAt:dd.MM.yyyy HH:mm}");
        sb.AppendLine();
        sb.Append(note.Content);
        return sb.ToString();
    }

    private string BackupCorruptFile()
    {
        string backup = $"{FilePath}.bozuk-{DateTime.Now:yyyyMMdd-HHmmss}";
        try
        {
            File.Copy(FilePath, backup, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "(yedek alınamadı)";
        }

        return backup;
    }
}
