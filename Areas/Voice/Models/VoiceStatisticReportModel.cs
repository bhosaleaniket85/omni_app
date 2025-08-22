using OmniApp.Core.Models;
using System.Collections.Generic;
using System.Numerics;
using static OmniApp.UI.Areas.Voice.Models.VoiceStatisticReportModel;

namespace OmniApp.UI.Areas.Voice.Models
{
    public class VoiceStatisticReportModel 
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public string UserName { get; set; }
        public List<Dispositions> Dispositions { get; set; }
        public TotalData TotalCount
        {
            get
            {
                TotalData totalSent = new TotalData();
                if (Dispositions != null)
                {
                    totalSent.TotalCount = Dispositions.Select(r => r.StatusCount).Sum();
                }
                return totalSent;
            }
        }
        public class TotalData
        {
            public int TotalCount { get; set; }
        }
    }

    public class Dispositions
    {
        public string CallStatus { get; set; }
        public int StatusCount { get; set; }
    }
}
