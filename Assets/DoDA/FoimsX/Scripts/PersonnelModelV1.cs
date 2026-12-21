using System.Collections.Generic;

namespace DoDA.FoimsX
{
    /// <summary>
    /// Whether a person has an assignment: none, a full one (assignment id, task id and task title all set), or an invalid mix of them.
    /// </summary>
    public enum PersonAssignmentClassification { Unassigned, Assigned, Invalid }

    /// <summary>
    /// The outcome of getting a personnel snapshot: none yet, a wrong API version, a snapshot that failed a check, a valid empty one, or a valid one with people.
    /// </summary>
    public enum PersonnelAcquisitionState { Unavailable, InvalidVersion, InvalidSnapshot, Empty, Populated }

    /// <summary>Why a personnel snapshot was rejected, or None.</summary>
    public enum PersonnelValidationReason
    {
        /// <summary>No problem: the snapshot was accepted.</summary>
        None,
        /// <summary>The API version of the snapshot is not the one this code supports.</summary>
        IncompatibleApiVersion,
        /// <summary>A count in the snapshot is negative.</summary>
        NegativeCount,
        /// <summary>A count does not match the number of entries it describes.</summary>
        CountSizeMismatch,
        /// <summary>A person has a blank id.</summary>
        BlankPersonId,
        /// <summary>A person has a blank display name.</summary>
        BlankDisplayName,
        /// <summary>Two people share the same id.</summary>
        DuplicatePersonId,
        /// <summary>A person has a status value that is not valid.</summary>
        InvalidStatusValue,
        /// <summary>A person has assignment fields that are only partly set.</summary>
        MixedAssignmentTriple
    }

    /// <summary>One person of a personnel snapshot.</summary>
    public sealed class PersonRecordV1
    {
        /// <summary>The person id, as text.</summary>
        public string PersonIdText = "";
        /// <summary>The name shown for the person.</summary>
        public string DisplayName = "";
        /// <summary>The status number. A negative value is rejected, and an unmapped value shows as UNKNOWN.</summary>
        public int Status;
        /// <summary>The skill value of the person.</summary>
        public int Skill;
        /// <summary>The workload value of the person.</summary>
        public int Workload;
        /// <summary>The id of the current assignment, or empty.</summary>
        public string CurrentAssignmentIdText = "";
        /// <summary>The id of the current task, or empty.</summary>
        public string CurrentTaskIdText = "";
        /// <summary>The title of the current task, or empty.</summary>
        public string CurrentTaskTitle = "";

        /// <summary>
        /// Unassigned when the assignment id, task id and task title are all empty, Assigned when all three are set, otherwise Invalid.
        /// </summary>
        public PersonAssignmentClassification GetAssignmentClassification()
        {
            bool hasAssign = !string.IsNullOrEmpty(CurrentAssignmentIdText);
            bool hasTask = !string.IsNullOrEmpty(CurrentTaskIdText);
            bool hasTitle = !string.IsNullOrEmpty(CurrentTaskTitle);
            if (!hasAssign && !hasTask && !hasTitle) return PersonAssignmentClassification.Unassigned;
            if (hasAssign && hasTask && hasTitle) return PersonAssignmentClassification.Assigned;
            return PersonAssignmentClassification.Invalid;
        }
    }

    /// <summary>
    /// One snapshot of the personnel list, as a Unity C# model of the DoDA Personnel V1 snapshot.
    /// </summary>
    public sealed class PersonnelSnapshotV1
    {
        /// <summary>The API version of the snapshot.</summary>
        public int ApiVersion;
        /// <summary>The revision of the snapshot, as text.</summary>
        public string RevisionText = "";
        /// <summary>The strategic minutes of the snapshot, as text.</summary>
        public string StrategicMinutesText = "";
        /// <summary>The number of records the snapshot says it holds.</summary>
        public int Count;
        /// <summary>The person records of the snapshot.</summary>
        public List<PersonRecordV1> Records = new List<PersonRecordV1>();

        /// <summary>True after PersonnelSnapshotValidator.Validate accepted the snapshot.</summary>
        public bool IsValid;
        /// <summary>The acquisition state set by Validate.</summary>
        public PersonnelAcquisitionState AcquisitionState = PersonnelAcquisitionState.Unavailable;
        /// <summary>Why Validate rejected the snapshot, or None.</summary>
        public PersonnelValidationReason ValidationReason = PersonnelValidationReason.None;

        /// <summary>The record with the given person id, or null when the id is empty or no record has it.</summary>
        public PersonRecordV1 FindRecordById(string personIdText)
        {
            if (string.IsNullOrEmpty(personIdText)) return null;
            for (int i = 0; i < Records.Count; i++)
            {
                if (Records[i] != null && Records[i].PersonIdText == personIdText) return Records[i];
            }
            return null;
        }
    }

    /// <summary>Checks a personnel snapshot and sets its IsValid, AcquisitionState and ValidationReason.</summary>
    public static class PersonnelSnapshotValidator
    {
        /// <summary>
        /// The API version this model supports.
        /// </summary>
        public const int SupportedApiVersion = 1;

        /// <summary>
        /// Checks the snapshot in this order: API version, count, count against the number of records, then each record (id, name, duplicate id, status, assignment). The first failure rejects it.
        /// </summary>
        public static void Validate(PersonnelSnapshotV1 s)
        {
            s.IsValid = false;
            s.ValidationReason = PersonnelValidationReason.None;

            if (s.ApiVersion != SupportedApiVersion)
            {
                s.AcquisitionState = PersonnelAcquisitionState.InvalidVersion;
                s.ValidationReason = PersonnelValidationReason.IncompatibleApiVersion;
                return;
            }
            if (s.Count < 0) { Reject(s, PersonnelValidationReason.NegativeCount); return; }
            if (s.Count != s.Records.Count) { Reject(s, PersonnelValidationReason.CountSizeMismatch); return; }

            var seen = new HashSet<string>();
            foreach (PersonRecordV1 r in s.Records)
            {
                if (r == null || string.IsNullOrWhiteSpace(r.PersonIdText)) { Reject(s, PersonnelValidationReason.BlankPersonId); return; }
                if (string.IsNullOrWhiteSpace(r.DisplayName)) { Reject(s, PersonnelValidationReason.BlankDisplayName); return; }
                if (!seen.Add(r.PersonIdText)) { Reject(s, PersonnelValidationReason.DuplicatePersonId); return; }
                if (r.Status < 0) { Reject(s, PersonnelValidationReason.InvalidStatusValue); return; }
                if (r.GetAssignmentClassification() == PersonAssignmentClassification.Invalid)
                {
                    Reject(s, PersonnelValidationReason.MixedAssignmentTriple);
                    return;
                }
            }

            s.IsValid = true;
            s.AcquisitionState = s.Count == 0 ? PersonnelAcquisitionState.Empty : PersonnelAcquisitionState.Populated;
        }

        private static void Reject(PersonnelSnapshotV1 s, PersonnelValidationReason reason)
        {
            s.IsValid = false;
            s.AcquisitionState = PersonnelAcquisitionState.InvalidSnapshot;
            s.ValidationReason = reason;
        }
    }
}
