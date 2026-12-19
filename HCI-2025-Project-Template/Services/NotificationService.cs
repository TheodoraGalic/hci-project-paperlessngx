using System;
using MaterialDesignThemes.Wpf;

namespace HCI_2025_Project_Template.Services;

// Obavještenja u aplikaciji (Snackbar). Snackbar je u MainWindow.xaml.
public static class NotificationService
{
    public static SnackbarMessageQueue Queue { get; } =
        new SnackbarMessageQueue(TimeSpan.FromSeconds(4));

    // Novo obavještenje odmah zamjenjuje prethodno (promote: true), ne čeka u redu
    public static void Show(string message) =>
        Queue.Enqueue(message, null, null, null, true, false, null);

    // Sklanja obavještenje kad korisnik uradi sljedeću akciju
    public static void Dismiss() => Queue.Clear();

    // Obavještenje sa dugmetom; duže stoji da korisnik stigne da klikne.
    public static void ShowWithAction(string message, string actionText, Action action) =>
        Queue.Enqueue(message, actionText, _ => action(), null, true, false, TimeSpan.FromSeconds(10));
}
