using System.Linq;
using UnityEngine.UIElements;

namespace PackageInstaller.Editor
{
    public class PackageGroupElement : VisualElement
    {
        private readonly PackageGroupRecord _record;
        private readonly PackageElement[] _elements;

        internal PackageGroupElement(PackageGroupRecord packageGroupRecord, PackageElement[] elements)
        {
            _record = packageGroupRecord;
            _elements = elements;

            this.Add(new Label()
            {
                name = "package-group__name-text",
                text = packageGroupRecord.Name.ToUpperInvariant()
            });

            VisualElement packageContainer = new()
            {
                name = "package-group__container"
            };
            this.Add(packageContainer);
            for (var i = 0; i < elements.Length; i++)
            {
                elements[i].EnableInClassList("package-row--first", i == 0);
                packageContainer.Add(elements[i]);
            }
        }

        /// <summary>
        /// Hides the whole group when none of its rows is visible
        /// </summary>
        internal void UpdateVisibility()
        {
            bool any = _elements.Any(e => e.style.display != DisplayStyle.None);
            style.display = any ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
