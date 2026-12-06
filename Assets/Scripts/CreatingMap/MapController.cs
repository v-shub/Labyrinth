using System;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MapController : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private GridGenerator gridGenerator;

    [Header("Палитра")]
    [Tooltip("Единый список вьюх. Используется для восстановления спрайтов при загрузке. " +
             "Тот же ассет должен быть назначен в PaletteItem.")]
    [SerializeField] private FillPalette fillPalette;

    [Header("Clear")]
    [SerializeField] private bool clearByReloadingScene = true;

    [Header("Метаданные (UI)")]
    [SerializeField] private TMP_InputField nameInput;
    [SerializeField] private TMP_InputField descriptionInput;

    [Header("Сообщения")]
    [SerializeField] private MessageView messageView;

    private Map _map;

    public Map Map
    {
        get { EnsureMap(); return _map; }
    }

    void Awake()
    {
        if (gridGenerator == null)
            gridGenerator = FindFirstObjectByType<GridGenerator>();
    }

    void Start()
    {
        // Если пришли из сцены выбора карты с намерением «загрузить» — грузим.
        if (PlayerPrefs.GetInt("PendingMapLoad", 0) == 1)
        {
            PlayerPrefs.DeleteKey("PendingMapLoad");
            PlayerPrefs.Save();
            LoadMap();
        }
    }

    private void EnsureMap()
    {
        if (_map != null) return;
        if (gridGenerator.Cells == null) gridGenerator.Generate();

        int rows = gridGenerator.Cells.GetLength(1);
        int cols = gridGenerator.Cells.GetLength(0);

        _map = new Map(rows, cols);
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
                _map[r, c] = new CellContainer();
    }

    public bool TryPlace(int row, int col, ICellFill fill)
    {
        EnsureMap();
        var container = _map[row, col];
        if (!container.CanAdd(fill))
        {
            Debug.LogWarning($"Нельзя добавить {fill.FillType.Name} в ({row},{col}): конфликт правил.");
            return false;
        }
        container.Add(fill);
        return true;
    }

    public void RemoveFill(Cell cell, ICellFill fill)
    {
        EnsureMap();
        _map[cell.Y, cell.X].Remove(fill);
    }

    public void RefreshAllVisuals()
    {
        if (gridGenerator == null || gridGenerator.Cells == null) return;
        int rows = gridGenerator.Cells.GetLength(1);
        int cols = gridGenerator.Cells.GetLength(0);
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
                gridGenerator.Cells[x, y]?.RefreshVisual();
    }

    // ---------- Сообщения ----------

    private void ShowError(string message)
    {
        Debug.LogError(message);
        if (messageView != null) messageView.ShowError(message);
    }

    private void ShowSuccess(string message)
    {
        Debug.Log(message);
        if (messageView != null) messageView.ShowSuccess(message);
    }

    // ---------- Очистка ----------

    public void ClearMap()
    {
        if (clearByReloadingScene)
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return;
        }
        ClearMapManual();
    }

    private void ClearMapManual()
    {
        try
        {
            EnsureMap();
            if (gridGenerator == null || gridGenerator.Cells == null)
            {
                ShowError("Очистка невозможна: сетка не создана.");
                return;
            }

            int h = gridGenerator.Cells.GetLength(1);
            int w = gridGenerator.Cells.GetLength(0);

            for (int r = 0; r < h; r++)
                for (int c = 0; c < w; c++)
                    _map[r, c] = new CellContainer();

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    gridGenerator.Cells[x, y]?.ClearAll();

            _map.SetMetadata(string.Empty, string.Empty);
            if (nameInput != null) nameInput.text = string.Empty;
            if (descriptionInput != null) descriptionInput.text = string.Empty;

            ShowSuccess("Карта очищена.");
        }
        catch (Exception ex)
        {
            ShowError($"Ошибка очистки: {ex.Message}");
        }
    }

    // ---------- Сохранение ----------

    public void SaveMap()
    {
        try
        {
            EnsureMap();

            var name = nameInput != null ? nameInput.text?.Trim() : null;
            var desc = descriptionInput != null ? descriptionInput.text?.Trim() : null;
            _map.SetMetadata(name, desc);

            // Валидация при сохранении остаётся: защищает от записи некорректного
            // состояния, которое пользователь мог создать в редакторе.
            try { MapValidator.Validate(_map); }
            catch (MapValidationException ex) { ShowError(ex.Message); return; }

            string selectedPath = PlayerPrefs.GetString("SelectedMapPath", "");

            // 1) Перезапись существующей пользовательской карты
            if (!string.IsNullOrEmpty(selectedPath) && File.Exists(selectedPath)
                && !MapStorage.IsDefaultMap(selectedPath))
            {
                MapStorage.OverwriteMap(selectedPath, _map.ToJson());
                ShowSuccess($"Карта сохранена: {Path.GetFileName(selectedPath)}");
                return;
            }

            // 2) Создание новой карты
            if (!MapStorage.CanAddMap())
            {
                ShowError($"Достигнут лимит карт ({MapStorage.MaxMaps}).");
                return;
            }

            string baseName = string.IsNullOrEmpty(name) ? "map" : name;
            string savedPath = MapStorage.SaveMapJson(baseName, _map.ToJson());

            PlayerPrefs.SetString("SelectedMapPath", savedPath);
            PlayerPrefs.Save();

            ShowSuccess($"Создана новая карта: {Path.GetFileName(savedPath)}");
        }
        catch (Exception ex)
        {
            ShowError($"Ошибка сохранения: {ex.Message}");
        }
    }

    // ---------- Загрузка ----------

    public void LoadMap()
    {
        try
        {
            string path = PlayerPrefs.GetString("SelectedMapPath", "");
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                path = Path.Combine(MapStorage.MapsDirectory, MapStorage.DefaultMapName);

            if (!File.Exists(path))
            {
                ShowError($"Файл не найден: {path}");
                return;
            }

            Map loaded;
            try { loaded = Map.LoadFromJson(path); }
            catch (Exception ex) { ShowError($"Ошибка чтения карты: {ex.Message}"); return; }

            if (loaded == null) { ShowError("Не удалось загрузить карту."); return; }

            if (gridGenerator.Cells == null) gridGenerator.Generate();
            int sceneCols = gridGenerator.Cells.GetLength(0);
            int sceneRows = gridGenerator.Cells.GetLength(1);

            if (loaded.Rows != sceneRows || loaded.Cols != sceneCols)
            {
                ShowError($"Размер не совпадает: JSON {loaded.Rows}x{loaded.Cols}, сцена {sceneRows}x{sceneCols}");
                return;
            }

            if (fillPalette == null)
            {
                ShowError("fillPalette не назначена — нельзя восстановить спрайты.");
                return;
            }

            // Валидация убрана: карта уже проверена в MapSelectionController
            // (при импорте и при построении списка). Здесь только применяем.

            try
            {
                for (int y = 0; y < sceneRows; y++)
                    for (int x = 0; x < sceneCols; x++)
                        gridGenerator.Cells[x, y]?.ClearAll();

                _map = loaded;

                for (int y = 0; y < sceneRows; y++)
                {
                    for (int x = 0; x < sceneCols; x++)
                    {
                        var cell = gridGenerator.Cells[x, y];
                        if (cell == null) continue;

                        var container = loaded[y, x];
                        foreach (var fill in container.Fills)
                        {
                            if (fill == null) continue;
                            var sprite = fillPalette.ResolveSprite(fill);
                            if (sprite == null)
                                Debug.LogWarning($"Нет спрайта для {fill.FillType?.Name} в ({y},{x})");
                            cell.AddFill(fill, sprite);
                        }
                    }
                }

                if (nameInput != null) nameInput.text = loaded.Name ?? string.Empty;
                if (descriptionInput != null) descriptionInput.text = loaded.Description ?? string.Empty;

                ShowSuccess($"Карта загружена: {Path.GetFileName(path)}");
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка применения карты: {ex.Message}");
            }
        }
        catch (Exception ex)
        {
            ShowError($"Ошибка загрузки: {ex.Message}");
        }
    }
}