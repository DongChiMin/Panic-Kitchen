namespace PanicKitchen.Data
{
    public static class ApiConfig
    {
        public static string BaseServerUrl => EnvLoader.Get("SERVER_BASE_URL", "http://localhost:5000");

        public static string AuthUrl => $"{BaseServerUrl}/api/auth";
        public static string ProfileUrl => $"{BaseServerUrl}/api/profile";

        public static string GoogleClientId => EnvLoader.Get("GOOGLE_CLIENT_ID");
        public static string GoogleClientSecret => EnvLoader.Get("GOOGLE_CLIENT_SECRET");
        public static string FirebaseApiKey => EnvLoader.Get("FIREBASE_API_KEY");
    }
}
