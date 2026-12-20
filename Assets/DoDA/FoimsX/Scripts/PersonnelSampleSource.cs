namespace DoDA.FoimsX
{
    /// <summary>
    /// The built-in sample sets: two valid revisions, an empty list, a wrong API version, and a record with a mixed assignment triple.
    /// </summary>
    public enum PersonnelSampleSet { ValidRevision1, Empty, InvalidVersion, MixedTriple, ValidRevision2 }

    /// <summary>A source of personnel snapshots.</summary>
    public interface IPersonnelSnapshotSource
    {
        /// <summary>Gets a snapshot of the personnel.</summary>
        PersonnelSnapshotV1 Acquire();
    }

    /// <summary>
    /// A source that returns built-in sample snapshots.
    /// </summary>
    /// System.Xml.XmlDocument
    public sealed class PersonnelSampleSource : IPersonnelSnapshotSource
    {
        /// <summary>The sample set that Acquire returns.</summary>
        public PersonnelSampleSet Active = PersonnelSampleSet.ValidRevision1;

        /// <summary>Builds the active sample set, validates it and returns it.</summary>
        public PersonnelSnapshotV1 Acquire()
        {
            PersonnelSnapshotV1 s = Build(Active);
            PersonnelSnapshotValidator.Validate(s);
            return s;
        }

        private static PersonnelSnapshotV1 Build(PersonnelSampleSet set)
        {
            var s = new PersonnelSnapshotV1();
            s.ApiVersion = PersonnelSnapshotValidator.SupportedApiVersion;
            s.RevisionText = "R1";
            s.StrategicMinutesText = "480";

            switch (set)
            {
                case PersonnelSampleSet.Empty:
                    s.RevisionText = "R3";
                    s.StrategicMinutesText = "600";
                    s.Count = 0;
                    return s;
                case PersonnelSampleSet.InvalidVersion:
                    s.ApiVersion = 99;
                    s.RevisionText = "R4";
                    AddValid(s);
                    return s;
                case PersonnelSampleSet.MixedTriple:
                    s.RevisionText = "R5";
                    AddValid(s);
                    s.Records[3] = P("AGT-004", "Jordan Wells", 1, 40, 60, "ASG-102", "", "");
                    return s;
                case PersonnelSampleSet.ValidRevision2:
                    s.RevisionText = "R2";
                    s.StrategicMinutesText = "540";
                    AddValid(s);
                    s.Records.RemoveAt(2);
                    s.Records[0] = P("AGT-001", "Avery Holt", 0, 72, 95);
                    s.Count = s.Records.Count;
                    return s;
                default:
                    AddValid(s);
                    return s;
            }
        }

        private static void AddValid(PersonnelSnapshotV1 s)
        {
            s.Records.Add(P("AGT-001", "Avery Holt", 0, 72, 10));
            s.Records.Add(P("AGT-002", "Dana Ruiz", 0, 55, 0));
            s.Records.Add(P("AGT-003", "Morgan Pike", 1, 88, 85, "ASG-101", "TSK-2001", "Process Evidence Batch 4"));
            s.Records.Add(P("AGT-004", "Jordan Wells", 1, 40, 60, "ASG-102", "TSK-2002", "Review Signals Log"));
            s.Records.Add(P("AGT-005", "Casey Moreno", 2, 63, 0));
            s.Records.Add(P("AGT-006", "Riley Chen", 2, 91, 30, "ASG-103", "TSK-2003", "Field Readiness Audit"));
            s.Records.Add(P("AGT-007", "Sam Okafor", 0, 28, 100, "ASG-104", "TSK-2004", "Network Maintenance Window"));
            s.Records.Add(P("AGT-008", "Taylor Brandt", 1, 100, 45));
            s.Records.Add(P("AGT-009", "Jamie Novak", 7, 15, 5));
            s.Records.Add(P("AGT-010", "Quinn Delacroix", 0, 50, 50));
            s.Count = s.Records.Count;
        }

        private static PersonRecordV1 P(string id, string name, int status, int skill, int workload,
            string assignmentId = "", string taskId = "", string taskTitle = "")
        {
            var r = new PersonRecordV1();
            r.PersonIdText = id;
            r.DisplayName = name;
            r.Status = status;
            r.Skill = skill;
            r.Workload = workload;
            r.CurrentAssignmentIdText = assignmentId;
            r.CurrentTaskIdText = taskId;
            r.CurrentTaskTitle = taskTitle;
            return r;
        }
    }
}
