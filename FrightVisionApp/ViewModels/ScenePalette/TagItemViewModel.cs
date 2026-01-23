using FrightVision.Models;
using System;

namespace FrightVision.App.ViewModels.ScenePalette
{
    internal class TagItemViewModel
    {
        public string MainIdentifier { get; set; }

        public string SecondaryIdentifier { get; set; }

        public string ReaderName { get; set; }

        public string TimePeriodInRange { get; set; }

        public string TotalTimePeriod { get; set; }

        public TagConnectionStrength ConnectionRank { get; set; }

        public string SignalStrength { get; set; }

        internal TagItemViewModel(Tag t, bool hideNickNames = false)
        {
            if (hideNickNames)
            {
                MainIdentifier = t.Label;
                SecondaryIdentifier = $"{t.EPC}";
            }
            else
            {
                MainIdentifier = $"{t.EPC}";
                SecondaryIdentifier = string.Empty;
            }

            ReaderName = t.ReaderName ?? "-";
            TimePeriodInRange = t.TimePeriodInRange.ToString("hh\\:mm\\:ss");
            TotalTimePeriod = t.TotalTimePeriod.ToString("hh\\:mm\\:ss");
            SignalStrength = string.Format("{0:0.##} dB", t.SignalStrength);
        }
    }
}
