using System;
using System.Collections.Generic;

namespace DoDA.Data
{
    [Flags]
    public enum RoseVaseIssues
    {
        None = 0,
        NoTarget = 1,
        DifferentScene = 2,
        VaseTypeNotAllowed = 4,
        RulesNotLoaded = 8,
        NoEvidence = 16,
        NoVaseType = 32
    }

    public static class RoseVaseValidator
    {
        // allowedVaseTypeIds == null means the Workbench rules export is not loaded.
        // An empty collection means rules are loaded and no vase type is allowed.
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

        public static RoseVaseIssues ValidateEvidence(string evidenceInstanceId)
        {
            return string.IsNullOrWhiteSpace(evidenceInstanceId) ? RoseVaseIssues.NoEvidence : RoseVaseIssues.None;
        }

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
