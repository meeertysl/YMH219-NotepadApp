using NotepadApp.Models;
using NotepadApp.Services;

namespace NotepadApp;

/// <summary>
/// Not defterinin ana penceresi. Arayüz kod ile oluşturulur;
/// veri işlemleri <see cref="NoteRepository"/> sınıfına bırakılır.
/// </summary>
public class MainForm : Form
{
    private readonly NoteRepository _repository = new();
    private List<Note> _notes = new();
    private Note? _current;
    private bool _loadingEditor;      // Editör doldurulurken TextChanged tetiklenmesin
    private bool _suppressSelection;  // Liste yenilenirken seçim olayı tetiklenmesin
    private bool _dirty;              // Editörde kaydedilmemiş değişiklik var mı

    private readonly TextBox _searchBox = new()
    {
        Dock = DockStyle.Fill,
        PlaceholderText = "Ara (başlık veya içerik)..."
    };

    private readonly ListBox _noteList = new()
    {
        Dock = DockStyle.Fill,
        IntegralHeight = false,
        DisplayMember = nameof(Note.DisplayText)
    };

    private readonly TextBox _titleBox = new()
    {
        Dock = DockStyle.Fill,
        Font = new Font("Segoe UI", 12F, FontStyle.Bold),
        PlaceholderText = "Başlık"
    };

    private readonly TextBox _contentBox = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ScrollBars = ScrollBars.Vertical,
        AcceptsTab = true,
        Font = new Font("Segoe UI", 11F)
    };

    private readonly Label _dateLabel = new()
    {
        Dock = DockStyle.Fill,
        AutoSize = false,
        Height = 24,
        TextAlign = ContentAlignment.MiddleLeft,
        ForeColor = SystemColors.GrayText
    };

    private readonly Button _newButton = new() { Text = "Yeni Not", AutoSize = true };
    private readonly Button _saveButton = new() { Text = "Kaydet", AutoSize = true };
    private readonly Button _deleteButton = new() { Text = "Sil", AutoSize = true };
    private readonly Button _exportButton = new() { Text = "TXT Olarak Dışa Aktar", AutoSize = true };

    private readonly ToolStripStatusLabel _statusLabel = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripStatusLabel _countLabel = new();

    public MainForm()
    {
        Text = "Not Defteri";
        ClientSize = new Size(900, 560);
        MinimumSize = new Size(640, 400);
        StartPosition = FormStartPosition.CenterScreen;

        BuildLayout();
        WireEvents();
        Shown += (_, _) => LoadNotes();
    }

    // ---------------------------------------------------------------- Arayüz

    private void BuildLayout()
    {
        // Sol panel: arama kutusu + not listesi
        var leftPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        leftPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        leftPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        leftPanel.Controls.Add(_searchBox, 0, 0);
        leftPanel.Controls.Add(_noteList, 0, 1);

        // Alt butonlar
        var buttonPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
        buttonPanel.Controls.AddRange(new Control[] { _newButton, _saveButton, _deleteButton, _exportButton });

        // Sağ panel: başlık, içerik, tarih bilgisi, butonlar
        var rightPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(6, 0, 0, 0) };
        rightPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rightPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        rightPanel.Controls.Add(_titleBox, 0, 0);
        rightPanel.Controls.Add(_contentBox, 0, 1);
        rightPanel.Controls.Add(_dateLabel, 0, 2);
        rightPanel.Controls.Add(buttonPanel, 0, 3);

        var split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1 };
        // SplitterDistance, kontrol boyutlandıktan sonra ayarlanmalıdır.
        Load += (_, _) => split.SplitterDistance = 260;
        split.Panel1.Padding = new Padding(6);
        split.Panel2.Padding = new Padding(6);
        split.Panel1.Controls.Add(leftPanel);
        split.Panel2.Controls.Add(rightPanel);

        var statusStrip = new StatusStrip();
        statusStrip.Items.Add(_statusLabel);
        statusStrip.Items.Add(_countLabel);

        var menu = new MenuStrip();
        var fileMenu = new ToolStripMenuItem("&Dosya");
        fileMenu.DropDownItems.Add(CreateMenuItem("&Yeni Not", Keys.Control | Keys.N, (_, _) => CreateNote()));
        fileMenu.DropDownItems.Add(CreateMenuItem("&Kaydet", Keys.Control | Keys.S, (_, _) => SaveCurrent()));
        fileMenu.DropDownItems.Add(CreateMenuItem("Dosyadan Yeniden &Yükle", Keys.Control | Keys.R, (_, _) => ReloadFromDisk()));
        fileMenu.DropDownItems.Add(CreateMenuItem("Seçili Notu &Dışa Aktar (.txt)", Keys.Control | Keys.E, (_, _) => ExportCurrent()));
        fileMenu.DropDownItems.Add(new ToolStripSeparator());
        fileMenu.DropDownItems.Add(CreateMenuItem("Ç&ıkış", Keys.Alt | Keys.F4, (_, _) => Close()));
        menu.Items.Add(fileMenu);

        // Eklenme sırası önemli: en son eklenen kontrol en üste yerleşir.
        Controls.Add(split);
        Controls.Add(statusStrip);
        Controls.Add(menu);
        MainMenuStrip = menu;

        SetEditorEnabled(false);
    }

    private static ToolStripMenuItem CreateMenuItem(string text, Keys shortcut, EventHandler onClick)
    {
        return new ToolStripMenuItem(text, null, onClick) { ShortcutKeys = shortcut };
    }

    private void WireEvents()
    {
        _newButton.Click += (_, _) => CreateNote();
        _saveButton.Click += (_, _) => SaveCurrent();
        _deleteButton.Click += (_, _) => DeleteCurrent();
        _exportButton.Click += (_, _) => ExportCurrent();

        _searchBox.TextChanged += (_, _) => RefreshList(_current?.Id);
        _noteList.SelectedIndexChanged += OnSelectionChanged;

        _titleBox.TextChanged += OnEditorChanged;
        _contentBox.TextChanged += OnEditorChanged;

        FormClosing += (_, _) => CommitIfDirty();
    }

    // ------------------------------------------------------- Yükleme / liste

    private void LoadNotes()
    {
        try
        {
            _notes = _repository.Load();
            SetStatus(_notes.Count == 0 ? "Henüz not yok. \"Yeni Not\" ile başlayın." : "Notlar yüklendi.");
        }
        catch (NoteStorageException ex)
        {
            _notes = new List<Note>();
            ShowError(ex.Message);
            SetStatus("Not dosyası yüklenemedi, boş listeyle başlandı.");
        }

        _current = null;
        RefreshList(null);
        LoadEditor();
    }

    private void ReloadFromDisk()
    {
        _dirty = false; // Dosyadaki hâli esas alınır
        LoadNotes();
    }

    /// <summary>Arama filtresine göre listeyi yeniler; verilen notu seçili bırakır.</summary>
    private void RefreshList(Guid? selectId)
    {
        _suppressSelection = true;
        try
        {
            var visible = _notes
                .Where(n => n.Matches(_searchBox.Text))
                .OrderByDescending(n => n.UpdatedAt)
                .ToArray();

            _noteList.BeginUpdate();
            _noteList.Items.Clear();
            _noteList.Items.AddRange(visible);
            if (selectId != null)
            {
                _noteList.SelectedItem = visible.FirstOrDefault(n => n.Id == selectId);
            }
            _noteList.EndUpdate();

            _countLabel.Text = string.IsNullOrWhiteSpace(_searchBox.Text)
                ? $"{_notes.Count} not"
                : $"{visible.Length} / {_notes.Count} not";
        }
        finally
        {
            _suppressSelection = false;
        }
    }

    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        if (_suppressSelection)
        {
            return;
        }

        var next = _noteList.SelectedItem as Note;
        CommitIfDirty();
        _current = next;
        RefreshList(_current?.Id); // Önceki notun başlık/tarih bilgisi listede güncellensin
        LoadEditor();
    }

    // ------------------------------------------------------------- Editör

    private void LoadEditor()
    {
        _loadingEditor = true;
        try
        {
            _titleBox.Text = _current?.Title ?? string.Empty;
            _contentBox.Text = _current?.Content ?? string.Empty;
            _dateLabel.Text = _current == null
                ? string.Empty
                : $"Oluşturma: {_current.CreatedAt:dd.MM.yyyy HH:mm}   |   Son düzenleme: {_current.UpdatedAt:dd.MM.yyyy HH:mm}";
        }
        finally
        {
            _loadingEditor = false;
        }

        _dirty = false;
        SetEditorEnabled(_current != null);
    }

    private void SetEditorEnabled(bool enabled)
    {
        _titleBox.Enabled = enabled;
        _contentBox.Enabled = enabled;
        _saveButton.Enabled = enabled;
        _deleteButton.Enabled = enabled;
        _exportButton.Enabled = enabled;
    }

    private void OnEditorChanged(object? sender, EventArgs e)
    {
        if (_loadingEditor || _current == null)
        {
            return;
        }

        _dirty = true;
        SetStatus("Kaydedilmemiş değişiklik var (Ctrl+S).");
    }

    /// <summary>Editördeki metni seçili nota uygular (listeyi yenilemez).</summary>
    private bool ApplyEditorToCurrent()
    {
        if (_current == null)
        {
            return false;
        }

        string title = _titleBox.Text.Trim();
        if (title.Length == 0)
        {
            title = "Başlıksız not";
        }

        _current.Update(title, _contentBox.Text);
        _dirty = false;
        return true;
    }

    private void CommitIfDirty()
    {
        if (_dirty && ApplyEditorToCurrent())
        {
            TrySave();
        }
    }

    // ----------------------------------------------------------- İşlemler

    private void CreateNote()
    {
        CommitIfDirty();

        var note = new Note { Title = "Yeni not" };
        _notes.Add(note);
        _current = note;

        _searchBox.Text = string.Empty; // Yeni not filtreye takılıp gizlenmesin
        RefreshList(note.Id);
        LoadEditor();
        TrySave();

        _titleBox.Focus();
        _titleBox.SelectAll();
    }

    private void SaveCurrent()
    {
        if (_current == null)
        {
            SetStatus("Kaydedilecek seçili not yok.");
            return;
        }

        ApplyEditorToCurrent();
        RefreshList(_current.Id);
        LoadEditor();
        if (TrySave())
        {
            SetStatus($"Kaydedildi ({DateTime.Now:HH:mm:ss}).");
        }
    }

    private void DeleteCurrent()
    {
        if (_current == null)
        {
            return;
        }

        var answer = MessageBox.Show(
            $"\"{_current.Title}\" notu silinsin mi?",
            "Notu Sil",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);
        if (answer != DialogResult.Yes)
        {
            return;
        }

        _notes.Remove(_current);
        _current = null;
        RefreshList(null);
        LoadEditor();
        if (TrySave())
        {
            SetStatus("Not silindi.");
        }
    }

    private void ExportCurrent()
    {
        if (_current == null)
        {
            SetStatus("Dışa aktarılacak seçili not yok.");
            return;
        }

        ApplyEditorToCurrent();
        TrySave();

        using var dialog = new SaveFileDialog
        {
            Title = "Notu düz metin olarak dışa aktar",
            Filter = "Metin dosyası (*.txt)|*.txt",
            FileName = MakeSafeFileName(_current.Title) + ".txt"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _repository.ExportToText(_current, dialog.FileName);
            SetStatus($"Dışa aktarıldı: {dialog.FileName}");
        }
        catch (NoteStorageException ex)
        {
            ShowError(ex.Message);
        }
    }

    // --------------------------------------------------------------- Yardımcı

    private bool TrySave()
    {
        try
        {
            _repository.Save(_notes);
            return true;
        }
        catch (NoteStorageException ex)
        {
            ShowError(ex.Message);
            SetStatus("Kaydetme başarısız.");
            return false;
        }
    }

    private static string MakeSafeFileName(string title)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            title = title.Replace(c, '_');
        }

        return string.IsNullOrWhiteSpace(title) ? "not" : title.Trim();
    }

    private void SetStatus(string message) => _statusLabel.Text = message;

    private void ShowError(string message) =>
        MessageBox.Show(this, message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
