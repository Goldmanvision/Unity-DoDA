namespace DoDA.FoimsX
{
    /// <summary>
    /// What the personnel view shows.
    /// </summary>
    public enum PersonnelViewStateKind
    {
        /// <summary>No personnel snapshot is available yet.</summary>
        Unavailable,
        /// <summary>The snapshot has an incompatible API version.</summary>
        InvalidVersion,
        /// <summary>A valid snapshot with no people.</summary>
        Empty,
        /// <summary>The view shows data that is out of date.</summary>
        Stale,
        /// <summary>The selected person is no longer in the snapshot.</summary>
        SelectedPersonDisappeared,
        /// <summary>The selected person has no assignment.</summary>
        Unassigned,
        /// <summary>A valid snapshot with people to show.</summary>
        Populated
    }

    /// <summary>
    /// The state of the personnel view: what it shows, the selected person and the last accepted snapshot.
    /// </summary>
    public sealed class PersonnelViewState
    {
        /// <summary>What the view shows now.</summary>
        public PersonnelViewStateKind Kind { get; private set; } = PersonnelViewStateKind.Unavailable;
        /// <summary>The id of the selected person, or empty.</summary>
        public string SelectedPersonIdText { get; private set; } = "";
        /// <summary>The id of the person who was selected before leaving the snapshot, or empty.</summary>
        public string PreviousSelectedPersonIdText { get; private set; } = "";
        /// <summary>True when a person is selected.</summary>
        public bool HasSelection { get; private set; }
        /// <summary>The record of the selected person, or null.</summary>
        public PersonRecordV1 SelectedRecord { get; private set; }
        /// <summary>The last snapshot that passed validation, or null.</summary>
        public PersonnelSnapshotV1 LastAccepted { get; private set; }

        /// <summary>
        /// Takes a new snapshot. An invalid one keeps the last accepted snapshot and sets Stale, or sets Unavailable or InvalidVersion when none was accepted yet. A valid one becomes the last accepted snapshot, and the selection is kept by person id.
        /// </summary>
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

        /// <summary>
        /// Selects the person with the given id from the last accepted snapshot. An empty id clears the selection.
        /// </summary>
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

        /// <summary>Clears the selection. The kind returns to Empty or Populated unless it is Stale.</summary>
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
