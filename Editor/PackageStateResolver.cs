using System;
using System.Collections.Generic;
using System.Linq;

namespace PackageInstaller.Editor
{
    /// <summary>
    /// State of a package row. Installed / UpdateAvailable / NotInstalled are resolved from the installed packages,
    /// ToBe* states are applied on top when a row is selected.
    /// </summary>
    internal enum PackageState
    {
        NotInstalled,
        Installed,
        UpdateAvailable,
        ToBeInstalled,
        ToBeUpdated,
        ToBeRemoved
    }

    internal struct RemovalPlan
    {
        /// <summary>Package ids that will be removed</summary>
        public List<string> Remove;
        /// <summary>Selected package ids that are kept because other (or locked) packages still need them</summary>
        public List<string> Kept;
    }

    /// <summary>
    /// Pure logic: version comparison, state resolution and dependency checks. Has no Unity API dependencies so it is easy to test.
    /// </summary>
    internal static class PackageStateResolver
    {
        /// <summary>
        /// Package that is required by the installer and can not be removed
        /// </summary>
        public const string LOCKED_PACKAGE_ID = "com.fixer33.core";

        public static bool IsLocked(string packageId) => packageId == LOCKED_PACKAGE_ID;

        public static bool TryParseVersion(string text, out Version version)
        {
            version = null;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            text = text.Trim();
            if (text.StartsWith("v") || text.StartsWith("V"))
                text = text.Substring(1);
            int suffix = text.IndexOfAny(new[] { '-', '+' });
            if (suffix >= 0)
                text = text.Substring(0, suffix);
            if (text.Count(c => c == '.') == 0)
                text += ".0";

            return Version.TryParse(text, out version);
        }

        /// <summary>
        /// Returns positive if a is newer than b, negative if older and zero if equal or not comparable
        /// </summary>
        public static int CompareVersions(string a, string b)
        {
            if (TryParseVersion(a, out var va) == false || TryParseVersion(b, out var vb) == false)
                return 0;
            return va.CompareTo(vb);
        }

        /// <param name="installedVersion">Installed version or null/empty if the package is not installed</param>
        /// <param name="isInstalled">Whether the package is installed</param>
        /// <param name="listedVersion">Version from packages-list.json (may be empty)</param>
        public static PackageState ResolveBaseState(bool isInstalled, string installedVersion, string listedVersion)
        {
            if (isInstalled == false)
                return PackageState.NotInstalled;

            return CompareVersions(listedVersion, installedVersion) > 0
                ? PackageState.UpdateAvailable
                : PackageState.Installed;
        }

        public static PackageState ApplySelection(PackageState baseState, bool isSelected)
        {
            if (isSelected == false)
                return baseState;

            return baseState switch
            {
                PackageState.NotInstalled => PackageState.ToBeInstalled,
                PackageState.UpdateAvailable => PackageState.ToBeUpdated,
                PackageState.Installed => PackageState.ToBeRemoved,
                _ => baseState
            };
        }

        /// <summary>
        /// Finds installed packages that depend (directly or transitively) on any of the given ids.
        /// Given ids themselves are not part of the result unless they depend on each other in a cycle.
        /// </summary>
        public static HashSet<string> GetDependents(IEnumerable<PackageRecord> all, ICollection<string> installedIds, IEnumerable<string> ids)
        {
            var records = all.Where(r => installedIds.Contains(r.PackageId) && r.Dependencies is { Length: > 0 }).ToList();
            var result = new HashSet<string>();
            var queue = new Queue<string>(ids);
            while (queue.Count > 0)
            {
                string current = queue.Dequeue();
                foreach (var record in records)
                {
                    if (record.Dependencies.Contains(current) && result.Add(record.PackageId))
                        queue.Enqueue(record.PackageId);
                }
            }

            return result;
        }

        /// <summary>
        /// Calculates which of the selected installed packages can actually be removed.
        /// The locked package is never removed. Packages required by an installed package that stays are kept.
        /// </summary>
        /// <param name="alsoRemoveDependents">Remove installed packages that depend on the selected ones too</param>
        public static RemovalPlan PlanRemoval(IReadOnlyList<PackageRecord> all, ICollection<string> installedIds,
            IEnumerable<string> selectedIds, bool alsoRemoveDependents)
        {
            var selected = selectedIds.Where(installedIds.Contains).Distinct().ToList();
            var set = new HashSet<string>(selected.Where(i => IsLocked(i) == false));
            HashSet<string> full;

            if (alsoRemoveDependents)
            {
                foreach (string id in set.ToArray())
                {
                    if (GetDependents(all, installedIds, new[] { id }).Any(IsLocked))
                        set.Remove(id);
                }

                full = new HashSet<string>(set);
                full.UnionWith(GetDependents(all, installedIds, set));
            }
            else
            {
                bool changed;
                do
                {
                    changed = false;
                    foreach (string id in set.ToArray())
                    {
                        var direct = GetDirectDependents(all, installedIds, id);
                        if (direct.Any(d => set.Contains(d) == false))
                        {
                            set.Remove(id);
                            changed = true;
                        }
                    }
                } while (changed);

                full = set;
            }

            return new RemovalPlan
            {
                Remove = selected.Where(full.Contains).Concat(full.Where(i => selected.Contains(i) == false)).ToList(),
                Kept = selected.Where(i => full.Contains(i) == false).ToList()
            };
        }

        private static List<string> GetDirectDependents(IEnumerable<PackageRecord> all, ICollection<string> installedIds, string id)
        {
            return all.Where(r => installedIds.Contains(r.PackageId) && r.Dependencies != null && r.Dependencies.Contains(id))
                .Select(r => r.PackageId).ToList();
        }
    }
}
