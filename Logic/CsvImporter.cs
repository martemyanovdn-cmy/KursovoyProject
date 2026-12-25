using System.Globalization;
using System.IO;
using System.Text;

namespace Курсовой_проект.Logic;

// Запись (record) одной строки CSV.
public record CsvPacketRow(
    // Дата и время пакета.
    DateTime Timestamp,
    // IP источника.
    string SourceIp,
    // Порт источника.
    int? SourcePort,
    // IP назначения.
    string DestIp,
    // Порт назначения.
    int? DestPort,
    // Название протокола.
    string Protocol,
    // Длина пакета.
    int Length,
    // Счётчик жизни пакета.
    int Ttl,
    // Флаги.
    string? Flags,
    // Полезная нагрузка в виде текста.
    string Payload);

public static class CsvImporter
{
    // Метод читает файл и возвращает список строк.
    public static List<CsvPacketRow> Load(string path)
    {
        // Создаём пустой список результатов.
        var rows = new List<CsvPacketRow>();
        // Читаем все строки файла в массив.
        var lines = File.ReadAllLines(path);

        // Если файл пустой, возвращаем пустой список.
        if (lines.Length == 0)
            return rows;

        // Проверяем, есть ли в первой строке заголовок SourceIp.
        // Если есть, начинаем со второй строки.
        int start = lines[0].Contains("SourceIp", StringComparison.OrdinalIgnoreCase) ? 1 : 0;

        // Проходим по всем строкам начиная с нужной.
        for (int i = start; i < lines.Length; i++)
        {
            // Убираем пробелы по краям строки.
            string line = lines[i].Trim();
            // Пропускаем пустые строки.
            if (line.Length == 0)
                continue;

            // Разбиваем строку на поля с учётом кавычек.
            var parts = SplitLine(line);
            // Если полей меньше 9, строка неполная — пропускаем.
            if (parts.Length < 9)
                continue;

            // Пробуем разобрать дату.
            if (!DateTime.TryParse(parts[0], CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out var timestamp))
                // Если дата не разобралась, ставим текущую.
                timestamp = DateTime.Now;

            string sourceIp = parts[1];
            int? sourcePort = ParsePort(parts[2]);
            string destIp = parts[3];
            int? destPort = ParsePort(parts[4]);
            string protocol = parts[5];
            int length = int.TryParse(parts[6], out var len) ? len : 0;
            int ttl = int.TryParse(parts[7], out var t) ? t : 64;
            string? flags = string.IsNullOrWhiteSpace(parts[8]) ? null : parts[8];
            string payload = parts.Length > 9 ? parts[9] : "";

            // Добавляем разобранную строку в список.
            rows.Add(new CsvPacketRow(
                timestamp, sourceIp, sourcePort, destIp, destPort,
                protocol, length, ttl, flags, payload));
        }

        return rows;
    }

    // Метод разбора порта.
    private static int? ParsePort(string value)
    {
        return int.TryParse(value, out var port) ? port : null;
    }

    // Метод разбивает строку CSV на поля.
    private static string[] SplitLine(string line)
    {
        // Список готовых полей.
        var result = new List<string>();
        // Буфер текущего поля.
        var current = new StringBuilder();
        // Флаг: находимся ли мы внутри кавычек.
        bool inQuotes = false;

        // Проходим по каждому символу строки.
        foreach (char c in line)
        {
            // Если встретили кавычку.
            if (c == '"')
            {
                // Переключаем режим: вошли в кавычки или вышли из них.
                inQuotes = !inQuotes;
                // Саму кавычку в поле не добавляем.
                continue;
            }

            // Если встретили запятую вне кавычек.
            if (c == ',' && !inQuotes)
            {
                // Завершаем текущее поле.
                result.Add(current.ToString());
                // Очищаем буфер.
                current.Clear();
            }
            else
            {
                // Иначе добавляем символ в текущее поле.
                current.Append(c);
            }
        }
        // Добавляем последнее поле.
        result.Add(current.ToString());
        // Возвращаем массив полей.
        return result.ToArray();
    }
}