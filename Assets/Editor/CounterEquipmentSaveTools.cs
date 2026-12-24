#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

internal static class CounterEquipmentSaveTools
{
    [MenuItem("Platu Salmon/Debug/PlayerPrefs Editor")]
    private static void OpenPlayerPrefsEditor()
    {
        PlayerPrefsEditorWindow.Open();
    }

    [MenuItem("Platu Salmon/Debug/Reset America Equipment Inventory")]
    private static void ResetAmericaEquipmentInventory()
    {
        string accountId = LoginManager.UserId;
        if (string.IsNullOrWhiteSpace(accountId)) accountId = "local";

        string key = $"CounterEquipment.{accountId}.{CountryId.America}";
        bool confirmed = EditorUtility.DisplayDialog(
            "Reset America Equipment Inventory",
            "ล้างข้อมูลซื้อและติดตั้งอุปกรณ์ของ America สำหรับบัญชีนี้?\nเงินและเซฟส่วนอื่นจะไม่ถูกลบ",
            "ล้างคลัง",
            "ยกเลิก");
        if (!confirmed) return;

        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        EditorUtility.DisplayDialog(
            "Reset Complete",
            "ล้างเซฟคลังอุปกรณ์แล้ว กลับเข้า scene AdjustCounter_USA ใหม่เพื่อเริ่มด้วยคลังว่าง",
            "ตกลง");
    }
}

internal sealed class PlayerPrefsEditorWindow : EditorWindow
{
    private enum StoredType
    {
        String,
        Integer,
        Float
    }

    private string key = string.Empty;
    private string stringValue = string.Empty;
    private int intValue;
    private float floatValue;
    private StoredType storedType;
    private string status = "";

    internal static void Open()
    {
        PlayerPrefsEditorWindow window = GetWindow<PlayerPrefsEditorWindow>("PlayerPrefs");
        window.minSize = new Vector2(420f, 260f);
        window.Show();
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "แก้ค่า PlayerPrefs ทีละ key ได้ เครื่องมือ Unity ไม่มี API สำหรับไล่รายชื่อ key ทั้งหมด เลือกชนิดข้อมูลให้ตรงกับค่าที่บันทึกไว้",
            MessageType.Info);

        string userId = LoginManager.UserId;
        EditorGUILayout.LabelField("User ID", string.IsNullOrWhiteSpace(userId) ? "local / not signed in" : userId);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("America Equipment Key"))
        {
            string accountId = string.IsNullOrWhiteSpace(userId) ? "local" : userId;
            key = $"CounterEquipment.{accountId}.{CountryId.America}";
            storedType = StoredType.String;
            LoadValue();
        }
        if (GUILayout.Button("Coin State Key") && !string.IsNullOrWhiteSpace(userId))
        {
            key = "CoinManager.LocalState." + userId;
            storedType = StoredType.String;
            LoadValue();
        }
        EditorGUILayout.EndHorizontal();

        key = EditorGUILayout.TextField("Key", key);
        storedType = (StoredType)EditorGUILayout.EnumPopup("Value Type", storedType);

        switch (storedType)
        {
            case StoredType.String:
                stringValue = EditorGUILayout.TextArea(stringValue, GUILayout.MinHeight(70f));
                break;
            case StoredType.Integer:
                intValue = EditorGUILayout.IntField("Value", intValue);
                break;
            case StoredType.Float:
                floatValue = EditorGUILayout.FloatField("Value", floatValue);
                break;
        }

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Load")) LoadValue();
        if (GUILayout.Button("Save")) SaveValue();
        if (GUILayout.Button("Delete Key")) DeleteValue();
        EditorGUILayout.EndHorizontal();

        if (!string.IsNullOrEmpty(status))
            EditorGUILayout.HelpBox(status, MessageType.None);
    }

    private void LoadValue()
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            status = "ใส่ key ก่อน";
            return;
        }

        if (!PlayerPrefs.HasKey(key))
        {
            status = "ไม่พบ key นี้ใน PlayerPrefs";
            return;
        }

        switch (storedType)
        {
            case StoredType.String:
                stringValue = PlayerPrefs.GetString(key);
                break;
            case StoredType.Integer:
                intValue = PlayerPrefs.GetInt(key);
                break;
            case StoredType.Float:
                floatValue = PlayerPrefs.GetFloat(key);
                break;
        }
        status = "โหลดค่าแล้ว";
    }

    private void SaveValue()
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            status = "ใส่ key ก่อน";
            return;
        }

        switch (storedType)
        {
            case StoredType.String:
                PlayerPrefs.SetString(key, stringValue);
                break;
            case StoredType.Integer:
                PlayerPrefs.SetInt(key, intValue);
                break;
            case StoredType.Float:
                PlayerPrefs.SetFloat(key, floatValue);
                break;
        }
        PlayerPrefs.Save();
        status = "บันทึกแล้ว ถ้าเกมกำลังรัน ให้หยุดแล้วเริ่ม Play Mode ใหม่เพื่อโหลดค่าล่าสุด";
    }

    private void DeleteValue()
    {
        if (string.IsNullOrWhiteSpace(key) || !PlayerPrefs.HasKey(key))
        {
            status = "ไม่พบ key นี้ใน PlayerPrefs";
            return;
        }

        if (!EditorUtility.DisplayDialog("Delete PlayerPrefs Key", $"ลบ key นี้หรือไม่?\n{key}", "ลบ", "ยกเลิก"))
            return;

        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        status = "ลบ key แล้ว";
    }
}
#endif
