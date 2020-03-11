using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Karst.DB
{
    public class AlarmMessage
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int Id { get; set; }
        /// <summary>
        /// Время, когда событие имело место
        /// </summary>
        public DateTime Time { get; set; }
        
        [MaxLength(1)]
        /// <summary>
        /// Имя скипа L | R
        /// </summary>
        public string SkipName { get; set; }

        [MaxLength(1)]
        /// <summary>
        /// Тип сообщения:
        /// "" | E - exceeding, превышение абсолютных значений
        /// F - forbid start, запрет пуска, срабатывание по ярусу
        /// C - clear/close - разовое квитирование
        /// A - acknowledgement - квитирование по ярусу
        /// R - revision - включение режима Ревизия - сброс всех исключений по ярусам
        /// W - work mode - вЫключение режима Ревизия 
        /// </summary>
        public string MsgType { get; set; }

        /// <summary>
        /// Превышение лимита по координате X
        /// </summary>
        public bool Xalm { get; set; }
        /// <summary>
        /// Значение ускорения по координате X
        /// </summary>
        public int X { get; set; }

        /// <summary>
        /// Превышение лимита по координате Y
        /// </summary>
        public bool Yalm { get; set; }
        /// <summary>
        /// Значение ускорения по координате Y
        /// </summary>
        public int Y { get; set; }

        /// <summary>
        /// Превышение лимита по координате Z
        /// </summary>
        public bool Zalm { get; set; }
        /// <summary>
        /// Значение ускорения по координате Z
        /// </summary>
        public int Z { get; set; }

        public string displayX { get { return (MsgType == "F" || MsgType == "C" || MsgType == "A") ? " " : X.ToString(); } }
        public string displayY { get { return (MsgType == "F" || MsgType == "C" || MsgType == "A") ? " " : Y.ToString(); } }
        public string displayZ { get { return (MsgType == "F" || MsgType == "C" || MsgType == "A") ? " " : Z.ToString(); } }

        /// <summary>
        /// Положение скипа
        /// </summary>
        public double Hsk { get; set; }
        /// <summary>
        /// Скорость скипа
        /// </summary>
        public double Vsk { get; set; }

        /// <summary>
        /// Absolute number of skip movement cycle
        /// </summary>
        public int AbsNsk { get; set; }

        public string Prop { get { return (SkipName == "L") ? "Л" : "П"; } }

        public string Direction
        {
            get
            {
                if (Vsk > 0) return "под.";
                else if (Vsk < 0) return "спус.";
                else return "";
            }
        }

        public string HumanMsgType
        {
            get
            {
                switch (MsgType)
                {
                    case "F": return "Запр.";
                    case "C": return "Кв.раз.";
                    case "A": return "Квит.яр.";
                    case "R": return "Ревиз.";
                    case "W": return "Кон.рвз";
                    default: return "Прев.";
                }
            }
        }

        public double Hdisplay
        {
            get
            {
                return (App.HUpDisplay) ? Hsk + App.Hskip : Hsk;
            }
        }

        //public delegate int HskToStageDelegate(double Hsk);
        //public HskToStageDelegate HskToStage;

        public int StageNum
        {
            get
            {
                return HVInquiry.GetStageNum(this.Hsk);
                //if (HskToStage != null) return HskToStage(this.Hsk);
                //else return (int)Hsk;
            }
        }

        /// <summary>
        /// Подсчитывается число ближних по времени и положению алармов
        /// </summary>
        [NotMapped]
        public int NearAlarms { get; set; }

        /// <summary>
        /// Критическое ли число ближайших алармов. Используется для выделения строк в таблице (used to mark rows with color)
        /// </summary>
        public bool NearAlarmsCritical { get { return (NearAlarms >= 3); } }
    }
}
