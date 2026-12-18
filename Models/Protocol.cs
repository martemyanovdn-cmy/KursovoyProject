using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Курсовой_проект.Models
{
    public class Protocol
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int Layer { get; set; }
        public int? DefaultPort { get; set; }
        public string Description { get; set; } = "";
    }
}
