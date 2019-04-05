using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst.DB
{
    public class Cycle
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
        /// Положение скипа
        /// </summary>
        public double Hsk { get; set; }

        /// <summary>
        /// Absolute number of skip movement cycle
        /// </summary>
        public int AbsNsk { get; set; }

        [MaxLength(1)]
        /// <summary>
        /// Имя скипа L | R
        /// </summary>
        public string SkipName { get; set; }

        public double Hdisplay
        {
            get
            {
                return (App.HUpDisplay) ? Hsk + App.Hskip : Hsk;
            }
        }

    }
}
