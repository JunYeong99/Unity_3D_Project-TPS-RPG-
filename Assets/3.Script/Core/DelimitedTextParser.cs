using System;
using System.Collections.Generic;
using System.Text;

// === Script Overview ===
// 담당 기능: CSV/TSV처럼 구분자로 나뉜 텍스트 데이터를 Dictionary 목록으로 변환합니다.
// 사용 이유: 아이템과 퀘스트 데이터가 외부 텍스트 파일로 관리되므로, 같은 파싱 로직을 여러 매니저에 중복 작성하지 않기 위해 사용했습니다.
// 핵심 동작: 따옴표로 감싼 값, 빈 칸, enum/정수 변환을 처리해 런타임 데이터 로딩을 안정화합니다.
// 연결 구조: ItemManager, QuestManager, QuestCondition, ItemDatabaseAssetBuilder
// =======================

public static class DelimitedTextParser
{
    public static List<Dictionary<string, string>> Parse(string text, char delimiter)
    {
        List<List<string>> rows = ParseRows(text, delimiter);
        List<Dictionary<string, string>> records = new List<Dictionary<string, string>>();

        if (rows.Count == 0)
            return records;

        List<string> headers = rows[0];
        for (int i = 0; i < headers.Count; i++)
            headers[i] = CleanHeader(headers[i]);

        for (int i = 1; i < rows.Count; i++)
        {
            List<string> row = rows[i];
            if (IsEmptyRow(row)) continue;
            if (row.Count > 0 && row[0].TrimStart().StartsWith("#", StringComparison.Ordinal)) continue;

            Dictionary<string, string> record = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int column = 0; column < headers.Count; column++)
            {
                if (string.IsNullOrWhiteSpace(headers[column])) continue;

                string value = column < row.Count ? row[column].Trim() : string.Empty;
                record[headers[column]] = value;
            }

            records.Add(record);
        }

        return records;
    }

    // 동작 메모: 문자열 데이터를 안전한 enum, 숫자, 조건 객체로 변환합니다.
    private static List<List<string>> ParseRows(string text, char delimiter)
    {
        List<List<string>> rows = new List<List<string>>();
        if (string.IsNullOrEmpty(text))
            return rows;

        List<string> currentRow = new List<string>();
        StringBuilder currentValue = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < text.Length; i++)
        {
            char character = text[i];

            if (inQuotes)
            {
                if (character == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        currentValue.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    currentValue.Append(character);
                }

                continue;
            }

            if (character == '"')
            {
                inQuotes = true;
                continue;
            }

            if (character == delimiter)
            {
                AddCell(currentRow, currentValue);
                continue;
            }

            if (character == '\r' || character == '\n')
            {
                if (character == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    i++;

                AddCell(currentRow, currentValue);
                AddRow(rows, currentRow);
                currentRow = new List<string>();
                continue;
            }

            currentValue.Append(character);
        }

        if (currentRow.Count > 0 || currentValue.Length > 0)
        {
            AddCell(currentRow, currentValue);
            AddRow(rows, currentRow);
        }

        return rows;
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private static string CleanHeader(string value)
    {
        return (value ?? string.Empty).Trim('\uFEFF').Trim();
    }

    // 동작 메모: 목록이나 수량에 새 데이터를 추가하고 필요한 이벤트를 발생시킵니다.
    private static void AddCell(List<string> row, StringBuilder value)
    {
        row.Add(value.ToString());
        value.Length = 0;
    }

    // 동작 메모: 목록이나 수량에 새 데이터를 추가하고 필요한 이벤트를 발생시킵니다.
    private static void AddRow(List<List<string>> rows, List<string> row)
    {
        if (IsEmptyRow(row)) return;
        rows.Add(row);
    }

    // 동작 메모: 이 메서드는 이 스크립트의 세부 동작을 분리해 호출 지점의 조건문과 중복을 줄입니다.
    private static bool IsEmptyRow(List<string> row)
    {
        if (row == null || row.Count == 0) return true;

        for (int i = 0; i < row.Count; i++)
        {
            if (!string.IsNullOrWhiteSpace(row[i]))
                return false;
        }

        return true;
    }
}
