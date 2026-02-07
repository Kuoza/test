using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace Karst
{
    public class HVInquiry : Inquirer
    {
        public CycledArray<int> H;
        public CycledArray<int> V;
        public CycledArray<int> H2;

        public SSI_Processor Processor;

        public CycledArray<int> Hl
        {
            get { return (HSkipIndex == "L") ? H : H2; }
        }
        public CycledArray<int> Hr
        {
            get { return (HSkipIndex == "R") ? H : H2; }
        }

        public double Hl_last
        {
            get { return (double)Hl[Index - 1] / 1000; }
        }
        public double Hr_last
        {
            get { return (double)Hr[Index - 1] / 1000; }
        }
        public double Vl_last
        {
            get { return (double)Vl(Index - 1) / 100; }
        }
        public double Vr_last
        {
            get { return (double)Vr(Index - 1) / 100; }
        }

        /// <summary>
        /// Вернхяя точка ствола (в мм, точнее - в единицах значений, получаемых с контроллера)
        /// </summary>
        public int H0 { get; set; }
        /// <summary>
        /// Нижняя точка ствола (в мм, точнее - в единицах значений, получаемых с контроллера)
        /// </summary>
        public int HL { get; set; }
        /// <summary>
        /// Индекс положения скипа, приходящего с контроллера (L / R)
        /// </summary>
        public string HSkipIndex { get; set; }

        /// <summary>
        /// Объект для управления устройством
        /// </summary>
        private HVDevice Device;

        public override event EventHandler<DataRecievedEventArgs> DataReceived;

        /// <summary>
        /// Movement cycle ends if skip is closer to H0 than CycleEndedDelta mm
        /// </summary>
        public int CycleEndedDelta = 2000;
        public event EventHandler HlCycleEnded;
        public event EventHandler HrCycleEnded;

        /// <summary>
        /// Задержка перед выполнением следующего цикла чтения данных (мс)
        /// </summary>
        public const int PauseBetweenPosts = 5;

        /// <summary>
        /// Время последнего чтения Hsk
        /// </summary>
        public TimeSpan LastHskReadTime;
        /// <summary>
        /// Время последнего чтения Vsk
        /// </summary>
        public TimeSpan LastVskReadTime;
        public TimeSpan QueryTimeSum = new TimeSpan(0);
        public long TotalRequests = 0;
        /// <summary>
        /// How much indexes were filled by linear
        /// </summary>
        public long Skips = 0;

        /// <summary>
        /// array of coordinates of stages
        /// </summary>
        public static double[] Stages;
        public static int StageOffset = 0;
        public static double[] StagesThreshold;

        public HVInquiry(HVDevice device)
        {
            H = new CycledArray<int>(Length);
            V = new CycledArray<int>(Length);
            H2 = new CycledArray<int>(Length);
            Device = device;
            Status = InquirerStatus.Initialization;

            // read Stages.csv file
            try
            {
                HVInquiry.Stages = this.LoadStagesFromFile();
            }
            catch (SystemException exc)
            {
                MessageBox.Show("Ошибка чтения файла ярусов Stages.csv: " + exc.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public double[] LoadStagesFromFile()
        {
            string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
            string dirName = System.IO.Path.GetDirectoryName(exePath);

            StreamReader File;
            try
            {
                File = new StreamReader(dirName + @"\" + "Stages.csv", true);
            }
            catch
            {
                throw new IOException("Не могу открыть файл Stages.csv");
            }
            double[] stages = new double[2000];     // will redim it later
            int maxStageNum = 0, minStageNum = 0;
            while (File.Peek() >= 0)
            {
                string line = File.ReadLine();
                string[] parts = line.Split(',');
                if (parts.Length < 2)
                {
                    throw new IOException("Строка в Stages.csv в неверном формате: " + line);
                }
                try
                {
                    int stageNum = Int32.Parse(parts[0]);
                    double stageH = Double.Parse(parts[1]);
                    stages[stageNum + 1000] = stageH;

                    if (stageNum > maxStageNum)
                    {
                        maxStageNum = stageNum;
                    }
                    if (stageNum < minStageNum)
                    {
                        minStageNum = stageNum;
                    }
                }
                catch (SystemException)
                {
                    throw new IOException("Строка в Stages.csv в неверном формате: " + line);               
                }

            }
            File.Close();

            // redim stage
            double[] result = new double[maxStageNum - minStageNum + 1];
            /*
            if (result[0] == 0)
            {
                result[0] = result[1] + 10;
            }
            */
            //Array.Copy(stages, result, maxStageNum + 1);
            Array.Copy(stages, 1000 + minStageNum, result, 0, result.Length);
            HVInquiry.StageOffset = minStageNum;

            HVInquiry.StagesThreshold = new double[result.Length];
            //HVInquiry.StagesThreshold[0] = result[0] - 10;
            for (int i = 1; i < result.Length; i++)
            {
                HVInquiry.StagesThreshold[i - 1] = (result[i - 1] + result[i]) / 2;
            }
            HVInquiry.StagesThreshold[result.Length - 1] = result[result.Length - 1] + 1000;

            return result;
        }

        /// <summary>
        /// Возвращает положение второго скипа по положению первого, исходя из длины ствола
        /// </summary>
        /// <param name="Hsk"></param>
        /// <returns></returns>
        public int OtherH(int Hsk)
        {
            // TODO: use Processor to calculate another H
            return H0 + HL - Hsk;
        }

        /// <summary>
        /// Returns Stage number nearest to Hsk
        /// </summary>
        /// <param name="Hsk"></param>
        /// <returns></returns>
        public static int GetStageNum(double Hsk, int startIndex = 0)
        {
            // return stage num by Stages table
            if (startIndex < 0) startIndex = 0;
            int i = Array.FindIndex(HVInquiry.StagesThreshold, startIndex, (x => x > Hsk));
            if (i == -1) return HVInquiry.Stages.Length - 1 + HVInquiry.StageOffset;
            //if (i == 0) return HVInquiry.StageOffset;
            return i + HVInquiry.StageOffset;

            /*
            // comapare distance to (i) and (i-1) stage
            double d1 = Math.Abs(Hsk - HVInquiry.Stages[i]);
            double d2 = Math.Abs(Hsk - HVInquiry.Stages[i - 1]);
            if (d1 < d2) return i;
            else return i - 1;
            */
            //return (int)Math.Round(Hsk / 4);
        }

        public static double GetHofStage(int StageNum)
        {
            int stageIndex = StageNum-+ HVInquiry.StageOffset;
            // edge cases
            if (stageIndex < 0) stageIndex = 0;
            if (stageIndex >= HVInquiry.Stages.Length) stageIndex = HVInquiry.Stages.Length - 1;

            return HVInquiry.Stages[stageIndex];

        }

        /// <summary>
        /// Скорость левого скипа в заданной точке
        /// </summary>
        /// <param name="i"></param>
        /// <returns></returns>
        public int Vl(long i)
        {
            return (HSkipIndex == "L") ? V[i] : -V[i];
        }
        /// <summary>
        /// Скорость правого скипа в заданной точке
        /// </summary>
        /// <param name="i"></param>
        /// <returns></returns>
        public int Vr(long i)
        {
            return (HSkipIndex == "L") ? -V[i] : +V[i];
        }

        public override void Start()
        {
            bool init = Device.InitCommPort();
            //this.StartTime = DateTime.Now;
            WaitForStart();
            TimeElapsed teHread = new TimeElapsed(), teVread = new TimeElapsed();
            DateTime dtHskRead = default(DateTime), dtVskRead;

            // state of CycleEnded trigger
            bool HlTriggered = false, HrTriggered = false;

            try
            {
                while (DoInquiry)   // пока поток не останавливают, продолжать опрос
                {
                    CheckTimeChange();

                    // получить текущие Hsk, Vsk
                    int Hsk, Vsk, Hsk2;
                    bool ok;
                    if (Device.CanReadHVSimultaneous)
                    {
                        teHread.Elapsed();
                        InquirerStatus oldStatus = Status;
                        // чтение
                        TotalRequests++;
                        ok = Device.ReadHV(out Hsk, out Vsk);
                        // чтение прошло неудачно - повторить
                        if (ok)
                        {
                            // transform raw data from device to real Hl, Hr, Vsk
                            if (Device.ProcessingNeeded && Processor != null)
                            {
                                int ssiH = Hsk, ssiV = Vsk;
                                Processor.Process(ssiH, ssiV, out Hsk, out Hsk2, out Vsk);
                            }

                            Status = InquirerStatus.Ok;
                            // фиксируем время
                            LastHskReadTime = LastVskReadTime = teHread.Elapsed();
                            if (TotalRequests > 1) {
                                QueryTimeSum += (dtHskRead - Device.LastReceivedDate);
                            }
                            dtHskRead = dtVskRead = Device.LastReceivedDate;
                            // логирование
                            if (oldStatus != InquirerStatus.Ok)
                                App.Logger.Log(this.Name, "Связь установлена");
                        }
                        else
                        {
                            // если не можем прочитать более 0.3 сек - нет соединения
                            if ((DateTime.Now - dtHskRead).TotalSeconds > 0.3)
                            {
                                Status = InquirerStatus.NoConnection;
                                // логирование
                                if ((oldStatus == InquirerStatus.Ok) || (oldStatus == InquirerStatus.Initialization))
                                    App.Logger.Log(this.Name, "Ошибка чтения положения и скорости");
                            }
                            else
                            {
                                // не заполняем нулями массивы в течение таймаута, а пробуем прочитать еще 
                                Thread.Sleep(PauseBetweenPosts);
                                continue;
                            }
                        }
                    }
                    else
                    {
                        // чтение Hsk
                        teHread.Elapsed();
                        ok = Device.ReadHsk(out Hsk);
                        LastHskReadTime = teHread.Elapsed(); dtHskRead = DateTime.Now;
                        // чтение Vsk
                        teVread.Elapsed();
                        Device.ReadVsk(out Vsk);
                        LastVskReadTime = teVread.Elapsed(); dtVskRead = DateTime.Now;
                    }
                    // запись полученных значений в массив
                    DateTime dtI = (ok) ? dtHskRead : DateTime.Now;
                    long newIndex = GetActualIndex(dtI) + 1;
                    // заполнение массивов новыми данными по линейному закону
                    int oldHsk = 0, oldVsk = 0;
                    if (newIndex - Index > 0)
                    {
                        oldHsk = H[Index - 1];
                        oldVsk = V[Index - 1];
                        Skips += (newIndex - Index - 1);
                        for (long i = Index; i < newIndex; i++)
                        {
                            H[i] = (int)((double)(Hsk - oldHsk) / (newIndex - Index) * (i - Index + 1) + oldHsk);
                            V[i] = (int)((double)(Vsk - oldVsk) / (newIndex - Index) * (i - Index + 1) + oldVsk);
                            if (ok)
                                // TODO: use Processor to calculate another H
                                H2[i] = H0 + HL - H[i];
                            else H2[i] = 0;
                        }
                    }
                    else
                    {
                        H[newIndex] = Hsk;
                        V[newIndex] = Vsk;
                        H2[newIndex] = H0 + HL - Hsk;
                    }
                    // массивы заполнены, обновляем индекс
                    DataRecievedEventArgs drea = new DataRecievedEventArgs(Index, newIndex - Index);
                    Index = newIndex;

                    // появились новые данные
                    DataReceived?.Invoke(this, drea);

                    // trigger CycleEnded event
                    if (Status == InquirerStatus.Ok)
                    {
                        if (Math.Abs(Hl[Index - 1] - H0) < CycleEndedDelta)
                        {
                            if (!HlTriggered)
                            {
                                HlCycleEnded?.Invoke(this, EventArgs.Empty);
                                HlTriggered = true;
                                HrTriggered = false;
                            }
                        }
                        else
                        {
                            // TODO: remove to start only full new cycle (left on the top, then right one, then left, etc)
                            HlTriggered = false;

                            if (Math.Abs(Hr[Index - 1] - H0) < CycleEndedDelta)     //правый привязывать только если левый не у привязки 1.0.0.10
                            {
                                if (!HrTriggered)
                                {
                                    HrCycleEnded?.Invoke(this, EventArgs.Empty);
                                    HrTriggered = true;
                                    HlTriggered = false;
                                }
                            }
                            else
                            {
                                // TODO: remove to start only full new cycle (left on the top, then right one, then left, etc)
                                HrTriggered = false;
                            }
                        }
                    }

                    // TODO: пауза между посылками к РПУ сейчас не менее 10 мс - может убрать Thread.Sleep?
                    Thread.Sleep(PauseBetweenPosts);
                }
            }
            catch (ThreadAbortException)
            {
            }
            catch (SystemException exc)
            {
                if (!(exc is TaskCanceledException))
                {
                    string msg = App.Logger.LogError(this.Name + ": ОШИБКА В ПОТОКЕ чтения положения и скорости! Программа будет завершена.", exc);
                    //MessageBox.Show(msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);   v1.0.0.11
                    /*Thread.Sleep(10000);    //v1.0.0.11
                    if (App.DemoMode)
                        System.Diagnostics.Process.Start(System.Windows.Forms.Application.ExecutablePath, " -DEMO"); // to start new instance of application
                    else
                        System.Diagnostics.Process.Start(System.Windows.Forms.Application.ExecutablePath); // to start new instance of application*/ //v1.0.0.28
                    System.Diagnostics.Process.GetCurrentProcess().Kill();
                }
            }
            catch (Exception exc)
            {
                string msg = App.Logger.LogError(this.Name + ": СЕРЬЕЗНАЯ ОШИБКА В ПОТОКЕ! Программа будет завершена.", exc);
                //MessageBox.Show(msg, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);   v1.0.0.11
                /*Thread.Sleep(10000);    //v1.0.0.11
                if (App.DemoMode)
                    System.Diagnostics.Process.Start(System.Windows.Forms.Application.ExecutablePath, " -DEMO"); // to start new instance of application
                else
                    System.Diagnostics.Process.Start(System.Windows.Forms.Application.ExecutablePath); // to start new instance of application*/ //v1.0.0.28
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }
            finally
            {
                if (Device != null)
                {
                    Device.ClosePort();
                }
            }
        }

    }
}
