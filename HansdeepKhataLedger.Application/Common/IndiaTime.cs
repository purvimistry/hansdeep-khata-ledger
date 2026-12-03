using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HansdeepKhataLedger.Application.Common
{
    public static class IndiaTime
    {
        private static readonly TimeZoneInfo IndiaTimeZone =
           TimeZoneInfo.CreateCustomTimeZone(
               "India Standard Time",
               TimeSpan.FromHours(5.5),
               "India Standard Time",
               "India Standard Time");

        public static DateTime Now =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, IndiaTimeZone);

        public static DateTime Today => Now.Date;
    }
}
