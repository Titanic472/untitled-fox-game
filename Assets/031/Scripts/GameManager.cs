// Batorski, Budziński
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game031
{
    [DefaultExecutionOrder(-200)]
    [RequireComponent(typeof(UIManager), typeof(HUDController))]
    public sealed class GameManager : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] public float globalSFXVolume = 1f;
        public enum GameState { GAME, PAUSE_MENU, LEVEL_COMPLETED, GAME_OVER, MAIN_MENU, DIALOGUE }
        public static GameManager instance { get; private set; }
        public GameState currentGameState { get; private set; } = GameState.MAIN_MENU;
        public const int maxKeysNumber = 3;
        public bool keysCompleted => keysFound >= maxKeysNumber;

        private const int StartingLives = 3;
        private int livesNumber = StartingLives;
        private int keysFound;
        private int score;
        private int killsNumber;
        private float elapsed;
        private UIManager ui;
        private HUDController hud;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize()
        {
            instance = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Additive) return;
            bool menu = scene.name == "MainMenu";
            if (!menu && !FindFirstObjectByType<PlayerController>() && !FindFirstObjectByType<GameActions>())
                return;

            if (!instance)
            {
                var prefab = Resources.Load<GameObject>("GameSystems");
                if (!prefab)
                {
                    Debug.LogError("Missing Resources/GameSystems.prefab");
                    return;
                }
                Instantiate(prefab).name = "GameSystems";
            }

            if (menu)
            {
                ResetSession();
                instance.SetGameState(GameState.MAIN_MENU);
            }
            else
                instance.BeginLevel();
        }

        private void Awake()
        {
            if (instance && instance != this)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            instance = this;
            DontDestroyOnLoad(gameObject);
            ui = GetComponent<UIManager>();
            hud = GetComponent<HUDController>();
        }

        internal static void ResetSession()
        {
            if (instance) instance.livesNumber = StartingLives;
            PlayerController.ClearReturnPoints();
        }

        private void BeginLevel()
        {
            // Health and the respawn checkpoint belong to the session.
            score = killsNumber = keysFound = 0;
            elapsed = 0f;
            hud.ResetKeys();
            hud.SetScore(score);
            hud.SetKills(killsNumber);
            hud.SetHealth(livesNumber);
            hud.SetTime(0);
            InGame();
        }

        private void Update()
        {
            if (SceneTravel.Loading || currentGameState == GameState.MAIN_MENU) return;
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (currentGameState == GameState.GAME) PauseMenu();
                else if (currentGameState == GameState.PAUSE_MENU) InGame();
            }

            if (currentGameState != GameState.GAME) return;
            int seconds = (int)elapsed;
            elapsed += Time.deltaTime;
            if ((int)elapsed != seconds) hud.SetTime((int)elapsed);
        }

        private void SetGameState(GameState state)
        {
            currentGameState = state;
            RefreshTimeScale();
            ui.Show(state);
        }

        internal void RefreshTimeScale()
        {
            bool running = currentGameState == GameState.GAME || currentGameState == GameState.MAIN_MENU;
            Time.timeScale = running && !SceneTravel.Loading ? 1f : 0f;
        }

        internal int Health => livesNumber;
        internal int FullHealth => StartingLives;

        public void AddLives(int lives)
        {
            livesNumber += lives;
            hud.SetHealth(livesNumber);
        }

        public bool LoseLife()
        {
            if (livesNumber > 1)
            {
                AddLives(-1);
                return true;
            }
            livesNumber = StartingLives;
            hud.SetHealth(livesNumber);
            return false;
        }

        public void AddKeys(Color keyColor)
        {
            if (keysCompleted) return;
            hud.ShowKey(keysFound++, keyColor);
        }

        public void AddPoints(int points)
        {
            score += points;
            hud.SetScore(score);
        }

        public void addKill() => hud.SetKills(++killsNumber);

        public void LevelCompleted()
        {
            if (currentGameState != GameState.GAME) return;
            AddPoints(100 * livesNumber + 40 * killsNumber);
            string scene = SceneManager.GetActiveScene().name;
            string key = scene == "Level 1" ? "HighScoreLevel1" : "HighScore_" + scene;
            int best = Mathf.Max(score, PlayerPrefs.GetInt(key));
            PlayerPrefs.SetInt(key, best);
            ui.SetResult(score, best);
            SetGameState(GameState.LEVEL_COMPLETED);
        }

        internal void BeginDialogue() => SetGameState(GameState.DIALOGUE);
        public void PauseMenu() => SetGameState(GameState.PAUSE_MENU);
        public void InGame() => SetGameState(GameState.GAME);
        public void OnResumeButtonClicked() => InGame();
        public void LoadSceneAt(string destination) => SceneTravel.Load(destination);
        public void GameOver() => OnRestartButtonClicked();

        public void OnRestartButtonClicked()
        {
            SceneTravel.Load(SceneManager.GetActiveScene().name, resetSession: true);
        }

        public void OnReturnToMainMenuButtonClicked()
        {
            SceneTravel.Load("MainMenu");
        }
    }
}
