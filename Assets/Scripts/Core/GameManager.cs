using System;
using UnityEngine;

namespace CatchUp
{
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        public GameState State { get; private set; } = GameState.MainMenu;
        public GameSessionData Session { get; private set; }
        public bool IsPaused { get; private set; }
        public string EndingId { get; private set; }

        public event Action<GameState> StateChanged;
        public event Action<bool> PauseChanged;
        public event Action<GameSessionData> ClassroomReady;

        private float resumeTimeScale = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance == null)
                new GameObject(nameof(GameManager)).AddComponent<GameManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (Instance != this)
                return;

            if (IsPaused)
                Time.timeScale = resumeTimeScale;

            Instance = null;
        }

        public void StartNewGame()
        {
            SetPaused(false);
            var notice = GuaranteedEvent.All[UnityEngine.Random.Range(0, GuaranteedEvent.All.Count)];
            Session = new GameSessionData((Weather)UnityEngine.Random.Range(0, 3), notice.EventId);
            EndingId = null;
            ChangeState(GameState.DailyBriefing);
        }

        public void ReturnToMainMenu()
        {
            SetPaused(false);
            Session = null;
            EndingId = null;
            ChangeState(GameState.MainMenu);
        }

        public bool BeginScavenging()
        {
            if (State != GameState.DailyBriefing || IsPaused)
                return false;

            ChangeState(GameState.Scavenging);
            return true;
        }

        public bool Depart(bool early)
        {
            if (State != GameState.Scavenging || IsPaused || !Session.TryDepart(early))
                return false;

            ChangeState(GameState.Transit);
            return true;
        }

        public bool CompleteTransit()
        {
            if (State != GameState.Transit || IsPaused)
                return false;

            GameSessionData handoff = Session;
            ChangeState(GameState.Classroom);
            if (State == GameState.Classroom && ReferenceEquals(Session, handoff))
                ClassroomReady?.Invoke(handoff);

            return true;
        }

        public bool CompleteClassroom(bool cleared)
        {
            if (State != GameState.Classroom || IsPaused)
                return false;

            EndingId = Session.GetEndingId(cleared);
            if (EndingId == null)
                return false;

            ChangeState(GameState.Ending);
            return true;
        }

        public bool SetPaused(bool paused)
        {
            if (IsPaused == paused)
                return false;
            if (paused && State != GameState.Scavenging && State != GameState.Classroom)
                return false;

            if (paused)
                resumeTimeScale = Time.timeScale;

            IsPaused = paused;
            Time.timeScale = paused ? 0f : resumeTimeScale;
            PauseChanged?.Invoke(paused);
            return true;
        }

        private void ChangeState(GameState state)
        {
            State = state;
            StateChanged?.Invoke(state);
        }
    }
}
