using UnityEngine;

public class ShowIfAttribute : PropertyAttribute
{
    public string conditionField;
    public bool showWhen;

    public ShowIfAttribute(string conditionField, bool showWhen = true)
    {
        this.conditionField = conditionField;
        this.showWhen = showWhen;
    }
}