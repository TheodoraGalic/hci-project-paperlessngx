namespace HCI_2025_Project_Template.Services;

public static class SessionManager
{
    public static string? Token { get; private set; }

    public static void SetToken(string token)
    {
        Token = token;
    }

    public static void Clear()
    {
        Token = null;
    }
}