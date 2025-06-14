namespace TestAssets.CustomersApi.Services;

public interface IGitHubService
{
    Task<bool> IsValidGitHubUser(string username);
}
