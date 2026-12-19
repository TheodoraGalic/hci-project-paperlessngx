namespace HCI_2025_Project_Template.Services;

public class CredentialStorageService
{
    public void SaveToken(string token)
    {
        HCI_2025_Project_Template.Properties.Settings.Default.SavedToken = token;
        HCI_2025_Project_Template.Properties.Settings.Default.Save();
    }

    public string? LoadToken()
    {
        // Token iz trenutne sesije ima prednost (radi i kad "Zapamti me" nije uključeno)
        return SessionManager.Token
            ?? HCI_2025_Project_Template.Properties.Settings.Default.SavedToken;
    }

    public void ClearToken()
    {
        HCI_2025_Project_Template.Properties.Settings.Default.SavedToken = null;
        HCI_2025_Project_Template.Properties.Settings.Default.Save();
    }

    public void SetRememberMe(bool value)
    {
        HCI_2025_Project_Template.Properties.Settings.Default.RememberMe = value;
        HCI_2025_Project_Template.Properties.Settings.Default.Save();
    }

    public bool GetRememberMe()
    {
        return HCI_2025_Project_Template.Properties.Settings.Default.RememberMe;
    }
}
