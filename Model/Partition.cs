using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Model
{
    /// <summary>
    /// a partition is a contiguous slice of the leaderboard order
    /// (score descending, then customer ID ascending)
    /// </summary>
    public class Partition
    {
        /// <summary>
        /// highest-ranked customer allowed in this partition (inclusive), or null for no upper bound
        /// </summary>
        public Customer? HighestAllowed { get; set; }
        /// <summary>
        /// lowest-ranked customer allowed in this partition, or null for no lower bound
        /// </summary>
        public Customer? LowestAllowed { get; set; }
        /// <summary>
        /// when true, LowestAllowed belongs to the next partition rather than this one
        /// </summary>
        public bool LowestAllowedExclusive { get; set; }
        public int HighRank { get; set; }
        public int LowRank { get; set; }
        /// <summary>
        /// the customers in this partition, ordered by the leaderboard comparer
        /// </summary>
        public SortedList<Customer,object> PtCustomers { get; set; } = new SortedList<Customer,object>(new CustomerComparer());
    }
}
