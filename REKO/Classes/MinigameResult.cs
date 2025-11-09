using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace REKO.Classes
{
    public class MinigameResult
    {
        public int UserID { get; set; }
        public int MinigameID { get; set; }
        public int Score { get; set; }
        public int DurationSeconds { get; set; }
        public DateTime PlayedAt { get; set; }
    }
}
