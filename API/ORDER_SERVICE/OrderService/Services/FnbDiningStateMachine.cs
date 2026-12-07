namespace OrderService.Services
{
    /// <summary>
    /// Pure domain state machine cho KDS Ticket & Dining Table SLA (V15.0).
    /// </summary>
    public static class FnbDiningStateMachine
    {
        private static readonly Dictionary<string, HashSet<string>> AllowedKdsTransitions = new(StringComparer.OrdinalIgnoreCase)
        {
            ["QUEUED"]      = new(StringComparer.OrdinalIgnoreCase) { "IN_PROGRESS", "READY", "VOIDED" },
            ["IN_PROGRESS"] = new(StringComparer.OrdinalIgnoreCase) { "READY", "BUMPED", "VOIDED" },
            ["READY"]       = new(StringComparer.OrdinalIgnoreCase) { "BUMPED", "IN_PROGRESS" },
            ["BUMPED"]      = new(StringComparer.OrdinalIgnoreCase),
            ["VOIDED"]      = new(StringComparer.OrdinalIgnoreCase)
        };

        public static bool CanTransitionKdsStatus(string fromStatus, string toStatus)
        {
            if (string.IsNullOrWhiteSpace(fromStatus) || string.IsNullOrWhiteSpace(toStatus))
                return false;
            return AllowedKdsTransitions.TryGetValue(fromStatus.Trim(), out var nextSet)
                   && nextSet.Contains(toStatus.Trim());
        }

        public static string EvaluateKdsSlaLevel(int elapsedMinutes, int warnThresholdMin = 10, int criticalThresholdMin = 20)
        {
            if (elapsedMinutes >= criticalThresholdMin) return "CRITICAL";
            if (elapsedMinutes >= warnThresholdMin) return "WARNING";
            return "NORMAL";
        }
    }
}
