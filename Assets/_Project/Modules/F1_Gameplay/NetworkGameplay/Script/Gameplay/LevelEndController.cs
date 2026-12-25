using Unity.Netcode;
using UnityEngine;

namespace PanicKitchen.Network.Gameplay
{
    /// <summary>
    /// Network orchestrator cho cuối level: nghe event OnLevelTimeOut (local, mỗi máy đều bắn
    /// khi đồng hồ về 0) → chỉ server build kết quả + broadcast; mọi máy pause gameplay
    /// trước khi panel tổng kết hiện.
    /// </summary>
    public class LevelEndController : NetworkBehaviour
    {
        /// <summary>True từ lúc hết giờ tới khi rời scene — chặn mọi lệnh resume (nút Setting, v.v.).</summary>
        public static bool HasLevelEnded { get; private set; }

        /// <summary>Tăng mỗi lần một lượt chơi (scene gameplay) bắt đầu — định danh lượt để báo kết quả đúng một lần.</summary>
        public static int RunId { get; private set; }

        [SerializeField] private Data.LevelTimerEvent _onLevelTimeOut;
        [SerializeField] private GamePauseEvent _gamePauseEvent;

        public override void OnNetworkSpawn()
        {
            base.OnNetworkSpawn();
            HasLevelEnded = false;
            RunId++;
            _onLevelTimeOut.Register(HandleLevelTimeOut);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            _onLevelTimeOut.Unregister(HandleLevelTimeOut);
            HasLevelEnded = false;
        }

        // Đổi scene: Netcode không gọi OnNetworkDespawn cho component nằm trước NetworkObject → gỡ event asset ở đây.
        public override void OnDestroy()
        {
            if (_onLevelTimeOut != null) _onLevelTimeOut.Unregister(HandleLevelTimeOut);
            base.OnDestroy();
        }

        private void HandleLevelTimeOut()
        {
            HasLevelEnded = true;

            // Pause gameplay trên mọi máy (nút bấm, vật lý, coroutine không SetUpdate).
            _gamePauseEvent.Raise();

            // Chỉ server tổng hợp kết quả rồi broadcast xuống mọi máy (kể cả host).
            if (LevelSummaryController.Instance != null)
                LevelSummaryController.Instance.Server_BuildAndBroadcast();
        }
    }
}
