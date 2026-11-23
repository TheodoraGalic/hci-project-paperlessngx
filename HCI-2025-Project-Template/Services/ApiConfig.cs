namespace HCI_2025_Project_Template.Services;

/// <summary>
/// Adresa Paperless servera na jednom mjestu.
/// Ako se server ponovo premjesti, mijenja se samo ova linija.
/// Koristi se IP adresa jer server odbija zahtjeve sa Host headerom
/// paperless-etfbl.duckdns.org (odgovara sa 400 Bad Request).
/// </summary>
public static class ApiConfig
{
    public const string BaseUrl = "http://204.168.168.158:8000/";
}
