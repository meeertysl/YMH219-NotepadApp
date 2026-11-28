namespace NotepadApp.Services;

/// <summary>
/// Not dosyasının okunması/yazılması sırasında oluşan hataları kullanıcıya
/// anlaşılır bir mesajla iletmek için kullanılır.
/// </summary>
public class NoteStorageException : Exception
{
    public NoteStorageException(string message) : base(message)
    {
    }

    public NoteStorageException(string message, Exception inner) : base(message, inner)
    {
    }
}
