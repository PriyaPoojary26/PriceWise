namespace PriceWise.Infrastructure.Live;

/// <summary>
/// Counts live API calls per UTC day, so a burst of searches (or a bot) can't use up the month's free quota.
/// Kept in memory: it resets when the app restarts, which only ever errs on the side of a few extra calls.
/// </summary>
public sealed class DailyQuota(TimeProvider time, int limit)
{
    private readonly Lock gate = new();
    private DateOnly day;
    private int used;

    public int Limit => limit;

    public bool HasRemaining
    {
        get
        {
            lock (gate)
            {
                ResetIfNewDay();
                return used < limit;
            }
        }
    }

    public bool TryConsume()
    {
        lock (gate)
        {
            ResetIfNewDay();
            if (used >= limit)
            {
                return false;
            }

            used++;
            return true;
        }
    }

    /// <summary>Gives a call back when it failed, since failed calls don't count against the provider's quota.</summary>
    public void Refund()
    {
        lock (gate)
        {
            ResetIfNewDay();
            used = Math.Max(0, used - 1);
        }
    }

    private void ResetIfNewDay()
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        if (today != day)
        {
            day = today;
            used = 0;
        }
    }
}
