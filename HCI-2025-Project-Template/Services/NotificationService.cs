using System;
using System.Windows;
using MaterialDesignThemes.Wpf;

namespace HCI_2025_Project_Template.Services;

// Obavještenja u aplikaciji (Snackbar). Snackbar je u MainWindow.xaml.
public static class NotificationService
{
    public static SnackbarMessageQueue Queue { get; } =
        new SnackbarMessageQueue(TimeSpan.FromSeconds(4));

    // Novo obavještenje odmah zamjenjuje prethodno (promote: true), ne čeka u redu
    public static void Show(string message) =>
        OnUiThread(() => Queue.Enqueue(message, null, null, null, true, false, null));

    // Sklanja obavještenje kad korisnik uradi sljedeću akciju
    public static void Dismiss() => OnUiThread(() => Queue.Clear());

    // Obavještenje sa dugmetom; duže stoji da korisnik stigne da klikne.
    public static void ShowWithAction(string message, string actionText, Action action) =>
        OnUiThread(() => Queue.Enqueue(message, actionText, _ => action(), null, true, false, TimeSpan.FromSeconds(10)));

    // Snackbar se mijenja samo na UI niti. Obrada uploada završava se na pozadinskoj niti,
    // pa bi se obavještenje sa dugmetom inače dodalo van UI niti.
    private static void OnUiThread(Action action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null || dispatcher.CheckAccess())
            action();
        else
            dispatcher.Invoke(action);
    }
}
