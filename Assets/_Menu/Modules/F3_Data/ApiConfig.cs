namespace PanicKitchen.Data
{
    public static class ApiConfig
    {
        public const string BASE_SERVER_URL = "http://localhost:5000";

        public static string AuthUrl => $"{BASE_SERVER_URL}/api/auth";
        public static string ProfileUrl => $"{BASE_SERVER_URL}/api/profile";
    }
}
