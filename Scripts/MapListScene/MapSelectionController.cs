using SimpleFileBrowser;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MapSelectionController : MonoBehaviour
{
    [Header("Встроенная карта по умолчанию")]
    [SerializeField] private TextAsset defaultMapAsset;

    [Header("UI")]
    [SerializeField] private Transform listContainer;
    [SerializeField] private GameObject mapItemPrefab;
    [SerializeField] private Button importButton;
    [SerializeField] private TextMeshProUGUI messageText;

    [Header("Сцены")]
    [Tooltip("Сцена с MapController (редактор). Если вернулись сюда — ставим PendingMapLoad и возвращаемся.")]
    [SerializeField] private string mapEditorSceneName = "GameScene";

    [Tooltip("Сцена запуска игры (из меню). Сюда идём, если предыдущая — не редактор.")]
    [SerializeField] private string nextSceneName = "PlayScene";

    [Header("Навигация")]
    [SerializeField] private SceneLoader sceneLoader;

    private void Start()
    {
        MapStorage.EnsureDefaultMap(defaultMapAsset);
        RefreshList();

        importButton.onClick.AddListener(OnImportClicked);

        FileBrowser.SetFilters(true, new FileBrowser.Filter("Карта JSON", ".json"));
        FileBrowser.SetDefaultFilter(".json");
    }

    private void RefreshList()
    {
        foreach (Transform child in listContainer)
            Destroy(child.gameObject);

        var paths = MapStorage.GetAllMapPaths();

        foreach (var path in paths)
        {
            var go = Instantiate(mapItemPrefab, listContainer);
            var item = go.GetComponent<MapItemUI>();

            string fileName = Path.GetFileNameWithoutExtension(path);
            bool isDefault = MapStorage.IsDefaultMap(path);
            item.Setup(fileName, isDefault,
                onSelect: () => OnSelectMap(path),
                onExport: () => OnExportMap(path),
                onDelete: isDefault ? null : () => OnDeleteMap(path));
        }

        importButton.interactable = MapStorage.CanAddMap();
    }

    private void OnSelectMap(string path)
    {
        PlayerPrefs.SetString("SelectedMapPath", path);
        PlayerPrefs.Save();

        string previous = PlayerPrefs.GetString("PreviousSceneName", "");

        if (previous == mapEditorSceneName)
        {
            // Возврат в редактор → MapController загрузит карту по PendingMapLoad
            PlayerPrefs.SetInt("PendingMapLoad", 1);
            PlayerPrefs.Save();

            if (sceneLoader != null) sceneLoader.LoadPreviousScene();
            else SceneManager.LoadScene(mapEditorSceneName);
        }
        else
        {
            // Запуск игры из меню → флаг не нужен, сразу в игровую сцену
            PlayerPrefs.DeleteKey("PendingMapLoad");
            PlayerPrefs.Save();

            SceneManager.LoadScene(nextSceneName);
        }
    }

    private void OnImportClicked()
    {
        if (!MapStorage.CanAddMap())
        {
            ShowMessage($"Достигнут лимит карт ({MapStorage.MaxMaps}).");
            return;
        }

        FileBrowser.ShowLoadDialog(
            (paths) =>
            {
                if (paths == null || paths.Length == 0) return;

                string selectedPath = paths[0];
                byte[] data = File.ReadAllBytes(selectedPath);

                try
                {
                    Map.LoadFromJsonString(System.Text.Encoding.UTF8.GetString(data));
                }
                catch (System.Exception ex)
                {
                    ShowMessage($"Файл не является корректной картой: {ex.Message}");
                    return;
                }

                string savedPath = MapStorage.SaveImportedMap(
                    Path.GetFileName(selectedPath), data);
                ShowMessage($"Импортировано: {Path.GetFileName(savedPath)}");
                RefreshList();
            },
            () => { },
            FileBrowser.PickMode.Files,
            false, null, null,
            "Выберите файл карты",
            "Импорт");
    }

    private void OnExportMap(string path)
    {
        byte[] data = File.ReadAllBytes(path);
        string fileName = Path.GetFileName(path);

        FileBrowser.ShowSaveDialog(
            (paths) =>
            {
                if (paths == null || paths.Length == 0) return;
                File.WriteAllBytes(paths[0], data);
                ShowMessage($"Экспортировано: {Path.GetFileName(paths[0])}");
            },
            () => { },
            FileBrowser.PickMode.Files,
            false,
            fileName,
            null,
            "Сохранить карту как",
            "Сохранить");
    }

    private void OnDeleteMap(string path)
    {
        if (MapStorage.DeleteMap(path))
        {
            ShowMessage($"Удалено: {Path.GetFileName(path)}");

            string selected = PlayerPrefs.GetString("SelectedMapPath", "");
            if (selected == path)
            {
                PlayerPrefs.DeleteKey("SelectedMapPath");
                PlayerPrefs.Save();
            }

            RefreshList();
        }
    }

    private void ShowMessage(string msg)
    {
        if (messageText != null) messageText.text = msg;
        Debug.Log(msg);
    }
}