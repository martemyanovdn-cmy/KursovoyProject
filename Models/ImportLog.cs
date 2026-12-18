using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Курсовой_проект.Models
{
    public class ImportLog
    {
        public int Id { get; set; }
        public int CaptureId { get; set; }
        public string FileName { get; set; } = "";
        public DateTime ImportedAt { get; set; } = DateTime.Now;
        public int RowsOk { get; set; }
        public int RowsFailed { get; set; }

        public Capture? Capture { get; set; }
    }
}
