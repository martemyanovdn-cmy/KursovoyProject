using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Курсовой_проект.Models
{
    // Класс Protocol — справочник протоколов.
    public class Protocol
    {
        public int Id { get; set; }

        // Название протокола: TCP, UDP, ICMP, DNS, HTTP.
        public string Name { get; set; } = "";

        // Уровень протокола.
        public int Layer { get; set; }

        // Порт по умолчанию. Может быть null.
        public int? DefaultPort { get; set; }

        // Описание протокола.
        public string Description { get; set; } = "";
    }
}
