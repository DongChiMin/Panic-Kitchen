namespace PanicKitchen.Menu.Data
{
    public static class ApiConfig
    {
        public static string BaseServerUrl => EnvLoader.Get("SERVER_BASE_URL", "http://localhost:5000");
        public static string BaseApiUrl => $"{BaseServerUrl}/api";

        public static class Auth
        {
            public static string Base => $"{BaseApiUrl}/auth";
            public static string Register => $"{Base}/register";
            public static string Login => $"{Base}/login";
            public static string Google => $"{Base}/google";
            public static string Refresh => $"{Base}/refresh";
            public static string PasswordRecoveryRequestOtp => $"{Base}/password-recovery/request-otp";
            public static string PasswordRecoveryVerifyOtp => $"{Base}/password-recovery/verify-otp";
            public static string PasswordRecoveryReset => $"{Base}/password-recovery/reset-password";
        }

        public static class Profile
        {
            public static string Base => $"{BaseApiUrl}/profile";
            public static string Avatar => $"{Base}/avatar";
            public static string ChangePassword => $"{Base}/change-password";
        }

        public static class Game
        {
            public static string Base => $"{BaseApiUrl}/game";
            public static string Result => $"{Base}/result";
        }

        public static class Leaderboard
        {
            public static string Base => $"{BaseApiUrl}/leaderboard";
            public static string Top(int count) => $"{Base}/{count}";
            public static string MyRank => $"{Base}/me";
        }

        public static class Account
        {
            public static string Base => $"{BaseApiUrl}/account";
            public static string Restore => $"{Base}/restore";
        }

        public static class Lobby
        {
            public static string Base    => $"{BaseApiUrl}/lobbies";
            public static string Join    => $"{Base}/join";
            public static string Current => $"{Base}/current";
        }

        public static class Hubs
        {
            public static string Presence => $"{BaseServerUrl}/hubs/presence";
        }

        public static string GoogleClientId => EnvLoader.Get("GOOGLE_CLIENT_ID");
        public static string GoogleClientSecret => EnvLoader.Get("GOOGLE_CLIENT_SECRET");
        public static string FirebaseApiKey => EnvLoader.Get("FIREBASE_API_KEY");
    }
}
