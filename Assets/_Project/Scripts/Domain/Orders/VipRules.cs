using System;
using System.Collections.Generic;

namespace SushiPanic.Domain.Orders
{
    /// <summary>
    /// VIP customers: now and then, a customer pays much more but only waits so long. If the time runs out, they
    /// leave with no penalty (spec §7).
    /// </summary>
    public sealed class VipRules
    {
        public VipRules(int ordersBefore, int chancePercent, int rewardPercent, TimeSpan patience)
        {
            OrdersBefore = ordersBefore;
            ChancePercent = chancePercent;
            RewardPercent = rewardPercent;
            Patience = patience;
        }

        /// <summary>Completed orders before VIPs start to come.</summary>
        public int OrdersBefore { get; }

        public int ChancePercent { get; }

        /// <summary>A VIP pays this percentage of the usual reward.</summary>
        public int RewardPercent { get; }

        public TimeSpan Patience { get; }

        public void Validate(ICollection<string> problems)
        {
            if (OrdersBefore < 0 || ChancePercent < 0 || ChancePercent > 100)
            {
                problems.Add("VIPs need a count of 0 or more and a chance from 0 to 100.");
            }

            if (RewardPercent < 100)
            {
                problems.Add("A VIP must pay at least the usual reward.");
            }

            if (Patience <= TimeSpan.Zero)
            {
                problems.Add("A VIP needs some patience.");
            }
        }
    }
}
