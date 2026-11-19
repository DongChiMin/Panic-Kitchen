namespace GameBackend.API.Constants;

public static class ApiRoutes
{
    public const string Root = "api";
    public const string Base = Root;

    public static class Auth
    {
        public const string Controller = Base + "/auth";
        public const string Register = "register";
        public const string Login = "login";
        public const string Google = "google";
        public const string Refresh = "refresh";
        public const string OAuthSuccess = "oauth-success";
        public const string ForgotPassword = "forgot-password";
        public const string ResetPassword = "reset-password";
    }

    public static class Profile
    {
        public const string Controller = Base + "/profile";
        public const string Get = "";
        public const string Update = "";
        public const string Avatar = "avatar";
        public const string ChangePassword = "change-password";
    }

    public static class Friend
    {
        public const string Controller = Base + "/friend";
        public const string Search = "search";
        public const string Request = "request";
    }

    public static class Game
    {
        public const string Controller = Base + "/game";
        public const string Result   = "result";
        public const string Progress = "progress";
    }

    public static class Leaderboard
    {
        public const string Controller = Base + "/leaderboard";
    }

    public static class Account
    {
        public const string Controller = Base + "/account";
        public const string Get = "";
    }

    public static class Lobby
    {
        public const string Controller = Base + "/lobbies";
        public const string Join      = "join";
        public const string Leave     = "{code}/leave";
        public const string Kick      = "{code}/kick";
        public const string Close     = "{code}/close";
        public const string Heartbeat = "{code}/heartbeat";
        public const string Map       = "{code}/map";
        public const string EndGame   = "{code}/end-game";
        public const string Get       = "{code}";
        public const string Current   = "current";
    }
}
