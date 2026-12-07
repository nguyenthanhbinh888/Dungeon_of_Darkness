using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace DungeonOfDarkness
{
    public sealed class GameManager : MonoBehaviour
    {
        public enum State { MainMenu, Loading, Playing, Paused, GameOver, Victory }

        public static GameManager Instance { get; private set; }
        public State Current { get; private set; }
        public bool Playing => Current == State.Playing;
        public int Level { get; private set; } = 1;
        public int Gold { get; private set; }
        public int Keys { get; private set; }
        public int Xp { get; private set; }
        public int RequiredXp => Level == 1 ? 60 : 100;
        public int MaxHp => 100 + (Level - 1) * 20;
        public int Damage => 20 + (Level - 1) * 5;
        public int SavedHp { get; private set; } = 100;
        public bool BossDefeated { get; private set; }
        public PlayerController Player { get; private set; }
        public EnemyAI Boss { get; private set; }
        public event Action Changed;
        public event Action<string> Notified;

        private int stage;
        private bool loading, escapeHeld;

        private void Awake()
        {
            if (Instance && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            string scene = gameObject.scene.name;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
            EnterScene(scene);
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            bool pressed = Keyboard.current?.escapeKey.isPressed == true;
            bool pressedNow = pressed && !escapeHeld;
            escapeHeld = pressed;
            if (!pressedNow) return;
            if (Playing) SetState(State.Paused, true);
            else if (Current == State.Paused) Resume();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EnterScene(scene.name);

        private void EnterScene(string scene)
        {
            loading = false;
            Keys = 0;
            BossDefeated = false;
            Player = FindAnyObjectByType<PlayerController>();
            Boss = null;
            stage = scene == "Dungeon01" ? 1 : scene == "Dungeon02" ? 2 : scene == "Dungeon03" ? 3 : 0;
            if (stage != 0)
            {
                foreach (var enemy in FindObjectsByType<EnemyAI>())
                    if (enemy.IsBoss) Boss = enemy;
            }

            SetState(stage > 0 ? State.Playing : State.MainMenu, false);
        }

        public void NewGame()
        {
            if (loading) return;
            Level = 1;
            Xp = Gold = Keys = 0;
            SavedHp = MaxHp;
            Load("Dungeon01");
        }

        public void BackToMenu()
        {
            if (!loading) Load("MainMenu");
        }

        public void Resume()
        {
            if (Current == State.Paused) SetState(State.Playing, false);
        }

        public bool TryOpenDoor()
        {
            if (!Playing || stage == 0) return false;
            if (Keys == 0)
            {
                Notify("Cần chìa khóa để mở cửa.");
                return false;
            }

            if (stage == 3)
            {
                Keys--;
                Changed?.Invoke();
            }
            return true;
        }

        public void LeaveStage()
        {
            if (!Playing || stage is < 1 or > 2 || Keys == 0 || !Player || !Player.Health.Alive) return;
            Keys--;
            SavedHp = Player.Health.Current;
            Load(stage == 1 ? "Dungeon02" : "Dungeon03");
        }

        public bool Collect(ItemPickup.Kind item, int value)
        {
            if (!Playing || !Player || !Player.Health.Alive) return false;
            switch (item)
            {
                case ItemPickup.Kind.Gold: Gold += value; break;
                case ItemPickup.Kind.Key: Keys += value; Notify("Đã nhặt chìa khóa."); break;
                case ItemPickup.Kind.Potion: Player.Health.Heal(value); break;
                case ItemPickup.Kind.Stone:
                    if (!BossDefeated) return false;
                    SetState(State.Victory, false);
                    break;
            }
            Changed?.Invoke();
            return true;
        }

        public void Reward(int xp, bool boss)
        {
            if (!Playing || !Player || !Player.Health.Alive) return;
            BossDefeated |= boss;
            if (Level < 3) Xp += xp;
            while (Level < 3 && Xp >= RequiredXp)
            {
                Xp -= RequiredXp;
                Level++;
                Player.Health.Configure(MaxHp, Player.Health.Current + 20);
                Notify($"Lên cấp {Level}");
            }
            if (Level == 3) Xp = 0;
            Changed?.Invoke();
        }

        public void Lose()
        {
            if (Playing) SetState(State.GameOver, false);
        }

        public void Notify(string message) => Notified?.Invoke(message);

        private void Load(string scene)
        {
            loading = true;
            SetState(State.Loading, false);
            SceneManager.LoadSceneAsync(scene);
        }

        private void SetState(State state, bool freeze)
        {
            Current = state;
            Time.timeScale = freeze ? 0f : 1f;
            Changed?.Invoke();
        }
    }
}
