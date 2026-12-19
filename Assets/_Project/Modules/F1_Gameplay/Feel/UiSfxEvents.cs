using System;

namespace PanicKitchen.Feel
{
    /// <summary>Âm thanh giao diện (menu, lobby, popup, toast). Map clip nằm trong Resources/UiSfxLibrary.</summary>
    public enum UiSfx
    {
        Click, Back, Hover,
        ToastSuccess, ToastError,
        ConfirmImportant,
        PlayerJoined, FriendNotify, StartMatch,
        // Thêm mới luôn đặt CUỐI enum: UiSfxLibrary.asset lưu enum dạng số
        PanelOpen, PanelClose, PlayerLeft, FriendAccepted
    }

    /// <summary>Ngữ cảnh nhạc nền. Map clip trong Resources/UiSfxLibrary (mục Music); không có clip = im lặng.</summary>
    public enum MusicCue { Menu, Lobby, Gameplay, Summary }

    /// <summary>Cổng yêu cầu đổi nhạc nền; MusicDirector (khu _Menu) lắng nghe và phát qua AudioManager.</summary>
    public static class MusicEvents
    {
        public static event Action<MusicCue> Requested;

        public static void Request(MusicCue cue) => Requested?.Invoke(cue);
    }

    /// <summary>
    /// Cổng một chiều: bất kỳ module nào gọi <see cref="Play"/>; UiSfxPlayer (khu _Menu) lắng nghe và phát.
    /// Không có listener = không làm gì.
    /// </summary>
    public static class UiSfxEvents
    {
        public static event Action<UiSfx> Requested;

        public static void Play(UiSfx sfx) => Requested?.Invoke(sfx);
    }
}
