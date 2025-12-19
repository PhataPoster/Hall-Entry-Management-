using System;
using System.Collections.Generic;

namespace HallEntryManagement.Models
{
    public class ReportsViewModel
    {
        public DateTime SelectedDate { get; set; }

        public IList<HallEntryLog> DailyEntries { get; set; } = new List<HallEntryLog>();

        public int DailyTotalEntries { get; set; }
        public int DailyUniqueStudents { get; set; }
        public int DailyStaffEntries { get; set; }
        public int DailyFailedAttempts { get; set; }
    }
}