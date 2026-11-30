namespace FitManager.API.Services
{
    public static class MembershipStateCalculator
    {
        public const int ExpiringSoonDays = 30;

        public static string Get(DateTime? endDate, DateTime now)
        {
            if (endDate == null) return "New";
            if (endDate.Value < now) return "Expired";
            if (endDate.Value <= now.AddDays(ExpiringSoonDays)) return "Expiring Soon";
            return "Active";
        }
    }
}
