using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Курсовой_проект.Models
{
    public class Capture
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string Source { get; set; } = "Generated";
        public string? Description { get; set; }

        public List<Packet> Packets { get; set; } = new();
        public List<ImportLog> ImportLogs { get; set; } = new();
    }
}
