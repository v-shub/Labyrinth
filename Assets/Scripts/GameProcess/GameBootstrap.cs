using System.IO;
using UnityEngine;

public class GameBootstrap : MonoBehaviour
{
    [Header("Резервная карта (если SelectedMapPath не задан)")]
    [SerializeField] private TextAsset mapJson;

    [SerializeField] private DragonChoiceUI dragonChoiceUI;
    [SerializeField] private DragonFightUI dragonFightUI;
    [SerializeField] private HudController hud;

    [Header("End game")]
    [SerializeField] private float endGameDelay = 3f;
    [SerializeField] private SceneLoader sceneLoader;

    public TurnController Turns { get; private set; }
    public GameContext Context { get; private set; }

    public Map Map => Context?.Map;
    public PlayerState Player => Context?.Player;

    private void Awake()
    {
        Map map = LoadSelectedMap();

        GameLaunchArgs.Consume(out int pNum, out int sRow, out int sCol);
        var player = new PlayerState(pNum, sRow, sCol);

        Context = new GameContext(map, player);
        Context.Logger = Debug.Log;

        Turns = new TurnController(map, Context);

        Context.DragonChoiceHandler = req =>
            dragonChoiceUI.Show(req, giveKey => Context.OnDragonChoice(req.Row, req.Col, giveKey));

        Context.DragonFightHandler = req =>
            dragonFightUI.Show(req, fight => Context.OnDragonFight(req.Row, req.Col, fight));

        System.Action renderAndHistory = () =>
        {
            hud.ShowTurnMessages(Context.Messages);

            var currentCell = Map[Player.Row, Player.Col];
            var animator = FindFirstObjectByType<TurnAnimator>();
            if (animator != null)
                animator.ForceRedraw(currentCell, Context);

            if (Context.Messages.Count > 0)
                hud.AppendHistory(string.Join(" ", Context.Messages));
        };

        Context.OnTurnCompleted = renderAndHistory;
        Context.OnDragonResolved = renderAndHistory;

        Context.OnWin = () =>
        {
            Context.AddMessage("Вы победили!");
            StartCoroutine(ExitAfterDelay());
        };

        Context.OnLose = () => StartCoroutine(ExitAfterDelay());

        Turns.StartGame();
    }

    private Map LoadSelectedMap()
    {
        // 1) Пытаемся взять выбранную карту
        string path = PlayerPrefs.GetString("SelectedMapPath", "");
        if (!string.IsNullOrEmpty(path) && File.Exists(path))
        {
            try { return Map.LoadFromJson(path); }
            catch (System.Exception ex)
            {
                Debug.LogError($"Ошибка чтения выбранной карты: {ex.Message}. Используем резервную.");
            }
        }

        // 2) Fallback: карта по умолчанию
        string defaultPath = Path.Combine(MapStorage.MapsDirectory, MapStorage.DefaultMapName);
        if (File.Exists(defaultPath))
        {
            try { return Map.LoadFromJson(defaultPath); }
            catch (System.Exception ex)
            {
                Debug.LogError($"Ошибка чтения карты по умолчанию: {ex.Message}. Используем TextAsset.");
            }
        }

        // 3) Крайний fallback: TextAsset из инспектора
        if (mapJson != null)
            return Map.LoadFromJsonString(mapJson.text);

        throw new System.InvalidOperationException(
            "Не удалось загрузить ни одну карту: нет SelectedMapPath, нет _default_map.json, не назначен mapJson.");
    }

    private System.Collections.IEnumerator ExitAfterDelay()
    {
        yield return new WaitForSeconds(endGameDelay);

        if (sceneLoader != null) sceneLoader.LoadScene();
        else UnityEngine.SceneManagement.SceneManager.LoadScene(0);
    }
}