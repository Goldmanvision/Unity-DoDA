using System.Collections.Generic;

namespace DoDA.Data
{
    /// <summary>The user-facing messages for the ROSE and vase issue flags.</summary>
    public static class RoseVaseMessages
    {
        /// <summary>Returns one message for each flag set in issues, in a fixed order. Empty when no flag is set.</summary>
        public static string[] Describe(RoseVaseIssues issues)
        {
            List<string> list = new List<string>();

            if ((issues & RoseVaseIssues.NoTarget) != 0)
            {
                list.Add("No target vase is set. Use Pick vase or drag a vase into Target Vase.");
            }

            if ((issues & RoseVaseIssues.DifferentScene) != 0)
            {
                list.Add("The target vase is in a different scene. A ROSE and its vase must be in the same scene.");
            }

            if ((issues & RoseVaseIssues.VaseTypeNotAllowed) != 0)
            {
                list.Add("The vase type is not allowed for this evidence type.");
            }

            if ((issues & RoseVaseIssues.RulesNotLoaded) != 0)
            {
                list.Add("Workbench rules are not loaded, so the vase type was not checked.");
            }

            if ((issues & RoseVaseIssues.NoEvidence) != 0)
            {
                list.Add("No evidence type is set. Choose one in Evidence Instance Id.");
            }

            if ((issues & RoseVaseIssues.NoVaseType) != 0)
            {
                list.Add("No vase type is set. Choose one on the vase object.");
            }

            return list.ToArray();
        }
    }
}
