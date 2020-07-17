using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst.DB
{
    public class StageLoads
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }

        // Время, когда событие имело место
        // public DateTime Time { get; set; }
        
        [MaxLength(1)]
        /// <summary>
        /// Имя скипа L | R
        /// </summary>
        public string SkipName { get; set; }

        /// Значение ускорения по координате X
        /// </summary>
        public int X { get; set; }

        /// <summary>
        /// Значение ускорения по координате Y
        /// </summary>
        public int Y { get; set; }

        /// <summary>
        /// Значение ускорения по координате Z
        /// </summary>
        public int Z { get; set; }

        /// <summary>
        /// Flag that stage is selected as the one with maximum loads 
        /// </summary>
        public bool IsWarning { get; set; }

        /// <summary>
        /// Flag that stage has no data (some data is missing)
        /// </summary>
        public bool IsMissing { get; set; }

        [Index]
        /// <summary>
        /// Stage Number
        /// </summary>
        public int StageNum { get; set; }

        [Index]
        /// <summary>
        /// Absolute number of skip movement cycle
        /// </summary>
        public int AbsNsk { get; set; }

        public string HumanSkipName { get { return (SkipName == "L") ? App.Settings.SkipNameL : App.Settings.SkipNameR; } } //нашел и исправил на R 17.07.2020

        /// <summary>
        /// +1 when speed of skip is possitive, otherwise -1
        /// </summary>
        public short Direction { get; set; }

        /// <summary>
        /// Подсчитывается число ближних по времени и положению алармов
        /// </summary>
        [NotMapped]
        public int NearAlarms { get; set; }

        /// <summary>
        /// Velocity of skip - to save later in AlarmMessage table
        /// </summary>
        [NotMapped]
        public double Vsk { get; set; }

        /// <summary>
        /// Критическое ли число ближайших алармов. Используется для выделения строк в таблице
        /// </summary>
        public bool NearAlarmsCritical { get { return (NearAlarms >= 3); } }
    }

    public class StageTriggerCount
    {
        public int StageNum { get; set; }
        public int Count { get; set; }
        public int CountPos { get; set; }
        public int CountNeg { get; set; }
    }
}
