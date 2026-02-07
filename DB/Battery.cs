using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst.DB
{
    public class Battery    //v1.0.0.39
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        [Index]
        /// <summary>
        /// Время, когда событие имело место
        /// </summary>
        public DateTime Time { get; set; }

        /// <summary>
        /// Заряд батареи %
        /// </summary>
        public byte BattPerc { get; set; }

        [MaxLength(1)]
        /// <summary>
        /// Имя скипа L | R
        /// </summary>
        public string SkipName { get; set; }

    }
}
