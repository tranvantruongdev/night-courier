using UnityEngine;
using UnityEngine.UI;

namespace Template.UI
{
    /// <summary>
    /// Scale With Screen Size that always fits the whole reference resolution into <see cref="PortraitFrame.Column"/>
    /// (the whole screen when the frame is off), so a layout made for the reference is never cut.
    /// </summary>
    public sealed class ColumnCanvasScaler : CanvasScaler
    {
        protected override void HandleScaleWithScreenSize()
        {
            var column = PortraitFrame.Column;
            SetScaleFactor(Mathf.Min(column.width / referenceResolution.x, column.height / referenceResolution.y));
            SetReferencePixelsPerUnit(referencePixelsPerUnit);
        }
    }
}
