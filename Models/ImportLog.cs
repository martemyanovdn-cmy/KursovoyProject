using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Курсовой_проект.Models
{
    // Класс ImportLog — запись журнала импорта CSV.
    public class ImportLog
    {
        public int Id { get; set; }

        // Внешний ключ: к какой сессии относится импорт.
        public int CaptureId { get; set; }

        // Имя импортированного файла.
        public string FileName { get; set; } = "";
        public DateTime ImportedAt { get; set; } = DateTime.Now;

        // Сколько строк успешно разобрано.
        public int RowsOk { get; set; }

        // Сколько строк не удалось разобрать.
        public int RowsFailed { get; set; }

        // Навигационное свойство: сама сессия.
        public Capture? Capture { get; set; }
    }
}
