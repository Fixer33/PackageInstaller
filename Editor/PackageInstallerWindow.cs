using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using UnityEngine.UIElements;

namespace PackageInstaller.Editor
{
    internal class PackageInstallerWindow : EditorWindow
    {
        private enum Filter
        {
            All,
            Installed,
            Updates
        }

        private const float LOADING_INDICATOR_ROTATION_STEP = 30;

        [MenuItem("Tools/Fixer33/Package Installer", priority = 0)]
        private static void ShowWindow()
        {
            var window = GetWindow<PackageInstallerWindow>();
            window.titleContent = new GUIContent("Package Installer");
            window.minSize = new Vector2(520, 420);
            window.Show();
        }

        private readonly HashSet<string> _selected = new();
        private readonly List<PackageElement> _packageElements = new();
        private readonly List<PackageGroupElement> _groupElements = new();
        private readonly List<PackageRecord> _allRecords = new();
        private readonly Dictionary<Filter, Button> _tabs = new();

        /// <summary>Installed package name -> version. Cached after each Client.List</summary>
        private Dictionary<string, string> _installed;
        private Filter _filter = Filter.All;
        private string _search = "";

        private ScrollView _scrollView;
        private VisualElement _overlay;
        private VisualElement _loadingIndicator;
        private Label _statusLabel;
        private Label _emptyLabel;
        private Button _updateAllBtn;
        private Button _checkBtn;
        private VisualElement _bulkBar;
        private Label _selectedLabel;
        private Button _installBtn, _updateBtn, _removeBtn;

        private PackageOperationSession _session;
        private AddAndRemoveRequest _request;
        private IVisualElementScheduledItem _pollItem;

        private void CreateGUI()
        {
            string loadPath = "Packages/com.fixer33.package-installer/Editor/Styles/PackageInstallerWindow.uss";
#if PACKAGES_DEV
            loadPath = "Assets/" + loadPath;
#endif
            var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(loadPath);
            if (style != null)
            {
                rootVisualElement.styleSheets.Add(style);
            }
            rootVisualElement.AddToClassList("installer-root");

            BuildHeader();
            BuildToolbar();

            rootVisualElement.Add(_scrollView = new ScrollView()
            {
                name = "container"
            });
            _scrollView.Add(_emptyLabel = new Label("No packages match the filter") { name = "empty-label" });
            _emptyLabel.style.display = DisplayStyle.None;

            BuildBulkBar();

            _overlay = new VisualElement() { name = "overlay" };
            _overlay.style.display = DisplayStyle.None;
            rootVisualElement.Add(_overlay);

            _pollItem = rootVisualElement.schedule.Execute(PollRequest).Every(100);

            _session = PackageOperationSession.Load();
            if (_session != null)
            {
                ResumeSession();
                return;
            }

            RefreshList();
        }

        #region Building UI

        private void BuildHeader()
        {
            var header = new VisualElement() { name = "header" };
            var titles = new VisualElement() { name = "header__titles" };
            titles.Add(new Label("Fixer33 Packages") { name = "header__title" });
            titles.Add(_statusLabel = new Label() { name = "header__status" });
            header.Add(titles);
            header.Add(new VisualElement() { name = "header__spacer" });

            header.Add(_checkBtn = MakeButton("Check for updates", "btn--ghost", RefreshList));
            _checkBtn.name = "check-btn";
            header.Add(_updateAllBtn = MakeButton("Update all", "btn--primary", OnUpdateAllPress));
            _updateAllBtn.name = "update-all-btn";
            rootVisualElement.Add(header);
        }

        private void BuildToolbar()
        {
            var toolbar = new VisualElement() { name = "toolbar" };
            var search = new TextField() { name = "search-field" };
            search.textEdition.placeholder = "Search packages";
            search.textEdition.hidePlaceholderOnFocus = true;
            search.RegisterValueChangedCallback(evt =>
            {
                _search = evt.newValue ?? "";
                ApplyFilter();
            });
            toolbar.Add(search);

            foreach (Filter filter in Enum.GetValues(typeof(Filter)))
            {
                var captured = filter;
                var tab = MakeButton(filter.ToString(), "tab", () =>
                {
                    _filter = captured;
                    ApplyFilter();
                });
                _tabs[filter] = tab;
                toolbar.Add(tab);
            }
            rootVisualElement.Add(toolbar);
        }

        private void BuildBulkBar()
        {
            _bulkBar = new VisualElement() { name = "bulk-bar" };
            _bulkBar.style.display = DisplayStyle.None;
            _bulkBar.Add(_selectedLabel = new Label() { name = "bulk-bar__count" });
            _bulkBar.Add(MakeButton("Clear", "btn--ghost", ClearSelection));
            _bulkBar.Add(new VisualElement() { name = "bulk-bar__spacer" });
            _bulkBar.Add(_installBtn = MakeButton("Install", "btn--primary", OnInstallPress));
            _bulkBar.Add(_updateBtn = MakeButton("Update", "btn--secondary", OnUpdateSelectedPress));
            _bulkBar.Add(_removeBtn = MakeButton("Remove", "btn--danger", OnRemovePress));
            _installBtn.name = "install-btn";
            rootVisualElement.Add(_bulkBar);
        }

        private static Button MakeButton(string text, string variant, Action onClick)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("btn");
            button.AddToClassList(variant);
            return button;
        }

        #endregion

        #region List

        private void RefreshList()
        {
            if (_session != null && _session.Finished == false)
                return;

            ShowLoading();
            if (PackageInstaller.RefreshInstalledPackages(installed =>
                {
                    _installed = installed;
                    HideOverlay();
                    BuildList();
                }) == false)
                HideOverlay();
        }

        private void BuildList()
        {
            _selected.Clear();
            _packageElements.Clear();
            _groupElements.Clear();
            _allRecords.Clear();
            _allRecords.AddRange(PackageInstaller.GetAllRecords());

            foreach (var child in _scrollView.contentContainer.Children().Where(c => c is PackageGroupElement).ToArray())
                child.RemoveFromHierarchy();

            foreach (var packageGroupRecord in PackageInstaller.GetPackageGroupRecords())
            {
                var elements = new List<PackageElement>();
                foreach (var packageRecord in packageGroupRecord.Records)
                {
                    var element = new PackageElement(packageRecord, OnSelectionChanged, OnSingleUpdatePress);
                    elements.Add(element);
                    _packageElements.Add(element);
                }
                var group = new PackageGroupElement(packageGroupRecord, elements.ToArray());
                _groupElements.Add(group);
                _scrollView.contentContainer.Insert(_scrollView.contentContainer.childCount - 1, group);
            }

            UpdateInstalledInfo();
        }

        private void UpdateInstalledInfo()
        {
            foreach (var element in _packageElements)
            {
                bool installed = _installed.TryGetValue(element.Record.PackageId, out string version);
                element.SetInstalledInfo(installed, version);
            }

            RefreshSelectionVisuals();
            ApplyFilter();
        }

        private int CountUpdates() => _packageElements.Count(e => e.BaseState == PackageState.UpdateAvailable);

        private void ApplyFilter()
        {
            int installedCount = _packageElements.Count(e => e.BaseState is PackageState.Installed or PackageState.UpdateAvailable);
            int updates = CountUpdates();
            _statusLabel.text = $"{installedCount} installed · {updates} update{(updates == 1 ? "" : "s")} available";
            _updateAllBtn.text = $"Update all ({updates})";
            _updateAllBtn.SetEnabled(updates > 0);
            _tabs[Filter.Updates].text = $"Updates ({updates})";
            foreach (var pair in _tabs)
                pair.Value.EnableInClassList("tab--selected", pair.Key == _filter);

            foreach (var element in _packageElements)
            {
                bool matchesFilter = _filter switch
                {
                    Filter.Installed => element.BaseState is PackageState.Installed or PackageState.UpdateAvailable,
                    Filter.Updates => element.BaseState == PackageState.UpdateAvailable,
                    _ => true
                };
                element.style.display = matchesFilter && element.Matches(_search) ? DisplayStyle.Flex : DisplayStyle.None;
            }

            foreach (var group in _groupElements)
                group.UpdateVisibility();
            _emptyLabel.style.display = _groupElements.Any(g => g.style.display != DisplayStyle.None)
                ? DisplayStyle.None
                : DisplayStyle.Flex;
        }

        #endregion

        #region Selection

        private void OnSelectionChanged(PackageRecord record, bool isSelected)
        {
            if (isSelected)
                _selected.Add(record.PackageId);
            else
                _selected.Remove(record.PackageId);

            RefreshSelectionVisuals();
        }

        private void ClearSelection()
        {
            _selected.Clear();
            foreach (var element in _packageElements)
                element.SetSelected(false);
            RefreshSelectionVisuals();
        }

        private IEnumerable<PackageElement> SelectedElements(PackageState state) =>
            _packageElements.Where(e => e.IsSelected && e.BaseState == state);

        private void RefreshSelectionVisuals()
        {
            var toInstall = SelectedElements(PackageState.NotInstalled).Select(e => e.Record).ToArray();
            List<string> dependencies = toInstall.Length > 0
                ? PackageInstaller.GetPackagesWithDependencies(toInstall)
                : new List<string>();

            foreach (var packageElement in _packageElements)
            {
                bool isDependency = dependencies.Contains(packageElement.Record.PackageId)
                                    && packageElement.IsSelected == false
                                    && packageElement.BaseState == PackageState.NotInstalled;
                packageElement.HighlightAsDependency(isDependency);
            }

            int install = toInstall.Length;
            int update = SelectedElements(PackageState.UpdateAvailable).Count();
            int remove = SelectedElements(PackageState.Installed).Count(e => e.IsLocked == false);
            int selected = _packageElements.Count(e => e.IsSelected);

            _bulkBar.style.display = selected > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _selectedLabel.text = $"{selected} selected";
            SetButton(_installBtn, $"Install ({install})", install);
            SetButton(_updateBtn, $"Update ({update})", update);
            SetButton(_removeBtn, $"Remove ({remove})", remove);
        }

        private static void SetButton(Button button, string text, int count)
        {
            button.text = text;
            button.style.display = count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        #endregion

        #region Actions

        private void OnInstallPress()
        {
            var records = SelectedElements(PackageState.NotInstalled).Select(e => e.Record).ToArray();
            StartOperations(BuildInstallOperations(records));
        }

        private void OnUpdateSelectedPress()
        {
            StartOperations(SelectedElements(PackageState.UpdateAvailable).Select(e => BuildUpdateOperation(e)).ToList());
        }

        private void OnSingleUpdatePress(PackageRecord record)
        {
            var element = _packageElements.FirstOrDefault(e => e.Record.PackageId == record.PackageId);
            if (element == null)
                return;
            StartOperations(new List<PackageOperation> { BuildUpdateOperation(element) });
        }

        private void OnUpdateAllPress()
        {
            StartOperations(_packageElements.Where(e => e.BaseState == PackageState.UpdateAvailable)
                .Select(BuildUpdateOperation).ToList());
        }

        private void OnRemovePress()
        {
            var ids = SelectedElements(PackageState.Installed).Where(e => e.IsLocked == false)
                .Select(e => e.Record.PackageId).ToList();
            ShowRemoveConfirmation(ids);
        }

        private List<PackageOperation> BuildInstallOperations(PackageRecord[] records)
        {
            var result = new List<PackageOperation>();
            foreach (string id in PackageInstaller.GetPackagesWithDependencies(records))
            {
                if (_installed.ContainsKey(id))
                    continue;

                var record = PackageInstaller.GetPackageById(id);
                result.Add(new PackageOperation()
                {
                    PackageId = id,
                    Name = record?.PackageName ?? id,
                    Kind = PackageOperationKind.Install,
                    Target = PackageInstaller.GetInstallTarget(id),
                    ToVersion = record?.Version
                });
            }

            return result;
        }

        private PackageOperation BuildUpdateOperation(PackageElement element)
        {
            return new PackageOperation()
            {
                PackageId = element.Record.PackageId,
                Name = element.Record.PackageName,
                Kind = PackageOperationKind.Update,
                Target = PackageInstaller.GetInstallTarget(element.Record.PackageId),
                FromVersion = element.InstalledVersion,
                ToVersion = element.Record.Version
            };
        }

        #endregion

        #region Remove confirmation

        private void ShowRemoveConfirmation(List<string> selectedIds)
        {
            if (selectedIds.Count == 0)
                return;

            var installedIds = _installed.Keys.ToList();
            var dependents = PackageStateResolver.GetDependents(_allRecords, installedIds, selectedIds)
                .Where(d => selectedIds.Contains(d) == false).ToList();
            bool alsoDependents = dependents.Count > 0;

            _overlay.Clear();
            var card = NewCard("confirm-card");
            _overlay.Add(card);
            var title = new Label() { name = "card__title" };
            card.Add(title);
            var items = new VisualElement() { name = "confirm-items" };
            card.Add(items);

            VisualElement warning = null;
            Toggle dependentsToggle = null;
            if (dependents.Count > 0)
            {
                warning = new VisualElement() { name = "confirm-warning" };
                warning.Add(new Label("Required by other packages") { name = "confirm-warning__title" });
                warning.Add(new Label($"{string.Join(", ", dependents.Select(NameOf))} depend{(dependents.Count == 1 ? "s" : "")} on the selected packages. Remove them as well, or keep both.")
                    { name = "confirm-warning__text" });
                card.Add(warning);

                dependentsToggle = new Toggle($"Also remove dependents ({string.Join(", ", dependents.Select(NameOf))})")
                {
                    name = "confirm-dependents-toggle",
                    value = true
                };
                card.Add(dependentsToggle);
            }

            var keptLabel = new Label() { name = "confirm-kept" };
            card.Add(keptLabel);

            var actions = new VisualElement() { name = "card__actions" };
            var removeBtn = MakeButton("Remove", "btn--danger", null);
            actions.Add(MakeButton("Cancel", "btn--secondary", HideOverlay));
            actions.Add(removeBtn);
            card.Add(actions);

            RemovalPlan plan = default;
            void Recalculate()
            {
                alsoDependents = dependentsToggle?.value ?? false;
                plan = PackageStateResolver.PlanRemoval(_allRecords, installedIds, selectedIds, alsoDependents);
                title.text = $"Remove {plan.Remove.Count} package{(plan.Remove.Count == 1 ? "" : "s")}?";
                items.Clear();
                foreach (string id in plan.Remove)
                {
                    var item = new Label($"{NameOf(id)}  v{_installed[id]}");
                    item.AddToClassList("confirm-item");
                    items.Add(item);
                }

                keptLabel.text = plan.Kept.Count > 0
                    ? $"Not removed, still required: {string.Join(", ", plan.Kept.Select(NameOf))}"
                    : "";
                keptLabel.style.display = plan.Kept.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                removeBtn.text = $"Remove {plan.Remove.Count} package{(plan.Remove.Count == 1 ? "" : "s")}";
                removeBtn.SetEnabled(plan.Remove.Count > 0);
            }

            dependentsToggle?.RegisterValueChangedCallback(_ => Recalculate());
            removeBtn.clicked += () =>
            {
                var ops = plan.Remove.Select(id => new PackageOperation()
                {
                    PackageId = id,
                    Name = NameOf(id),
                    Kind = PackageOperationKind.Remove,
                    FromVersion = _installed[id]
                }).ToList();
                StartOperations(ops);
            };
            Recalculate();
            _overlay.style.display = DisplayStyle.Flex;
        }

        private string NameOf(string packageId)
        {
            var record = PackageInstaller.GetPackageById(packageId);
            return record.HasValue ? record.Value.PackageName : packageId;
        }

        #endregion

        #region Operations

        private void StartOperations(List<PackageOperation> operations)
        {
            if (operations == null || operations.Count == 0)
                return;
            if (_request != null || (_session != null && _session.Finished == false))
                return;

            _session = new PackageOperationSession() { Operations = operations };
            _session.SetAll(PackageOperationStatus.Running);
            _request = PackageInstaller.Apply(_session.GetTargetsToAdd(), _session.GetIdsToRemove());
            _session.Save();
            ShowProgress();
        }

        private void PollRequest()
        {
            if (_request == null || _request.IsCompleted == false)
                return;

            var request = _request;
            _request = null;
            if (_session == null)
                return; // the session was closed or lost (e.g. after a reload) while the request was still running
            bool success = request.Status == StatusCode.Success;
            string error = success ? null : request.Error?.message ?? "Unknown error";
            OnRequestCompleted(success, error);
        }

        private void OnRequestCompleted(bool success, string error)
        {
            if (_session.Individual == false)
            {
                if (success)
                {
                    _session.SetAll(PackageOperationStatus.Done);
                }
                else if (_session.Total > 1)
                {
                    // One of the changes is invalid: apply them one by one so the valid ones go through
                    _session.Individual = true;
                    _session.SetAll(PackageOperationStatus.Queued);
                    _session.Save();
                    StartNextIndividual();
                    return;
                }
                else
                {
                    _session.SetStatus(0, PackageOperationStatus.Failed, error);
                }

                FinishSession();
                return;
            }

            int running = _session.Operations.FindIndex(o => o.Status == PackageOperationStatus.Running);
            if (running >= 0)
                _session.SetStatus(running, success ? PackageOperationStatus.Done : PackageOperationStatus.Failed, error);
            StartNextIndividual();
        }

        private void StartNextIndividual()
        {
            if (_session.CancelRequested)
            {
                for (int i = 0; i < _session.Total; i++)
                {
                    if (_session.Operations[i].Status == PackageOperationStatus.Queued)
                        _session.SetStatus(i, PackageOperationStatus.Skipped);
                }
            }

            int next = _session.Operations.FindIndex(o => o.Status == PackageOperationStatus.Queued);
            if (next < 0)
            {
                FinishSession();
                return;
            }

            _session.SetStatus(next, PackageOperationStatus.Running);
            var op = _session.Operations[next];
            _request = op.Kind == PackageOperationKind.Remove
                ? PackageInstaller.Apply(null, new[] { op.PackageId })
                : PackageInstaller.Apply(new[] { op.Target }, null);
            _session.Save();
            ShowProgress();
        }

        private void FinishSession()
        {
            _session.Finished = true;
            _session.Save();
            ShowProgress();
            // refresh the list underneath so it is correct once the summary is closed
            PackageInstaller.RefreshInstalledPackages(installed =>
            {
                _installed = installed;
                BuildList();
            });
        }

        /// <summary>
        /// Window was recreated (domain reload after the operation): reconcile operation statuses with installed packages
        /// </summary>
        private void ResumeSession()
        {
            ShowLoading();
            PackageInstaller.RefreshInstalledPackages(installed =>
            {
                _installed = installed;
                BuildList();

                for (int i = 0; i < _session.Total; i++)
                {
                    var op = _session.Operations[i];
                    if (op.Status != PackageOperationStatus.Running)
                        continue;

                    bool applied = op.Kind == PackageOperationKind.Remove
                        ? installed.ContainsKey(op.PackageId) == false
                        : installed.TryGetValue(op.PackageId, out string version) &&
                          (op.Kind == PackageOperationKind.Install || PackageStateResolver.CompareVersions(version, op.FromVersion) != 0 ||
                           PackageStateResolver.CompareVersions(op.ToVersion, version) <= 0);
                    _session.SetStatus(i, applied ? PackageOperationStatus.Done : PackageOperationStatus.Failed,
                        applied ? null : "The change was not applied");
                }

                if (_session.Finished == false && _session.Individual && _session.Operations.Any(o => o.Status == PackageOperationStatus.Queued))
                    StartNextIndividual();
                else
                    FinishSession();
            });
        }

        private void CloseSession()
        {
            _session = null;
            PackageOperationSession.Clear();
            HideOverlay();
            RefreshList();
        }

        #endregion

        #region Overlays

        private static VisualElement NewCard(string cardName)
        {
            var card = new VisualElement() { name = cardName };
            card.AddToClassList("card");
            return card;
        }

        private void HideOverlay()
        {
            _overlay.style.display = DisplayStyle.None;
            _overlay.Clear();
        }

        private void ShowLoading()
        {
            _overlay.Clear();
            string loadingIndicator = "Packages/com.fixer33.package-installer/Editor/Textures/ic_loading.png";
#if PACKAGES_DEV
            loadingIndicator = "Assets/" + loadingIndicator;
#endif
            var pivot = new VisualElement() { name = "loading-indicator-pivot" };
            pivot.Add(_loadingIndicator = new VisualElement()
            {
                name = "loading-indicator",
                style = { backgroundImage = AssetDatabase.LoadAssetAtPath<Texture2D>(loadingIndicator) }
            });
            _overlay.Add(pivot);
            _overlay.style.display = DisplayStyle.Flex;
            float angle = 0;
            var indicator = _loadingIndicator;
            indicator.schedule.Execute(() =>
            {
                angle += LOADING_INDICATOR_ROTATION_STEP;
                indicator.style.rotate = new Rotate(angle);
            }).Every(100);
        }

        private void ShowProgress()
        {
            _overlay.Clear();
            var card = NewCard("progress-card");
            _overlay.Add(card);

            bool finished = _session.Finished;
            bool failed = _session.HasFailures;
            bool onlyRemove = _session.Operations.All(o => o.Kind == PackageOperationKind.Remove);
            string title = finished
                ? (failed ? "Finished with errors" : "All done")
                : onlyRemove ? "Removing packages" : "Updating packages";
            card.Add(new Label(title) { name = "card__title" });

            string subtitle = finished
                ? $"{_session.Operations.Count(o => o.Status == PackageOperationStatus.Done)} succeeded · {_session.Operations.Count(o => o.Status == PackageOperationStatus.Failed)} failed"
                : $"{_session.Completed} of {_session.Total} · Unity will reload scripts once at the end";
            card.Add(new Label(subtitle) { name = "card__subtitle" });

            var track = new VisualElement() { name = "progress-track" };
            var fill = new VisualElement() { name = "progress-fill" };
            fill.style.width = Length.Percent(_session.Total == 0 ? 0 : 100f * (finished ? _session.Total : _session.Completed) / _session.Total);
            if (finished && failed)
                fill.AddToClassList("progress-fill--failed");
            track.Add(fill);
            card.Add(track);

            var list = new ScrollView() { name = "progress-list" };
            card.Add(list);
            bool firstProgressRow = true;
            foreach (var op in _session.Operations)
            {
                var row = new VisualElement();
                row.AddToClassList("progress-row");
                row.EnableInClassList("progress-row--first", firstProgressRow);
                firstProgressRow = false;
                row.EnableInClassList("progress-row--failed", op.Status == PackageOperationStatus.Failed);
                var info = new VisualElement() { name = "package-element__info" };
                info.Add(new Label(op.Name) { name = "package-element__name-text" });
                info.Add(new Label(op.Status == PackageOperationStatus.Failed && string.IsNullOrEmpty(op.Error) == false
                    ? op.Error : op.GetCaption()) { name = "package-element__version-text", tooltip = op.Error });
                row.Add(info);
                row.Add(new VisualElement() { name = "package-element__spacer" });

                var badge = new Label();
                badge.AddToClassList("badge");
                switch (op.Status)
                {
                    case PackageOperationStatus.Done:
                        badge.text = "Done";
                        badge.AddToClassList("badge--success");
                        break;
                    case PackageOperationStatus.Running:
                        badge.text = "Updating…";
                        badge.AddToClassList("badge--accent");
                        break;
                    case PackageOperationStatus.Failed:
                        badge.text = "Failed";
                        badge.AddToClassList("badge--danger");
                        break;
                    case PackageOperationStatus.Skipped:
                        badge.text = "Skipped";
                        badge.AddToClassList("badge--neutral");
                        break;
                    default:
                        badge.text = "Queued";
                        badge.AddToClassList("badge--neutral");
                        break;
                }
                row.Add(badge);
                list.Add(row);
            }

            if (finished)
            {
                card.Add(MakeButton("Close", "btn--secondary", CloseSession));
            }
            else if (_session.Individual)
            {
                var cancel = MakeButton("Cancel remaining", "btn--secondary", () =>
                {
                    _session.CancelRequested = true;
                    _session.Save();
                });
                card.Add(cancel);
            }

            _overlay.style.display = DisplayStyle.Flex;
        }

        #endregion
    }
}
