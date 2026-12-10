namespace InventoryDB.Helpers
{
    // Perú no usa horario de verano (UTC-5 fijo todo el año).
    // Las fechas se guardan en UTC en la BD, pero los cortes de día y reportes
    // deben alinearse con el día calendario local [00:00, 24:00) UTC-5.
    public static class PeruTime
    {
        private static readonly TimeSpan UtcOffset = TimeSpan.FromHours(-5);

        public static DateTime Now => DateTime.UtcNow + UtcOffset;

        public static DateOnly Today => DateOnly.FromDateTime(Now);

        public static DateTime ToLocal(DateTime utcDateTime) => utcDateTime + UtcOffset;

        public static DateTime StartOfDayUtc(DateOnly localDate) =>
            DateTime.SpecifyKind(localDate.ToDateTime(TimeOnly.MinValue) - UtcOffset, DateTimeKind.Utc);

        public static (DateTime StartUtc, DateTime EndUtc) ToUtcRange(DateOnly localDate)
        {
            var start = StartOfDayUtc(localDate);
            return (start, start.AddDays(1));
        }
    }
}
