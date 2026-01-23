using FrightVision.Data.Model;

namespace FrightVision.Lib.Auxiliary
{
    public static class ClipHelper
    {
        public static (double offset, double duration, int recordingIndex) CalculateOffsetFromRecordings(RecordingEntity[] R, DateTime detectionStart, TimeSpan detectionDuration)
        {
            TimeSpan offset = default;
            int index = 0;

            for (int i = 0; i < R.Length; i++)
            {
                DateTime end = R[i].EndDate;

                if (end == default)
                {
                    if (i < R.Length - 1)
                    {
                        end = R[i + 1].StartDate.Subtract(TimeSpan.FromTicks(1));
                    }
                    else
                    {
                        end = DateTime.Now;
                    }
                }

                if (detectionStart >= R[i].StartDate && detectionStart <= end)
                {
                    if (detectionStart.Add(detectionDuration) > end)
                    {
                        throw new InvalidDataException($"Clip overruns bounds of recording - " +
                            $"start {detectionStart:T}, duration {detectionDuration.TotalSeconds}, end {end:T}");
                    }

                    index = i;

                    offset = detectionStart - R[i].StartDate;
                }
            }

            if (offset == default)
            {
                throw new InvalidDataException("Event not found within any recording");
            }

            return (offset.TotalSeconds, detectionDuration.TotalSeconds, index);
        }
    }
}