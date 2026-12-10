namespace AgendaLabs.Services;

/// <summary>
/// Hora "local" da aplicação. Servidores do Azure rodam em UTC, então usamos o fuso configurado
/// em App:TimeZone (padrão America/Sao_Paulo) para validar horários de agendamento.
/// </summary>
public static class AppClock
{
    private static TimeZoneInfo _timeZone = TimeZoneInfo.Local;

    public static void Configure(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId)) return;
        try
        {
            _timeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            _timeZone = TimeZoneInfo.Local;
        }
    }

    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _timeZone);
    public static DateTime Today => Now.Date;
}
