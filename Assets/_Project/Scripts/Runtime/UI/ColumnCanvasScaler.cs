using UnityEngine;
using UnityEngine.UI;

namespace Template.UI
{
    /// <summary>
    /// Scale With Screen Size that always fits the whole reference resolution into <see cref="PortraitFrame.Column"/>
    /// (the whole screen when the frame is off) and the safe area, so a layout made for the reference is never cut.
    /// </summary>
    public sealed class ColumnCanvasScaler : CanvasScaler
    {
        protected override void HandleScaleWithScreenSize()
        {
            var column = PortraitFrame.Column;
            var safe = Screen.safeArea; // the layouts live inside it
            SetScaleFactor(Mathf.Min(Mathf.Min(column.width, safe.width) / referenceResolution.x,
                Mathf.Min(column.height, safe.height) / referenceResolution.y));
            SetReferencePixelsPerUnit(referencePixelsPerUnit);
        }
    }
}
