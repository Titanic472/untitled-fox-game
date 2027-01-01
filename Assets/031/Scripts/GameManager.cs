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
        public MusicPlayer Music { get; private set; }
        public GameState currentGameState { get; private set; } = GameState.MAIN_MENU;
        public const int maxKeysNumber = 3;
        public bool keysCompleted => keysFound >= maxKeysNumber;

        private const int StartingLives = 5;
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
                instance.Music.RestoreMenuMusic();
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
            globalSFXVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(AudioSettingsMenu.EffectsKey, globalSFXVolume));
            Music = GetComponent<MusicPlayer>();
            DontDestroyOnLoad(gameObject);
            ui = GetComponent<UIManager>();
            hud = GetComponent<HUDController>();
        }

        internal static void ResetSession()
        {
            if (instance)
            {
                instance.livesNumber = StartingLives;
                instance.elapsed = 0f;
            }
            PlayerController.ClearReturnPoints();
        }

        private void BeginLevel()
        {
            // Health, elapsed time and the respawn checkpoint belong to the session.
            score = killsNumber = keysFound = 0;
            hud.SetHealth(livesNumber, immediate: true);
            hud.SetTime((int)elapsed);
            InGame();
        }

        private void Update()
        {
            if (AudioSettingsMenu.Active)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) AudioSettingsMenu.Active.Close();
                return;
            }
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
            livesNumber = Mathf.Clamp(livesNumber + lives, 0, FullHealth);
            hud.SetHealth(livesNumber);
        }

        public bool LoseLife()
        {
            if (livesNumber > 1)
            {
                AddLives(-1);
                return true;
            }
            AddLives(-1);
            return false;
        }

        public void AddKeys()
        {
            if (keysCompleted) return;
            keysFound++;
        }

        public void AddPoints(int points) => score += points;

        public void addKill() => killsNumber++;

        public void LevelCompleted()
        {
            if (currentGameState != GameState.GAME) return;
            ui.SetCompletionTime((int)elapsed);
            SetGameState(GameState.LEVEL_COMPLETED);
        }

        internal void BeginDialogue() => SetGameState(GameState.DIALOGUE);
        public void PauseMenu()
        {
            ui.SetPauseTime((int)elapsed);
            SetGameState(GameState.PAUSE_MENU);
        }
        public void InGame() => SetGameState(GameState.GAME);
        public void OnResumeButtonClicked() => InGame();
        public void LoadSceneAt(string destination) => SceneTravel.Load(destination);
        public void GameOver() => SetGameState(GameState.GAME_OVER);

        public void OnRespawnButtonClicked()
        {
            if (currentGameState != GameState.GAME_OVER || SceneTravel.Loading) return;
            livesNumber = StartingLives;
            hud.SetHealth(livesNumber, immediate: true);
            InGame();
        }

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
