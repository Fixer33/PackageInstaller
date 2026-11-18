using System;
using System.Collections.Generic;
using System.Linq;

namespace PackageInstaller.Editor
{
    internal enum PackageOperationKind
    {
        Install = 0,
        Update = 1,
        Remove = 2
    }

    internal enum PackageOperationStatus
    {
        Queued = 0,
        Running = 1,
        Done = 2,
        Failed = 3,
        Skipped = 4
    }

    [Serializable]
    internal struct PackageOperation
    {
        public string PackageId;
        public string Name;
        public PackageOperationKind Kind;
        /// <summary>Value passed to the Package Manager when adding (git url)</summary>
        public string Target;
        public string FromVersion;
        public string ToVersion;
        public PackageOperationStatus Status;
        public string Error;

        public string GetCaption()
        {
            return Kind switch
            {
                PackageOperationKind.Update => $"{FromVersion} → {ToVersion}",
                PackageOperationKind.Remove => string.IsNullOrEmpty(FromVersion) ? "Remove" : $"Remove v{FromVersion}",
                _ => string.IsNullOrEmpty(ToVersion) ? "Install" : $"Install v{ToVersion}"
            };
        }
    }

    /// <summary>
    /// A set of package changes executed together. Serialized to SessionState so progress survives a domain reload.
    /// </summary>
    [Serializable]
    internal class PackageOperationSession
    {
        private const string SESSION_KEY = "PackageInstaller.OperationSession";

        public List<PackageOperation> Operations = new();
        /// <summary>true after the combined request failed and changes are applied one by one</summary>
        public bool Individual;
        public bool CancelRequested;
        public bool Finished;

        public int Total => Operations.Count;
        public int Completed => Operations.Count(o => o.Status is PackageOperationStatus.Done or PackageOperationStatus.Failed);
        public bool HasFailures => Operations.Any(o => o.Status == PackageOperationStatus.Failed);

        public void SetStatus(int index, PackageOperationStatus status, string error = null)
        {
            var op = Operations[index];
            op.Status = status;
            op.Error = error;
            Operations[index] = op;
        }

        public void SetAll(PackageOperationStatus status)
        {
            for (int i = 0; i < Operations.Count; i++)
                SetStatus(i, status);
        }

        public string[] GetTargetsToAdd(Func<PackageOperation, bool> filter = null) =>
            Operations.Where(o => o.Kind != PackageOperationKind.Remove && (filter?.Invoke(o) ?? true)).Select(o => o.Target).ToArray();

        public string[] GetIdsToRemove(Func<PackageOperation, bool> filter = null) =>
            Operations.Where(o => o.Kind == PackageOperationKind.Remove && (filter?.Invoke(o) ?? true)).Select(o => o.PackageId).ToArray();

        public void Save()
        {
            try
            {
                UnityEditor.SessionState.SetString(SESSION_KEY, UnityEngine.JsonUtility.ToJson(this));
            }
            catch (Exception) { /* ignore */ }
        }

        public static PackageOperationSession Load()
        {
            string json = UnityEditor.SessionState.GetString(SESSION_KEY, "");
            if (string.IsNullOrEmpty(json))
                return null;
            try
            {
                return UnityEngine.JsonUtility.FromJson<PackageOperationSession>(json);
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static void Clear() => UnityEditor.SessionState.EraseString(SESSION_KEY);
    }
}
