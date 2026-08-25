namespace UserManagementWebApi.Configurations
{
    public class ApiTokenConfigurations
    {
        public const string SectionName = "ApiTokens";

        public List<string> AllowedPaths { get; set; } = new();

        public List<ApiClient> Clients { get; set; } = new();
    }

    public class ApiClient
    {
        public string Token { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string Role { get; set; } = string.Empty;
    }
}
