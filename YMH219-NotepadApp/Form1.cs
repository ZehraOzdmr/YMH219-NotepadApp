namespace YMH219_NotepadApp;

public partial class Form1 : Form
{
    private readonly NotDefteri _defter = new NotDefteri();

    private Guid? _currentId;          // Editörde açık olan notun kimliği (null: yeni not)
    private bool _isDirty;             // Editörde kaydedilmemiş değişiklik var mı?
    private bool _loadingEditor;       // Editör kodla doldurulurken değişiklik sayılmasın
    private bool _changingSelection;   // Liste seçimi kodla değiştirilirken olay çalışmasın

    // Arayüz kontrolleri (BuildUi içinde oluşturulur)
    private TextBox txtSearch = null!;
    private Label lblCount = null!;
    private ListBox lstNotes = null!;
    private Button btnNew = null!;
    private Button btnDelete = null!;
    private TextBox txtTitle = null!;
    private TextBox txtContent = null!;
    private Label lblDates = null!;
    private Button btnSave = null!;
    private Button btnExport = null!;
    private Label lblStatus = null!;

    public Form1()
    {
        InitializeComponent();
        BuildUi();

        LoadNotes();                          // Önce dosyadan geri yükle
        _defter.Changed += OnNotesChanged;    // Bundan sonraki her değişiklikte otomatik kaydet

        txtSearch.TextChanged += txtSearch_TextChanged;
        lstNotes.SelectedIndexChanged += lstNotes_SelectedIndexChanged;
        lstNotes.Format += lstNotes_Format;
        btnNew.Click += btnNew_Click;
        btnDelete.Click += btnDelete_Click;
        btnSave.Click += btnSave_Click;
        btnExport.Click += btnExport_Click;
        txtTitle.TextChanged += EditorTextChanged;
        txtContent.TextChanged += EditorTextChanged;
        FormClosing += Form1_FormClosing;

        RefreshList();
        StartNewNote();
    }

    /// <summary>Bütün kontrolleri oluşturup forma yerleştirir.</summary>
    private void BuildUi()
    {
        Text = "YMH219 Not Defteri";
        ClientSize = new Size(880, 580);
        MinimumSize = new Size(720, 520);
        StartPosition = FormStartPosition.CenterScreen;

        // ----- Sol taraf: arama ve not listesi -----
        txtSearch = new TextBox
        {
            Location = new Point(12, 12),
            Width = 280,
            PlaceholderText = "Ara (başlık veya içerik)"
        };
        lblCount = new Label { AutoSize = true, Location = new Point(12, 44) };
        lstNotes = new ListBox
        {
            Location = new Point(12, 66),
            Size = new Size(280, 408),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left,
            IntegralHeight = false,
            FormattingEnabled = true,
            HorizontalScrollbar = true
        };
        btnNew = new Button
        {
            Text = "Yeni Not",
            Location = new Point(12, 484),
            Size = new Size(136, 32),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };
        btnDelete = new Button
        {
            Text = "Notu Sil",
            Location = new Point(156, 484),
            Size = new Size(136, 32),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        // ----- Sağ taraf: not editörü -----
        Label lblTitle = new Label { Text = "Başlık:", AutoSize = true, Location = new Point(308, 16) };
        txtTitle = new TextBox
        {
            Location = new Point(370, 12),
            Width = 498,
            MaxLength = NotDefteri.MaxTitleLength,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        Label lblContent = new Label { Text = "İçerik:", AutoSize = true, Location = new Point(308, 52) };
        txtContent = new TextBox
        {
            Location = new Point(308, 74),
            Size = new Size(560, 340),
            Multiline = true,
            AcceptsReturn = true,
            ScrollBars = ScrollBars.Vertical,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        lblDates = new Label
        {
            AutoSize = true,
            Location = new Point(308, 428),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };
        btnSave = new Button
        {
            Text = "Notu Ekle",
            Location = new Point(308, 484),
            Size = new Size(140, 32),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };
        btnExport = new Button
        {
            Text = "Dışa Aktar (.txt)",
            Location = new Point(456, 484),
            Size = new Size(180, 32),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left
        };

        // ----- Alt durum satırı -----
        lblStatus = new Label
        {
            AutoSize = false,
            Location = new Point(12, 550),
            Size = new Size(856, 20),
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };

        Controls.AddRange(new Control[]
        {
            txtSearch, lblCount, lstNotes, btnNew, btnDelete,
            lblTitle, txtTitle, lblContent, txtContent, lblDates, btnSave, btnExport,
            lblStatus
        });
    }

    // ---------- Açılışta yükleme ----------
    private void LoadNotes()
    {
        LoadResult result = NoteStorage.Load();
        _defter.ReplaceAll(result.Notes);

        switch (result.Status)
        {
            case LoadStatus.Loaded:
                SetStatus($"{_defter.Count} not dosyadan yüklendi.");
                break;

            case LoadStatus.FileNotFound:
                SetStatus(result.Message);
                break;

            default:   // Bozuk dosya veya okuma hatası: kullanıcıya açıkça söyle, program çökmesin
                SetStatus("Notlar yüklenemedi, boş not defteriyle başlandı.", true);
                MessageBox.Show(result.Message, "Notlar yüklenemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                break;
        }
    }

    // ---------- Düğmeler ----------
    private void btnNew_Click(object? sender, EventArgs e)
    {
        if (!ConfirmDiscardChanges())
        {
            return;
        }

        StartNewNote();
    }

    private void btnSave_Click(object? sender, EventArgs e)
    {
        if (_currentId == null)
        {
            // Yeni not ekle
            if (!_defter.TryAdd(txtTitle.Text, txtContent.Text, out Not? added, out string addError))
            {
                MessageBox.Show(addError, "Not eklenemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTitle.Focus();
                return;
            }

            ShowNote(added!);
        }
        else
        {
            // Var olan notu güncelle
            if (!_defter.TryUpdate(_currentId.Value, txtTitle.Text, txtContent.Text, out string updateError))
            {
                MessageBox.Show(updateError, "Not güncellenemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTitle.Focus();
                return;
            }

            Not? updated = _defter.GetById(_currentId.Value);
            if (updated != null)
            {
                ShowNote(updated);
            }
        }
    }

    private void btnDelete_Click(object? sender, EventArgs e)
    {
        Not? note = _currentId == null ? null : _defter.GetById(_currentId.Value);
        if (note == null)
        {
            return;
        }

        DialogResult answer = MessageBox.Show(
            $"\"{note}\" notu silinsin mi? Bu işlem geri alınamaz.",
            "Notu sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (answer != DialogResult.Yes)
        {
            return;
        }

        _defter.Remove(note.Id);   // Changed olayı listeyi yeniler ve dosyaya kaydeder
        StartNewNote();
    }

    private void btnExport_Click(object? sender, EventArgs e)
    {
        Not? note = _currentId == null ? null : _defter.GetById(_currentId.Value);
        if (note == null)
        {
            MessageBox.Show("Dışa aktarmak için listeden kayıtlı bir not seç.",
                "Not seçilmedi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_isDirty)
        {
            MessageBox.Show("Notta kaydedilmemiş değişiklikler var. Önce \"Notu Güncelle\" ile kaydet, sonra dışa aktar.",
                "Önce kaydet", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using SaveFileDialog dialog = new SaveFileDialog
        {
            Title = "Notu dışa aktar",
            Filter = "Metin dosyası (*.txt)|*.txt",
            FileName = NoteStorage.GetSafeFileName(note.Title) + ".txt"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        if (NoteStorage.TryExportText(note, dialog.FileName, out string error))
        {
            SetStatus("Not dışa aktarıldı: " + dialog.FileName);
        }
        else
        {
            SetStatus("Dışa aktarma hatası!", true);
            MessageBox.Show(error, "Dışa aktarma hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ---------- Arama, liste ve editör olayları ----------
    private void txtSearch_TextChanged(object? sender, EventArgs e)
    {
        RefreshList(_currentId);
    }

    private void lstNotes_Format(object? sender, ListControlConvertEventArgs e)
    {
        if (e.ListItem is Not note)
        {
            e.Value = $"{note}   ({note.ModifiedAt:dd.MM.yy HH:mm})";
        }
    }

    private void lstNotes_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_changingSelection || lstNotes.SelectedItem is not Not selected)
        {
            return;
        }

        if (selected.Id == _currentId)
        {
            return;
        }

        if (!ConfirmDiscardChanges())
        {
            SelectInList(_currentId);   // Vazgeçti: eski seçime geri dön
            return;
        }

        ShowNote(selected);
    }

    private void EditorTextChanged(object? sender, EventArgs e)
    {
        if (_loadingEditor)
        {
            return;
        }

        _isDirty = true;
        UpdateUiState();
    }

    private void Form1_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!ConfirmDiscardChanges())
        {
            e.Cancel = true;   // Kullanıcı vazgeçti, pencere kapanmasın
        }
    }

    /// <summary>NotDefteri'nde bir değişiklik olunca: dosyaya otomatik kaydet ve listeyi yenile.</summary>
    private void OnNotesChanged()
    {
        if (NoteStorage.TrySave(_defter.Notes, out string error))
        {
            SetStatus($"Dosyaya kaydedildi ({DateTime.Now:HH:mm:ss}).");
        }
        else
        {
            SetStatus("Kaydetme hatası!", true);
            MessageBox.Show(error, "Kaydetme hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        RefreshList(_currentId);
    }

    // ---------- Yardımcılar ----------
    /// <summary>Listeyi, arama kutusundaki metne göre yeniden doldurur.</summary>
    private void RefreshList(Guid? selectId = null)
    {
        List<Not> notes = _defter.Search(txtSearch.Text);

        _changingSelection = true;
        lstNotes.BeginUpdate();
        lstNotes.Items.Clear();
        foreach (Not note in notes)
        {
            lstNotes.Items.Add(note);
        }
        lstNotes.EndUpdate();
        _changingSelection = false;

        SelectInList(selectId);

        lblCount.Text = txtSearch.Text.Trim().Length == 0
            ? $"Toplam: {_defter.Count} not"
            : $"Bulunan: {notes.Count} / {_defter.Count} not";
    }

    /// <summary>Verilen kimlikli notu listede seçili yapar (yoksa seçimi kaldırır).</summary>
    private void SelectInList(Guid? id)
    {
        _changingSelection = true;
        lstNotes.ClearSelected();

        if (id != null)
        {
            for (int i = 0; i < lstNotes.Items.Count; i++)
            {
                if (lstNotes.Items[i] is Not note && note.Id == id)
                {
                    lstNotes.SelectedIndex = i;
                    break;
                }
            }
        }

        _changingSelection = false;
    }

    /// <summary>Bir notu editörde gösterir.</summary>
    private void ShowNote(Not note)
    {
        _loadingEditor = true;
        txtTitle.Text = note.Title;
        txtContent.Text = note.Content;
        _loadingEditor = false;

        _currentId = note.Id;
        _isDirty = false;
        SelectInList(note.Id);
        UpdateUiState();
    }

    /// <summary>Editörü boşaltıp yeni not yazmaya hazırlar.</summary>
    private void StartNewNote()
    {
        _loadingEditor = true;
        txtTitle.Clear();
        txtContent.Clear();
        _loadingEditor = false;

        _currentId = null;
        _isDirty = false;
        SelectInList(null);
        UpdateUiState();
        txtTitle.Focus();
    }

    /// <summary>Kaydedilmemiş değişiklik varsa kullanıcıya sorar. Devam edilebilirse true döner.</summary>
    private bool ConfirmDiscardChanges()
    {
        if (!_isDirty)
        {
            return true;
        }

        DialogResult answer = MessageBox.Show(
            "Notta kaydedilmemiş değişiklikler var. Kaydetmeden devam edilsin mi?",
            "Kaydedilmemiş değişiklik", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

        return answer == DialogResult.Yes;
    }

    /// <summary>Düğmeleri ve tarih satırını mevcut duruma göre ayarlar.</summary>
    private void UpdateUiState()
    {
        bool hasSavedNote = _currentId != null;

        btnSave.Text = hasSavedNote ? "Notu Güncelle" : "Notu Ekle";
        btnDelete.Enabled = hasSavedNote;
        btnExport.Enabled = hasSavedNote;

        Not? note = _currentId == null ? null : _defter.GetById(_currentId.Value);
        string text = note == null
            ? "Yeni not (henüz kaydedilmedi)"
            : $"Oluşturma: {note.CreatedAt:dd.MM.yyyy HH:mm}     Son düzenleme: {note.ModifiedAt:dd.MM.yyyy HH:mm}";

        if (_isDirty)
        {
            text += "     • Kaydedilmemiş değişiklik var";
        }

        lblDates.Text = text;
        lblDates.ForeColor = _isDirty ? Color.DarkOrange : SystemColors.ControlText;
    }

    private void SetStatus(string text, bool isError = false)
    {
        lblStatus.Text = text;
        lblStatus.ForeColor = isError ? Color.Firebrick : Color.DimGray;
    }
}