using System;
using UnityEngine.UIElements;

namespace PackageInstaller.Editor
{
    /// <summary>
    /// Represents package element in the list
    /// </summary>
    internal class PackageElement : VisualElement
    {
        private const string IS_DEPENDENCY_CLASS_NAME = "dependencyPackage";
        private const string TO_BE_INSTALLED_CLASS_NAME = "toBeInstalled";
        private const string SELECTED_CLASS_NAME = "selected";

        public PackageRecord Record => _record;
        public PackageState BaseState { get; private set; }
        public string InstalledVersion { get; private set; }
        public bool IsSelected => _toggle.value;
        public bool IsLocked => PackageStateResolver.IsLocked(_record.PackageId);

        private readonly PackageRecord _record;
        private readonly Action<PackageRecord, bool> _selectedStateChange;
        private readonly Toggle _toggle;
        private readonly Label _versionLabel;
        private readonly Label _badge;
        private readonly Button _updateButton;
        private bool _isDependency;

        internal PackageElement(PackageRecord record, Action<PackageRecord, bool> selectedStateChange, Action<PackageRecord> updateClicked)
        {
            _record = record;
            _selectedStateChange = selectedStateChange;
            AddToClassList("package-row");

            _toggle = new Toggle()
            {
                name = "package-element__selection-toggle",
            };
            _toggle.RegisterValueChangedCallback(OnSelectionValueChanged);
            this.Add(_toggle);

            var info = new VisualElement() { name = "package-element__info" };
            info.Add(new Label()
            {
                name = "package-element__name-text",
                text = record.PackageName
            });
            info.Add(_versionLabel = new Label() { name = "package-element__version-text" });
            this.Add(info);

            this.Add(new VisualElement() { name = "package-element__spacer" });

            this.Add(_badge = new Label() { name = "package-element__badge" });

            _updateButton = new Button(() => updateClicked?.Invoke(_record))
            {
                name = "package-element__update-btn",
                text = "Update"
            };
            _updateButton.AddToClassList("btn");
            _updateButton.AddToClassList("btn--secondary");
            this.Add(_updateButton);

            // Clicking anywhere on a row toggles selection
            this.RegisterCallback<ClickEvent>(evt =>
            {
                if (IsLocked || evt.target is Button || evt.target is Toggle || (evt.target as VisualElement)?.GetFirstAncestorOfType<Toggle>() != null)
                    return;
                _toggle.value = !_toggle.value;
            });
        }

        /// <summary>
        /// Updates row according to the installed package info
        /// </summary>
        public void SetInstalledInfo(bool isInstalled, string installedVersion)
        {
            InstalledVersion = installedVersion;
            BaseState = PackageStateResolver.ResolveBaseState(isInstalled, installedVersion, _record.Version);
            _toggle.SetEnabled(IsLocked == false);
            if (IsLocked)
                _toggle.SetValueWithoutNotify(false);
            Refresh();
        }

        public void SetSelected(bool isSelected)
        {
            _toggle.SetValueWithoutNotify(isSelected && IsLocked == false);
            Refresh();
        }

        /// <summary>
        /// Selected package or dependency state changed, redraw the row
        /// </summary>
        public void Refresh()
        {
            bool installed = BaseState is PackageState.Installed or PackageState.UpdateAvailable;
            string version = installed ? InstalledVersion : _record.Version;
            string versionText = string.IsNullOrEmpty(version) ? "" : "v" + version;
            if (installed == false)
                versionText = string.IsNullOrEmpty(versionText) ? "not installed" : versionText + " · not installed";
            else if (IsLocked)
                versionText += " · required";
            _versionLabel.text = versionText;

            var effective = PackageStateResolver.ApplySelection(BaseState, IsSelected);
            string text = null;
            string cls = null;
            switch (effective)
            {
                case PackageState.Installed:
                    text = "Installed";
                    cls = "badge--neutral";
                    break;
                case PackageState.UpdateAvailable:
                    text = "Update " + _record.Version;
                    cls = "badge--accent";
                    break;
                case PackageState.ToBeInstalled:
                    text = "To be installed";
                    cls = "badge--success";
                    break;
                case PackageState.ToBeUpdated:
                    text = "To be updated";
                    cls = "badge--accent";
                    break;
                case PackageState.ToBeRemoved:
                    text = "To be removed";
                    cls = "badge--danger";
                    break;
                case PackageState.NotInstalled:
                    if (_isDependency)
                    {
                        text = "Dependency";
                        cls = "badge--warning";
                    }
                    break;
            }

            _badge.ClearClassList();
            _badge.AddToClassList("badge");
            _badge.style.display = text == null ? DisplayStyle.None : DisplayStyle.Flex;
            _badge.text = text ?? "";
            if (cls != null)
                _badge.AddToClassList(cls);

            _updateButton.style.display = BaseState == PackageState.UpdateAvailable ? DisplayStyle.Flex : DisplayStyle.None;
            EnableInClassList(SELECTED_CLASS_NAME, IsSelected);
            EnableInClassList(TO_BE_INSTALLED_CLASS_NAME, effective == PackageState.ToBeInstalled);
            EnableInClassList(IS_DEPENDENCY_CLASS_NAME, _isDependency && BaseState == PackageState.NotInstalled);
        }

        private void OnSelectionValueChanged(ChangeEvent<bool> evt)
        {
            Refresh();
            _selectedStateChange?.Invoke(_record, evt.newValue);
        }

        public void HighlightAsDependency(bool isHighlighted)
        {
            _isDependency = isHighlighted;
            Refresh();
        }

        public bool Matches(string search)
        {
            if (string.IsNullOrWhiteSpace(search))
                return true;
            return _record.PackageName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   _record.PackageId.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
