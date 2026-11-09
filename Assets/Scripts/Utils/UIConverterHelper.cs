using Unity.Properties;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

static class RegisterGlobalConverters
{
    #if UNITY_EDITOR
    [InitializeOnLoadMethod]
#endif
    [RuntimeInitializeOnLoadMethod]
    public static void Register()
    {
        ConverterGroup group = new("BoolToDisplay");

        group.AddConverter((ref bool value) => new StyleEnum<DisplayStyle>(value ? DisplayStyle.Flex : DisplayStyle.None));
        
        ConverterGroups.RegisterConverterGroup(group);
    }
}

public static class UIConverters
{
    public static void Register()
    {
        
    }
}