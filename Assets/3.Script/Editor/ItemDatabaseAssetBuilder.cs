#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// === Script Overview ===
// 담당 기능: CSV 아이템 데이터를 ItemDatabase ScriptableObject 자산으로 변환하는 에디터 유틸리티입니다.
// 사용 이유: 기획 데이터는 CSV로 빠르게 수정하고, 런타임에서는 Unity 자산으로 안정적으로 참조하기 위해 사용했습니다.
// 핵심 동작: 에디터 메뉴에서 CSV를 읽고 ItemDefinition 목록을 만들어 프로젝트 자산으로 저장합니다.
// 연결 구조: DelimitedTextParser, ItemDatabase, ItemDefinition, ItemType
// =======================

public static class ItemDatabaseAssetBuilder
{
    private const string CsvAssetPath = "Assets/Resources/Data/items.csv";
    private const string DatabaseAssetPath = "Assets/Resources/Data/ItemDatabase.asset";
    private const string ItemFolderPath = "Assets/Resources/Data/Items";

    [MenuItem("Tools/Game Data/Rebuild Item Database From CSV")]
    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    public static void Rebuild()
    {
        TextAsset csv = AssetDatabase.LoadAssetAtPath<TextAsset>(CsvAssetPath);
        if (csv == null)
        {
            Debug.LogError("Item CSV not found: " + CsvAssetPath);
            return;
        }

        EnsureFolder(ItemFolderPath);

        ItemDatabase database = AssetDatabase.LoadAssetAtPath<ItemDatabase>(DatabaseAssetPath);
        if (database == null)
        {
            database = ScriptableObject.CreateInstance<ItemDatabase>();
            AssetDatabase.CreateAsset(database, DatabaseAssetPath);
        }

        database.Clear();

        List<Dictionary<string, string>> records = DelimitedTextParser.Parse(csv.text, ',');
        for (int i = 0; i < records.Count; i++)
        {
            Dictionary<string, string> record = records[i];
            string key = GetValue(record, "Key");
            if (string.IsNullOrWhiteSpace(key)) continue;

            string assetPath = ItemFolderPath + "/" + MakeSafeFileName(key) + ".asset";
            ItemDefinition definition = AssetDatabase.LoadAssetAtPath<ItemDefinition>(assetPath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<ItemDefinition>();
                AssetDatabase.CreateAsset(definition, assetPath);
            }

            definition.SetDefaults(
                key,
                GetValue(record, "Name", key),
                ParseItemType(GetValue(record, "Type")),
                ParseInt(GetValue(record, "HealAmount"), 0),
                ParseFloat(GetValue(record, "Cooldown"), 0f),
                GetValue(record, "Description"));

            EditorUtility.SetDirty(definition);
            database.AddOrReplace(definition);
        }

        EditorUtility.SetDirty(database);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Item database rebuilt from CSV.");
    }

    // 동작 메모: 필요한 컴포넌트나 오브젝트가 없으면 생성해 이후 코드가 안전하게 실행되도록 보장합니다.
    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;

        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);

            current = next;
        }
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private static string MakeSafeFileName(string value)
    {
        string fileName = value;
        foreach (char invalid in Path.GetInvalidFileNameChars())
            fileName = fileName.Replace(invalid, '_');

        return fileName;
    }

    // 동작 메모: 현재 상태에서 필요한 값이나 참조를 계산해 반환합니다.
    private static string GetValue(Dictionary<string, string> record, string key, string fallback = "")
    {
        if (record != null && record.TryGetValue(key, out string value))
            return value;

        return fallback;
    }

    // 동작 메모: 문자열 데이터를 안전한 enum, 숫자, 조건 객체로 변환합니다.
    private static int ParseInt(string value, int fallback)
    {
        if (int.TryParse(value, out int result))
            return result;

        return fallback;
    }

    // 동작 메모: 문자열 데이터를 안전한 enum, 숫자, 조건 객체로 변환합니다.
    private static float ParseFloat(string value, float fallback)
    {
        if (float.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float result))
            return result;

        return fallback;
    }

    private static ItemType ParseItemType(string value)
    {
        if (Enum.TryParse(value, true, out ItemType result))
            return result;

        return ItemType.None;
    }
}
#endif
