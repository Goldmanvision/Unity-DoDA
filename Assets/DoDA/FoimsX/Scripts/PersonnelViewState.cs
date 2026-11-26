namespace DoDA.FoimsX
{
    public enum PersonnelViewStateKind
    {
        Unavailable,
        InvalidVersion,
        Empty,
        Stale,
        SelectedPersonDisappeared,
        Unassigned,
        Populated
    }

    // Ticket 02: selection is keyed by PersonIdText only (never row index); no automatic fallback selection.
    public sealed class PersonnelViewState
    {
        public PersonnelViewStateKind Kind { get; private set; } = PersonnelViewStateKind.Unavailable;
        public string SelectedPersonIdText { get; private set; } = "";
        public string PreviousSelectedPersonIdText { get; private set; } = "";
        public bool HasSelection { get; private set; }
        public PersonRecordV1 SelectedRecord { get; private set; }
        public PersonnelSnapshotV1 LastAccepted { get; private set; }

        public void UpdateFromSnapshot(PersonnelSnapshotV1 s)
        {
            if (s == null || !s.IsValid)
            {
                if (LastAccepted != null)
                {
                    Kind = PersonnelViewStateKind.Stale;
                    return;
                }
                ClearSelection();
                Kind = (s != null && s.AcquisitionState == PersonnelAcquisitionState.InvalidVersion)
                    ? PersonnelViewStateKind.InvalidVersion
                    : PersonnelViewStateKind.Unavailable;
                return;
            }

            LastAccepted = s;

            if (s.Count == 0)
            {
                ClearSelection();
                Kind = PersonnelViewStateKind.Empty;
                return;
            }

            if (SelectedPersonIdText.Length > 0)
            {
                PersonRecordV1 rec = s.FindRecordById(SelectedPersonIdText);
                if (rec != null)
                {
                    PreviousSelectedPersonIdText = "";
                    Apply(rec);
                }
                else
                {
                    PreviousSelectedPersonIdText = SelectedPersonIdText;
                    SelectedPersonIdText = "";
                    HasSelection = false;
                    SelectedRecord = null;
                    Kind = PersonnelViewStateKind.SelectedPersonDisappeared;
                }
            }
            else
            {
                HasSelection = false;
                SelectedRecord = null;
                Kind = PersonnelViewStateKind.Populated;
            }
        }

        public bool SelectById(string personIdText)
        {
            if (string.IsNullOrEmpty(personIdText))
            {
                ClearSelection();
                return false;
            }
            if (LastAccepted == null) return false;
            PersonRecordV1 rec = LastAccepted.FindRecordById(personIdText);
            if (rec == null) return false;
            SelectedPersonIdText = personIdText;
            PreviousSelectedPersonIdText = "";
            Apply(rec);
            return true;
        }

        public void ClearSelection()
        {
            SelectedPersonIdText = "";
            PreviousSelectedPersonIdText = "";
            HasSelection = false;
            SelectedRecord = null;
            if (LastAccepted != null && Kind != PersonnelViewStateKind.Stale)
            {
                Kind = LastAccepted.Count == 0 ? PersonnelViewStateKind.Empty : PersonnelViewStateKind.Populated;
            }
        }

        private void Apply(PersonRecordV1 rec)
        {
            HasSelection = true;
            SelectedRecord = rec;
            Kind = rec.GetAssignmentClassification() == PersonAssignmentClassification.Assigned
                ? PersonnelViewStateKind.Populated
                : PersonnelViewStateKind.Unassigned;
        }
    }
}
