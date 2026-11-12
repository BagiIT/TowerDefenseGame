using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class SegmentedBar : VisualElement
{
    private readonly VisualElement fill;
    private readonly VisualElement dividers;

    private int count = -1;
    private int currentValue;
    
    [UxmlAttribute, CreateProperty]
    public int segmentCount
    {
        get => count;
        set
        {
            int next = Mathf.Max(1, value);
            if (count == next) return;

            count = next;
            RebuildDividers();
            UpdateFill();
        }
    }

    [UxmlAttribute, CreateProperty]
    public int value
    {
        get => currentValue;
        set
        {
            if (currentValue == value) return;

            currentValue = value;
            UpdateFill();
        }
    }

    public SegmentedBar()
    {
        AddToClassList("segmented-bar");

        fill = new VisualElement { pickingMode = PickingMode.Ignore };
        fill.AddToClassList("segmented-bar_fill");
        Add(fill);

        dividers = new VisualElement { pickingMode = PickingMode.Ignore };
        dividers.AddToClassList("segmented-bar_dividers");
        Add(dividers);

        segmentCount = 10;
    }

    private void RebuildDividers()
    {
        dividers.Clear();

        for (int i = 1; i < count; i++)
        {
            var line = new VisualElement
            {
                pickingMode = PickingMode.Ignore
            };

            line.AddToClassList("segmented-bar_divider");
            line.style.bottom = Length.Percent(100f * i / count);
            dividers.Add(line);
        }
    }

    private void UpdateFill()
    {
        fill.style.height = Length.Percent(
            100f * Mathf.Clamp(currentValue, 0, count) / count);
    }
}