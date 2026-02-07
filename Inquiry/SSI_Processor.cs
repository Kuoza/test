using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Karst
{
    public class SSI_Processor
    {
        /// <summary>
        /// Вернхяя точка ствола (в мм, точнее - в единицах значений, получаемых с контроллера)
        /// </summary>
        public int H0 { get; set; }
        /// <summary>
        /// Нижняя точка ствола (в мм, точнее - в единицах значений, получаемых с контроллера)
        /// </summary>
        public int HL { get; set; }

        public int SSI_L { get; set; }
        public int SSI_R { get; set; }

        public bool AutoKfi { get; set; }

        public double Kfi { get; set; }

        private int prevSSI;
        public int PrevSSI { get { return prevSSI; } }

        private const int MaxSSI = 16777215;

        private DateTime LastCalibrate = new DateTime();

        public SSI_Processor()
        {
            this.AutoKfi = true;
            this.Kfi = 1.0;
        }

        private int InLoop(int ssi)
        {
            if (Math.Abs(ssi) > (MaxSSI >> 1))
            {
                if (ssi > 0)
                    return (ssi - MaxSSI);
                else
                    return (ssi + MaxSSI);
            }
            else
            {
                return ssi;
            }
        }

        public void Process(int ssiH, int ssiV, out int HskL, out int HskR, out int Vsk)
        {
            //if (this.AutoKfi && SSI_L != SSI_R)
            //if (this.AutoKfi && Math.Abs(SSI_L - SSI_R) > Math.Abs(H0 - HL))    //1.0.0.21
            if (this.AutoKfi && SSI_L != SSI_R && SSI_L!=0 && SSI_R!=0) //1.0.0.25
            {
                double TmpKfi = (double)(H0 - HL) / InLoop(SSI_L - SSI_R);              //1.0.0.31 чтоб не поганился Kfi при случайномсрабатывании привязки
                if ( Math.Abs(TmpKfi) < 500 && Math.Abs(TmpKfi) > 0.05 )                 //1.0.0.31
                    {
                    this.Kfi = (double)(H0 - HL) / InLoop(SSI_L - SSI_R);
                    }
            }
            HskL = (int)( + InLoop(ssiH - SSI_L) * Kfi + H0);
            HskR = (int)( - InLoop(ssiH - SSI_R) * Kfi + H0);
            Vsk = (int)(ssiV * Kfi / 10);

            this.prevSSI = ssiH;
        }

        public void Calibrate(DioDevice dio)
        {
            // do not process if no triggered Up signals
            if (!dio.UpL && !dio.UpR) return;

            // check date/time of prevSSI calibrate
            TimeSpan prevCalibrate = DateTime.Now - this.LastCalibrate;
            //if (prevCalibrate.TotalMinutes < 1.0) return;
            if (prevCalibrate.TotalMinutes < 0.5) return; //1.0.0.25

            // TODO: consider Vsk=0 ?
            if (dio.UpL && !dio.UpR)
            {
                this.SSI_L = this.prevSSI;

                this.LastCalibrate = DateTime.Now;
                this.SaveToFile("ssi.json");
            }
            else if (dio.UpR && !dio.UpL)
            {
                this.SSI_R = this.prevSSI;

                this.LastCalibrate = DateTime.Now;
                this.SaveToFile("ssi.json");
            }
        }

        public void SaveToFile(string FileName)
        {
            string json = new JavaScriptSerializer().Serialize(this);

            string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string dirName = System.IO.Path.GetDirectoryName(exePath);

            StreamWriter File = new StreamWriter(dirName + @"\" + FileName, false);
            File.Write(json);
            File.Flush();
            File.Close();
        }

        public static SSI_Processor LoadFromFile(string FileName)
        {
            string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string dirName = System.IO.Path.GetDirectoryName(exePath);

            StreamReader File = new StreamReader(dirName + @"\" + FileName, true);
            string json = File.ReadToEnd();
            File.Close();

            SSI_Processor ret = (SSI_Processor)new JavaScriptSerializer().Deserialize(json, typeof(SSI_Processor));

            return ret;
        }
    }
}
