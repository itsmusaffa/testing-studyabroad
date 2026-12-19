namespace StudyAbroadSystem.Services;

// Fictional planning estimates only. Never use this as evidence that a payment was made.
public static class SandboxQuoteCalculator
{
    // Whole BDT per hour and integer minutes; round half up to the nearest paisa.
    public static long TotalPaisa(int hourlyRateBdt, int durationMinutes)
    {
        if (hourlyRateBdt is < 1 or > 1_000_000) throw new ArgumentOutOfRangeException(nameof(hourlyRateBdt));
        if (durationMinutes is < 1 or > 1440) throw new ArgumentOutOfRangeException(nameof(durationMinutes));
        return (hourlyRateBdt * 100L * durationMinutes + 30L) / 60L;
    }
}
