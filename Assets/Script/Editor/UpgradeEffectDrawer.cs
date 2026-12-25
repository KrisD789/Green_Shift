#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(UpgradeEffect))]
public class UpgradeEffectDrawer : PropertyDrawer
{
    private const float WarningHeight = 40f;

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        float line = EditorGUIUtility.singleLineHeight;
        float gap = EditorGUIUtility.standardVerticalSpacing;

        if (!property.isExpanded)
            return line;

        int lineCount = 4; // หัวข้อ foldout + stat + operation + scope
        if (ShowZoneType(property)) lineCount++;
        if (ShowZoneName(property)) lineCount++;
        if (ShowValuePerLevel(property)) lineCount++;

        float height = (lineCount * line) + ((lineCount - 1) * gap);
        if (GetScopeWarning(property) != null)
            height += gap + WarningHeight;

        return height;
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        float line = EditorGUIUtility.singleLineHeight;
        float gap = EditorGUIUtility.standardVerticalSpacing;
        float y = position.y;

        Rect foldoutRect = new Rect(position.x, y, position.width, line);
        property.isExpanded = EditorGUI.Foldout(foldoutRect, property.isExpanded, label, true);

        if (property.isExpanded)
        {
            EditorGUI.indentLevel++;
            y += line + gap;

            void Draw(string propName)
            {
                SerializedProperty prop = property.FindPropertyRelative(propName);
                if (prop == null) return;
                EditorGUI.PropertyField(new Rect(position.x, y, position.width, line), prop, true);
                y += line + gap;
            }

            Draw("stat");
            Draw("operation");
            Draw("scope");

            if (ShowZoneType(property)) Draw("targetZoneType");
            if (ShowZoneName(property)) Draw("targetZoneName");
            if (ShowValuePerLevel(property)) Draw("valuePerLevel");

            string warning = GetScopeWarning(property);
            if (warning != null)
            {
                Rect helpRect = EditorGUI.IndentedRect(new Rect(position.x, y, position.width, WarningHeight));
                EditorGUI.HelpBox(helpRect, warning, MessageType.Warning);
            }

            EditorGUI.indentLevel--;
        }

        EditorGUI.EndProperty();
    }

    private static bool ShowZoneType(SerializedProperty property)
    {
        SerializedProperty scopeProp = property.FindPropertyRelative("scope");
        return scopeProp != null
            && scopeProp.enumValueIndex >= 0
            && (UpgradeTargetScope)scopeProp.enumValueIndex == UpgradeTargetScope.ByZoneType;
    }

    private static bool ShowZoneName(SerializedProperty property)
    {
        SerializedProperty scopeProp = property.FindPropertyRelative("scope");
        return scopeProp != null
            && scopeProp.enumValueIndex >= 0
            && (UpgradeTargetScope)scopeProp.enumValueIndex == UpgradeTargetScope.ByZoneName;
    }

    private static bool ShowValuePerLevel(SerializedProperty property)
    {
        SerializedProperty opProp = property.FindPropertyRelative("operation");
        return opProp == null
            || opProp.enumValueIndex < 0
            || (ModifierOp)opProp.enumValueIndex != ModifierOp.SetTrue;
    }

    private static string GetScopeWarning(SerializedProperty property)
    {
        SerializedProperty statProp = property.FindPropertyRelative("stat");
        SerializedProperty scopeProp = property.FindPropertyRelative("scope");
        if (statProp == null || scopeProp == null) return null;
        if (statProp.enumValueIndex < 0 || scopeProp.enumValueIndex < 0) return null;

        UpgradeStatType stat = (UpgradeStatType)statProp.enumValueIndex;
        UpgradeTargetScope scope = (UpgradeTargetScope)scopeProp.enumValueIndex;

        bool isGlobalStat = stat == UpgradeStatType.GlobalMaxPowerCap
            || stat == UpgradeStatType.GlobalPatienceMultiplier
            || stat == UpgradeStatType.GlobalStudySpeedMultiplier;

        if (!isGlobalStat && scope == UpgradeTargetScope.Global)
            return "ค่าของห้อง (Zone...) จะไม่มีผลเมื่อ Scope = Global — ให้เปลี่ยนเป็น All Zones / By Zone Type / By Zone Name";

        if (isGlobalStat && scope != UpgradeTargetScope.Global)
            return "ค่ากลุ่ม Global... จะมีผลเฉพาะเมื่อ Scope = Global เท่านั้น";

        return null;
    }
}
#endif