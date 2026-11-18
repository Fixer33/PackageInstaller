using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace PackageInstaller.Editor
{
    /// <summary>
    /// API for working with the Package Manager
    /// </summary>
    internal static class PackageInstaller
    {
        private static readonly PackageRecordArray _recordArray;

        static PackageInstaller()
        {
            string filePath = "Packages/com.fixer33.package-installer/packages-list.json";
#if PACKAGES_DEV
            filePath = "Assets/" + filePath;
#endif
            var file = AssetDatabase.LoadAssetAtPath<TextAsset>(filePath);

            _recordArray = JsonUtility.FromJson<PackageRecordArray>(file.text);
        }

        #region Package listing

        private static ListRequest _listRequest;
        private static Action<Dictionary<string, string>> _listRequestCallback;

        /// <summary>
        /// Requests installed packages. Callback receives package name -> installed version
        /// </summary>
        internal static bool RefreshInstalledPackages(Action<Dictionary<string, string>> callback)
        {
            if (_listRequest is { IsCompleted: false })
                return false;

            _listRequestCallback = callback;
            _listRequest = Client.List();
            EditorApplication.update -= ListRequestProgress;
            EditorApplication.update += ListRequestProgress;
            return true;
        }

        private static void ListRequestProgress()
        {
            if (_listRequest.IsCompleted == false)
                return;

            EditorApplication.update -= ListRequestProgress;
            var result = new Dictionary<string, string>();
            if (_listRequest.Status == StatusCode.Success && _listRequest.Result != null)
            {
                foreach (var info in _listRequest.Result)
                    result[info.name] = info.version;
            }

            var callback = _listRequestCallback;
            _listRequestCallback = null;
            _listRequest = null;
            callback?.Invoke(result);
        }

        #endregion

        #region Package changes

        /// <summary>
        /// Adds and removes packages in a single Package Manager operation, so Unity resolves and reloads once
        /// </summary>
        internal static AddAndRemoveRequest Apply(string[] urlsToAdd, string[] idsToRemove)
        {
            return Client.AddAndRemove(urlsToAdd is { Length: > 0 } ? urlsToAdd : null,
                idsToRemove is { Length: > 0 } ? idsToRemove : null);
        }

        /// <summary>
        /// Resolves package ids to the values that can be passed to the Package Manager (git urls for known packages)
        /// </summary>
        internal static string GetInstallTarget(string packageId)
        {
            var record = GetPackageById(packageId);
            return record.HasValue && string.IsNullOrEmpty(record.Value.PackageUrl) == false
                ? record.Value.PackageUrl
                : packageId;
        }

        #endregion

        internal static List<string> GetPackagesWithDependencies(PackageRecord[] packages)
        {
            List<PackageRecord> packageList = new(packages);
            List<string> result = new();
            bool hasNewDependencies = true;
            int cycles = 0;
            while (hasNewDependencies)
            {
                if (cycles++ >= 1000)
                {
                    throw new OverflowException("Dependency fetch cycle overloop! Aborting package install");
                }

                hasNewDependencies = false;
                foreach (var packageRecord in packageList.ToArray())
                {
                    if (result.Contains(packageRecord.PackageId) == false)
                        result.Add(packageRecord.PackageId);

                    if (packageRecord.Dependencies is not { Length: > 0})
                        continue;

                    foreach (var packageDependency in packageRecord.Dependencies)
                    {
                        var packageById = GetPackageById(packageDependency);
                        if (packageById.HasValue)
                        {
                            if (packageList.Contains(packageById.Value) == false)
                            {
                                hasNewDependencies = true;
                                packageList.Add(packageById.Value);
                            }
                        }
                        else if (result.Contains(packageDependency) == false)
                        {
                            result.Add(packageDependency);
                        }
                    }
                }
            }

            result.Reverse();
            return result;
        }

        internal static PackageRecord? GetPackageById(string id)
        {
            foreach (var packageGroupRecord in _recordArray.Groups)
            {
                foreach (var packageRecord in packageGroupRecord.Records)
                {
                    if (packageRecord.PackageId == id)
                        return packageRecord;
                }
            }

            return null;
        }

        internal static PackageGroupRecord[] GetPackageGroupRecords() => _recordArray.Groups;

        internal static List<PackageRecord> GetAllRecords() =>
            _recordArray.Groups.SelectMany(g => g.Records).ToList();
    }
}
