using FrightVision.Data.Model;

namespace FrightVision.Lib.Auxiliary.Tests
{
    [TestClass()]
    public class ClipHelperTests
    {
        private static RecordingEntity[] SingleValidRecording => new RecordingEntity[]
        {
            new RecordingEntity()
            {
                StartDate = DateTime.Parse("19 August 1987 13:37:01"),
                EndDate = DateTime.Parse("19 August 1987 13:38:01"),
            }
        };

        private static RecordingEntity[] Single_OngoingRecording => new RecordingEntity[]
{
            new RecordingEntity()
            {
                StartDate = DateTime.Parse("19 August 1987 13:37:01"),
                EndDate = default,
            }
};

        private static RecordingEntity[] Three_Valid_Recordings_Ongoing => new RecordingEntity[]
        {
            new RecordingEntity()
            {
                StartDate = DateTime.Parse("19 August 1987 13:37:01"),
                EndDate = DateTime.Parse("19 August 1987 13:38:01"),
            },
            new RecordingEntity()
            {
                StartDate = DateTime.Parse("19 August 1987 13:38:03"),
                EndDate = DateTime.Parse("19 August 1987 13:39:03"),
            },
            new RecordingEntity()
            {
                StartDate = DateTime.Parse("19 August 1987 13:39:10"),
                EndDate = DateTime.MinValue,
            }
        };

        private static RecordingEntity[] BugSquash_180723_Field_Data => new RecordingEntity[]
        {
            new RecordingEntity()
            {
                StartDate = DateTime.Parse("2023-07-18 17:35:00.9897376"),
                EndDate = DateTime.Parse("2023-07-18 17:35:49.1087874"),
            },
            new RecordingEntity()
            {
                StartDate = DateTime.Parse("2023-07-18 17:36:11.4311277"),
                EndDate = DateTime.Parse("2023-07-18 18:59:30.5803629"),
            }
        };

        [TestMethod]
        public void Detection_Within_Single_Recording()
        {
            (RecordingEntity[] recordings, DateTime start, TimeSpan duration) data =
                (SingleValidRecording, 
                DateTime.Parse("19 August 1987 13:37:31"), 
                TimeSpan.FromSeconds(10));

            (double offset, double length, int recordingIndex) actual = ClipHelper.CalculateOffsetFromRecordings(data.recordings, data.start, data.duration);

            double diff_of_event_and_first_recording = (data.start - data.recordings.First().StartDate).TotalSeconds;

            Assert.AreEqual(0, actual.recordingIndex);
            Assert.AreEqual(diff_of_event_and_first_recording, actual.offset);
            Assert.AreEqual(data.duration.TotalSeconds, actual.length);
        }

        [TestMethod]
        public void Detection_Within_Ongoing_Recording()
        {
            (RecordingEntity[] recordings, DateTime start, TimeSpan duration) data =
                (Single_OngoingRecording,
                DateTime.Parse("19 August 1987 13:37:31"),
                TimeSpan.FromSeconds(10));

            (double offset, double length, int recordingIndex) actual = ClipHelper.CalculateOffsetFromRecordings(data.recordings, data.start, data.duration);

            double diff_of_event_and_first_recording = (data.start - data.recordings.First().StartDate).TotalSeconds;

            Assert.AreEqual(0, actual.recordingIndex);
            Assert.AreEqual(diff_of_event_and_first_recording, actual.offset);
            Assert.AreEqual(data.duration.TotalSeconds, actual.length);
        }

        [TestMethod]
        public void Detection_Within_First_Recording_Of_Multiple_Ongoing()
        {
            (RecordingEntity[] recordings, DateTime start, TimeSpan duration) data =
                (Three_Valid_Recordings_Ongoing,
                 Three_Valid_Recordings_Ongoing.First().StartDate.AddSeconds(10),
                 TimeSpan.FromSeconds(10));

            (double offset, double length, int recordingIndex) actual = ClipHelper.CalculateOffsetFromRecordings(data.recordings, data.start, data.duration);

            double diff_of_event_and_first_recording = (data.start - data.recordings.First().StartDate).TotalSeconds;

            Assert.AreEqual(0, actual.recordingIndex);
            Assert.AreEqual(diff_of_event_and_first_recording, actual.offset);
            Assert.AreEqual(data.duration.TotalSeconds, actual.length);
        }

        [TestMethod]
        public void Detection_Within_Middle_Recording_Of_Multiple_Ongoing()
        {
            (RecordingEntity[] recordings, DateTime event_, TimeSpan duration) data =
                (Three_Valid_Recordings_Ongoing,
                 Three_Valid_Recordings_Ongoing[1].StartDate.AddSeconds(10),
                 TimeSpan.FromSeconds(10));

            (double offset, double length, int recordingIndex) actual = ClipHelper.CalculateOffsetFromRecordings(data.recordings, data.event_, data.duration);

            TimeSpan event_offset_into_second_recording = data.event_ - data.recordings[1].StartDate;

            Assert.AreEqual(1, actual.recordingIndex);
            Assert.AreEqual(event_offset_into_second_recording.TotalSeconds, actual.offset);
            Assert.AreEqual(data.duration.TotalSeconds, actual.length);
        }

        [TestMethod]
        public void Detection_Within_Last_Recording_Of_Multiple_Ongoing()
        {
            (RecordingEntity[] recordings, DateTime event_, TimeSpan duration) data =
                (Three_Valid_Recordings_Ongoing,
                 Three_Valid_Recordings_Ongoing[2].StartDate.AddSeconds(10),
                 TimeSpan.FromSeconds(10));

            (double offset, double length, int recordingIndex) actual = ClipHelper.CalculateOffsetFromRecordings(data.recordings, data.event_, data.duration);

            TimeSpan event_offset_into_last_recording = data.event_ - data.recordings[2].StartDate;

            Assert.AreEqual(2, actual.recordingIndex);
            Assert.AreEqual(event_offset_into_last_recording.TotalSeconds, actual.offset);
            Assert.AreEqual(data.duration.TotalSeconds, actual.length);
        }

        [TestMethod]
        public void Field_Test_180723()
        {
            (RecordingEntity[] recordings, DateTime event_, TimeSpan duration) data =
                (BugSquash_180723_Field_Data,
                 DateTime.Parse("18/07/2023 17:36:22"),
                 TimeSpan.FromSeconds(7.3392181));

            (double offset, double length, int recordingIndex) actual = ClipHelper.CalculateOffsetFromRecordings(data.recordings, data.event_, data.duration);

            TimeSpan event_offset_into_second_recording = data.event_ - data.recordings[1].StartDate;

            Assert.AreEqual(1, actual.recordingIndex);
            Assert.AreEqual(event_offset_into_second_recording.TotalSeconds, actual.offset);
        }

        [TestMethod]
        public void Detection_Spans_First_Two_Recordings_Of_Multiple()
        {
            (RecordingEntity[] recordings, DateTime event_, TimeSpan duration) data =
                (Three_Valid_Recordings_Ongoing,
                 Three_Valid_Recordings_Ongoing[0].EndDate.Subtract(TimeSpan.FromSeconds(1)),
                 TimeSpan.FromSeconds(15));

            Assert.ThrowsException<InvalidDataException>(() => ClipHelper.CalculateOffsetFromRecordings(data.recordings, data.event_, data.duration));
        }

        [TestMethod]
        public void Detection_Spans_Last_Two_Recordings_Of_Multiple()
        {
            (RecordingEntity[] recordings, DateTime event_, TimeSpan duration) data =
                (Three_Valid_Recordings_Ongoing,
                 Three_Valid_Recordings_Ongoing[1].EndDate.Subtract(TimeSpan.FromSeconds(1)),
                 TimeSpan.FromSeconds(15));

            Assert.ThrowsException<InvalidDataException>(() => ClipHelper.CalculateOffsetFromRecordings(data.recordings, data.event_, data.duration));
        }

        [TestMethod]
        public void Detection_Spans_Three_Recordings()
        {
            TimeSpan both_gaps_plus_duration_of_middle_recording = 
                (Three_Valid_Recordings_Ongoing[1].EndDate - Three_Valid_Recordings_Ongoing[1].StartDate) +
                (Three_Valid_Recordings_Ongoing[1].StartDate - Three_Valid_Recordings_Ongoing[0].EndDate) +
                (Three_Valid_Recordings_Ongoing[2].StartDate - Three_Valid_Recordings_Ongoing[1].EndDate);

            (RecordingEntity[] recordings, DateTime event_, TimeSpan duration) data =
                (Three_Valid_Recordings_Ongoing,
                 Three_Valid_Recordings_Ongoing[0].EndDate.Subtract(TimeSpan.FromSeconds(5)),
                 both_gaps_plus_duration_of_middle_recording + TimeSpan.FromSeconds(10));

            Assert.AreEqual(69, both_gaps_plus_duration_of_middle_recording.TotalSeconds);

            Assert.ThrowsException<InvalidDataException>(() => ClipHelper.CalculateOffsetFromRecordings(data.recordings, data.event_, data.duration));
        }

        #region Invalid Data Tests

        [TestMethod]
        public void Detection_Starts_Before_Single_Recording()
        {
            (RecordingEntity[] recordings, DateTime start, TimeSpan duration) data =
                (SingleValidRecording,
                SingleValidRecording.First().StartDate.Subtract(TimeSpan.FromSeconds(20)),
                TimeSpan.FromSeconds(10));

            Assert.ThrowsException<InvalidDataException>(() => ClipHelper.CalculateOffsetFromRecordings(data.recordings, data.start, data.duration));
        }

        [TestMethod]
        public void Detection_Overruns_Single_Recording()
        {
            (RecordingEntity[] recordings, DateTime start, TimeSpan duration) data =
                (SingleValidRecording,
                DateTime.Parse("19 August 1987 13:37:59"),
                TimeSpan.FromSeconds(10));

            Assert.ThrowsException<InvalidDataException>(() => ClipHelper.CalculateOffsetFromRecordings(data.recordings, data.start, data.duration));
        }

        [TestMethod]
        public void Detection_OVerruns_Ongoing_Recording()
        {
            (RecordingEntity[] recordings, DateTime start, TimeSpan duration) data =
                (Single_OngoingRecording,
                DateTime.Now.Subtract(TimeSpan.FromSeconds(5)),
                TimeSpan.FromSeconds(10));

            Assert.ThrowsException<InvalidDataException>(() => ClipHelper.CalculateOffsetFromRecordings(data.recordings, data.start, data.duration));
        }

        [TestMethod]
        public void Recordings_Overlap()
        {
            throw new NotImplementedException();
        }

        /* todo:
         * 
         * single recording.startdate default
         * zero duration
         * negative duration
         * duration too big
         * default start
         * start after recordings
         * start in future
         * scenes in wrong/reverse order
         * 
         */

        #endregion
    }
}