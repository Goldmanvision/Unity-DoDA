using System;
using System.Collections.Generic;

namespace DoDA.Data
{
    /// <summary>The problems the validator can find on a ROSE and its target vase. Flags can be combined.</summary>
    [Flags]
    public enum RoseVaseIssues
    {
        /// <summary>No problem.</summary>
        None = 0,
        /// <summary>The ROSE has no target vase.</summary>
        NoTarget = 1,
        /// <summary>The target vase is in a different scene.</summary>
        DifferentScene = 2,
        /// <summary>The vase type is not allowed for the ROSE evidence type.</summary>
        VaseTypeNotAllowed = 4,
        /// <summary>The Workbench rules are not loaded, so the vase type could not be checked.</summary>
        RulesNotLoaded = 8,
        /// <summary>The ROSE has no evidence type.</summary>
        NoEvidence = 16,
        /// <summary>The vase has no vase type.</summary>
        NoVaseType = 32
    }

    /// <summary>
    /// Checks a ROSE and its target vase and returns the problems as flags. Pure logic with no Unity objects.
    /// </summary>
    public static class RoseVaseValidator
    {
        /// <summary>
        /// Checks the target vase of a ROSE. With no target the result is NoTarget alone. Otherwise it reports a vase in another scene, and either RulesNotLoaded or VaseTypeNotAllowed.
        /// </summary>
        /// <remarks>
        /// An allowedVaseTypeIds of null means the Workbench rules export is not loaded. An empty collection means the rules are loaded and no vase type is allowed.
        /// </remarks>
        public static RoseVaseIssues Validate(
            bool hasTarget,
            bool sameScene,
            string vaseTypeId,
            IReadOnlyCollection<string> allowedVaseTypeIds)
        {
            if (!hasTarget)
            {
                return RoseVaseIssues.NoTarget;
            }

            RoseVaseIssues issues = RoseVaseIssues.None;

            if (!sameScene)
            {
                issues |= RoseVaseIssues.DifferentScene;
            }

            if (allowedVaseTypeIds == null)
            {
                issues |= RoseVaseIssues.RulesNotLoaded;
            }
            else if (!Contains(allowedVaseTypeIds, vaseTypeId))
            {
                issues |= RoseVaseIssues.VaseTypeNotAllowed;
            }

            return issues;
        }

        /// <summary>NoEvidence when the evidence id is empty or blank, otherwise None.</summary>
        public static RoseVaseIssues ValidateEvidence(string evidenceInstanceId)
        {
            return string.IsNullOrWhiteSpace(evidenceInstanceId) ? RoseVaseIssues.NoEvidence : RoseVaseIssues.None;
        }

        /// <summary>NoVaseType when the vase type id is empty or blank, otherwise None.</summary>
        public static RoseVaseIssues ValidateVaseType(string vaseTypeId)
        {
            return string.IsNullOrWhiteSpace(vaseTypeId) ? RoseVaseIssues.NoVaseType : RoseVaseIssues.None;
        }

        private static bool Contains(IReadOnlyCollection<string> allowed, string vaseTypeId)
        {
            if (string.IsNullOrEmpty(vaseTypeId))
            {
                return false;
            }

            foreach (string id in allowed)
            {
                if (string.Equals(id, vaseTypeId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
