using System.Collections.Generic;

namespace DoDA.FoimsX
{
    // Ticket 02: Unity C# model mirroring the DoDA Personnel V1 snapshot (behavioral reference only).
    public enum PersonAssignmentClassification { Unassigned, Assigned, Invalid }

    public enum PersonnelAcquisitionState { Unavailable, InvalidVersion, InvalidSnapshot, Empty, Populated }

    public enum PersonnelValidationReason
    {
        None,
        IncompatibleApiVersion,
        NegativeCount,
        CountSizeMismatch,
        BlankPersonId,
        BlankDisplayName,
        DuplicatePersonId,
        InvalidStatusValue,
        MixedAssignmentTriple
    }

    public sealed class PersonRecordV1
    {
        public string PersonIdText = "";
        public string DisplayName = "";
        public int Status;
        public int Skill;
        public int Workload;
        public string CurrentAssignmentIdText = "";
        public string CurrentTaskIdText = "";
        public string CurrentTaskTitle = "";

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

    public sealed class PersonnelSnapshotV1
    {
        public int ApiVersion;
        public string RevisionText = "";
        public string StrategicMinutesText = "";
        public int Count;
        public List<PersonRecordV1> Records = new List<PersonRecordV1>();

        public bool IsValid;
        public PersonnelAcquisitionState AcquisitionState = PersonnelAcquisitionState.Unavailable;
        public PersonnelValidationReason ValidationReason = PersonnelValidationReason.None;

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

    public static class PersonnelSnapshotValidator
    {
        // ASSUMPTION: API version 1 is the only supported version.
        public const int SupportedApiVersion = 1;

        // ASSUMPTION: only a negative Status is rejected; other unmapped values display as UNKNOWN.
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
