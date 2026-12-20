using PanicKitchen.Data;
using PanicKitchen.Feel;
using PanicKitchen.Item;
using PanicKitchen.Network.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Gameplay.UI
{
    /// <summary>
    /// Đồng hồ đếm ngược của level, đồng bộ theo server time.
    ///
    /// Cơ chế giống PotNetworkAdapter/PotCookLogic:
    /// server chỉ phát đi một mốc neo (StartTime, TotalTime) còn mỗi máy tự nội suy
    /// dựa trên NetworkManager.ServerTime.Time, nên không cần gửi dữ liệu mỗi frame.
    ///
    /// Vòng đời:
    ///  - Bắt đầu khi Countdown của LevelIntro chạy xong (OnStartLevelTimer do LevelIntroUIController bắn ra).
    ///  - Tạm dừng khi game pause, chạy tiếp khi resume (dồn tiến độ đã trôi qua như PotNetworkAdapter.Server_StopCooking).
    ///  - Hết giờ thì Raise OnLevelTimeOut.
    /// </summary>
    public class LevelTimerUIController : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private LevelSO _levelData;
        [Tooltip("Bắn ra khi countdown của LevelIntro chạy xong. Đồng hồ chỉ bắt đầu đếm từ lúc này.")]
        [SerializeField] private LevelTimerEvent _onStartLevelTimer;
        [SerializeField] private GamePauseEvent _gamePauseEvent;
        [SerializeField] private GamePauseEvent _gameResumeEvent;
        [Tooltip("Event bắn ra khi đồng hồ về 0. Phần xử lý kết thúc level sẽ được gắn sau.")]
        [SerializeField] private LevelTimerEvent _onLevelTimeOut;

        [Header("References")]
        [SerializeField] private LevelTimerUIView _view;

        [Header("Settings")]
        [Tooltip("Bỏ qua khoảng trễ giữa lúc nhận event và lúc đồng hồ thực sự chạy (thời gian cho hiệu ứng chuyển cảnh).")]
        [SerializeField] private float _startDelay = 0f;

        /// <summary>Mốc server time mà đồng hồ bắt đầu chạy (đã cộng _startDelay).</summary>
        private double _startTime;
        /// <summary>Tổng thời gian của level, lấy từ LevelSO.</summary>
        private double _totalTime;
        /// <summary>Thời gian đã trôi qua được dồn lại qua các lần pause.</summary>
        private double _accumulatedTime;
        private bool _isRunning;
        private bool _hasTimedOut;
        /// <summary>True khi OnStartLevelTimer đã bắn ra ở lượt chơi hiện tại.</summary>
        private bool _isArmed;

        private static LevelTimerUIController _instance;
        private static bool _tutorialHold;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            _tutorialHold = false;
        }

        /// <summary>
        /// Tutorial: giữ đồng hồ đứng yên (true) hoặc cho chạy (false). Đặt true từ đầu thì đồng hồ không khởi động
        /// khi countdown của intro kết thúc; đặt false thì chạy từ thời gian đầy.
        /// </summary>
        public static void SetTutorialHold(bool hold)
        {
            _tutorialHold = hold;
            if (_instance != null) _instance.ApplyTutorialHold();
        }

        private void ApplyTutorialHold()
        {
            if (_tutorialHold)
            {
                if (!_isRunning) return;
                _accumulatedTime += GetElapsedSinceStart();
                _isRunning = false;
                _view.StopAllEffects();
            }
            else if (_isArmed && !_isRunning && !_hasTimedOut && _totalTime > 0.0)
            {
                _isRunning = true;
                _startTime = GetServerTime();
            }
        }

        private void OnEnable()
        {
            _instance = this;
            _onStartLevelTimer.Register(HandleStartLevelTimer);
            _gamePauseEvent.Register(HandleGamePause);
            _gameResumeEvent.Register(HandleGameResume);
        }

        private void OnDisable()
        {
            if (_instance == this) _instance = null;
            _onStartLevelTimer.Unregister(HandleStartLevelTimer);
            _gamePauseEvent.Unregister(HandleGamePause);
            _gameResumeEvent.Unregister(HandleGameResume);
        }

        // Đồng hồ chỉ được arm sau countdown, nên ngay khi vào scene phải tự đặt HUD về thời gian đầy của level
        // (không thì hiện giá trị mặc định lưu trong scene: 09:00 / 50%).
        private void Start()
        {
            var level = GameplayLevelSelection.Resolve(_levelData);
            if (level != null && level.levelDuration > 0f) _view.Initialize(level.levelDuration);
        }

        private void HandleStartLevelTimer()
        {
            InitializeTimer();

            // Level không cấu hình thời gian thì không chạy đồng hồ, tránh bắn timeout ngay frame đầu.
            if (_totalTime <= 0.0)
            {
                Debug.LogWarning($"{nameof(LevelTimerUIController)}: levelDuration <= 0, đồng hồ không được chạy.");
                return;
            }

            _isArmed = true;
            if (_tutorialHold) return; // tutorial đang học: chờ SetTutorialHold(false) mới đếm
            StartTimer();
        }

        private void InitializeTimer()
        {
            // Mọi máy đọc cùng một LevelSO nên chỉ cần server time làm mốc chung.
            var level = GameplayLevelSelection.Resolve(_levelData); // level người chơi đã chọn (giống OrderManager)
            _totalTime = level != null ? level.levelDuration : 0f;
            _accumulatedTime = 0.0;
            _hasTimedOut = false;
            _isArmed = false;
            _isRunning = false;

            _view.Initialize((float)_totalTime);
        }

        private void StartTimer()
        {
            _isRunning = true;
            _startTime = GetServerTime() + _startDelay;
        }

        private void HandleGamePause()
        {
            if (!_isRunning) return;

            // Dồn phần thời gian đã trôi qua trước khi pause, giống cách PotNetworkAdapter.Server_StopCooking làm.
            _accumulatedTime += GetElapsedSinceStart();
            _isRunning = false;

            // Đồng hồ đứng yên thì tắt luôn nhịp tim/nhảy số để UI không còn "động" trong lúc pause.
            _view.StopAllEffects();
        }

        private void HandleGameResume()
        {
            // Chỉ chạy tiếp khi đồng hồ đã thực sự được arm bởi OnStartLevelTimer.
            // Nếu không có cờ này, event resume dùng để kết thúc countdown sẽ vô tình khởi động đồng hồ.
            if (!_isArmed || _isRunning || _hasTimedOut || _totalTime <= 0.0 || _tutorialHold) return;

            _isRunning = true;
            _startTime = GetServerTime();
        }

        private void Update()
        {
            if (!_isRunning) return;

            double elapsed = _accumulatedTime + GetElapsedSinceStart();
            double timeRemaining = _totalTime - elapsed;

            if (timeRemaining <= 0.0)
            {
                timeRemaining = 0.0;
                _isRunning = false;
                _hasTimedOut = true;

                _view.UpdateTimerUI(0f, 0f);
                _view.PlayTimeUp();

                GameFeelEvents.Raise(FeelEvent.TimeUp, Vector3.zero);
                _onLevelTimeOut.Raise();
                return;
            }

            float progress = _totalTime > 0.0 ? (float)(timeRemaining / _totalTime) : 0f;
            _view.UpdateTimerUI(progress, (float)timeRemaining);
        }

        /// <summary>Cheat/debug: tua nhanh đồng hồ (cộng vào thời gian đã trôi). Chỉ có tác dụng khi đồng hồ đang chạy.</summary>
        public void Cheat_SkipTime(float seconds)
        {
            if (_isRunning) _accumulatedTime += seconds;
        }

        private double GetElapsedSinceStart()
        {
            // Trừ startDelay vì đồng hồ chưa thực sự bắt đầu trong khoảng đó.
            return Mathf.Max(0f, (float)(GetServerTime() - _startTime));
        }

        private double GetServerTime()
        {
            // Fallback về Time.time khi chạy ngoài context networked (ví dụ test trong Editor).
            NetworkManager networkManager = NetworkManager.Singleton;
            return networkManager != null ? networkManager.ServerTime.Time : Time.time;
        }
    }
}
