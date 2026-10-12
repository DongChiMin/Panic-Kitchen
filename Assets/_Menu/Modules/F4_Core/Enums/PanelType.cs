using UnityEngine;

namespace PanicKitchen.Menu.Core
{
    public enum MenuEnum
    {
        Main,
        Auth,
        Lobby
    }
    public enum AuthMenu
    {
        Login,
        Register
    }

    public enum MainMenu
    {
        Menu,
        Account,
        Profile,
        JoinLobby,
        Setting
    }

    public enum LobbyMenu
    {
        Lobby,
        LevelList,
        Invite,
        Profile
    }
}